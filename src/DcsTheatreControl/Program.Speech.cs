using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using NAudio.Wave;

namespace DcsTheatreControl;
static partial class Program
{
    /// In-game text only (TTS unchanged), forum Killg0re NL: JTAC 9-line one item per line like DCS's own JTAC.
    /// Forum: numbers as digits ("altimeter 2992", "251.5", "Enfield 1-1"); a single digit word stays a word ("case one", "fox two").
    internal static string ShownText(string role, string text)
    {
        bool jtac = role is "JTAC" or "FACA";
        if (jtac) text = GridWords.Replace(text, GridShown);   // before the digit chains: "grid 37T GH 2621 keypad 7" as pilots write it
        text = DigitChain.Replace(text, ShownDigits);
        // #34: 9-line one numbered line per item like the DCS JTAC ("4. Elevation 660 feet"), the voice keeps "Line 4, ..." with its pause
        return jtac ? Regex.Replace(Regex.Replace(text, @"\. (?=Line [1-9]\b|Remarks\b|Read back\b)", ".\n"), @"(?m)^Line ([1-9]), (.)", m => m.Groups[1].Value + ". " + m.Groups[2].Value.ToUpperInvariant()) : text;
    }
    const string Dg = "(?i:zero|one|two|three|four|five|six|seven|eight|nine|niner)";
    static readonly Regex GridWords = new($@"\b(?<k>grid|MGRS) (?<z>{Dg}(?: {Dg})*) (?<b>[a-z]+), (?<c>[a-z]+) (?<d>[a-z]+), (?<e>{Dg}(?: {Dg})*), (?<n>{Dg}(?: {Dg})*)(?:, keypad (?<p>{Dg}))?");
    static string GridShown(Match m)
    {
        string Num(string w) => string.Concat(w.Split(' ').Select(x => x.Equals("nine", StringComparison.OrdinalIgnoreCase) ? "9" : Array.IndexOf(Tower.DigitWords, x.ToLowerInvariant()).ToString()));
        string Ch(string w) => char.ToUpperInvariant(w[0]).ToString();
        string e = Num(m.Groups["e"].Value), n = Num(m.Groups["n"].Value);
        var head = $"{m.Groups["k"].Value} {Num(m.Groups["z"].Value)}{Ch(m.Groups["b"].Value)} {Ch(m.Groups["c"].Value)}{Ch(m.Groups["d"].Value)}";
        return m.Groups["p"].Success ? $"{head} {e}{n} keypad {Num(m.Groups["p"].Value)}" : $"{head} {e} {n}";
    }
    static readonly Regex DigitChain = new($@"(?:\b(?<name>[A-Z][a-z]+) )?\b(?<n>{Dg}(?: (?:(?i:decimal|point) )?{Dg})*)\b");
    static readonly HashSet<string> PlainNumber = new(StringComparer.OrdinalIgnoreCase)
    {
        "Alpha", "Alfa", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel", "India", "Juliett", "Kilo", "Lima", "Mike", "November", "Oscar", "Papa", "Quebec", "Romeo", "Sierra", "Tango", "Uniform", "Victor", "Whiskey", "Xray", "Yankee", "Zulu",
        "Runway", "Angels", "Heading", "Channel", "Spot", "Stand", "Gate", "Line", "Case", "State", "Number", "Fox", "Track", "Radial", "Bearing", "Approach", "Tower", "Ground", "Departure", "Center",
        "Temperature", "Dewpoint", "Visibility", "Wind", "Time", "Pattern", "Squawk", "Altimeter", "Information", "Frequency", "Contact"   // ATIS/weather: "Temperature one niner" is 19
    };
    static string ShownDigits(Match m)
    {
        string name = m.Groups["name"].Value, chain = m.Groups["n"].Value;
        if (name != "" && Regex.IsMatch(name, $"^{Dg}$")) { chain = name + " " + chain; name = ""; }   // "Niner one" is a number, not a callsign
        var w = chain.Split(' ').Select(x => x.ToLowerInvariant() is "decimal" or "point" ? "." : x.ToLowerInvariant() == "nine" ? "9" : Array.IndexOf(Tower.DigitWords, x.ToLowerInvariant()).ToString()).ToArray();
        var pre = name != "" ? name + " " : "";
        if (w.Contains(".")) return pre + string.Concat(w);   // "five point niner" -> 5.9
        if (w.Length == 1) return m.Value;
        return name != "" && w.Length == 2 && !PlainNumber.Contains(name) ? $"{name} {w[0]}-{w[1]}" : pre + string.Concat(w);
    }

    // ------------------------------------------------------------ Speech recognition (whisper.cpp)
    /// Text and mean word confidence (0–1, Whisper token probabilities from -ojf).
    /// role: controller of the receiving frequency (SrsRole/FreqRoute, null = unknown, local push-to-talk), via: airfield of that frequency.
    static (string Text, double Conf) Transcribe(string wav, Pilot? p = null, bool keep = true, string? role = null, Airfield? via = null)
    {
        string cs, prompt;
        List<string> names;   // expected names: a word one letter off becomes the name (Tower.FixNames)
        lock (TowerLock)
        {
            var h = p ?? Host();   // A141: callsign and airfield of the sender (SRS), otherwise of the host
            cs = h?.Callsign ?? Cfg.Callsign;
            names = Fields.SelectMany(f => new[] { f.Name, f.Callsign }).Concat(PromptNames(role, h)).Concat(PromptNames(null, h)).Concat(Pilots.Values.Select(x => x.Callsign)).Append(cs).ToList();
            prompt = WhisperPrompt(role, via ?? (h?.Lead ?? h)?.Active?.F ?? Fields[0], Fields, PromptNames(role, h),
                                   (h?.SlotCallsign is { Length: > 0 } sc && sc != cs ? $"{sc}, {cs}" : cs)   // slot call sign too ("Trident 5-1" with own "Victory 9-1")
                                   + (role == "Carrier" && h?.Modex is { Length: > 0 } mx ? $", {mx}" : ""),   // #12: board number on the carrier frequencies ("Marshal, 103, ...")
                                   h?.Tel != null && role is null or "Ground" or "Tower" or "Approach" or "Departure" ? LlmFallback.Entries(WheelFits(h)).Select(x => x.Text).ToList() : null);   // #89: calls that fit now
        }
        var model = Path.Combine(Root, "models", "ggml-small.en.bin");   // small: significantly fewer mishearings than base, ~1.7 s instead of 0.5 s
        if (!File.Exists(model)) model = Path.Combine(Root, "models", "ggml-base.en.bin");
        var sw = Stopwatch.StartNew();
        if (Cfg.AsrApiUrl != "" && AsrApi.Transcribe(wav, prompt) is { } api)   // #11: endpoint first, local whisper if it fails
        {
            Trace("WHISPER", $"{Path.GetFileName(wav)} API {Cfg.AsrApiModel} {sw.ElapsedMilliseconds} ms conf {api.Conf:0.00} (Sender {cs}, Prompt {role ?? "allgemein"}): {api.Text}");
            if (keep) Keep(wav, api.Text);
            return (Tower.FixNames(api.Text, names), api.Conf);
        }
        AsrServer.Ensure(model, Cfg.AsrGpu ? asrDev : -1);   // resident whisper-server (background start; until it answers whisper-cli below)
        if (AsrServer.Up)
        {
            AsrGate.Wait();
            (string Text, double Conf)? sr;
            try { sr = AsrServer.Transcribe(wav, prompt); } finally { AsrGate.Release(); }
            if (sr is { } srv)   // failure: server stopped by AsrServer (GPU -> asrDev CPU), whisper-cli takes this call
            {
                Trace("WHISPER", $"{Path.GetFileName(wav)} {Path.GetFileName(model)} server {(AsrServer.Dev < 0 ? "CPU" : $"GPU {AsrServer.Dev}")} {sw.ElapsedMilliseconds} ms conf {srv.Conf:0.00} (Sender {cs}, Prompt {role ?? "allgemein"}): {srv.Text}");
                if (keep) Keep(wav, srv.Text);
                return (Tower.FixNames(srv.Text, names), srv.Conf);
            }
        }
        var json = Path.ChangeExtension(wav, null);   // -of: <wav without extension>.json
        try { File.Delete(json + ".json"); } catch (IOException) { }   // do not read old confidence
        var exe = Path.Combine(Root, "tools", "whisper", "Release", "whisper-cli.exe");
        string[] args = { "-m", model, "-t", AsrThreads.ToString(), "-f", wav, "-nt", "-l", "en", "--prompt", prompt, "-ojf", "-of", json };   // ponytail: -t leaves two cores to DCS (main/render thread), 16 threads -> 6; raise if replies lag, lower if DCS stutters while talking
        string[] On(int d) => args.Concat(d == -2 ? Array.Empty<string>() : d < 0 ? new[] { "-np", "-ng" } : new[] { "-np", "-dev", d.ToString() }).ToArray();   // -2: without -np, whisper lists its devices
        string output;
        AsrGate.Wait();   // #11 (log: 15 at once on a CPU server, minutes each): one whisper at a time, each already uses half the cores; one after the other is faster for all
        long queued = sw.ElapsedMilliseconds;
        int dev = Cfg.AsrGpu ? asrDev : -1;
        try
        {
            (output, var exit, var err) = RunErr(exe, null, On(dev));
            if (exit != 0 && dev != -1)   // GPU1: GPU failed (memory full, driver): this call again and the rest of the session on the CPU
            {
                asrDev = dev = -1;
                Log(L("[ASR] Grafikkarte fehlgeschlagen, Spracherkennung ab jetzt auf dem Prozessor", "[ASR] Graphics card failed, speech recognition on the CPU from now on"));
                (output, _, _) = RunErr(exe, null, On(-1));
            }
            else if (dev == -2)
            {
                (asrDev, var name) = GpuOf(err);
                Log(asrDev < 0 ? L("[ASR] Keine dedizierte Grafikkarte: Spracherkennung auf dem Prozessor", "[ASR] No dedicated graphics card: speech recognition on the CPU")
                               : L($"[ASR] Spracherkennung auf der Grafikkarte: {name}", $"[ASR] Speech recognition on the graphics card: {name}"));
            }
        }
        finally { AsrGate.Release(); }
        AsrServer.Ensure(model, Cfg.AsrGpu ? asrDev : -1);   // device known now (first call)
        double conf = 1;
        try { conf = Confidence(File.ReadAllText(json + ".json")); File.Delete(json + ".json"); } catch (Exception e) when (e is IOException or JsonException or KeyNotFoundException or InvalidOperationException) { Trace("FEHLER", $"Whisper-Sicherheit: {e.GetType().Name}: {e.Message}"); }
        Trace("WHISPER", $"{Path.GetFileName(wav)} {Path.GetFileName(model)} {(dev == -2 ? "Gerätewahl" : dev < 0 ? "CPU" : $"GPU {dev}")} {sw.ElapsedMilliseconds} ms{(queued > 100 ? $" (davon {queued} ms gewartet)" : "")} conf {conf:0.00} (Sender {cs}, Prompt {role ?? "allgemein"}): {output.Trim()}");
        if (keep) Keep(wav, output.Trim());   // corpus keeps what Whisper wrote
        return (Tower.FixNames(output.Trim(), names), conf);
    }

    /// #28 (the first radio call of the day made DCS stutter in the air): the first whisper run reads the model from disk, builds the Vulkan pipelines
    /// and picks the device. One run on a second of silence at the start does that on the ground, before the first radio call.
    static void AsrWarm()
    {
        if (Cfg.AsrApiUrl != "" || Fields.Count == 0) return;   // endpoint: local whisper is only the fallback
        try
        {
            var wav = Path.Combine(Root, "tmp", "warm.wav");
            using (var w = new WaveFileWriter(wav, new WaveFormat(16000, 16, 1))) w.WriteSamples(new short[16000], 0, 16000);
            Transcribe(wav, keep: false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception) { Trace("FEHLER", $"Whisper vorab: {e.GetType().Name}: {e.Message}"); }
    }

    /// GPU1: whisper device: -2 = not yet known (the first call lists the devices), -1 = CPU, otherwise Vulkan device of the dedicated GPU.
    internal static volatile int asrDev = -2;
    static readonly SemaphoreSlim AsrGate = new(1);   // #11: whisper processes one after the other

    /// GPU1: whisper's Vulkan list ("ggml_vulkan: 0 = NVIDIA GeForce RTX 5070 Ti (NVIDIA) | uma: 0 | …") -> first dedicated GPU, -1 = none (no Vulkan or iGPU only:
    /// an iGPU is slower than the CPU, GPU-MESSUNG.md 3.8 s instead of 2.1 s). ponytail: the first call runs on whisper's device 0, which may be the iGPU (one slow call)
    internal static (int Dev, string Name) GpuOf(string stderr) =>
        Regex.Match(stderr, @"ggml_vulkan: (\d+) = (.+?)(?: \([^)]*\))? \| uma: 0 ") is { Success: true } m ? (int.Parse(m.Groups[1].Value), m.Groups[2].Value) : (-1, "");

    /// LF1: phrases per frequency role; airfield roles (Ground/Tower/Approach/Departure) and unknown use the airfield phrases.
    static readonly Dictionary<string, string> PromptPhrases = new()
    {
        ["AWACS"] = "Checking in as fragged, angels 25, playtime 30 minutes. Request picture. Bogey dope. Bullseye 270, 30. Committing. Fox 3. Splash one. Cranking. Picture clean. Checking out.",
        ["Tanker"] = "Request rejoin. Visual. Pre-contact. Ready pre-contact. Contact. Disconnect. Abort. Request 10,000 pounds. Fuel state. Clear of the tanker.",
        ["Center"] = "Checking in, flight level 250. Request flight following. Request direct. Request descent. Leaving frequency. Switching to approach.",
        ["Range"] = "Checking in. IP inbound. In hot. Off safe. Cleared hot. Off dry. Range Alpha.",
        ["Carrier"] = "Request case 1 recovery. See you at 10. Commencing. Platform. Hornet ball, 4.5. Clara. Marshal, Paddles, Strike, Mother.",
        ["JTAC"] = "Checking in, ready for nine line. IP inbound. In hot. Contact. Tally. Capture. Laser on. Spot. Type 2 control.",
        ["OCS"] = "Checking in, request tasking. Request CAS tasking. Say available tasks. Request vector to task area. On station. Task complete. Unable. Winchester. SEAD, strike, recon, CSAR, CAP.",   // #66
    };

    /// LF1: Whisper prompt for the role of the receiving frequency (null = unknown: airfield plus AWACS/tanker). whisper.cpp keeps only the last
    /// n_text_ctx/2 = 224 prompt tokens, so phrases first, then the five nearest other airfields, mission call names, own stations, the sender's callsign last.
    /// #89 (rmac7664, AI_RADIO "candidate context"): fits = radio wheel entries of the controllers that fit the pilot's phase now; up to 6 of them as phrases after the fixed ones
    /// (whisper.cpp drops the beginning of a long prompt first, names and callsign stay at the end).
    internal static string WhisperPrompt(string? role, Airfield f, IEnumerable<Airfield> fields, IEnumerable<string> names, string cs, IEnumerable<string>? fits = null)
    {
        if (PromptPhrases.TryGetValue(role ?? "", out var ph)) return $"{ph} {string.Join(", ", names.Append(cs).Distinct())}.";
        string Fn(Airfield x) => x.Name.Replace('-', ' ') + (x.Name.Contains(x.Callsign) ? "" : $" ({x.Callsign})");   // "Mineralnye Vody (Minvody)"
        var crps = f.Charted ? string.Join(", ", f.Crp.Keys.Select(k => Airfield.Say(k).Replace("C R P", "CRP"))   // chart CRP names ("black sea", "river west"), named fixes ("Craig")
            .Concat(f.Routes.Values.SelectMany(r => r.Pts.Where(p => !Airfield.Silent(p.Fix)).Select(p => Airfield.Say(p.Fix)).Prepend(Airfield.Say(r.Name) + " recovery").Concat((r.Say ?? Array.Empty<string>()).Select(Airfield.Say))))
            .Concat(f.Departures.Values.Select(r => Airfield.SayName(r.Name) + " departure")).Distinct()) : "CRP South";
        const string fixedPh = "Request startup. Request taxi. Ready for departure runway 25. Airborne, switching to departure. Inbound, {0}. Initial 07, overhead, break, downwind. Final, touch and go. Request ILS approach. Runway vacated. Roger. Wilco. ";
        var cands = (fits ?? Array.Empty<string>()).Select(x => x[(x.IndexOf(':') + 1)..].Trim()).Where(x => x.Length is > 3 and < 45)
            .Select(x => char.ToUpperInvariant(x[0]) + x[1..] + ".").Where(x => !fixedPh.Contains(x, StringComparison.OrdinalIgnoreCase)).Distinct().Take(6).ToList();
        var rest = (role == null ? "Request picture. Request rejoin. " : "") +
               string.Join(", ", fields.OrderBy(x => Dist(x.X, x.Z, f.X, f.Z)).Take(6).Reverse().Select(Fn).Where(n => !f.StationOf("Tower").StartsWith(n))   // the five nearest and the own airfield (unless its stations already say it)
                   .Concat(names).Concat(Airfield.Roles.Select(f.StationOf)).Append(cs).Distinct()) + ".";
        var head = string.Format(fixedPh, crps);
        foreach (var c in cands) if ((head.Length + c.Length + 1 + rest.Length + 2) / 3 < 215) head += c + " ";   // ponytail: chars/3 as in PromptTest; whisper keeps 224 tokens
        return head + rest;
    }

    /// LF1: call names of the mission for the role (under TowerLock): AWACS (own as Ops names it, plus all with a mission frequency), tankers, Center, JTAC;
    /// then the call names of the four nearest other players ("Springfield").
    static IEnumerable<string> PromptNames(string? role, Pilot? h)
    {
        static string Word(string cs) => Regex.Match(cs, "^[A-Za-z]{3,}").Value is { Length: > 0 } w ? Tower.Cap(w.ToLowerInvariant()) : "";   // "Darkstar11" -> Darkstar
        var mission = Ops.AwacsFreq.Keys.Select(g => Word(AiCallsign.GetValueOrDefault(g, ""))).Where(w => w != "").ToList();
        var own = h == null ? "Overlord" : Ops.AwacsName(h.Ops.MyAwacs(TrafficFor(h), MeOf(h)), MeOf(h));
        var awacs = own == "Overlord" && mission.Count > 0 ? mission : mission.Prepend(own);   // Overlord is the fallback name: not next to a mission AWACS
        var tankers = Ops.TankerFreq.Keys.Select(g => Word(AiCallsign.GetValueOrDefault(g, ""))).Where(w => w != "").Concat(new[] { "Texaco", "Arco", "Shell" });   // DCS tanker call names
        var others = Pilots.Values.Where(x => x != h && x.Tel != null).OrderBy(x => h?.Tel is { } t ? Dist(t.X, t.Z, x.Tel!.X, x.Tel.Z) : 0)
                           .SelectMany(x => new[] { Word(x.Callsign), Word(x.SlotCallsign) }).Where(w => w != "").Distinct().Take(4);
        return (role switch
        {
            "AWACS" => awacs,
            "Tanker" => tankers,
            "Range" => Ops.Ranges.Select(z => z.Name),   // #56: zone names
            "Center" => new[] { (h?.Tel is { } t ? Tower.CenterFor(h.Coalition, t.X, t.Z)?.Name : null) ?? Tower.CenterName(h?.Coalition ?? 2) ?? "Center" },
            "JTAC" => Ops.Leaders.Where(l => l.Alive && l.Side == (h?.Coalition ?? 2)).Select(l => l.Cs).Take(4),
            "OCS" => new[] { Ops.OcsName },   // #66
            null => awacs.Concat(tankers).Concat(Ops.Tasks.Count > 0 ? new[] { Ops.OcsName } : Array.Empty<string>()),
            _ => Array.Empty<string>(),
        }).Concat(others);
    }

    /// ASR corpus (V3): every radio call as WAV + recognized text in debrief\asr, the newest 400.
    /// Correct the text in the .txt = reference for --asr-test; moved to debrief\asr\fest\ it stays forever.
    static void Keep(string wav, string text)
    {
        if (Tower.Normalize(text).Length < 2) return;   // [BLANK_AUDIO], noise
        try
        {
            var dir = Path.Combine(Root, "debrief", "asr");
            Directory.CreateDirectory(dir);
            var b = Path.Combine(dir, $"{Clock:yyyyMMdd_HHmmss_fff}");
            File.Copy(wav, b + ".wav", true);
            File.WriteAllText(b + ".txt", text);
            foreach (var old in Directory.GetFiles(dir, "*.wav").OrderByDescending(f => f).Skip(400)) { File.Delete(old); File.Delete(Path.ChangeExtension(old, ".txt")); }
        }
        catch (IOException) { }
    }

    /// LF1: every airfield of airfields.txt and every role under 200 prompt tokens (with four other players and a slot call sign), own stations and callsign at the end,
    /// AWACS prompt with the mission AWACS and without the fallback Overlord.
    static void PromptTest()
    {
        static int Tokens(string s) => (s.Length + 2) / 3;   // ponytail: chars/3, measured 3.2-3.6 for these prompts (airfield names alone 2.5); whisper tokenizer if it gets tight
        var fields = Airfield.Load(Path.Combine(Root, "airfields.txt"));
        var keep = Pilots.ToList();
        AiCallsign["LF1-AWACS"] = "Darkstar11"; Ops.AwacsFreq["LF1-AWACS"] = 324.4;
        try
        {
            Pilots.Clear();
            foreach (var (u, cs, slot) in new[] { ("LF1a", "Springfield 1-1", ""), ("LF1b", "Dodge 1-1", ""), ("LF1c", "Colt 1-1", "Trident 5-1"), ("LF1d", "Pontiac 1-1", "") })
                Pilots[u] = new Pilot { Unit = u, Callsign = cs, SlotCallsign = slot, Tel = new Telemetry(0, 0, 0, 0, 0, 0, 0, 0, 0) };
            var all = fields.SelectMany(f => new string?[] { null, "Ground", "Tower", "Approach", "Departure", "AWACS", "Tanker", "Center", "Range", "Carrier", "JTAC", "OCS" }
                                                .Select(r => (F: f.Name, R: r ?? "allgemein", P: WhisperPrompt(r, f, fields, PromptNames(r, null), "Trident 5-1, Victory 9-1")))).ToList();
            var max = all.MaxBy(x => x.P.Length);
            var kut = all.First(x => x.F == "Kutaisi" && x.R == "Tower").P;
            var aw = all.First(x => x.R == "AWACS").P;
            if (Tokens(max.P) >= 200 || !all.All(x => x.P.EndsWith(" Trident 5-1, Victory 9-1.")) || !kut.EndsWith("Kutaisi Tower, Kutaisi Approach, Kutaisi Departure, Trident 5-1, Victory 9-1.")
                || !kut.Contains("Senaki") || kut.Contains("Anapa") || !aw.EndsWith("Darkstar, Springfield, Dodge, Colt, Trident, Trident 5-1, Victory 9-1.") || !aw.Contains("Bullseye") || aw.Contains("Overlord"))
                throw new Exception($"LF1 Whisper-Prompt: längster {Tokens(max.P)} Token ({max.F} {max.R}): {max.P} / Kutaisi Tower: {kut} / AWACS: {aw}");
            // #89: wheel entries that fit as phrases after the fixed ones (max 6, none twice, not the fixed "Request taxi"), longest prompt still under whisper's 224 tokens
            var fitsT = new[] { "Ground: request taxi", "Tower: ready for departure, request unrestricted climb", "Tower: ready for departure, closed pattern", "Ground: request IFR clearance", "Tower: request scramble departure",
                                "Ground: alert five", "Tower: ready for departure, practice approach", "Ground: request runway crossing" };
            var withF = fields.Select(f => WhisperPrompt("Tower", f, fields, PromptNames("Tower", null), "Trident 5-1, Victory 9-1", fitsT)).MaxBy(x => x.Length)!;
            var kf = WhisperPrompt("Ground", fields.First(f => f.Name == "Kutaisi"), fields, PromptNames("Ground", null), "Trident 5-1", fitsT);
            if (Tokens(withF) >= 224 || !kf.Contains("Wilco. Ready for departure, closed pattern. Request IFR clearance. ") || kf.Contains("unrestricted climb")   // too long for a prompt phrase
                || Regex.Matches(kf, "Request taxi").Count != 1 || !kf.EndsWith("Trident 5-1.") || WhisperPrompt("Tower", fields[0], fields, PromptNames("Tower", null), "Trident 5-1") != WhisperPrompt("Tower", fields[0], fields, PromptNames("Tower", null), "Trident 5-1", null))
                throw new Exception($"#89 Whisper-Prompt mit passenden Funkrad-Rufen: {Tokens(withF)} Token / {kf}");
            Console.WriteLine($"OK   #89 Whisper-Prompt: passende Funkrad-Rufe nach den festen Sätzen (höchstens 6, keine doppelt, gekürzt auf das Token-Budget), längster {Tokens(withF)} Token unter 224");
            Console.WriteLine($"OK   LF1 Whisper-Prompt: {fields.Count} Plätze x 12 Rollen unter 200 Token (längster {Tokens(max.P)}, {max.F} {max.R}), Kutaisi nur 5 Nachbarn, " +
                              "Stationen, Slot- und eigenes Rufzeichen am Ende, 4 andere Spieler, AWACS mit Darkstar ohne Overlord");
        }
        finally { Pilots.Clear(); foreach (var kv in keep) Pilots[kv.Key] = kv.Value; AiCallsign.Remove("LF1-AWACS"); Ops.AwacsFreq.Remove("LF1-AWACS"); }
    }

    /// GPU1: first dedicated GPU of whisper's Vulkan list (also behind an iGPU), iGPU only or no Vulkan -> CPU.
    static void GpuTest()
    {
        const string nv = "ggml_vulkan: 0 = NVIDIA GeForce RTX 5070 Ti (NVIDIA) | uma: 0 | fp16: 1 | bf16: 1\n", amd = "ggml_vulkan: 1 = AMD Radeon(TM) Graphics (AMD proprietary driver) | uma: 1 | fp16: 1\n";
        var (a, b, c, d) = (GpuOf("ggml_vulkan: Found 2 Vulkan devices:\n" + nv + amd), GpuOf(amd.Replace(": 1 =", ": 0 =") + nv.Replace(": 0 =", ": 1 =")), GpuOf(amd), GpuOf("load_backend: loaded CPU backend\n"));
        if (a != (0, "NVIDIA GeForce RTX 5070 Ti") || b.Dev != 1 || c.Dev != -1 || d.Dev != -1) throw new Exception($"GPU1 Whisper-Gerät: {a} {b} {c} {d}");
        Console.WriteLine("OK   GPU1 Whisper-Gerät: erste dedizierte GPU (auch hinter einer iGPU), nur iGPU oder kein Vulkan -> CPU");
    }

    /// --asr-test [Ordner]: re-recognize the corpus, word errors against the .txt (normalized: "6,000" = "6000", "one" = "1").
    static int AsrTest(string dir)
    {
        if (!Directory.Exists(dir)) { Console.WriteLine($"Kein Korpus: {dir}"); return 1; }
        LoadFields();
        var files = Directory.GetFiles(dir, "*.wav", SearchOption.AllDirectories).Where(f => File.Exists(Path.ChangeExtension(f, ".txt"))).Order().ToList();
        int errs = 0, words = 0; double conf = 0; var sw = Stopwatch.StartNew();
        string[] W(string s) => Tower.Normalize(s).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var f in files)
        {
            var want = W(File.ReadAllText(Path.ChangeExtension(f, ".txt")));
            var (text, c) = Transcribe(f, keep: false);
            var got = W(text);
            int e = Tower.Lev(want, got);
            errs += e; words += want.Length; conf += c;
            Console.WriteLine($"{Path.GetFileNameWithoutExtension(f)}  {e}/{want.Length}  ({c:0.00})  {text}" + (e > 0 ? $"   soll: {string.Join(' ', want)}" : ""));
        }
        AsrServer.Stop();   // ProcessExit is not registered in the test modes
        int n = Math.Max(1, files.Count);
        Console.WriteLine($"{files.Count} Sprüche, Wortfehler {100.0 * errs / Math.Max(1, words):0.0} %, Sicherheit {conf / n:0.00}, {sw.Elapsed.TotalSeconds / n:0.0} s je Spruch");
        return 0;
    }

    /// Mean of word confidence: word = tokens up to the next space, counts with its weakest token; [_BEG_] etc. and punctuation do not.
    internal static double Confidence(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return MeanWord(doc.RootElement.GetProperty("transcription").EnumerateArray().SelectMany(seg => seg.GetProperty("tokens").EnumerateArray())
                           .Select(tok => (tok.GetProperty("text").GetString() ?? "", tok.GetProperty("p").GetDouble())));
    }

    /// Tokens (text, probability) -> mean word confidence; shared by whisper-cli (-ojf) and whisper-server (verbose_json).
    internal static double MeanWord(IEnumerable<(string Text, double P)> tokens)
    {
        var words = new List<double>();
        foreach (var (s, p) in tokens)
        {
            if (s.TrimStart().StartsWith('[') || !s.Any(char.IsLetterOrDigit)) continue;
            if (s.StartsWith(' ') || words.Count == 0) words.Add(p); else words[^1] = Math.Min(words[^1], p);
        }
        return words.Count == 0 ? 1 : words.Average();
    }

    /// whisper threads: leaves two cores to DCS (main/render thread), 16 threads -> 6
    internal static int AsrThreads => Math.Clamp(Environment.ProcessorCount / 2 - 2, 2, 8);

    /// Selftest: Transcribe with the airfield list of the test (prompt needs one).
    internal static (string Text, double Conf) TranscribeForTest(string wav)
    {
        var f = Fields;
        if (f.Count == 0) Fields = new() { new Airfield { Name = "Kutaisi" } };
        try { return Transcribe(wav, keep: false); } finally { Fields = f; }
    }

    // ------------------------------------------------------------ Speech output (Piper -> ffmpeg -> SRS)
    /// One transmitter per frequency: different controllers speak simultaneously, on one frequency one after another –
    /// LK16: by rank (RankOf): emergency/defending before flights' combat brevity before AWACS threat before commit/answers before picture before AI chatter, within the same rank in order.
    record Item(string Mp3, string Name, Action Show, DateTime At, double Freq2, int Prio, double Sec, double MaxAge, int Side = 0, int Rank = 3, Func<double>? Redo = null, string? Mod = null, string? Key = null);   // Key: newer call with the same key replaces a waiting one, stale = dropped without text (AI aspect update, Issue #49); Mod: modulation of the mission leader (JTAC on FM), null = Cfg.Modulation; Rank: order on the frequency (LK16, RankOf)
    sealed class Chan { public readonly List<Item> Q = new(); public DateTime FreeAt; }
    static bool Lso(Item it) => it.Prio == 0 && it.Name == "Paddles";   // LSO call to a player (A19), not AI radio
    /// LD3: after fox/defending (AI brevity rank 1 or player) 5 s urgent only (rank ≤ 2) – picture, answers and chatter wait.
    /// F3 (#85): per frequency, a fox three on the AWACS frequency no longer holds up a tower reply; key 0 = frequency unknown = every frequency.
    static readonly ConcurrentDictionary<double, DateTime> HotUntil = new();
    internal static void HotOn(double freq) => HotUntil[Math.Round(Math.Max(0, freq), 3)] = Clock.AddSeconds(5);
    static DateTime HotEnd(double freq) => new[] { HotUntil.GetValueOrDefault(Math.Round(freq, 3)), HotUntil.GetValueOrDefault(0) }.Max();
    static bool Hot(double freq, IEnumerable<Item> q) => Clock < HotEnd(freq) && !q.Any(x => x.Rank <= 2);
    static readonly ConcurrentDictionary<double, Chan> Channels = new();

    /// Failed synth = no file; ExternalAudio waits ~10 min on a missing file and blocks the frequency, so text only instead.
    internal static bool Sendable(string mp3, double sec) => sec > 0 && File.Exists(mp3);

    /// show: text in the game only when transmitting, so text and sound match. maxAge: after that text only (backlog).
    static void Play(string mp3, double freq, string name, Action show, double freq2 = 0, int prio = 1, double sec = 0, double maxAge = 45, int side = 0, int rank = 3, Func<double>? redo = null, string? mod = null, string? key = null)
    {
        var ch = Channels.GetOrAdd(freq, f =>
        {
            var c = new Chan();
            new Thread(() =>
            {
                var lastEnd = DateTime.MinValue;
                while (true)
                {
                    lock (c) while (c.Q.Count == 0) Monitor.Wait(c);
                    var gap = Cfg.ReplyPause - (Clock - lastEnd).TotalSeconds;   // Pause like real radio, not blow by blow
                    long until = Environment.TickCount64 + (long)(Math.Max(0, gap) * (0.8 + Random.Shared.NextDouble() * 0.5) * 1000);
                    lock (c) for (long ms; ((ms = until - Environment.TickCount64) > 0 || (ms = (long)(HotEnd(f) - Clock).TotalMilliseconds) > 0 && Hot(f, c.Q)) && !c.Q.Any(Lso);) Monitor.Wait(c, (int)Math.Min(ms, 500));   // A19: Paddles does not wait for a pause, not even in the middle of one
                    Item it;
                    lock (c) { it = c.Q.MinBy(x => x.Rank)!; c.Q.Remove(it); c.FreeAt = Clock.AddSeconds(it.Sec); }   // choose only after the pause: urgent calls still overtake
                    try
                    {
                    if (it.Redo?.Invoke() is double s2 && s2 > 0) { it = it with { Sec = s2, At = Clock }; lock (c) c.FreeAt = Clock.AddSeconds(s2); }   // LD4: BRAA changed -> spoken with the current state
                    bool fresh = (Clock - it.At).TotalSeconds <= it.MaxAge;
                    if (fresh || !Lso(it) && it.Key == null) it.Show();   // A19: outdated LSO call not even as text; Issue #49: nor an outdated aspect update
                    Trace("SENDEN", FormattableString.Invariant($"{Path.GetFileName(it.Mp3)} {it.Name} {f:0.0##} prio {it.Prio} nach {(Clock - it.At).TotalSeconds:0.0} s in der Warteschlange, {it.Sec:0.0} s") + (fresh ? "" : $" -> verworfen, älter als {it.MaxAge:0} s" + (Lso(it) || it.Key != null ? "" : " (nur Text)")));
                    if (fresh && File.Exists(it.Mp3)) { Transmit(it.Mp3, f, it.Name, it.Freq2, it.Side, it.Mod); lastEnd = Clock; if (it.Rank == 1) HotOn(f); }
                    }
                    catch (Exception e) { Log($"[Funk] {it.Name} {f:0.0##}: {e}"); }   // one failed item must not end this frequency
                    lock (c) c.FreeAt = Clock;
                    try { File.Delete(it.Mp3); } catch (IOException) { }
                }
            }) { IsBackground = true }.Start();
            return c;
        });
        lock (ch)
        {
            if (key != null) foreach (var old in ch.Q.Where(x => x.Key == key).ToList()) { ch.Q.Remove(old); try { File.Delete(old.Mp3); } catch (IOException) { } }   // Issue #49: only the newest aspect update per flight stays waiting
            ch.Q.Add(new Item(mp3, name, show, Clock, freq2, prio, sec, maxAge, side, rank, redo, mod, key)); Monitor.Pulse(ch);
        }
    }

    /// Seconds still to be transmitted on the frequency before a normal reply: waiting calls (prio ≤ 1) with pauses.
    /// The running call and AI radio do not count (a single AI call over 5 s otherwise gave "stand by" every time).
    static double Backlog(double freq)
    {
        if (!Channels.TryGetValue(freq, out var c)) return 0;
        lock (c) return c.Q.Where(x => x.Prio <= 1).Sum(x => x.Sec + Cfg.ReplyPause);
    }

    /// From this much waiting time the controller first says "stand by".
    const double StandbySec = 8;
    static readonly Regex Urgent = new(@"\bgo around\b|traffic alert|\bthreat\b|\bmerged\b|cancel takeoff|stop immediately|\broger (?:mayday|pan pan)\b|emergency services|" +
                                       @"\bhold position\b|wheels down|low altitude|\btoo low\b|expedite vacating", RegexOptions.IgnoreCase);   // A24: emergency and safety warnings before everything else

    /// Who sees the radio call as text: only groups whose player has tuned the frequency in SRS
    /// (frequencies unknown = sees it). Intercom/info (freq ≤ 0) and without SRS: as before.
    /// R356: "to all" (gid 0) with side only to that coalition (like the audio, A133); gid 0 then means the whole coalition (Show).
    static IEnumerable<int> ShowTo(int gid, double freq, double freq2, int side = 0)
    {
        if (freq <= 0 || Srs is not { } srs || freq == Flights.Guard && side <= 0) return new[] { gid };
        bool On(double m, double f) => f > 0 && Math.Abs(m - f) < 0.005;
        bool Tuned(Pilot p) => freq == Flights.Guard || srs.TunedFreqs(p.Id) is not { } fq || fq.Any(m => On(m, freq) || On(m, freq2));   // Guard is heard by everyone (of the side)
        Pilot[] ps;
        try { ps = Pilots.Values.ToArray(); } catch (InvalidOperationException) { return new[] { gid }; }
        if (gid > 0) { var g = ps.Where(p => p.Gid == gid).ToArray(); return g.Length == 0 || g.Any(Tuned) ? new[] { gid } : Array.Empty<int>(); }
        ps = ps.Where(p => side <= 0 || p.Coalition == side).ToArray();
        if (ps.Any(p => p.Gid == 0 && Tuned(p))) return new[] { 0 };   // Group unknown
        return ps.Where(p => p.Gid > 0 && Tuned(p)).Select(p => p.Gid).Distinct().ToArray();   // "to all" individually to each group on the frequency
    }

    static double FreqOf(Tx tx) => tx.Role == "Crew" ? -(double)tx.Unit   // < 0: intercom of this aircraft (transmit)
                                 : tx.Freqs is { Length: > 0 } fs ? fs[0]   // Airfield frequency (UHF, plus VHF)
                                 : Cfg.Frequencies.GetValueOrDefault(tx.Role, Cfg.Frequencies.GetValueOrDefault("Tower", 265.0));

    static readonly List<(DateTime At, string Who, string Text, int Gid, bool Pilot)> RadioLog = new();   // FI7: the last 30 calls on the air

    /// FI7: snapshot for the map (Lagebild /state): own aircraft (host, on a server the first player), airfields and traffic within 150 NM,
    /// controller with phase, runway, ATIS letter and frequencies, the last 15 calls, the last controller call to you.
    static object MapState()
    {
        lock (TowerLock)
        {
            var h = ActivePilots().Count > 0 ? Host() ?? ActivePilots()[0] : null;   // Host() without mission data takes [0]
            var t = h?.Tel;
            var tw = (h?.Lead ?? h)?.Active;
            double x0 = t?.X ?? tw?.F.X ?? Fields.FirstOrDefault()?.X ?? 0, z0 = t?.Z ?? tw?.F.Z ?? Fields.FirstOrDefault()?.Z ?? 0;
            var cs = h == null ? "" : Tower.SpokenCallsign(h.Callsign);
            List<(DateTime At, string Who, string Text, int Gid, bool Pilot)> radio;
            lock (RadioLog) radio = RadioLog.ToList();
            bool Mine((DateTime At, string Who, string Text, int Gid, bool Pilot) r) => h != null && (r.Gid == h.Gid && h.Gid > 0 || cs != "" && r.Text.StartsWith(cs + ",", StringComparison.OrdinalIgnoreCase));
            return new
            {
                me = h == null || t == null ? null : new { cs = h.Callsign, type = h.Type, x = t.X, z = t.Z, hdg = t.Hdg, ft = t.AltMsl / 0.3048, kt = t.Ias / 0.514444, side = h.Coalition },
                center = new { x = x0, z = z0 },
                fields = Fields.Where(f => Dist(f.X, f.Z, x0, z0) < 150 * NM).Select(f => new
                {
                    name = f.Name, x = f.X, z = f.Z,
                    rw = f.Ends.Select(e => new[] { e.ThrX, e.ThrZ, e.ThrX + e.Len * e.Dx, e.ThrZ + e.Len * e.Dz }).ToList(),
                }).ToList(),
                traffic = h == null ? new List<object>() : TrafficFor(h).Where(a => Dist(a.X, a.Z, x0, z0) < 150 * NM)
                    .Select(a => (object)new { cs = a.Cs != "" ? a.Cs : a.Type, x = a.X, z = a.Z, hdg = a.Hdg, ft = a.AltMsl / 0.3048, kt = a.Speed / 0.514444, side = a.Coalition, air = a.InAir }).ToList(),
                atc = tw == null ? null : new
                {
                    field = tw.F.Name, phase = tw.Phase.ToString(), rw = tw.Runway, atis = Atis.TryGetValue(tw.F.Name, out var ai) && ai.Text != "" ? ai.Letter.ToString() : "",
                    freqs = new[] { "ATIS", "Ground", "Tower", "Approach" }.Select(r => new[] { r, string.Join(" / ", (r == "ATIS" ? new[] { AtisFreq(tw.F.Name) } : FieldFreqs(tw.F, r) ?? Array.Empty<double>()).Select(f => f.ToString("0.0##", CultureInfo.InvariantCulture))) })
                             .Where(f => f[1] != "").ToList(),
                },
                radio = radio.TakeLast(15).Select(r => new { t = r.At.ToString("HH:mm:ss"), who = r.Who, text = r.Text, mine = Mine(r) }).ToList(),
                last = radio.LastOrDefault(r => !r.Pilot && Mine(r)).Text,
            };
        }
    }

    /// Speaker of an AWACS-role transmission is a ground radar (module gci): station of the mission, GCI sector / Fighter Control, or Magic/Moscow while no AWACS of the side is up.
    internal static bool GciVoice(Tx tx) => Ops.IsStation(tx.Station) || tx.Station == "Fighter Control" || Tower.CenterSectors.Any(s => s.Gci && s.Name == tx.Station)
        || tx.Station is "Magic" or "Moscow" && Ops.AwacsOf(Ai, new Ops.Me("", null, "", tx.Side)) == null;
    /// F3 (#85): SynthWorkers > 1 = several calls are synthesized at the same time (cloud voices, strong PC); per frequency only one at a time, so a controller's order stays.
    /// 1 (default) = one after another as before. --say always one.
    static void SpeakLoop()
    {
        int workers = SayQueue.IsAddingCompleted ? 1 : Math.Clamp(Cfg.SynthWorkers, 1, 8);
        if (workers > 1)
        {
            Log($"[Sprache] {workers} Synthese-Worker");
            for (int i = 0; i < workers; i++) new Thread(SynthWorker) { IsBackground = true, Name = "Synth" + i }.Start();
            while (SayQueue.TryTake(out var t, Timeout.Infinite)) lock (SynthPend) { SynthPend.Add(t); Monitor.PulseAll(SynthPend); }
            return;
        }
        var pend = new List<Tx>();
        while (true)
        {
            if (pend.Count == 0) { if (!SayQueue.TryTake(out var first, Timeout.Infinite)) break; pend.Add(first); }   // blocks; false = completed (--say) and empty
            while (SayQueue.TryTake(out var more)) pend.Add(more);   // issue #85: take what is already waiting, answers to players before AI radio
            var tx = PickNext(pend); pend.Remove(tx);
            SpeakOne(tx);
        }
    }

    static readonly List<Tx> SynthPend = new();   // F3: waiting for a synth worker (lock SynthPend)
    static readonly HashSet<double> SynthBusy = new();   // F3: frequencies with a synthesis running
    static void SynthWorker()
    {
        while (true)
        {
            Tx tx; double key;
            lock (SynthPend)
            {
                Tx? next;
                while ((next = PickFree(SynthPend, SynthBusy)) == null) Monitor.Wait(SynthPend);
                tx = next; SynthPend.Remove(tx); SynthBusy.Add(key = SynthKey(tx));
            }
            try { SpeakOne(tx); }
            finally { lock (SynthPend) { SynthBusy.Remove(key); Monitor.PulseAll(SynthPend); } }
        }
    }
    internal static double SynthKey(Tx tx) => Math.Round(FreqOf(tx), 3);
    /// F3: next call for a free worker: PickNext among the calls whose frequency is not being synthesized right now (and no earlier call of the same station waits on a busy one); null = none.
    internal static Tx? PickFree(List<Tx> q, ICollection<double> busy)
    {
        var free = q.Where((x, i) => !busy.Contains(SynthKey(x)) && !q.Take(i).Any(y => y.Station == x.Station && busy.Contains(SynthKey(y)))).ToList();
        return free.Count == 0 ? null : PickNext(free);
    }

    static void SpeakOne(Tx tx)
    {
        try
        {
            if (tx.Role == "AWACS" && !tx.Pilot && GciVoice(tx) ? !On("gci") : !RoleOn(tx.Role) && !(tx.Role == "Crew" && tx.Station is "Instructor" or "Crew")) return;   // module switched off (settings): also catches AI pilots on its frequency; FI4/FI6 intercom is not the crew chief
            bool busy = tx.Standby != null && Backlog(FreqOf(tx.Standby)) > StandbySec;   // Controller still has other things to send before the reply: first "stand by", reply afterwards
            if (busy && !tx.Pilot) Say(tx.Standby!);   // Voice request (no own call before): "stand by" before the reply
            Say(tx);
            if (busy && tx.Pilot) Say(tx.Standby!);   // Menu/wheel: after the own call, before the reply
        }
        catch (Exception e) { Log($"[Sprache] {tx.Station}: {e}"); }   // one failed sentence must not end the radio

        void Say(Tx tx)
        {
            Heard(tx);   // Question to a player: radio wheel Enter suggests the answer
            var wbPilot = WarbirdTx(tx);   // warbird pilot: SCR-522 sound, 1944 controller voices
            if (Warbirds.Rewrite(tx, TypeOf(tx)) is not { } wb) return;   // warbird pilot: 1944 wording after the controller logic, alerts without radar are not said
            tx = wb;
            bool info = tx.Role == "Info";
            double freq = FreqOf(tx);
            var label = info ? "" : tx.Pilot || freq < 0 ? $"{tx.Station}: " : RadioLabel(tx.Station, freq);
            if (!info && !tx.Pilot && tx.Gid > 0) label = ">>> " + label;   // to me (own group): DCS text knows no colors
            var mod = tx.Role is "JTAC" or "FACA" && freq > 0 ? Ops.ModOn(freq) : null;   // JTAC on its own mission frequency: its modulation (FM) instead of Cfg.Modulation
            var eff = mod ?? (freq > 0 ? ModFor(freq) : Cfg.Modulation);   // effective modulation (Transmit decides per frequency when mod is null)
            var fm = !eff.Equals(Cfg.Modulation, StringComparison.OrdinalIgnoreCase) ? " " + eff : "";
            if (!tx.Pilot) Log(info ? $"[INF] {tx.Text}" : $"[{tx.Role[..3].ToUpperInvariant()}] {tx.Station}{(freq > 0 ? $" ({freq:0.0##}{fm})" : "")}: {tx.Text}");
            double freq2 = tx.Freqs is { Length: > 1 } f2 ? f2[1] : 0;
            double airSec = 0;   // real length of the synthesized call (Aired: end of the transmission for the PAR rhythm)
            var text = tx.Text;   // LD4: may change until sending (live)
            void Show()   // Text for the mission (*.out in the game, to the player's group; Gid -1 = speech only)
            {
                tx.Aired?.Invoke(airSec);
                if (!info) lock (RadioLog) { RadioLog.Add((Clock, label.TrimStart('>', ' ').TrimEnd(' ', ':'), text, tx.Gid, tx.Pilot)); if (RadioLog.Count > 30) RadioLog.RemoveAt(0); }   // FI7 map
                if (tx.Gid < 0 || !Cfg.RadioText && !info && freq != 0 || info && !Cfg.HintText) return;   // #6: RadioText off = speech only; #27: HintText off = notes only in the log
                var dur = ShowSec(tx, label);
                foreach (var gid in ShowTo(tx.Gid, info ? 0 : freq, freq2, tx.Side))
                    try
                    {
                        var f = Path.Combine(MenuDir, Clock.Ticks + "-" + gid + (gid == 0 && tx.Side > 0 ? "-c" + tx.Side : ""));   // R356: Lua shows "-c{side}" to that coalition only
                        File.WriteAllText(f + ".tmp", $"{gid}|{dur}|{label}{ShownText(tx.Role, text)}");
                        File.Move(f + ".tmp", f + ".out");
                    }
                    catch (IOException e) { Trace("FEHLER", $"Text an die Mission: {e.Message}"); }
            }
            if (info || freq == 0) { Show(); return; }   // Crew without SRS unit ID: text only
            if (tx.Role == "Flight") Log($"[KI-FUNK] {RadioLabel(tx.Station, freq)}{tx.Text}");
            if ((tx.Prio == 2 || tx.Role == "Flight") && freq != Flights.Guard && !ShowTo(tx.Gid, freq, freq2).Any()) { Trace("TTS", $"{tx.Station} {freq:0.0##}: niemand gerastet, nicht gesprochen: {tx.Text}"); return; }   // nobody tuned: no Piper (KF14)
            if (StaleBeforeSynth(tx, Environment.TickCount64))   // issue #85: too old already, no Piper run; like a stale call after synthesis: text only (not LSO calls, not aspect updates)
            {
                Trace("SENDEN", FormattableString.Invariant($"{tx.Role}{tx.Station} {freq:0.0##} prio {PrioOf(tx)} nach {(Environment.TickCount64 - tx.Enq) / 1000.0:0.0} s vor der Synthese -> verworfen, älter als {MaxAgeOf(tx):0} s") + (PrioOf(tx) == 0 && tx.Station == "Paddles" || AspectKey(tx) != null ? "" : " (nur Text)"));
                if (!(PrioOf(tx) == 0 && tx.Station == "Paddles" || AspectKey(tx) != null)) Show();
                return;
            }
            var mp3 = Path.Combine(Root, "tmp", SayFile(Interlocked.Increment(ref sayNo)));   // unambiguous: do not overwrite waiting calls (ring, F7)
            double sec;
            var voice = tx.Voice ?? (tx.Pilot ? Cfg.PilotVoice : StationTx(tx) ? GciVoice(tx.Station) : VoiceFor(tx.Role, tx.Station));            if (tx.Voice == null && !tx.Pilot && wbPilot && !voice.StartsWith("el:") && Warbirds.Voice(tx.Role, tx.Station, Cfg.Voices, Installed) is { } wv) voice = wv;
            wbPilot |= StationTx(tx) && Ops.Early;   // A6: before 1970 the stations sound like the tube radio (SCR-522 filter)
            var sw = Stopwatch.StartNew();
            sec = Synth(tx.Text, voice, mp3, tx.Pilot, tx.Stress, PaceOf(tx), wbPilot, tx.NoFx ? false : null);
            airSec = sec;
            Trace("TTS", FormattableString.Invariant($"{Path.GetFileName(mp3)} {tx.Role}{tx.Station} {freq:0.0##}{(freq2 > 0 ? $"/{freq2:0.0##}" : "")} gid {tx.Gid} prio {PrioOf(tx)} Seite {tx.Side} Stimme {voice} Tempo {(tx.Pilot ? 1.0 : Cfg.SpeechRate) * (tx.Stress ? 0.85 : 1) * PaceOf(tx):0.00} {sec:0.0} s, Synth {sw.ElapsedMilliseconds} ms, Rückstau {Backlog(freq):0} s: {tx.Text}"));
            if (!Sendable(mp3, sec)) { Trace("FEHLER", $"{Path.GetFileName(mp3)}: keine Sprachdatei, nur Text"); Show(); return; }
            if (SayQueue.IsAddingCompleted) { Show(); Transmit(mp3, freq, tx.Station, freq2, tx.Side, mod); }   // --say: wait until sent
            else Play(mp3, freq, tx.Station, Show, freq2, PrioOf(tx), sec, MaxAgeOf(tx), tx.Side, RankOf(tx),   // AI radio, picture: becomes outdated quickly
                      tx.Live == null ? null : () => tx.Live() is { } t2 && t2 != text ? airSec = Synth(text = t2, voice, mp3, tx.Pilot, tx.Stress, PaceOf(tx), wbPilot) : -1, mod, AspectKey(tx));   // LD4: re-spoken if the BRAA has changed
        }
    }

    /// Aircraft type of the addressed pilot (own group, otherwise you); null = unknown.
    /// Part 6: the transmission goes to / comes from a warbird pilot (SCR-522 sound, 1944 controller voices).
    internal static bool WarbirdTx(Tx tx) => Warbirds.Is(TypeOf(tx));

    static string? TypeOf(Tx tx) { lock (TowerLock) return (tx.Gid > 0 ? Pilots.Values.FirstOrDefault(p => p.Gid == tx.Gid) : Host())?.Type; }

    /// Seconds after which a call is outdated and only shown as text (AI radio, picture: quickly).
    internal static double MaxAgeOf(Tx tx) => tx.MaxAge > 0 ? tx.MaxAge : tx.Prio == 2 || tx.Role == "AWACS" ? 20 : 45;
    /// Issue #85: already older than its MaxAge before the synthesis (it waited behind others): no Piper run.
    internal static bool StaleBeforeSynth(Tx tx, long nowMs) => (nowMs - tx.Enq) / 1000.0 > MaxAgeOf(tx);
    /// Issue #85: next call to synthesize from the waiting ones: the first that is not AI radio/AWACS picture (answers to players, ATC), unless an earlier call of the same station
    /// is waiting (order of one controller stays); otherwise the first one. FIFO among equals.
    internal static Tx PickNext(List<Tx> q) =>
        q.Where((x, i) => !(x.Prio == 2 || x.Role == "Flight" || x.Role == "AWACS" && x.Gid <= 0) && !q.Take(i).Any(y => y.Station == x.Station)).FirstOrDefault() ?? q[0];
    static int PrioOf(Tx tx) => tx.Prio == 1 && (tx.Station == "Paddles" || Urgent.IsMatch(tx.Text)) ? 0 : tx.Prio;   // A19: LSO calls (not AI radio, prio 2) before everything else, without "stand by"

    /// LK16: rank on a frequency, only for the queue order (prio remains for stand by, backlog, LSO): 0 emergency, defending, LSO, safety warning;
    /// 1 flights' combat brevity (fox, pitbull, splash …: short, otherwise immediately outdated); 2 AWACS threat/merged/leaker/furball/pop-up; 3 commit/targeting, answers;
    /// 4 picture (picture, new group, faded, clean, on station, acknowledgements); 5 other AI radio. A long AWACS call in the queue does not hold up short brevity.
    static readonly Regex Brevity = new(@"\b(?:fox (?:one|two|three)|pitbull|splash|trashed|mad ?dog|timeout|engaged|winchester|bingo)\b", RegexOptions.IgnoreCase);
    static readonly Regex Tasking = new(@"\b(?:commit|recommit|committing|skip it|reset|resetting|maintain CAP|target|targeting|targeted|sorted)\b", RegexOptions.IgnoreCase);
    static readonly Regex Scope = new(@"\b(?:picture|new group|faded|combined|split|on station|copies)\b|, hostile\.$|, copy\.$", RegexOptions.IgnoreCase);
    /// Issue #49 (log 2026-11-30): AWACS aspect update to an AI flight ("Springfield one, Focus, single group, flank north.", prio 2) -> key = flight, else null.
    static readonly Regex AspectCall = new(@"^(?<f>[^,]+), [^,]+, [^,]+, (?:hot|(?:flank|beam|drag) \w+)\.$", RegexOptions.IgnoreCase);
    internal static string? AspectKey(Tx tx) => tx.Role == "AWACS" && tx.Prio == 2 && tx.Gid == 0 && AspectCall.Match(tx.Text) is { Success: true } m ? "aspect:" + m.Groups["f"].Value : null;
    internal static int RankOf(Tx tx)
    {
        if (AspectKey(tx) != null) return 5;   // Issue #49: AI chatter, a player's answer ("stand by", reply) does not wait behind it
        if (tx.Role == "AWACS")
            return tx.Text.Contains("merged") ? 1 : AwacsRow(tx.Text) is { Fresh: true } || tx.Text.Contains("pop-up group") ? 2 : Tasking.IsMatch(tx.Text) ? 3 : Scope.IsMatch(tx.Text) ? 4 : 3;
        int p = PrioOf(tx);
        if (p == 0) return 0;
        if (tx.Role == "Flight") return Brevity.IsMatch(tx.Text) ? 1 : p <= 1 || Tasking.IsMatch(tx.Text) ? 3 : 4;
        return p <= 1 ? 3 : 5;
    }

    /// Display duration of the text in the game (seconds, part of the .out line "gid|sek|text"): other AI radio is heard, not read (6–8 s),
    /// otherwise reading time at least 20 s, longer for long texts.
    internal static string RadioLabel(string station, double freq) => $"{station} ({freq:0.0##}): ";   // label of the in-game text

    internal static int ShowSec(Tx tx, string label) =>
        (int)Math.Ceiling(tx.Prio == 2 || tx.Role == "Flight" ? Math.Clamp(tx.Text.Length / 8.0, 6, 8) : Math.Max(20, (label + tx.Text).Length / 8.0));


    /// Text -> mp3 with radio sound. voice = "model[@pitch]". Returns the duration in seconds.
    static readonly Dictionary<string, (string Mp3, double Sec)> SynthCache = new();   // Text|voice -> finished mp3
    /// "two four zero" -> "two-four-zero": Piper otherwise stresses each digit individually and speaks numbers slowly
    static readonly Regex DigitRun = new($@"\b(?:{string.Join("|", Tower.DigitWords)})(?: (?:{string.Join("|", Tower.DigitWords)})\b)+");
    /// The user's respellings, for every voice: maps\<map>\pronunciation.jsonc (#95) first, it wins over the config entry "Pronunciation" of the same word.
    /// #97 (LtJaeger, 0.99.7): ElevenLabs got the text without them, "STRYK": "Strike" was only heard with Piper voices.
    internal static string Respell(string text)
    {
        var map = MapFolder.Pronunciation();
        foreach (var (k, v) in map.Concat(Cfg.Pronunciation.Where(x => !map.ContainsKey(x.Key))))
            if (k != "" && text.Contains(k, StringComparison.OrdinalIgnoreCase)) text = Regex.Replace(text, $@"(?<!\w){Regex.Escape(k)}(?!\w)", v.Replace("$", "$$"), RegexOptions.IgnoreCase);
        return text;
    }
    /// Pronunciation for Piper; slow (9-line): digits as single words for writing down, otherwise bound (brisk as on the radio).
    /// Forum (Abr): Piper spells "SAM" and says "sah two" for "SA-2". Forum (Lt_Jaeger): own respellings per word, config "Pronunciation" (German names on the English voice).
    internal static string ForPiper(string text, bool slow = false)
    {
        text = Respell(Regex.Replace(Regex.Replace(text.Replace("Kutaisi", "Koo-tie-see"), @"\bSAM\b", "sam"), @"\bSA-(\d+)\b", "S-A-$1"));
        return Regex.Replace(DigitRun.Replace(text, slow ? m => m.Value : m => m.Value.Replace(" ", "-")), @"[^.!?]+", m => SplitLong(m.Value));
    }
    /// #77 (LtJaeger, Nellis): Piper rushes a very long single sentence (57 words in 12 s, about 290 wpm instead of 150): above 40 words split at the comma nearest the middle.
    static string SplitLong(string s)
    {
        var w = s.Split(' ');
        if (w.Length <= 40) return s;
        int best = -1;
        for (int i = 0; i < w.Length - 1; i++) if (w[i].EndsWith(',') && (best < 0 || Math.Abs(i - w.Length / 2) < Math.Abs(best - w.Length / 2))) best = i;
        return best < 0 ? s : SplitLong(string.Join(' ', w[..(best + 1)]).TrimEnd(',')) + ". " + SplitLong(string.Join(' ', w[(best + 1)..]));
    }

    /// Equalize the natural pace per Piper voice: the same radio call takes 10.0 s (ryan) to 14.1 s (bryce) at length_scale 1.
    /// Factor = 11.5 s / measured duration, so that SpeechRate sounds equally fast for every voice (0.85 -> about 9.8 s); unknown voice 1.
    internal static readonly Dictionary<string, double> VoicePace = new()
    {
        ["en_US-ryan-medium"] = 1.14, ["en_US-bryce-medium"] = 0.82, ["en_US-ljspeech-medium"] = 0.95, ["en_GB-alan-medium"] = 0.88, ["en_US-joe-medium"] = 1.06,
        ["en_US-amy-medium"] = 0.90, ["en_US-hfc_female-medium"] = 1.03, ["en_US-kristin-medium"] = 0.93, ["en_US-lessac-medium"] = 1.06,
    };

    /// LK2: the AWACS speaks tersely and briskly as in combat (length_scale × 0.93; 0.85 sounded too fast in game, smaller = faster), without the overdriven combat voice; target ≤ 5 s per follow-up report.
    internal static double PaceOf(Tx tx) => tx.Pilot || tx.Stress ? 1 : tx.Role == "AWACS" ? 0.93 : 1;

    /// ElevenLabs speed: ElevenLabsSpeed (1 = normal, larger = faster) / (combat 0.85 x pace); the API takes 0.7-1.2, Extra is what ffmpeg atempo has to add.
    internal static (double Api, double Extra) ElevenSpeed(bool stress, double pace, double? speed = null)
    {
        var eff = (speed ?? Cfg.ElevenLabsSpeed) / ((stress ? 0.85 : 1) * pace);
        var api = Math.Clamp(eff, 0.7, 1.2);
        return (api, eff / api);
    }

    internal static double VoicePitch(string voice, string[] parts) => parts.Length < 2 ? 1 : double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var p) && double.IsFinite(p) ? p : BadPitch(voice);
    static double BadPitch(string voice) { Log(L($"Stimme \"{voice}\": Endung nach @ ist keine Zahl, nehme 1.", $"Voice \"{voice}\": suffix after @ is not a number, using 1.")); return 1; }

    /// ElevenLabs voice part "id@1.25" -> (id, speed); no or bad "@speed" -> ElevenLabsSpeed; speed clamped to 0.5-2.0.
    internal static (string Id, double Speed) ElevenSpec(string spec)
    {
        var at = spec.IndexOf('@');
        if (at < 0) return (spec, Cfg.ElevenLabsSpeed);
        var ok = double.TryParse(spec[(at + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && double.IsFinite(s);
        return (spec[..at], Math.Clamp(ok ? s : Cfg.ElevenLabsSpeed, 0.5, 2.0));
    }

    /// Radio sound styles for RadioFxStyle (the settings window lists them in this order).
    internal static readonly string[] RadioStyles = { "classic", "realistic", "strong", "extreme" };

    /// RadioFxStyle (case-insensitive, unknown = realistic) -> style name.
    internal static string RadioStyle(string? s) => RadioStyles.FirstOrDefault(x => x.Equals(s?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "realistic";

    /// Radio effect graph by RadioFxStyle. A bad band (or ratio) falls back to the default so ffmpeg never gets nonsense. classic = clear band (RadioFxBand, ratio), pink hiss, quiet squelch tail; realistic = speech clipper (compressor, +10 dB, tanh) BEFORE the band, presence +4 dB at 1.3 kHz, white noise and squelch bursts at start and end, combat keeps its overdriven voice; strong/extreme (normal only, fixed settings) = harder clipping, noise ducked by the voice, extreme with grit, crackle and fading. Combat stays realistic for strong/extreme.
    internal static string RadioGraph(string pre, bool stress, bool warbird = false)
    {
        if (warbird) return $"[0:a]{pre}" + Warbirds.Scr522;   // SCR-522 of a warbird pilot, whatever the style
        var style = RadioStyle(Cfg.RadioFxStyle);
        if (!stress && style == "strong")
            return $"[0:a]{pre}aresample=48000,highpass=f=200,acompressor=threshold=0.125:ratio=8:makeup=1.5,volume=16dB," + @"aeval=exprs='if(gt(val(0)\,0)\,tanh(1.5*val(0))\,0.8*tanh(2.5*val(0)))'" +
                   ",asoftclip=type=hard:oversample=4,highpass=f=350:p=2,highpass=f=350:p=2,lowpass=f=2600:p=2,lowpass=f=2600:p=2,equalizer=f=1200:t=q:w=1.5:g=6,loudnorm=I=-22:TP=-7:LRA=7,aresample=48000,asplit[v][sc];" +
                   "anoisesrc=r=48000:c=white:a=0.06,highpass=f=350,lowpass=f=2800[n0];[n0][sc]sidechaincompress=threshold=0.03:ratio=3:attack=5:release=200[n];[v][n]amix=inputs=2:duration=first:normalize=0[m];" + StrongBursts;
        if (!stress && style == "extreme")
            return $"[0:a]{pre}aresample=48000,highpass=f=200,acompressor=threshold=0.125:ratio=10:makeup=1.5,volume=22dB," + @"aeval=exprs='if(gt(val(0)\,0)\,tanh(1.5*val(0))\,0.8*tanh(2.5*val(0)))'" +
                   ",asoftclip=type=hard:oversample=4,acrusher=bits=7:mix=0.25:mode=log:aa=1,highpass=f=400:p=2,highpass=f=400:p=2,lowpass=f=2400:p=2,lowpass=f=2400:p=2,equalizer=f=1100:t=q:w=1.5:g=7,loudnorm=I=-22:TP=-7:LRA=7,aresample=48000,tremolo=f=0.5:d=0.15,asplit[v][sc];" +
                   "anoisesrc=r=48000:c=white:a=0.08,highpass=f=400,lowpass=f=2600[n0];anoisesrc=r=48000:c=velvet:a=0.2:density=0.0002,lowpass=f=2500[k];[n0][k]amix=inputs=2:normalize=0[nn];[nn][sc]sidechaincompress=threshold=0.03:ratio=3:attack=5:release=200[n];[v][n]amix=inputs=2:duration=first:normalize=0[m];" + StrongBursts;
        var b = Cfg.RadioFxBand;
        var (lo, hi) = b is { Length: 2 } && b[0] is >= 100 and <= 1000 && b[1] is >= 1500 and <= 5000 && b[0] < b[1] ? (b[0], b[1]) : (300, 2700);
        var ratio = Cfg.RadioFxRatio is >= 1 and <= 20 ? Cfg.RadioFxRatio : 6;
        if (style == "classic")   // the sound before RadioFxStyle
        {
            var cband = FormattableString.Invariant($"highpass=f={lo:0.##}:p=2,highpass=f={lo:0.##}:p=2,lowpass=f={hi:0.##}:p=2,lowpass=f={hi:0.##}:p=2,equalizer=f=1500:t=q:w=1:g=3,");
            return $"[0:a]{pre}aresample=48000," + (stress ? "volume=6dB,asoftclip=type=tanh,highpass=f=400,lowpass=f=2800," : cband) +
                   FormattableString.Invariant($"acompressor=threshold=0.125:ratio={(stress ? 3 : ratio):0.##}:makeup=1.5,") +
                   "loudnorm=I=-22:TP=-7:LRA=7,aresample=48000[v];" +
                   "anoisesrc=r=48000:c=pink:a=0.008[n];[v][n]amix=inputs=2:duration=first:normalize=0[m];" +
                   "anoisesrc=r=48000:c=pink:a=0.03:d=0.1,highpass=f=500,lowpass=f=3000,afade=t=out:d=0.1[sq];" +
                   "[m][sq]concat=n=2:v=0:a=1,alimiter=limit=0.5:level=disabled[out]";
        }
        var (nlo, nhi) = stress ? (400d, 2800d) : (lo, hi);   // band of noise and bursts
        var voice = stress
            ? "volume=6dB,asoftclip=type=tanh,highpass=f=400,lowpass=f=2800," + FormattableString.Invariant($"acompressor=threshold=0.125:ratio=3:makeup=1.5,")   // Combat: mask microphone, overdriven
            : FormattableString.Invariant($"highpass=f=200,acompressor=threshold=0.125:ratio={ratio:0.##}:makeup=1.5,volume=10dB,asoftclip=type=tanh:oversample=4,highpass=f={lo:0.##}:p=2,highpass=f={lo:0.##}:p=2,lowpass=f={hi:0.##}:p=2,lowpass=f={hi:0.##}:p=2,equalizer=f=1300:t=q:w=1.5:g=4,");
        var nb = FormattableString.Invariant($"highpass=f={nlo:0.##},lowpass=f={nhi:0.##}");
        return $"[0:a]{pre}aresample=48000," + voice +
               "loudnorm=I=-22:TP=-7:LRA=7,aresample=48000[v];" +   // all voices equally loud
               $"anoisesrc=r=48000:c=white:a=0.03,{nb}[n];[v][n]amix=inputs=2:duration=first:normalize=0[m];" +
               $"anoisesrc=r=48000:c=white:a=0.12:d=0.09,{nb},afade=t=out:st=0.03:d=0.06[s0];" +
               $"anoisesrc=r=48000:c=white:a=0.12:d=0.16,{nb},afade=t=out:st=0.04:d=0.12[s1];" +
               "[s0][m][s1]concat=n=3:v=0:a=1,alimiter=limit=0.5:level=disabled[out]";   // hard-limit peaks
    }

    /// Filter graph of one transmission: the radio effect (SCR-522 for a warbird pilot) or, with RadioFx off, only the limiter.
    internal static string GraphFor(string pre, bool stress, bool warbird, bool? radio = null) =>
        radio ?? Cfg.RadioFx ?RadioGraph(pre, stress, warbird) : $"[0:a]{pre}aresample=48000,alimiter=limit=0.5:level=disabled[out]";

    const string StrongBursts = "anoisesrc=r=48000:c=white:a=0.12:d=0.09,highpass=f=300,lowpass=f=3000,afade=t=out:st=0.03:d=0.06[s0];anoisesrc=r=48000:c=white:a=0.12:d=0.16,highpass=f=300,lowpass=f=3000,afade=t=out:st=0.04:d=0.12[s1];[s0][m][s1]concat=n=3:v=0:a=1,alimiter=limit=0.5:level=disabled[out]";

    /// mp3 = output file; ".ogg" (B2 voice files for the mission editor) is encoded as Vorbis and never cached. radio: null = Cfg.RadioFx, otherwise on/off for this call.
    static double Synth(string text,string voice, string mp3, bool pilot = false, bool stress = false, double pace = 1, bool warbird = false, bool? radio = null)
    {
        if (!voice.StartsWith("el:")) voice = SafeVoice(voice);   // every path ends here: no empty model for piper
        bool ogg = mp3.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase);
        var spoken = Respell(text);   // also in the key: after a change in pronunciation.jsonc a remembered phrase is spoken anew
        var key = FormattableString.Invariant($"{text}|{spoken}|{voice}|{pilot}|{stress}|{pace}|{warbird}|{Cfg.SpeechRate}|{Cfg.ElevenLabsSpeed}|{radio ?? Cfg.RadioFx}|{RadioStyle(Cfg.RadioFxStyle)}");
        lock (SynthCache)
            if (!ogg && SynthCache.TryGetValue(key, out var hit) && File.Exists(hit.Mp3))
                try { File.Copy(hit.Mp3, mp3, true); return hit.Sec; } catch (IOException) { }
        var wav = ogg ? Path.Combine(Root, "tmp", "export.wav") : Path.ChangeExtension(mp3, ".wav");   // never next to the user's file: a .wav of theirs with that name stays
        bool el = false, fell = false;   // ElevenLabs: "el:id#piper", on failure this call uses the Piper voice after the #
        double rest = 1;
        if (voice.StartsWith("el:") && voice.IndexOf('#') is var h and > 0)
        {
            var (id, spd) = ElevenSpec(voice[3..h]);
            var (api, r) = ElevenSpeed(stress, pace, spd);
            rest = r;
            el = ElevenLabs.Wav(id, spoken, api, wav);
            if (!el) { voice = voice[(h + 1)..]; fell = true; }
        }
        var parts = el ? new[] { "el" } : voice.Split('@');
        double pitch = VoicePitch(voice, parts);
        bool nine = Regex.IsMatch(text, @"\b[Ll]ine \d,");   // 9-line: natural pace, digits single, longer pause after each line (the pilot writes it down)
        string sil = nine ? "0.7" : "0.2", say = ForPiper(text, nine), model = Path.Combine(Root, "models", parts[0] + ".onnx"),   // Pronunciation; digits bound: brisk as on the radio
               scale = ((pilot ? 0.95 : Cfg.SpeechRate) * VoicePace.GetValueOrDefault(parts[0], 1) * (stress ? 0.85 : 1) * pace).ToString("0.###", CultureInfo.InvariantCulture);   // Combat: faster
        if (!el && !PiperWarm(model, scale, sil, say, wav) &&
            Run(Path.Combine(Root, "tools", "piper", "piper.exe"), say, "--model", model, "--length_scale", scale, "--sentence_silence", sil, "--output_file", wav).exit != 0)
            return 0;
        double sec = 0;
        for (int i = 0; ; i++)   // warm Piper reports the file before it closes it: otherwise 0.2 s transmission, call lost
            try { using var r = new WaveFileReader(wav); sec = r.TotalTime.TotalSeconds; break; }
            catch (IOException) when (i < 40) { Thread.Sleep(25); }
            catch (Exception e) { Trace("FEHLER", $"Piper-WAV {voice}: {e.GetType().Name}: {e.Message}"); break; }
        if (sec <= 0) return 0;
        // ponytail: Piper medium models deliver 22050 Hz; other rate -> pitch slightly different
        var pre = Math.Abs(pitch - 1) > 0.01 ? FormattableString.Invariant($"asetrate={22050 * pitch:0},atempo={1 / pitch:0.###},") : "";
        if (el && Math.Abs(rest - 1) > 0.01) { pre += FormattableString.Invariant($"atempo={rest:0.###},"); sec /= rest; }   // beyond the API range 0.7-1.2; duration follows
        var graph = GraphFor(pre, stress, warbird, radio);
        if (Run(Ffmpeg, null, "-y", "-loglevel", "error", "-i", wav, "-filter_complex", graph, "-map", "[out]", "-ac", "1",
            "-codec:a", ogg ? "libvorbis" : "libmp3lame", "-q:a", ogg ? "4" : "3", mp3).exit != 0) return 0;
        if (text.Length <= 30 && !fell && !ogg)   // remember short fixed phrases (LSO, "Roger ball."): no Piper/ffmpeg the next time
            try
            {
                lock (SynthCache)
                {
                    var keep = Path.Combine(Root, "tmp", $"cache{SynthCache.Count}.mp3");
                    File.Copy(mp3, keep, true);
                    SynthCache[key] = (keep, sec + 0.2);
                }
            }
            catch (IOException) { }
        return sec + 0.2;
    }

    /// Piper warm (V7): one process per voice and pace, model stays loaded (215 instead of 470 ms per call, ~100 MB per process,
    /// at most 4 (SynthWorkers + 2 with several workers), the longest unused one goes). If one jams -> false, then individually as before.
    static readonly Dictionary<string, (Process P, DateTime Used)> Pipers = new();
    static readonly ConcurrentDictionary<string, object> PiperLocks = new();   // F3: one lock per warm process, several synth workers use different voices at the same time
    static bool PiperWarm(string model, string scale, string sil, string text, string wav)
    {
        var key = model + "|" + scale + "|" + sil;
        lock (PiperLocks.GetOrAdd(key, _ => new object()))
        {
            try
            {
                Process? p;
                lock (Pipers) p = Pipers.TryGetValue(key, out var e) && !e.P.HasExited ? e.P : null;
                if (p == null)
                {
                    lock (Pipers)
                        while (Pipers.Count >= Math.Max(4, Math.Clamp(Cfg.SynthWorkers, 1, 8) + 2) && Pipers.Where(x => x.Key != key).OrderBy(x => x.Value.Used).FirstOrDefault() is { Key: not null } old)
                        {
                            if (!Monitor.TryEnter(PiperLocks.GetOrAdd(old.Key, _ => new object()))) break;   // in use by another worker: keep it, one more for a moment
                            try { Stop(old.Value.P); Pipers.Remove(old.Key); } finally { Monitor.Exit(PiperLocks[old.Key]); }
                        }
                    var psi = new ProcessStartInfo(Path.Combine(Root, "tools", "piper", "piper.exe"))
                    {
                        UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
                        RedirectStandardError = true, StandardInputEncoding = new System.Text.UTF8Encoding(false),
                    };
                    foreach (var a in new[] { "--model", model, "--length_scale", scale, "--sentence_silence", sil, "--json-input", "-q" }) psi.ArgumentList.Add(a);
                    p = Process.Start(psi)!;
                    Background(p);   // onnxruntime takes all cores: DCS frames first
                    p.ErrorDataReceived += (_, _) => { };
                    p.BeginErrorReadLine();
                }
                lock (Pipers) Pipers[key] = (p, Clock);
                p.StandardInput.WriteLine(JsonSerializer.Serialize(new { text, output_file = wav }));
                p.StandardInput.Flush();
                var done = p.StandardOutput.ReadLineAsync();   // Piper reports the finished file
                if (done.Wait(20000) && done.Result != null) return true;
                Stop(p);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { Trace("FEHLER", $"Piper warm {Path.GetFileName(model)}: {ex.GetType().Name}: {ex.Message}"); }
            lock (Pipers) Pipers.Remove(key);
            return false;
        }
        static void Stop(Process p) { try { p.Kill(); } catch (Exception) { } }
    }

    /// Real V/UHF radios (ARC-182/ARC-210) are FM-only in 30-88 and 156-174 MHz (issue #65); otherwise Cfg.Modulation.
    internal static string ModFor(double mhz) => mhz is >= 30 and < 88 or >= 156 and <= 174 ? "FM" : Cfg.Modulation;

    /// ExternalAudio --modulations value: explicit mod (JTAC/FACA) wins for both, otherwise per frequency.
    internal static string Modulations(double freq, double freq2, string? mod) =>
        (mod ?? ModFor(freq)) + (freq2 > 0 ? "," + (mod ?? ModFor(freq2)) : "");

    static void Transmit(string mp3, double freq, string name, double freq2 = 0, int side = 0, string? mod = null)   // side: SRS coalition (A133), 0 = Cfg.Coalition; mod: null = Cfg.Modulation
    {
        lock (OwnStations) OwnStations.Add(name.Replace(" ", ""));
        bool ic = freq < 0;   // Intercom: SRS delivers it if the unitId is the aircraft's
        Run(SrsFile(Cfg.SrsPath, "ExternalAudio", "DCS-SR-ExternalAudio.exe") ?? Path.Combine(Cfg.SrsPath, "ExternalAudio", "DCS-SR-ExternalAudio.exe"), null, new[] {
            $"--file={mp3}", $"--freqs={(ic ? "100" : freq.ToString("0.000", CultureInfo.InvariantCulture) + (freq2 > 0 ? "," + freq2.ToString("0.000", CultureInfo.InvariantCulture) : ""))}",
            $"--modulations={(ic ? "INTERCOM" : Modulations(freq, freq2, mod))}", $"--coalition={(side > 0 ? side : Cfg.Coalition)}", $"--port={SrsPort}", "--name=" + name.Replace(" ", ""),
            "--volume=" + Cfg.Volume.ToString(CultureInfo.InvariantCulture),
            $"--unitId={(ic ? -freq : 100000)}" }.Concat(PosArgs(name, freq)).ToArray());   // 100000: SrsListener does not overhear own controllers; FI2: position
    }

    /// FI2: lat/lon grid of the mission (L lines, coord.LOtoLL), x-major; empty = none yet.
    internal static (double X, double Z, double Lat, double Lon)[] LlGrid = Array.Empty<(double, double, double, double)>();

    /// FI2: DCS x/z -> lat/lon, bilinear in the grid (about 100 m off at most), outside linear from the edge cell; null = no grid.
    internal static (double Lat, double Lon)? LatLonOf(double x, double z)
    {
        var g = LlGrid;
        var (xs, zs) = (g.Select(q => q.X).Distinct().Order().ToArray(), g.Select(q => q.Z).Distinct().Order().ToArray());
        if (xs.Length < 2 || zs.Length < 2 || xs.Length * zs.Length != g.Length) return null;
        int i = Math.Clamp(Array.FindLastIndex(xs, v => v <= x), 0, xs.Length - 2), j = Math.Clamp(Array.FindLastIndex(zs, v => v <= z), 0, zs.Length - 2);
        double u = (x - xs[i]) / (xs[i + 1] - xs[i]), w = (z - zs[j]) / (zs[j + 1] - zs[j]);
        var (a, b, c, d) = (g[i * zs.Length + j], g[i * zs.Length + j + 1], g[(i + 1) * zs.Length + j], g[(i + 1) * zs.Length + j + 1]);
        return (a.Lat * (1 - u) * (1 - w) + b.Lat * (1 - u) * w + c.Lat * u * (1 - w) + d.Lat * u * w,
                a.Lon * (1 - u) * (1 - w) + b.Lon * (1 - u) * w + c.Lon * u * (1 - w) + d.Lon * u * w);
    }

    /// #15: lat/lon -> DCS x/z on any map, inverse of LatLonOf (Newton steps in the grid, converges in a few); null = no grid yet (before the mission data).
    internal static (double X, double Z)? XzOf(double lat, double lon)
    {
        var g = LlGrid;
        if (g.Length == 0 || LatLonOf(g[0].X, g[0].Z) == null) return null;
        double x = g.Average(q => q.X), z = g.Average(q => q.Z);
        for (int k = 0; k < 8; k++)
        {
            var (p, px, pz) = (LatLonOf(x, z)!.Value, LatLonOf(x + 1000, z)!.Value, LatLonOf(x, z + 1000)!.Value);
            double a = (px.Lat - p.Lat) / 1000, b = (pz.Lat - p.Lat) / 1000, c = (px.Lon - p.Lon) / 1000, d = (pz.Lon - p.Lon) / 1000, det = a * d - b * c;
            if (Math.Abs(det) < 1e-18) return null;
            (x, z) = (x + (d * (lat - p.Lat) - b * (lon - p.Lon)) / det, z + (a * (lon - p.Lon) - c * (lat - p.Lat)) / det);
        }
        return (x, z);
    }

    /// FI2: position of the transmitting station (x, z, m MSL) by its SRS name: player, airfield (antenna 30 m above the field), JTAC/FAC(A), AI aircraft (AWACS, tanker, flights).
    /// null = Center (antenna network), intercom, unknown -> without position as before. ponytail: carrier stations have none (close by over water), add with Carrier.Boats if LOS complaints come.
    static (double X, double Z, double Alt)? StationAt(string name)
    {
        var key = name.Split(' ')[0];
        lock (TowerLock)
        {
            if (Pilots.Values.FirstOrDefault(p => p.Callsign == name && p.Tel != null)?.Tel is { } pt) return (pt.X, pt.Z, pt.AltMsl);
            if (Fields.FirstOrDefault(f => name == f.Name + "ATIS" || f.StationOf("x") is var s && name.StartsWith(s[..^1]) && !name[(s.Length - 1)..].Contains(' ')) is { } fd) return (fd.X, fd.Z, fd.Elev + 30);
            if (Ops.Leaders.FirstOrDefault(l => l.Alive && l.Cs.Split(' ')[0] == key) is { } l) return (l.X, l.Z, l.Alt);
            var h = Host()?.Tel;
            if ((Ai.FirstOrDefault(a => a.Cs == name) ?? Ai.Where(a => a.Cs.Split(' ')[0] == key).MinBy(a => h == null ? 0 : Dist(a.X, a.Z, h.X, h.Z))) is { } ai) return (ai.X, ai.Z, ai.AltMsl);
        }
        return null;
    }

    /// FI2: --latitude/--longitude/--altitude for ExternalAudio. SRS uses them for range and line of sight if the server has that on (StationPositions).
    internal static string[] PosArgs(string name, double freq) => Cfg.StationPositions && freq > 0 && StationAt(name) is { } s && LatLonOf(s.X, s.Z) is { } ll
        ? new[] { FormattableString.Invariant($"--latitude={ll.Lat:0.000000}"), FormattableString.Invariant($"--longitude={ll.Lon:0.000000}"), FormattableString.Invariant($"--altitude={s.Alt:0}") }
        : Array.Empty<string>();

    /// whisper/piper/ffmpeg below normal: DCS frames first. Not limited to half the cores (0.16.2 tried that: voices choppy, answers slow).
    internal static void Background(Process p)
    {
        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }
    }

    static bool srsDown;   // LA24: ExternalAudio last could not connect
    static bool srsHinted;
    static double? noSrsClientAt;
    /// Forum (Tony86): with DCS in full screen nobody reads the console: SRS problem once per session as text in the game (Gid 0 = all).
    static void SrsHint(string text)
    {
        if (srsHinted) return;
        srsHinted = true;
        Log("[SRS] " + text);
        SayQueue.Add(new Tx(text, "Info", "", 0));
    }
    static string SrsDownText() => L($"Kein Lotsen-Ton: SRS-Server auf diesem PC (Port {SrsPort}) nicht erreichbar. SRS-Ordner in den Einstellungen prüfen, Server starten.",
                                     $"No controller voice: SRS server on this PC (port {SrsPort}) not reachable. Check the SRS folder in the settings, start the server.");
    static (string stdout, int exit) Run(string exe, string? stdin, params string[] args) { var (o, x, _) = RunErr(exe, stdin, args); return (o, x); }

    /// #20: SRS ExternalAudio (.NET) crashes when a GC collects its multimedia timer delegate (MMTimerProc) mid-transmission. That is a fail-fast, whose
    /// "Unknown Hard Error" box SetErrorMode cannot suppress; with a 128 MB gen0 budget no GC runs during a transmission, so the crash does not happen.
    static ProcessStartInfo StartInfo(string exe, bool stdin)
    {
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = stdin };
        if (exe.Contains("ExternalAudio")) psi.Environment["DOTNET_GCgen0size"] = "0x8000000";
        return psi;
    }

    /// Forum (oz555): ExternalAudio at Normal, not High: its start (0.3 s CPU on 21 threads) ran above DCS and triggered SimShaker's touchdown loop on every call. whisper/piper/ffmpeg: DCS frames first.
    internal static ProcessPriorityClass ChildPriority(string exe) => exe.Contains("ExternalAudio") ? ProcessPriorityClass.Normal : ProcessPriorityClass.BelowNormal;

    /// F7 (review no. 14): say files in a ring of SaySlots (a call older than its MaxAge is never still waiting when its slot comes round again), not one new file per call
    internal const int SaySlots = 200;
    static int sayNo;
    static string SayFile(int n) => $"say{(n - 1) % SaySlots + 1}.mp3";
    /// F7 (review no. 14): at the start, the say files of earlier runs go (the ring starts at say1 again); other tmp files stay (cache, srs, ptt are reused by name).
    internal static void CleanTmp(string dir)
    {
        try { foreach (var f in Directory.GetFiles(dir, "say*.*")) if (Regex.IsMatch(Path.GetFileName(f), @"^say\d+\.(?:mp3|wav)$", RegexOptions.IgnoreCase)) try { File.Delete(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    /// F7 (review no. 14): atc-log.txt / crash-log.txt over max bytes move to .old.txt at the start (one generation, like atc-debug.txt).
    internal static void RotateLog(string path, long max)
    {
        try { if (new FileInfo(path) is { Exists: true } fi && fi.Length > max) File.Move(path, Path.ChangeExtension(path, ".old.txt"), true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// F7 (review no. 8): longest run of a child process (ms); a hanging one is killed so speech output and recognition go on.
    internal static int RunTimeoutMs = 120_000;

    /// Run with stderr (GPU1: whisper's device list).
    static (string stdout, int exit, string stderr) RunErr(string exe, string? stdin, params string[] args)
    {
        var psi = StartInfo(exe, stdin != null);
        foreach (var a in args) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi)!;
            try { p.PriorityClass = ChildPriority(exe); } catch (Exception) { }
            if (stdin != null) { p.StandardInput.WriteLine(stdin); p.StandardInput.Close(); }
            var err = p.StandardError.ReadToEndAsync();
            var outTask = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(RunTimeoutMs))   // F7 (review no. 8): hanging child (piper, whisper, ffmpeg, ExternalAudio) no longer blocks the queue for good
            {
                try { p.Kill(true); } catch (Exception) { }
                Console.WriteLine(L($"      {Path.GetFileName(exe)} nach {RunTimeoutMs / 1000} s ohne Ende abgebrochen", $"      {Path.GetFileName(exe)} stopped after {RunTimeoutMs / 1000} s without finishing"));
                Trace("FEHLER", $"{Path.GetFileName(exe)} nach {RunTimeoutMs} ms abgebrochen (Zeitlimit)");
                return ("", -1, "");
            }
            p.WaitForExit();   // also waits for the redirected streams
            var o = outTask.Result;
            if (p.ExitCode != 0 && exe == Ffmpeg) Console.WriteLine($"      ffmpeg: {err.Result.Trim()}");
            // LA24 (log: "Could not connect" every 33 s as FEHLER, crash dump of ExternalAudio itself): SRS unreachable once until the next success, own crash as one line
            bool down = o.Contains("Could not connect"), first = down && !srsDown;
            if (exe.Contains("ExternalAudio")) srsDown = down;
            if (first) Console.WriteLine(L("      (SRS-Server nicht erreichbar)", "      (SRS server not reachable)"));
            if (down && (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds > 60) SrsHint(SrsDownText());   // right after the start the server may still be coming up
            if (p.ExitCode != 0 && !down || first)
                Trace("FEHLER", $"{Path.GetFileName(exe)} Exit {p.ExitCode}: " + (err.Result.Contains("garbage collected delegate") ? "Absturz in SRS ExternalAudio selbst (garbage collected delegate)" : $"{err.Result.Trim()} {o.Trim()}"));
            return (o, p.ExitCode, err.Result);
        }
        catch (Exception e)
        {
            Console.WriteLine(L("      Fehler beim Start von ", "      Error starting ") + $"{Path.GetFileName(exe)}: {e.Message}");
            Trace("FEHLER", $"Start {exe}: {e.GetType().Name}: {e.Message}");
            if (exe.Contains("ExternalAudio")) SrsHint(SrsDownText());
            return ("", -1, "");
        }
    }

}
