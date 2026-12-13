using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// F2 (#81): optional LLM fallback for calls the parser does not understand (default off). Only when the airfield controller would answer "say again":
/// transcript, situation and the radio wheel entries that fit right now go to an OpenAI-compatible chat endpoint; the model may only pick one of
/// those entries (or none), plus a destination for entries that take one. Above LlmMinConfidence the entry runs like from the wheel, below it,
/// on a timeout or an error the controller says "say again" as before. It cannot invent a clearance, it only maps onto calls the app knows.
static class LlmFallback
{
    static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };   // per call: LlmTimeoutMs
    internal record Entry(string Label, string Text, bool Dest);
    internal record Pick(string Text, double Conf, string Label);

    /// Test hook: replaces the HTTP call (transcript prompt -> model content or null); Sync = run in the calling thread.
    internal static Func<string, string, string?>? Asker;
    internal static bool Sync;

    static readonly Regex AtcEntry = new(@"^(?:Ground|Tower|Approach|Center): ");

    /// Airfield controller entries of the radio wheel (Ground, Tower, Approach, Center, also in submenus) that fit right now (Program.WheelFits), modules switched off removed.
    internal static List<Entry> Entries(Func<string, bool> fits)
    {
        var l = new List<Entry>();
        void Walk(IEnumerable<Wheel.Item> xs)
        {
            foreach (var i in Wheel.Mod(xs))
            {
                if (i.Text != null && AtcEntry.IsMatch(i.Text) && fits(i.Text) && l.All(e => e.Text != i.Text)) l.Add(new(i.Label, i.Text, i.Sub is { Length: 0 }));
                if (i.Sub is { Length: > 0 } s) Walk(s);
            }
        }
        Walk(Wheel.All.Where(i => i.Label is "Ground" or "Tower" or "Approach" or "Center"));
        return l;
    }

    /// Should the fallback be asked? Only for "say again" of the airfield controller: not understood (F1 reason) or uncertain recognition (from ExpConf).
    internal static bool Wanted((string Why, string? Hint)? reason, IReadOnlyList<Msg> msgs, bool unsure) =>
        msgs.Count > 0 && msgs.All(m => m.Role == "Info" || m.Text.EndsWith(", say again.")) && msgs.Any(m => m.Text.EndsWith(", say again."))
        && (unsure || reason is { Why: var w } && w.StartsWith("nicht verstanden"));

    internal static string System(IReadOnlyList<Entry> entries, IEnumerable<string> dests) =>
        "You map a pilot's radio call to air traffic control onto one entry of a fixed list. The speech recognition text may contain errors. " +
        "Answer only with JSON: {\"entry\": <number of the entry or 0 for none>, \"confidence\": <0 to 1>, \"destination\": \"<airfield name or empty>\"}. " +
        "Pick 0 when the call does not clearly mean one entry. Never pick an entry the pilot did not ask for. A destination only for entries marked [destination], from the airfield list.\n" +
        "Entries:\n" + string.Join("\n", entries.Select((e, i) => $"{i + 1}. {e.Text[(e.Text.IndexOf(':') + 2)..]} ({e.Text[..e.Text.IndexOf(':')]}){(e.Dest ? " [destination]" : "")}")) +
        "\nAirfields: " + string.Join(", ", dests);

    /// #89 (rmac7664): the numbered list the model was offered, one line for atc-debug.txt (was the right entry even in there?)
    internal static string Offered(IReadOnlyList<Entry> entries) => entries.Count == 0 ? "-" : string.Join(" | ", entries.Select((e, i) => $"{i + 1}. {e.Text}{(e.Dest ? " [destination]" : "")}"));

    internal static string User(string transcript, string station, string phase, bool ground) =>
        $"Controller: {station}. Aircraft {(ground ? "on the ground" : "airborne")}, phase {phase}.\nPilot said: \"{transcript}\"";

    /// Model answer -> entry text (with " to {destination}" for entries that take one and a known airfield); null = none or below the threshold.
    internal static Pick? Parse(string? content, IReadOnlyList<Entry> entries, IReadOnlyCollection<string> dests, double min)
    {
        if (content == null) return null;
        var m = Regex.Match(content, @"\{.*\}", RegexOptions.Singleline);   // also inside a code block
        if (!m.Success) return null;
        try
        {
            using var d = JsonDocument.Parse(m.Value);
            var r = d.RootElement;
            int n = r.TryGetProperty("entry", out var e) ? e.ValueKind == JsonValueKind.Number ? e.GetInt32() : e.ValueKind == JsonValueKind.String && int.TryParse(e.GetString(), out var es) ? es : 0 : 0;
            double c = r.TryGetProperty("confidence", out var cf) && cf.ValueKind == JsonValueKind.Number ? cf.GetDouble() : 0;
            if (n < 1 || n > entries.Count || !(c >= min) || c > 1) return null;
            var en = entries[n - 1];
            var dest = r.TryGetProperty("destination", out var ds) && ds.ValueKind == JsonValueKind.String ? ds.GetString() ?? "" : "";
            var known = dests.FirstOrDefault(x => x.Equals(dest.Trim(), StringComparison.OrdinalIgnoreCase));
            return new(en.Dest && known != null ? $"{en.Text} to {known}" : en.Text, c, en.Label);
        }
        catch (Exception x) when (x is JsonException or InvalidOperationException or FormatException) { return null; }
    }

    static string Key => Program.Cfg.LlmApiKey != "" ? Program.Cfg.LlmApiKey : Program.Cfg.AsrApiKey;

    /// One chat completion (OpenAI-compatible, JSON answer); null on timeout, error or an empty answer.
    internal static string? Ask(string system, string user)
    {
        if (Asker != null) return Asker(system, user);
        try
        {
            using var cts = new CancellationTokenSource(Math.Clamp(Program.Cfg.LlmTimeoutMs, 500, 30000));
            using var req = new HttpRequestMessage(HttpMethod.Post, Program.Cfg.LlmApiUrl);
            if (Key != "") req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Key);
            req.Content = new StringContent(JsonSerializer.Serialize(new
            {
                model = Program.Cfg.LlmModel,
                messages = new[] { new { role = "system", content = system }, new { role = "user", content = user } },
                response_format = new { type = "json_object" },
            }), Encoding.UTF8, "application/json");
            using var res = Http.Send(req, cts.Token);
            using var rd = new StreamReader(res.Content.ReadAsStream(cts.Token));   // #93: synchronous, no thread pool continuation (busy server: waited 8 s with LlmTimeoutMs 3000)
            var body = rd.ReadToEnd();
            if (!res.IsSuccessStatusCode) throw new HttpRequestException($"{(int)res.StatusCode} {body[..Math.Min(200, body.Length)]}");
            using var d = JsonDocument.Parse(body);
            return d.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or OperationCanceledException or AggregateException or JsonException or IOException or KeyNotFoundException or InvalidOperationException or UriFormatException or IndexOutOfRangeException)
        {
            Program.Trace("FEHLER", $"LLM-Fallback {Program.Cfg.LlmApiUrl}: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    /// Asks in the background (Sync: right away); found -> pick(text), otherwise none(). Every fallback is logged (transcript, entry, confidence).
    internal static void Run(string cs, string transcript, string system, string user, IReadOnlyList<Entry> entries, IReadOnlyCollection<string> dests, Action<Pick> pick, Action none)
    {
        void Go()
        {
            var t0 = Environment.TickCount64;
            Program.Trace("LLM", $"{cs}: angeboten {Offered(entries)}");
            var raw = AskHard(system, user);
            var p = Parse(raw, entries, dests, Program.Cfg.LlmMinConfidence);
            Program.Log(FormattableString.Invariant($"[LLM] {cs}: \"{transcript}\" -> {(p == null ? "keine Zuordnung" : $"\"{p.Text}\" ({p.Conf:0.00})")}, {Environment.TickCount64 - t0} ms"));
            Program.Trace("LLM", $"{cs}: Antwort {raw ?? "-"}");
            try { if (p != null) pick(p); else none(); }
            catch (Exception e) { Program.Log($"[LLM] {cs}: {e}"); }
        }
        if (Sync) Go(); else new Thread(Go) { IsBackground = true, Name = "LLM" }.Start();   // #93: own thread, not the (possibly busy) thread pool
    }

    /// #93 (rmac7664): LlmTimeoutMs as a hard limit. The request runs on its own thread; no answer by then = no match, the late answer is dropped.
    internal static string? AskHard(string system, string user)
    {
        string? r = null;
        var th = new Thread(() => r = Ask(system, user)) { IsBackground = true, Name = "LLM-Anfrage" };
        th.Start();
        var ms = Math.Clamp(Program.Cfg.LlmTimeoutMs, 500, 30000);
        if (th.Join(ms + 200)) return r;
        Program.Trace("FEHLER", $"LLM-Fallback: keine Antwort nach {ms} ms (LlmTimeoutMs), aufgegeben");
        return null;
    }

    /// #93 (rmac7664): a match answers only on the frequency it was made on. Ground, Tower, Approach and Departure of the airfield count as one (the tower logic routes between them);
    /// a match for another station (Center, AWACS, tanker …) from an airfield frequency is dropped.
    internal static bool SameStation(string callRole, string pick)
    {
        var pr = pick.Contains(':') ? pick[..pick.IndexOf(':')] : "";
        static bool Field(string r) => r is "Ground" or "Tower" or "Approach" or "Departure";
        return pr == callRole || Field(pr) && Field(callRole);
    }

    /// Self-test: entry list from the wheel, answer parsing (threshold, range, destination), the request to a fake endpoint, timeout -> null.
    internal static void SelfTest()
    {
        var all = Entries(_ => true);
        var gnd = Entries(t => t is "Ground: request startup" or "Ground: request IFR clearance" or "Range: in hot");
        var dests = new[] { "Kutaisi", "Batumi" };
        var (p1, p2, p3, p4, p5, p6) = (Parse("""{"entry": 2, "confidence": 0.8, "destination": "batumi"}""", gnd, dests, 0.6), Parse("""{"entry": 1, "confidence": 0.5}""", gnd, dests, 0.6),
            Parse("""{"entry": 0, "confidence": 0.9}""", gnd, dests, 0.6), Parse("""{"entry": 7, "confidence": 0.9}""", gnd, dests, 0.6), Parse("```json\n{\"entry\": \"1\", \"confidence\": 0.95, \"destination\": \"Mars\"}\n```", gnd, dests, 0.6),
            Parse("no idea", gnd, dests, 0.6));
        var sys = System(gnd, dests);
        if (Offered(gnd) != "1. Ground: request startup | 2. Ground: request IFR clearance [destination]" || Offered(Array.Empty<Entry>()) != "-")
            throw new Exception($"LLM-Fallback #89: angebotene Liste fürs Debug-Log: {Offered(gnd)}");
        if (all.Count < 20 || !all.Any(e => e.Text == "Tower: request S F O") || all.Any(e => !Regex.IsMatch(e.Text, "^(Ground|Tower|Approach|Center): "))
            || gnd.Count != 2 || gnd[0].Text != "Ground: request startup" || !gnd[1].Dest || gnd[0].Dest
            || p1?.Text != "Ground: request IFR clearance to Batumi" || p2 != null || p3 != null || p4 != null || p5?.Text != "Ground: request startup" || p6 != null
            || !sys.Contains("1. request startup (Ground)") || !sys.Contains("2. request IFR clearance (Ground) [destination]") || !sys.Contains("Airfields: Kutaisi, Batumi"))
            throw new Exception($"LLM-Fallback Einträge/Antwort: {all.Count} {gnd.Count} {p1?.Text} {p2?.Text} {p3?.Text} {p4?.Text} {p5?.Text} / {sys}");
        bool w1 = Wanted(("nicht verstanden (Phase Parked, am Boden): bogidobe", null), new[] { new Msg("Ground", "Enfield 1 1, say again.") }, false),
             w2 = Wanted(null, new[] { new Msg("Ground", "Enfield 1 1, say again.") }, true),
             w3 = Wanted(null, new[] { new Msg("Ground", "Enfield 1 1, say again.") }, false),   // "say again" from the logic for another reason
             w4 = Wanted(("kein Rufzeichen erkannt: x", "hint"), new[] { new Msg("Ground", "Station calling Kutaisi Ground, say again your callsign.") }, false),
             w5 = Wanted(("nicht verstanden", null), new[] { new Msg("Ground", "Enfield 1 1, negative, you are on the ground, say request.") }, false);
        if (!w1 || !w2 || w3 || w4 || w5) throw new Exception($"LLM-Fallback wann: {w1} {w2} {w3} {w4} {w5}");
        if (Program.MaskKey("{ \"LlmApiKey\": \"sk-llm\" }", "***") != "{ \"LlmApiKey\": \"***\" }") throw new Exception("LLM-Fallback: Schlüssel im Log/Diagnose-Zip nicht maskiert");

        var (url, key, asr, model, tmo) = (Program.Cfg.LlmApiUrl, Program.Cfg.LlmApiKey, Program.Cfg.AsrApiKey, Program.Cfg.LlmModel, Program.Cfg.LlmTimeoutMs);
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        string request = "";
        var srv = new Thread(() =>
        {
            for (int n = 0; n < 2; n++)
            {
                using var c = l.AcceptTcpClient();
                var s = c.GetStream();
                var buf = new MemoryStream();
                var b = new byte[65536];
                int len = -1;
                while (len < 0 || buf.Length < len)
                {
                    int k = s.Read(b, 0, b.Length);
                    if (k == 0) break;
                    buf.Write(b, 0, k);
                    var txt = Encoding.UTF8.GetString(buf.ToArray());
                    int h = txt.IndexOf("\r\n\r\n");
                    if (h >= 0 && len < 0) len = h + 4 + int.Parse(Regex.Match(txt, @"Content-Length: (\d+)", RegexOptions.IgnoreCase).Groups[1].Value);
                }
                if (n == 1) { Thread.Sleep(1500); continue; }   // too slow: the client gives up
                request = Encoding.UTF8.GetString(buf.ToArray());
                var body = """{"choices":[{"message":{"role":"assistant","content":"{\"entry\": 1, \"confidence\": 0.9, \"destination\": \"\"}"}}]}""";
                s.Write(Encoding.UTF8.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}"));
            }
        }) { IsBackground = true };
        srv.Start();
        try
        {
            (Program.Cfg.LlmApiUrl, Program.Cfg.LlmApiKey, Program.Cfg.AsrApiKey, Program.Cfg.LlmModel, Program.Cfg.LlmTimeoutMs) = ($"http://127.0.0.1:{port}/v1/chat/completions", "", "sk-asr", "test-model", 800);
            var ans = Ask(sys, User("Kutaisi Ground, Enfield 1-1, bogidobe", "Kutaisi Ground", "Parked", true));
            var sw = global::System.Diagnostics.Stopwatch.StartNew();
            var slow = Ask(sys, "x");
            if (Parse(ans, gnd, dests, 0.6)?.Text != "Ground: request startup" || slow != null || sw.ElapsedMilliseconds > 1400
                || !request.StartsWith("POST /v1/chat/completions") || !request.Contains("Authorization: Bearer sk-asr") || !request.Contains("\"model\":\"test-model\"")
                || !request.Contains("json_object") || !request.Contains("bogidobe") || !request.Contains("request startup (Ground)"))
                throw new Exception($"LLM-Fallback Anfrage: {ans} / langsam {slow} {sw.ElapsedMilliseconds} ms / {request[..Math.Min(300, request.Length)]}");
        }
        finally
        {
            l.Stop();
            (Program.Cfg.LlmApiUrl, Program.Cfg.LlmApiKey, Program.Cfg.AsrApiKey, Program.Cfg.LlmModel, Program.Cfg.LlmTimeoutMs) = (url, key, asr, model, tmo);
        }
        // #93: hard timeout even when the answer comes late; a match only for the station of the frequency
        var (ask0, tmo0) = (Asker, Program.Cfg.LlmTimeoutMs);
        try
        {
            (Asker, Program.Cfg.LlmTimeoutMs) = ((_, _) => { Thread.Sleep(2500); return "late"; }, 500);
            var sw2 = global::System.Diagnostics.Stopwatch.StartNew();
            var late = AskHard("s", "u");
            if (late != null || sw2.ElapsedMilliseconds > 1200) throw new Exception($"LLM-Fallback #93: LlmTimeoutMs keine harte Grenze: {late} nach {sw2.ElapsedMilliseconds} ms");
        }
        finally { (Asker, Program.Cfg.LlmTimeoutMs) = (ask0, tmo0); }
        if (SameStation("Departure", "Center: checking in") || !SameStation("Departure", "Approach: checking in") || !SameStation("Tower", "Ground: request taxi") || !SameStation("Center", "Center: checking in"))
            throw new Exception("LLM-Fallback #93: Zuordnung nur für den Lotsen der Frequenz");
        Console.WriteLine("OK   #93 LLM-Fallback: LlmTimeoutMs harte Grenze, Zuordnung nur für den Lotsen der gerufenen Frequenz (kein Center-Ruf von der Departure-Frequenz)");
        Console.WriteLine("OK   F2 LLM-Fallback (#81): Einträge aus dem Funkrad (nur Lotsen, nur passende), Antwort mit Schwelle/Bereich/Ziel, nur bei \"say again\" (nicht verstanden oder unsicher), Anfrage mit AsrApi-Schlüssel und JSON-Format, Zeitüberschreitung -> keine Zuordnung, angebotene Liste im Debug-Log (#89)");
    }
}
