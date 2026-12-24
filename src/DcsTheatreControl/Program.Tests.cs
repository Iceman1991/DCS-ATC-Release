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
    /// Self-test bug report helpers: log header with version, session line, station list with frequency clash, log mark (radio wheel and F10), report URL, marks in info.txt.
    /// #93 (rmac7664): flight check-ins and push calls get no answer; calls to the controller still do.
    static void FlightCheckTest()
    {
        var quiet = new[] { "Wichita, Check, Main.", "2 on main radio.", "Two.", "Three", "Wichita 5-1, push 4 main.", "Wichita Check, Maine.", "Wichita, push 5.", "four, main" };
        var talk = new[] { "Wichita 5-1, checking in", "Wichita 5-1, check in, flight of two", "Spangdahlem Ground, Wichita 5-1, request taxi", "Wichita 5-1, two miles final", "Tower, Wichita 5-1, ready",
                           "Ground, push 4", "Wichita 5-1 request push back", "Two thousand feet" };
        var bad = quiet.Where(q => !FlightCheck(q)).Concat(talk.Where(FlightCheck)).ToList();
        if (bad.Count > 0) throw new Exception("#93 Flight-Check-in/Push falsch erkannt: " + string.Join(" | ", bad));
        Console.WriteLine("OK   #93 Flight-Check-in (\"Wichita, check, main\", \"Two\") und Push (\"push 4 main\") ohne Antwort, Rufe an den Lotsen nicht");
    }

    static void DiagnoseTest()
    {
        void Check(bool ok, string what) { if (!ok) throw new Exception("Diagnose: " + what); }
        // log header with the version (real file in a temp directory)
        var (root0, sl0, dated0, fs0) = (Root, SimLog, logDated, Fields);
        var tmp = Directory.CreateTempSubdirectory("DcsTheatreControl-Diag-").FullName;
        try
        {
            (Root, SimLog, logDated) = (tmp, null, false);
            Log("probe");
            var first = File.ReadLines(Path.Combine(tmp, "atc-log.txt")).First();
            Check(first == $"===== {DateTime.Now:yyyy-MM-dd} DCS Theatre Control {Update.Own} =====", "Kopfzeile: " + first);
        }
        finally { (Root, SimLog, logDated) = (root0, sl0, dated0); try { Directory.Delete(tmp, true); } catch (IOException) { } }
        Console.WriteLine("OK   Diagnose: Log-Kopfzeile mit Version");

        // session line
        var cfg = new Config { RadioText = false, HintText = false };
        var s1 = SessionLine(new[] { "SESSION", "Caucasus", "Op Test", "0" }, cfg, false);
        var s2 = SessionLine(new[] { "SESSION", "Nevada", "", "1" }, new Config(), true);
        Check(s1 == "[ATC] Session: map Caucasus, mission \"Op Test\", Easy Communication off, mode host, RadioText off, HintText off", s1);
        Check(s2 == "[ATC] Session: map Nevada, Easy Communication on, mode dedicated", s2);
        Console.WriteLine("OK   Diagnose: Sitzungszeile (Karte, Mission, Easy Communication, Modus, RadioText/HintText)");

        // station list: one line per kind, tanker on an airfield frequency gives a warning
        var kut = Airfield.Kutaisi();
        var kr = new Airfield { Name = "Krasnodar-Center", X = kut.X + 300 * NM, Z = kut.Z, Uhf = 251.0 };
        var lines = StationLines(new[] { kut, kr }, new[] { ("AWACS", "Overlord", 251.5), ("Tanker", "Texaco", 251.0), ("Tanker", "Shell", 252.5), ("JTAC", "Axeman", 0.0) }).ToList();
        Check(lines.Contains("[ATC] AWACS: Overlord 251.5") && lines.Contains("[ATC] Tanker: Texaco 251.0, Shell 252.5") && !lines.Any(l => l.Contains("Axeman"))
              && lines.Contains("[ATC] Frequency clash: Tanker Texaco 251.0 = Krasnodar-Center UHF") && lines.Count(l => l.Contains("clash")) == 1, string.Join(" / ", lines));
        Console.WriteLine("OK   Diagnose: Stationsliste je Art mit Frequenzwarnung");

        // log mark: wheel/F10 text "mark log" -> [MARK] line and info text, only the last 3 radio calls
        try
        {
            Fields = new() { kut };
            SimLog = new();
            lock (RadioLog) { RadioLog.Clear(); for (int i = 1; i <= 5; i++) RadioLog.Add((new DateTime(2026, 1, 1, 12, i, 0), "Kutaisi Tower", "call " + i, 0, false)); }
            var pl = new Pilot { Unit = "U1", Callsign = "Enfield 1-1", Type = "F-16C", Tel = new Telemetry(1524, 0, 128.6, Math.PI * 1.5, kut.X + 3 * NM, kut.Z, 0, 0, 0) };
            Request(pl, "mark log", "RAD", true);
            var tx = SayQueue.TryTake(out var t) ? t : null;
            var mark = SimLog.FirstOrDefault(l => l.StartsWith("[MARK]")) ?? "";
            Check(mark.Contains("F-16C") && mark.Contains("near Kutaisi 3.0 NM") && mark.Contains("5000 ft, hdg 270 true, 250 kt") && mark.Contains("call 5") && mark.Contains("call 3") && !mark.Contains("call 2"), mark);
            Check(tx != null && (tx.Text.Contains("Log markiert") || tx.Text.Contains("Log marked")) && tx.Text.Contains(":"), tx?.Text ?? "keine Meldung");
            SimLog.Clear();
            Request(pl, "mark log", "T", false);   // by voice it is no wheel text
            Check(!SimLog.Any(l => l.StartsWith("[MARK]")), "Sprache");
        }
        finally { (SimLog, Fields) = (sl0, fs0); lock (RadioLog) RadioLog.Clear(); while (SayQueue.TryTake(out _)) { } }
        Console.WriteLine("OK   Diagnose: Log markieren (Funkrad/F10) schreibt [MARK] mit Typ, Platz, Höhe, Kurs, Funk und meldet die Zeit");

        // wheel: "Debriefing / Log" submenu in group General, group still at most 9 entries
        var gen = Wheel.All.FirstOrDefault(g => g.Label is "Allgemein" or "General");
        var sub = gen?.Sub?.FirstOrDefault(i => i.Label == "Debriefing / Log");
        Check(sub?.Sub != null && sub.Sub.Any(i => i.Text == "debrief") && sub.Sub.Any(i => i.Text == "mark log") && gen!.Sub!.Length <= 9, "Funkrad-Untermenü");
        Console.WriteLine("OK   Diagnose: Funkrad Allgemein -> Debriefing / Log (Debriefing, Log markieren), höchstens 9 Einträge");

        // mouse wheel must not change closed dropdowns or unfocused sliders (forum TAX 1-1: Modulation flipped to FM)
        var pick = typeof(Settings).GetNestedType("Pick", System.Reflection.BindingFlags.NonPublic);
        var pw = pick?.GetMethod("OnMouseWheel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Check(pick != null && typeof(System.Windows.Forms.ComboBox).IsAssignableFrom(pick) && pw?.DeclaringType == pick, "Auswahlliste ohne Mausrad");
        Check(Settings.WheelScroll(0, 120, 500) == 0 && Settings.WheelScroll(100, -120, 500) > 100 && Settings.WheelScroll(490, -1200, 500) == 500, "Mausrad scrollt Seite");
        Console.WriteLine("OK   Einstellungen: Mausrad ändert geschlossene Auswahllisten und Regler ohne Fokus nicht, es scrollt die Seite");

        // report data from the log of the last run and the URL
        var log = "===== 2026-11-17 DCS Theatre Control 0.23.0 =====\r\n10:00:00 [ATC] Session: map Syria, Easy Communication on, mode host\r\n10:00:01 [MARK] old\r\n"
                + "===== 2026-11-18 DCS Theatre Control 0.23.18-alpha =====\r\n22:00:00 [ATC] Session: map Caucasus, mission \"Op\", Easy Communication on, mode host\r\n22:00:05 [ATC] Spieler Max Mustermann (F-16C) als Enfield 1-1\r\n22:14:00 [MARK] a\r\n22:15:03 [MARK] b | x\r\n";
        var r = Settings.ReportFields(log);
        Check(r.Map == "Caucasus" && r.Aircraft == "F-16C" && r.When == "2026-11-18 22:15:03" && r.Marks.Count == 2 && Settings.ReportFields("").Map == "", $"{r.Map}/{r.Aircraft}/{r.When}/{r.Marks.Count}");
        var url = Settings.ReportUrl("0.23.18-alpha", r.Map, r.Aircraft, r.When);
        Check(url == "https://github.com/Iceman1991/DCS-ATC-Release/issues/new?template=bug_report.yml&version=0.23.18-alpha&map=Caucasus&aircraft=F-16C&when=2026-11-18%2022%3A15%3A03", url);
        Check(!url.Contains("Enfield") && !url.Contains("Mustermann") && Settings.ReportUrl("1", "A B&c", "", "").EndsWith("&map=A%20B%26c"), "URL-Kodierung");
        Console.WriteLine("OK   Diagnose: Fehlerbericht-URL aus dem Log des letzten Laufs, kodiert, ohne Rufzeichen und Namen");

        // marks in info.txt of the diagnostics zip
        var dir = Directory.CreateTempSubdirectory("DcsTheatreControl-Diag2-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "atc-log.txt"), log);
            File.WriteAllText(Path.Combine(dir, "flightplans.jsonc"), "{ \"flightplans\": {} }");
            using var ms = new MemoryStream();
            Settings.CollectDiagnostics(dir, ms);
            ms.Position = 0;
            using var zip = new System.IO.Compression.ZipArchive(ms);
            var info = new StreamReader(zip.GetEntry("info.txt")!.Open()).ReadToEnd();
            Check(info.Contains("22:14:00 [MARK] a") && info.Contains("22:15:03 [MARK] b") && !info.Contains("old"), info);
            Check(zip.GetEntry("flightplans.jsonc") != null, "flightplans.jsonc fehlt in der Diagnose-Zip (#79)");
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
        Console.WriteLine("OK   Diagnose: Log-Marken des Laufs in info.txt der Diagnose-Zip, flightplans.jsonc dabei");
    }

    /// Self-test: client version report from the hook ("~version"): log line, never a radio request.
    static void ClientVersionTest()
    {
        void Check(bool ok, string what) { if (!ok) throw new Exception("Mitspieler-Version: " + what); }
        var (sl, en) = (SimLog, En);
        SimLog = new();
        try
        {
            En = false;
            Check(ClientVersion("@Hawk|~version 0.23.18-alpha", "0.23.20-alpha"), "~version erkannt");
            Check(SimLog[^1] == "[ATC] Mitspieler Hawk: DCS Theatre Control 0.23.18-alpha (Server 0.23.20-alpha, älter)", SimLog[^1]);
            Check(ClientVersionLine("A", "0.24.0-alpha", "0.23.20-alpha").EndsWith("neuer)") && ClientVersionLine("A", "0.23.20-alpha", "0.23.20-alpha").EndsWith("gleich)"), "neuer/gleich");
            Check(ClientVersionLine("A", "0.99.8-beta", "1.0.0").EndsWith("älter)") && ClientVersionLine("A", "1.0.0", "0.99.8-beta").EndsWith("neuer)"), "Beta/Vollversion");
            var ded = Dedicated;
            Dedicated = false; Check(ConsoleTitle("1.0.0") == "DCS Theatre Control 1.0.0", "Konsolentitel");
            Dedicated = true; Check(ConsoleTitle("1.0.0") == "DCS Theatre Control 1.0.0 (server)", "Konsolentitel Server");
            Dedicated = ded;
            En = true;
            Check(ClientVersionLine("A", "0.23.1-alpha", "0.23.20-alpha") == "[ATC] Player A: DCS Theatre Control 0.23.1-alpha (server 0.23.20-alpha, older)", "englisch");
            Check(!ClientVersion("@Hawk|request taxi", "0.23.20-alpha") && !ClientVersion("request taxi", "0.23.20-alpha"), "normale Anfrage bleibt Anfrage");
        }
        finally { (SimLog, En) = (sl, en); }
        Console.WriteLine("OK   Mitspieler-Version: Log-Zeile älter/neuer/gleich, keine Funkanfrage");
    }

    /// Self-test: ElevenLabs speed is its own setting (not SpeechRate), above the API range the rest goes to ffmpeg atempo.
    /// Self-test: typos in config.jsonc and exceptions in a radio call must not crash the app or vanish.
    static void ConfigTypoTest()
    {
        var bad = new List<string>();
        void T(string what, Func<bool> ok) { try { if (!ok()) bad.Add(what); } catch (Exception e) { bad.Add($"{what}: {e.GetType().Name}"); } }
        T("Stimme @x", () => VoicePitch("amy@x", "amy@x".Split('@')) == 1);
        T("Stimme @1.2", () => VoicePitch("amy@1.2", "amy@1.2".Split('@')) == 1.2);
        T("Stimme ohne @", () => VoicePitch("amy", ["amy"]) == 1);
        var live = Path.Combine(Path.GetTempPath(), $"DcsTheatreControl-TypoTest-{Environment.ProcessId}.jsonc");
        var (kept, oldLog) = (Cfg, SimLog);
        try
        {
            File.WriteAllText(live, "{ \"Frequencies\": null, \"Voices\": null, \"CenterNames\": null, \"MapPort\": 70000, \"TelemetryPort\": -5 }");
            cfgFile = live;
            T("Frequencies/Voices null", () => LoadConfig() == null && Cfg.Frequencies.ContainsKey("Tower") && Cfg.Voices.ContainsKey("Approach") && Cfg.Voices.ContainsKey("Departure"));
            T("Port ausserhalb 0-65535", () => Cfg.MapPort == 18600 && Cfg.TelemetryPort == 18500);
            var log = SimLog = new();
            T("Funkspruch wirft", () => { SrsListener.RunTx(_ => throw new InvalidOperationException("boom"), new(Array.Empty<short>(), 251, 1, "x")); return log.Any(l => l.Contains("boom")); });
        }
        finally { cfgFile = null; SimLog = oldLog; File.Delete(live); LoadConfig(); Cfg = kept; }
        if (bad.Count > 0) throw new Exception("Tippfehler in config.jsonc / Funkspruch: " + string.Join("; ", bad));
        Console.WriteLine("OK   Tippfehler in config.jsonc: schlechte Stimmen-Endung, null-Listen und Ports ausserhalb des Bereichs stuerzen nicht ab; Fehler im Funkspruch steht im Log");
    }

    static void ElevenSpeedTest()
    {
        var (rate, speed) = (Cfg.SpeechRate, Cfg.ElevenLabsSpeed);
        try
        {
            (Cfg.SpeechRate, Cfg.ElevenLabsSpeed) = (1.1, 1.1);
            var (a, r) = ElevenSpeed(false, 1);
            var (sa, _) = ElevenSpeed(true, 1);
            Cfg.ElevenLabsSpeed = 1.4;
            var (a2, r2) = ElevenSpeed(false, 1);
            Cfg.ElevenLabsSpeed = 0.8;
            var (a3, r3) = ElevenSpeed(false, 1);
            var (a4, r4) = ElevenSpeed(false, 1.2);   // pace 1.2 (slower): 0.667 -> API 0.7, rest < 1
            if (Math.Abs(a - 1.1) > 1e-9 || Math.Abs(r - 1) > 1e-9 || sa <= a || Math.Abs(a2 - 1.2) > 1e-9 || Math.Abs(r2 - 1.4 / 1.2) > 1e-9
                || Math.Abs(a3 - 0.8) > 1e-9 || Math.Abs(r3 - 1) > 1e-9 || Math.Abs(a4 - 0.7) > 1e-9 || Math.Abs(r4 - 0.8 / 1.2 / 0.7) > 1e-9)
                throw new Exception($"ElevenLabs-Tempo: {a} {r} | Stress {sa} | 1,4: {a2} {r2} | 0,8: {a3} {r3} | 0,8 Pace 1,2: {a4} {r4}");
            Cfg.ElevenLabsSpeed = 1.1;
            var (a5, r5) = ElevenSpeed(false, 1, 1.3);
            if (ElevenSpec("abc@1.30") != ("abc", 1.3) || ElevenSpec("abc") != ("abc", 1.1) || ElevenSpec("abc@x") != ("abc", 1.1) || ElevenSpec("abc@9") != ("abc", 2.0)
                || Math.Abs(a5 - 1.2) > 1e-9 || Math.Abs(r5 - 1.3 / 1.2) > 1e-9)
                throw new Exception($"ElevenLabs-Tempo je Stimme: {ElevenSpec("abc@1.30")} {ElevenSpec("abc")} {ElevenSpec("abc@x")} {ElevenSpec("abc@9")} | {a5} {r5}");
        }
        finally { (Cfg.SpeechRate, Cfg.ElevenLabsSpeed) = (rate, speed); }
        Console.WriteLine("OK   ElevenLabs-Tempo: eigene Einstellung ElevenLabsSpeed (nicht SpeechRate), Stress schneller, über 1,2 / unter 0,7 der Rest per atempo");
    }

    /// Self-test B1: the SAY line of DCSTC.say (mission script) -> exactly one transmission on that frequency with that voice, text to side/group; bad lines -> none.
    static void MissionSayTest()
    {
        var inst = installed;
        installed = new[] { "en_US-bryce-medium", "en_US-joe-medium" };
        var p = new Pilot { Unit = "SAY1", Gid = 7, Id = 3, Coalition = 2 };
        Pilots[p.Unit] = p;
        List<Tx> Feed(string line)
        {
            while (SayQueue.TryTake(out _)) { }
            OnEvent(line);
            var l = new List<Tx>();
            while (SayQueue.TryTake(out var t)) l.Add(t);
            return l;
        }
        try
        {
            var a = Feed("SAY;251.000;2;7;radio;bryce;Batumi Coast Guard;Traffic in the bay; stay clear.");
            var b = Feed("SAY;305.500;0;0;none;;Radio;Ship to shore.");
            var c = Feed("SAY;124.000;0;7;intercom;joe;Radio;Inside.");
            var d = Feed("SAY;124.000;1;0;intercom;;Radio;Inside.");
            var bad = new[] { "SAY;251.000;2;7;radio;bryce;X", "SAY;10.000;0;0;radio;;X;hi", "SAY;251.000;3;0;radio;;X;hi", "SAY;251.000;0;-1;radio;;X;hi", "SAY;251.000;0;0;bogus;;X;hi", "SAY;abc;0;0;radio;;X;hi", "SAY;251.000;0;0;radio;;X;  ", "SAY;nan;0;0;radio;;X;hi" };
            if (a.Count != 1 || a[0].Text != "Traffic in the bay; stay clear." || FreqOf(a[0]) != 251 || a[0].Voice != "en_US-bryce-medium" || a[0].Station != "Batumi Coast Guard" || a[0].Gid != 7 || a[0].Side != 2 || a[0].NoFx
                || b.Count != 1 || FreqOf(b[0]) != 305.5 || !b[0].NoFx || b[0].Gid != 0 || b[0].Station != "Radio" || b[0].Voice == null
                || c.Count != 1 || FreqOf(c[0]) != -3 || c[0].Voice != "en_US-joe-medium" || d.Count != 0
                || bad.Any(l => Feed(l).Count != 0))
                throw new Exception($"DCSTC.say: {a.Count} {b.Count} {c.Count} {d.Count} | {string.Join(" | ", a.Concat(b).Concat(c).Select(t => $"{FreqOf(t)} {t.Voice} {t.Station} {t.Gid} {t.Text}"))} | schlechte Zeile ergibt eine Durchsage: {bad.FirstOrDefault(l => Feed(l).Count != 0)}");
        }
        finally { Pilots.Remove(p.Unit); installed = inst; }
        Console.WriteLine("OK   DCSTC.say: eine SAY-Zeile = genau eine Durchsage auf der Frequenz mit der Stimme, Text an Seite/Gruppe, Intercom je Pilot, schlechte Zeilen verworfen");
    }

    /// Self-test B3: "CFG;{json}" of DCSTC_CONFIG -> GCI station from the mission and frequency override on top of config.jsonc; unknown key / bad values ignored; SESSION (next mission) -> config.jsonc values again.
    static void MissionOptsTest()
    {
        var (fr, secs) = (new Dictionary<string, double>(Cfg.Frequencies), Tower.CenterSectors);
        var awacs0 = Cfg.Frequencies["AWACS"];
        try
        {
            var n0 = Tower.CenterSectors.Count(s => s.Gci);
            OnEvent("CFG;{\"Frequencies\":{\"AWACS\":262.5,\"Tanker\":5,\"Nope\":251,\"range\":268.0},\"CenterSectors\":[{\"Name\":\"Mission CRC; test\",\"Freq\":262.5,\"RadiusNm\":300,\"Gci\":true,\"Side\":\"blue\"},{\"Name\":\"NoFreq\"},{\"Name\":\"Far\",\"Freq\":251,\"Side\":\"green\"}],\"Bogus\":1,\"Notams\":{\"NoSuchField\":[\"x\"]}}");
            if (Cfg.Frequencies["AWACS"] != 262.5 || Cfg.Frequencies["Range"] != 268.0 || Cfg.Frequencies["Tanker"] != fr["Tanker"] || Cfg.Frequencies.ContainsKey("Nope")
                || Tower.CenterSectors.Count(s => s.Gci) != n0 + 1 || Tower.CenterSectors.Count != secs.Count + 1 || !Tower.CenterSectors.Any(s => s.Name == "Mission CRC; test" && s.Gci && s.Freq == 262.5))
                throw new Exception($"Missionsoptionen nicht angewendet: AWACS {Cfg.Frequencies["AWACS"]}, Sektoren {Tower.CenterSectors.Count} statt {secs.Count + 1}");
            OnEvent("CFG;{\"Frequencies\":{\"AWACS\":263.0}}");   // changed: replaces the first, no stacking
            if (Cfg.Frequencies["AWACS"] != 263.0 || Cfg.Frequencies["Range"] != fr["Range"] || Tower.CenterSectors.Count != secs.Count) throw new Exception("Missionsoptionen: neue Zeile ersetzt die alte nicht");
            OnEvent("CFG;not json"); OnEvent("CFG;[1]");   // garbage: nothing changes, no crash
            OnEvent("CFG;{\"Frequencies\":{\"AWACS\":262.5},\"CenterSectors\":[{\"Name\":\"Again\",\"Freq\":262.5,\"Gci\":true}]}");
            OnEvent("SESSION;Caucasus;Next;1");   // next mission
            if (Cfg.Frequencies["AWACS"] != awacs0 || !Cfg.Frequencies.OrderBy(x => x.Key).SequenceEqual(fr.OrderBy(x => x.Key)) || Tower.CenterSectors.Count != secs.Count) throw new Exception("Missionsoptionen: nach Missionsende nicht wieder config.jsonc");
            // Carrier recovery windows from the mission (cyclic ops for this mission only); bad values ignored, next mission = config.jsonc again
            var cv0 = (Carrier.OpsMode, Carrier.WinStart, Carrier.WinLen, Carrier.WinEvery);
            OnEvent("CFG;{\"CarrierOps\":\"Cyclic\",\"CarrierWindowStart\":15,\"CarrierWindowLength\":30,\"CarrierCycle\":90}");
            var cv1 = (Carrier.OpsMode, Carrier.WinStart, Carrier.WinLen, Carrier.WinEvery);
            OnEvent("CFG;{\"CarrierOps\":\"case x\",\"CarrierCycle\":-5}");
            var cv2 = (Carrier.OpsMode, Carrier.WinEvery);
            OnEvent("SESSION;Caucasus;Next2;1");
            if (cv1 != ("cyclic", 15, 30, 90) || cv2 != (cv0.OpsMode, cv0.WinEvery) || (Carrier.OpsMode, Carrier.WinStart, Carrier.WinLen, Carrier.WinEvery) != cv0)
                throw new Exception($"Missionsoptionen Träger: {cv1} / {cv2} / nach Missionsende {Carrier.OpsMode} {Carrier.WinEvery}");
        }
        finally { DropMissionOpts(); Cfg.Frequencies.Clear(); foreach (var x in fr) Cfg.Frequencies[x.Key] = x.Value; Tower.CenterSectors = secs; }
        Console.WriteLine("OK   Missionsoptionen (DCSTC_CONFIG): GCI-Station und Frequenz aus der Mission, Träger-Recovery-Fenster, unbekannter Schlüssel/schlechte Werte ignoriert, Missionsende = wieder config.jsonc");
    }

    /// Self-test B2: voice files for the mission editor: only licensed voices (no alan, no ElevenLabs), batch lines "file;voice;text", and where Piper and ffmpeg are there a real .ogg.
    static void VoiceFileTest()
    {
        var (ok, err) = ParseBatch(new[] { "# comment", "", "intro;bryce;Welcome; stand by.", " Tower.OGG ; en_US-ryan-medium ; Cleared to land. ", "a;alan;x", "b;el:abc;x", "c;joe", "d;;x", "..\\e;joe;x", "f;JOE;ok", ";joe;x" });
        if (ok.Count != 3 || ok[0] != ("intro.ogg", "en_US-bryce-medium", "Welcome; stand by.") || ok[1] != ("Tower.OGG", "en_US-ryan-medium", "Cleared to land.") || ok[2] != ("f.ogg", "en_US-joe-medium", "ok")
            || err.Count != 6 || !err[0].StartsWith("5: alan") || !err[1].StartsWith("6: el:abc") || !err[2].StartsWith("7:") || !err[3].StartsWith("8:") || !err[4].StartsWith("9:") || !err[5].StartsWith("11:")
            || ExportVoices.Any(v => v.Contains("alan") || v.StartsWith("el:")) || ExportVoice("x", "alan", true, "x.ogg") || ExportVoice("x", "el:abc", true, "x.ogg") || ExportVoice("  ", "joe", true, "x.ogg"))
            throw new Exception($"Sprachdateien: {string.Join(" | ", ok)} / Fehler: {string.Join(" | ", err)}");
        var dir = Path.Combine(Path.GetTempPath(), "dcstc-voicefile");
        if (File.Exists(Path.Combine(Root, "tools", "piper", "piper.exe")) && File.Exists(Path.Combine(Root, "models", "en_US-joe-medium.onnx")))
        {
            Directory.CreateDirectory(dir);
            var list = Path.Combine(dir, "list.txt");
            File.WriteAllText(list, "one;joe;Radio check.\r\ntwo;joe;Radio check, again.\r\nthree;alan;nope\r\n");
            var (done, errs) = ExportBatch(list, dir, true);
            var head = File.Exists(Path.Combine(dir, "one.ogg")) ? File.ReadAllBytes(Path.Combine(dir, "one.ogg")).Take(4).ToArray() : Array.Empty<byte>();
            if (done != 2 || errs.Count != 1 || !head.SequenceEqual("OggS"u8.ToArray()) || ExportVoice("Radio check.", "joe", false, Path.Combine(dir, "clean.ogg")) is false)
                throw new Exception($"Sprachdatei .ogg: {done} {string.Join("|", errs)} Kopf {BitConverter.ToString(head)}");
            Directory.Delete(dir, true);
        }
        Console.WriteLine("OK   Sprachdateien: nur freie Stimmen (kein alan, kein ElevenLabs), Stapelzeilen datei;stimme;text, ogg-Ausgabe" + (File.Exists(Path.Combine(Root, "tools", "piper", "piper.exe")) ? "" : " (ohne Piper hier: .ogg nicht erzeugt)"));
    }

    /// Self-test: child priorities: ExternalAudio at Normal (High ran its start burst above DCS, SimShaker touchdown loop), the rest below normal.
    static void ChildPriorityTest()
    {
        if (ChildPriority(@"C:\x\DCS-SR-ExternalAudio.exe") != ProcessPriorityClass.Normal || ChildPriority("whisper-cli.exe") != ProcessPriorityClass.BelowNormal
            || ChildPriority("piper.exe") != ProcessPriorityClass.BelowNormal || ChildPriority("ffmpeg.exe") != ProcessPriorityClass.BelowNormal)
            throw new Exception("Child priority: ExternalAudio " + ChildPriority("DCS-SR-ExternalAudio.exe") + ", whisper " + ChildPriority("whisper-cli.exe"));
        Console.WriteLine("OK   Kindprozesse: ExternalAudio mit Normal (nicht High), whisper/piper/ffmpeg unter Normal");
    }

    /// #87: a process started the hook's way (cmd start) keeps an inheritable socket bound after its owner closed it; started via Detach (ShellExecute) the port is free again
    static void DetachTest()
    {
        bool FreeAfter(Action start)
        {
            var l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); l.Start();
            int port = ((System.Net.IPEndPoint)l.LocalEndpoint).Port;
            SetHandleInformation(l.Server.Handle, 1, 1);   // inheritable like a LuaSocket socket in DCS (.NET's are not)
            start();   // ping -n 3: ends by itself after 2 s
            l.Stop();
            try { var t = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, port); t.Start(); t.Stop(); return true; } catch (System.Net.Sockets.SocketException) { return false; }
        }
        bool hook = FreeAfter(() => Process.Start(new ProcessStartInfo("cmd.exe", "/c start \"\" /min ping -n 3 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })!.WaitForExit());
        bool detached = FreeAfter(() => Detach("ping.exe", "-n 3 127.0.0.1", 0));
        if (hook || !detached) throw new Exception($"#87 Detach: Port frei nach Start wie der Hook {hook} (erwartet False), nach Detach {detached} (erwartet True)");
        Console.WriteLine("OK   #87: per Detach (ShellExecute) gestartet erbt die App keine DCS-Sockets (VAICOM-Port frei), per cmd start schon");
    }
    [DllImport("kernel32.dll")] static extern bool SetHandleInformation(IntPtr h, uint mask, uint flags);

    /// F1 (#84): the debug line says whether a "say again" came from recognition (confidence) or from the logic (reason), next to the transcript.
    static void ReasonTest()
    {
        var sa = new[] { new Msg("Tower", "Enfield one one, Kutaisi Tower, say again.") };
        var low = ReasonLine("Enfield 1-1", 0.40, "request taxi", null, sa);
        var logic = ReasonLine("Enfield 1-1", 0.90, "blue banana", ("nicht verstanden (Phase Parked, am Boden): blue banana", null), new[] { new Msg("Tower", "Enfield one one, say again.") });
        var none = ReasonLine("Enfield 1-1", 0.90, "request taxi", null, new[] { new Msg("Ground", "Enfield one one, taxi to ...") });
        if (low?.Contains("Erkennung unsicher (0.40") != true || logic != "Enfield 1-1: nicht verstanden (Phase Parked, am Boden): blue banana" || none != null)
            throw new Exception($"F1 Grund-Zeile: {low} / {logic} / {none}");
        Console.WriteLine("OK   F1 Grund im Debug-Log: Erkennung unsicher oder Grund der Logik, sonst nichts");
    }

    /// F7 (found during review fixes): a mission restart (run time jumps back) kept AI traffic, carrier AI, hold, carrier turn, JTAC and flare state of the old mission
    /// (same group names, new units: stale holds and queues, "ball" already called, a JTAC not announced again, flares refused).
    static void MissionResetTest()
    {
        aiSent["x"] = Clock; lastAiStart["Kutaisi"] = Clock; AiCallsign["G"] = "Dodge11"; aiStage["G"] = "final"; AiGid["G"] = 5;
        ArrQueue["Kutaisi"] = new() { "ai:G" }; AiFuel["G"] = 0.5; Holds["ai:G"] = (1, 2, 3000); boatInWind["CVN"] = Clock; boatTurnAt["CVN"] = Clock; JtacSeen.Add("J1");
        Carrier.SeedAiState(); Tower.SeedFlare();
        var ms0 = missionSec;
        MissionGap(500); MissionGap(10);   // run time jumps back
        missionSec = ms0;
        var left = new (string, int)[] { ("aiSent", aiSent.Count), ("lastAiStart", lastAiStart.Count), ("AiCallsign", AiCallsign.Count), ("aiStage", aiStage.Count), ("AiGid", AiGid.Count),
            ("ArrQueue", ArrQueue.Count), ("AiFuel", AiFuel.Count), ("Holds", Holds.Count), ("boatInWind", boatInWind.Count + boatTurnAt.Count), ("JtacSeen", JtacSeen.Count),
            ("Carrier KI", Carrier.AiStateCount), ("flareAt", Tower.FlareCount) }.Where(x => x.Item2 > 0).ToList();
        if (left.Count > 0) throw new Exception("Missions-Neustart, Zustand bleibt: " + string.Join(", ", left));
        Console.WriteLine("OK   F7 Missions-Neustart: KI-Verkehr, Holding, Warteschlangen, Träger-KI, Trägerkurs, JTAC-Meldung und Leuchtkugeln neu");
    }

    /// F7 (found during review fixes): TelemetryLoop without try around the socket: port taken or a socket error ended the app (thread exception = crash).
    static void TelemetryLoopTest()
    {
        using var busy = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port0 = Cfg.TelemetryPort;
        Cfg.TelemetryPort = ((IPEndPoint)busy.Client.LocalEndPoint!).Port;
        Exception? err = null; bool done = false;
        var sim = SimLog; SimLog = new();
        var th = new Thread(() => { try { TelemetryLoop(); done = true; } catch (Exception e) { err = e; } }) { IsBackground = true };
        th.Start();
        bool ended = th.Join(5000);
        var said = string.Join(" | ", SimLog);
        (Cfg.TelemetryPort, SimLog) = (port0, sim);
        if (err != null || !ended || !done || !said.Contains("TelemetryPort")) throw new Exception($"TelemetryLoop bei belegtem Port: {err?.GetType().Name} {err?.Message} (beendet {ended}) {said}");
        Console.WriteLine("OK   F7 Telemetrie: belegter Port beendet nur die Telemetrie (Meldung), nicht die App");
    }

    /// F7 (review no. 14): tmp\say{n}.mp3/.wav were never deleted (n counts up over the whole session), atc-log.txt and crash-log.txt grew without end.
    static void TmpCleanTest()
    {
        var d = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "dcstc-f7-tmp-" + Environment.ProcessId)).FullName;
        try
        {
            foreach (var f in new[] { "say1.mp3", "say1.wav", "say4711.mp3", "cache0.mp3", "srs3.wav" }) File.WriteAllText(Path.Combine(d, f), "x");
            CleanTmp(d);
            var left = string.Join(",", Directory.GetFiles(d).Select(Path.GetFileName).Order());
            var log = Path.Combine(d, "atc-log.txt");
            File.WriteAllText(log, new string('x', 2000));
            RotateLog(log, 1000);
            bool rotated = !File.Exists(log) && new FileInfo(Path.ChangeExtension(log, ".old.txt")).Length == 2000;
            File.WriteAllText(log, "small");
            RotateLog(log, 1000);
            bool kept = File.ReadAllText(log) == "small";
            var slots = Enumerable.Range(1, 1000).Select(SayFile).Distinct().Count();
            if (left != "cache0.mp3,srs3.wav" || !rotated || !kept || slots > SaySlots)
                throw new Exception($"tmp/Logs aufräumen: übrig {left}, rotiert {rotated}, klein behalten {kept}, {slots} say-Dateien");
        }
        finally { Directory.Delete(d, true); }
        Console.WriteLine("OK   F7 Aufräumen: alte say*.mp3/.wav beim Start gelöscht, say-Dateien im Ring, atc-log/crash-log über der Grenze nach .old.txt");
    }

    /// F7 (review no. 8): RunErr waited without a limit; a hanging ffmpeg/piper/whisper/ExternalAudio blocked speech output or recognition for good.
    static void RunTimeoutTest()
    {
        var old = RunTimeoutMs; RunTimeoutMs = 1500;
        try
        {
            var sw = Stopwatch.StartNew();
            var (o, exit, _) = OperatingSystem.IsWindows() ? RunErr("cmd.exe", null, "/c", "ping -n 30 127.0.0.1 >nul") : RunErr("sleep", null, "30");
            var ms = sw.ElapsedMilliseconds;
            var (o2, exit2, _) = OperatingSystem.IsWindows() ? RunErr("cmd.exe", null, "/c", "echo ok") : RunErr("echo", null, "ok");
            if (ms > 8000 || exit != -1 || o2.Trim() != "ok" || exit2 != 0)
                throw new Exception($"RunErr-Zeitlimit: {ms} ms, Exit {exit}, danach '{o2.Trim()}' Exit {exit2}");
        }
        finally { RunTimeoutMs = old; }
        Console.WriteLine("OK   F7 Kindprozess-Zeitlimit: hängender Prozess wird nach RunTimeoutMs beendet (Exit -1), der nächste läuft normal");
    }

    /// Self-test (issue #85, rmac7664): synthesis order and age. A reply to a player is synthesized before AWACS picture/AI radio that was queued earlier (the order of one
    /// station and FIFO among equals stay), a call already older than its MaxAge is not synthesized at all.
    static void SpeakOrderTest()
    {
        var pic = new Tx("Picture, two groups.", "AWACS", "Overlord", 0, Freqs: new[] { 251.0 }, Prio: 2);
        var ai = new Tx("Colt 1, fox two.", "Flight", "Colt", 0, true, Prio: 2);
        var twr = new Tx("Enfield one one, cleared to land.", "Tower", "Kutaisi Tower", 5);
        var twr2 = new Tx("Enfield one one, continue.", "Tower", "Kutaisi Tower", 5);
        var awr = new Tx("Enfield one one, bogey dope 270.", "AWACS", "Overlord", 5);
        var q = new List<Tx> { pic, ai, pic with { Text = "Picture 2." }, twr, twr2, awr };
        var order = new List<string>();
        while (q.Count > 0) { var t = PickNext(q); q.Remove(t); order.Add(t.Station + ":" + t.Text.Split(' ')[0]); }
        var want = "Kutaisi Tower:Enfield | Kutaisi Tower:Enfield | Overlord:Picture, | Colt:Colt | Overlord:Picture | Overlord:Enfield";   // AWACS answer stays behind the picture of the same station
        if (string.Join(" | ", order) != want) throw new Exception("Synthese-Reihenfolge: " + string.Join(" | ", order));
        var l = new List<Tx> { pic, ai };
        if (PickNext(l) != pic) throw new Exception("Synthese-Reihenfolge ohne Antwort: FIFO");
        long now = 1_000_000;
        var (old, young, slow) = (pic with { Enq = now - 30_000 }, pic with { Enq = now - 5_000 }, twr with { Enq = now - 30_000 });
        if (!StaleBeforeSynth(old, now) || StaleBeforeSynth(young, now) || StaleBeforeSynth(slow, now) || !StaleBeforeSynth(slow with { Enq = now - 50_000 }, now) || StaleBeforeSynth(old with { MaxAge = 60 }, now))
            throw new Exception($"Veraltet vor der Synthese: {StaleBeforeSynth(old, now)} {StaleBeforeSynth(young, now)} {StaleBeforeSynth(slow, now)}");
        Console.WriteLine("OK   Sprachausgabe: Antworten an Spieler vor AWACS-Bild/KI-Funk (Reihenfolge eines Lotsen bleibt), zu alte Rufe vor der Synthese verworfen");
    }

    /// Self-test: radio effect graph: narrow two-stage band, presence boost, compressor ratio from the config, bad band -> default, ffmpeg accepts it.
    static void RadioGraphTest()
    {
        var (band, ratio, style) = (Cfg.RadioFxBand, Cfg.RadioFxRatio, Cfg.RadioFxStyle);
        try
        {
            Cfg.RadioFxStyle = "realistic";
            string Chain(int lo, int hi) => $"asoftclip=type=tanh:oversample=4,highpass=f={lo}:p=2,highpass=f={lo}:p=2,lowpass=f={hi}:p=2,lowpass=f={hi}:p=2,equalizer=f=1300:t=q:w=1.5:g=4";
            (Cfg.RadioFxBand, Cfg.RadioFxRatio) = (new double[] { 300, 2700 }, 6);
            var def = RadioGraph("", false);
            Cfg.RadioFxBand = new double[] { 400, 3000 };
            var own = RadioGraph("", false);
            var bad = new[] { new double[] { 2700, 300 }, new double[] { 50, 2700 }, new double[] { 300, 9000 }, new double[] { 300 }, null! };
            var badOk = bad.All(b => { Cfg.RadioFxBand = b; return RadioGraph("", false).Contains(Chain(300, 2700)); });
            var stress = RadioGraph("", true);
            if (!def.Contains(Chain(300, 2700)) || !def.Contains("ratio=6") || !own.Contains(Chain(400, 3000)) || !badOk
                || !stress.Contains("highpass=f=400,lowpass=f=2800,") || stress.Contains("equalizer")
                || !def.Contains("[s0][m][s1]concat=n=3") || !stress.Contains("[s0][m][s1]concat=n=3"))
                throw new Exception($"Funkklang-Graph: {def} | {own} | ungültig ok {badOk} | {stress}");
            Cfg.RadioFxBand = new double[] { 300, 2700 };
            var o = Path.Combine(Path.GetTempPath(), "dcstc-fx.mp3");   // the string must be valid for ffmpeg: 1 s test tone through both graphs
            string G(string st, bool s) { Cfg.RadioFxStyle = st; return RadioGraph("", s); }
            if (!G("classic", false).Contains("equalizer=f=1500:t=q:w=1:g=3") || !G("classic", false).Contains("c=pink") || !G("strong", false).Contains("asoftclip=type=hard") || !G("strong", false).Contains("sidechaincompress")
                || !G("extreme", false).Contains("acrusher") || !G("extreme", false).Contains("c=velvet") || G("foo", false) != G("realistic", false) || G("EXTREME", false) != G("extreme", false)
                || G("strong", true) != G("realistic", true) || G("extreme", true) != G("realistic", true) || !G("strong", false).Contains(@"tanh(1.5*val(0))\,0.8*tanh"))
                throw new Exception("Funkklang-Stile: Graph passt nicht zum Stil");
            foreach (var st in RadioStyles)
                foreach (var s in new[] { false, true })
                    if (Run(Ffmpeg, null, "-y", "-loglevel", "error", "-f", "lavfi", "-i", "sine=f=440:d=1", "-filter_complex", G(st, s), "-map", "[out]", "-ac", "1", o).exit != 0)
                        throw new Exception($"ffmpeg lehnt den Funkklang-Graph ab ({st}, Stress {s}): {G(st, s)}");
            File.Delete(o);
        }
        finally { (Cfg.RadioFxBand, Cfg.RadioFxRatio, Cfg.RadioFxStyle) = (band, ratio, style); }
        Console.WriteLine("OK   Funkklang: Übersteuerung (Soft-Clip) vor dem Band 300-2700 Hz zweistufig, Präsenz +4 dB bei 1,3 kHz, Kompressor 1:6, weißes Rauschen mit Squelch-Bursts, RadioFxBand/RadioFxRatio einstellbar, ungültiges Band -> Standard, Gefecht unverändert, Stile klassisch/realistisch/stark/extrem (unbekannt -> realistisch), ffmpeg nimmt alle Graphen an");
    }

    /// Self-test: settings window writes config.jsonc (comments stay, missing keys added), callsign normalized.
    /// Forum (Killg0re NL): modules from the settings window go to every server instance of the installer, current one first, missing folders skipped
    /// Killg0re NL (Discord): two DCS server instances at the same time, one app each ("--instance <name>"): own exchange folder, config, logs, title; without it as before.
    static void ParallelInstancesTest()
    {
        var (root0, trace0) = (Root, TracePath);
        var d = Directory.CreateTempSubdirectory("dcstc-par").FullName;
        try
        {
            Root = Path.Combine(d, "app"); Directory.CreateDirectory(Root);
            File.WriteAllText(Path.Combine(Root, "config.jsonc"), "{ \"MapPort\": 18600 }");
            var on = UseInstance(new[] { "--auto", "--instance", "server 2!" }, Path.Combine(d, "tmp"));
            var tmp = Path.Combine(d, "tmp", "DcsTheatreControl-server2");
            var ok = on && Instance == "server2" && Directory.Exists(tmp) && StateFile == Path.Combine(tmp, "DcsTheatreControl-State.txt") && MenuDir == Path.Combine(tmp, "DcsTheatreControl-Menu")
                     && Wheel.GameDir == Path.Combine(tmp, "DcsTheatreControl-Wheel") && ConfigPath == Path.Combine(Root, "config-server2.jsonc") && File.ReadAllText(ConfigPath).Contains("18600")
                     && InstanceFile("atc-log.txt") == "atc-log-server2.txt" && TracePath == Path.Combine(Root, "atc-debug-server2.txt") && ConsoleTitle("1.0.0").Contains("[server2]");
            var off = UseInstance(new[] { "--auto" });
            ok &= !off && Instance == "" && Tmp == Path.GetTempPath() && StateFile == Path.Combine(Path.GetTempPath(), "DcsTheatreControl-State.txt") && InstanceFile("atc-log.txt") == "atc-log.txt";
            Console.WriteLine((ok ? "OK   " : "FAIL ") + $"Parallele Instanzen: eigener Austauschordner, Config, Logs, Titel ({StateFile} | {ConfigPath})");
            if (!ok) throw new Exception("Parallele Instanzen");
        }
        finally { UseInstance(Array.Empty<string>()); cfgFile = null; (Root, TracePath) = (root0, trace0); Directory.Delete(d, true); }
    }

    static void ServerInstancesTest()
    {
        var sv = Directory.CreateTempSubdirectory("dcstc-inst").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(sv, "Inst1", "Scripts", "DcsTheatreControl"));
            Directory.CreateDirectory(Path.Combine(sv, "Inst2", "Scripts", "DcsTheatreControl"));
            var cur = Path.Combine(sv, "Inst2", "Scripts", "DcsTheatreControl");
            var sd = ServerScriptDirs(cur, $" {Path.Combine(sv, "Inst1")}\\|{Path.Combine(sv, "fehlt")}||{Path.Combine(sv, "Inst2")}").ToList();
            if (sd.Count != 2 || sd[0] != cur || sd[1] != Path.Combine(sv, "Inst1", "Scripts", "DcsTheatreControl") || ServerScriptDirs(cur, null).Single() != cur)
                throw new Exception("Server-Instanzen: Modulliste nicht in jede Instanz");
        }
        finally { Directory.Delete(sv, true); }
        Console.WriteLine("OK   Server-Instanzen: Module aus dem Einstellungsfenster in jede Instanz des Installers (aktuelle zuerst, fehlende Ordner übersprungen)");
    }

    static void ConfigTest()
    {
        var c = "{\n  \"Callsign\": \"Enfield 1-1\",\n  \"Volume\": 0.6,   // leiser\n  \"Atis\": true\n}";
        c = WithConfigValue(WithConfigValue(WithConfigValue(c, "Volume", "0.8", ""), "Atis", "false", ""), "MyCallsign", "\"Viper 1-1\"", "Callsign");
        c = WithConfigValue(c, "MyCallsign", "\"\"", "Callsign");
        if (!c.Contains("\"Volume\": 0.8,   // leiser") || !c.Contains("\"Atis\": false") || !c.Contains("\"Callsign\": \"Enfield 1-1\",\n  \"MyCallsign\": \"\",") ||
            !WithConfigValue("{\n  \"SrsPath\": \"\",\n  \"Atis\": true\n}", "SrsStart", "false", "SrsPath").Contains("\"SrsPath\": \"\",\n  \"SrsStart\": false,\n  \"Atis\"") ||   // forum (Killg0re NL): saved into a file without the key
            WithConfigValue("{\n}", "RunwayLights", "\"dcs\"", "Fehlt") != "{\n  \"RunwayLights\": \"dcs\",\n}" || JsonSerializer.Deserialize<Config>("{ \"WheelStyle\": \"hud\" }") == null || NormCallsign("viper11") != "Viper 1-1" || NormCallsign("Viper") != null ||
            UnitCallsign("VICTORY 9-1") != "Victory 9-1" || UnitCallsign("WOLF-2-1") != "Wolf 2-1" || UnitCallsign("Aerial-1-1") != null || UnitCallsign("F-4E ADVERSARIES NELLIS 1-1") != null)
            throw new Exception("Einstellungen: " + c);
        {   // forum (Abr): CallsignFromUnit for AI flights, AWACS and tanker too; the own name of a mission AWACS/tanker is a station
            var (cu, kc, ka, kt) = (Cfg.CallsignFromUnit, Ops.Callsigns, Ops.AwacsFreq, Ops.TankerFreq);
            Cfg.CallsignFromUnit = true;
            var on = (AiCs("SENTRY 1-1", "Overlord11"), AiCs("AWACS Blue", "Overlord11"));
            Cfg.CallsignFromUnit = false;
            var off = AiCs("SENTRY 1-1", "Overlord11");
            {   // #45: callsign from the DCS player name (dedicated server, dynamic slots): own name > player name > unit name > slot; "HOWLING PUPPIES 1-1" has two words
                var (cp, mc) = (Cfg.CallsignFromPlayer, Cfg.MyCallsign);
                var pl = new Pilot { Name = "HOWLING PUPPIES 1-1 | RedButton", Unit = "Viper 2-1", SlotCallsign = "Pontiac 1-1" };
                var w = new List<string?>();
                (Cfg.CallsignFromPlayer, Cfg.CallsignFromUnit, Cfg.MyCallsign) = (false, true, "");
                w.Add(WantCallsign(pl));   // option off: unit name
                Cfg.CallsignFromPlayer = true;
                foreach (var n in new[] { "HOWLING PUPPIES 1-1 | RedButton", "GUARDIAN 1-1 | Christian", "Guardian 9-1", "GUARDIAN [TaktLwG66]" }) { pl.Name = n; w.Add(WantCallsign(pl)); }
                foreach (var n in new[] { "WICHITA 5-1 | MONTY", "HOWLING PUPPIES 1-1 | RedButton" }) { pl.Name = Regex.Replace(n, @"[;|\r\n]", " "); w.Add(WantCallsign(pl)); }   // Issue #70: as the Lua clean() sends it (no "|" left)
                pl.Name = "GUARDIAN [TaktLwG66]";
                Cfg.CallsignFromUnit = false; w.Add(WantCallsign(pl));   // no callsign in the name, unit name off: slot
                (Cfg.CallsignFromPlayer, Cfg.MyCallsign) = (cp, mc);
                if (!w.SequenceEqual(new[] { "Viper 2-1", "Howling Puppies 1-1", "Guardian 1-1", "Guardian 9-1", "Viper 2-1", "Wichita 5-1", "Howling Puppies 1-1", "Pontiac 1-1" }) || UnitCallsign("Aerial Target 1-1") != null)
                    throw new Exception("Rufzeichen aus dem Spielernamen: " + string.Join(" / ", w));
            }
            var before = Ops.RoleOf("sentry enfield 1 1 radio check");
            Ops.Callsigns = new Dictionary<string, string> { ["A"] = "Sentry 1-1", ["T"] = "Petrol 2-1" };
            (Ops.AwacsFreq, Ops.TankerFreq) = (new() { ["A"] = 251 }, new() { ["T"] = 252 });
            var roles = new[] { Ops.RoleOf("sentry enfield 1 1 radio check"), Ops.RoleOf("petrol enfield 1 1 radio check"), Ops.RoleOf("kutaisi tower enfield 1 1 radio check") };
            (Cfg.CallsignFromUnit, Ops.Callsigns, Ops.AwacsFreq, Ops.TankerFreq) = (cu, kc, ka, kt);
            if (on != ("Sentry 1-1", "Overlord11") || off != "Overlord11" || before != null || !roles.SequenceEqual(new[] { "AWACS", "Tanker", null }))
                throw new Exception($"KI-Rufzeichen aus dem Unitnamen: {on}, aus {off}, vorher {before}, Stationen {string.Join(",", roles.Select(r => r ?? "-"))}");
        }
        {   // forum (JSF_Aggie): AwacsMissionFreq=false -> DCS Theatre Control AWACS on Frequencies "AWACS", mission frequency ignored; tanker unchanged
            var (am, ka, kt) = (Cfg.AwacsMissionFreq, Ops.AwacsFreq, Ops.TankerFreq);
            (Ops.AwacsFreq, Ops.TankerFreq) = (new(), new());
            Cfg.AwacsMissionFreq = true; FreqLine(new[] { "F", "AwTest", "155.0" });
            var on = Ops.AwacsFreq["AwTest"];
            Cfg.AwacsMissionFreq = false; FreqLine(new[] { "F", "AwTest", "155.0" }); FreqLine(new[] { "F", "TkTest", "156.0", "t" });
            var (off, tk) = (Ops.AwacsFreq["AwTest"], Ops.TankerFreq["TkTest"]);
            (Cfg.AwacsMissionFreq, Ops.AwacsFreq, Ops.TankerFreq) = (am, ka, kt);
            if (on != 155.0 || off != Cfg.Frequencies.GetValueOrDefault("AWACS", 251.5) || tk != 156.0)
                throw new Exception($"AwacsMissionFreq: an {on}, aus {off}, Tanker {tk}");
            // forum (JSF_Aggie 2026-12-17): TankerMissionFreq=false -> tanker on Frequencies "Tanker" (DCS tanker stays on its mission frequency)
            var tmf = Cfg.TankerMissionFreq;
            (Ops.AwacsFreq, Ops.TankerFreq) = (new(), new());
            // forum (JSF_Aggie 2026-12-18): the basket comes from the DCS tanker, which only hears its own frequency -> with false it is switched to the "Tanker" frequency once per mission
            var (ahT, tcmd) = (AiHook, new List<string>());
            AiHook = tcmd.Add;
            TankerRetuned.Clear();
            Cfg.TankerMissionFreq = false; FreqLine(new[] { "F", "TkTest", "156.0", "t" }); FreqLine(new[] { "F", "AwTest", "155.0" });
            FreqLine(new[] { "F", "TkTest", "156.0", "t" });   // next state file: no second command
            var (tOff, aw) = (Ops.TankerFreq["TkTest"], Ops.AwacsFreq["AwTest"]);
            Cfg.TankerMissionFreq = true; FreqLine(new[] { "F", "TkTest2", "157.0", "t" });
            AiHook = ahT; TankerRetuned.Clear();
            (Cfg.TankerMissionFreq, Ops.AwacsFreq, Ops.TankerFreq) = (tmf, ka, kt);
            var tw = Cfg.Frequencies.GetValueOrDefault("Tanker", 255.5);
            if (tOff != tw || aw != 155.0 || string.Join(",", tcmd) != $"TFREQ;TkTest;{tw.ToString("0.000", CultureInfo.InvariantCulture)}")
                throw new Exception($"TankerMissionFreq: aus {tOff}, AWACS {aw}, Befehle {string.Join(",", tcmd)}");
        }
        var nest = "{\n  \"Frequencies\": { \"Tower\": 265.0, \"ATIS\": 263.5 },\n  \"Voices\": {\n    \"Tower\": \"ryan\",   // fest\n    \"ATIS\": \"amy\"\n  }\n}";   // Tower in both blocks: only the named one changes
        var nested = Settings.WithNested(Settings.WithNested(nest, "Voices", new[] { ("Tower", "\"alan|joe\"") }, ""), "Frequencies", new[] { ("Tower", "251.5"), ("Range", "267.5") }, "");
        if (!nested.Contains("\"Range\": 267.5, \"Tower\": 251.5, \"ATIS\": 263.5 }") || !nested.Contains("\"Tower\": \"alan|joe\",   // fest") || Settings.WithNested(nest, "Voices", Array.Empty<(string, string)>(), "") != nest ||
            Settings.WithNested("{\n}", "Voices", new[] { ("Tower", "\"x\"") }, "{\"Tower\":\"x\"}") != "{\n  \"Voices\": {\"Tower\":\"x\"},\n}")
            throw new Exception("Einstellungen (Block): " + nested);
        if (Settings.Touched("1.5", "2", "1.5") || !Settings.Touched("1.2", "2", "1.5") || Settings.Touched("\"\"", "\"USB Headset\"", "\"\"") || !Settings.Touched("\"Mic\"", "\"USB Headset\"", "\"\""))
            throw new Exception("Einstellungen: unberuehrter Regler/Mikrofon darf die config.jsonc nicht ueberschreiben");
        if (Settings.CallsignToSave("Howling Puppies 1-1", "Howling Puppies 1-1") != "Howling Puppies 1-1" || Settings.CallsignToSave("Howling Puppies 1-2", "Howling Puppies 1-1") != null || Settings.CallsignToSave("viper11", "Howling Puppies 1-1") != "Viper 1-1")
            throw new Exception("Einstellungen: unveraendertes Rufzeichen blockiert das Speichern");
        {   // dialog opens with hand-typed enum values the lists do not know
            var png = Path.Combine(Path.GetTempPath(), "dcstc-settings-" + Environment.ProcessId + ".png");
            Settings.Snapshot(new Config { WheelInGame = "ON", RunwayLights = "x", AltimeterUnit = "x", AiFlightComms = "x", MicName = "Gibt es nicht", WheelScreen = "DISPLAY99" }, png);
            File.Delete(png);
        }
        Console.WriteLine("OK   Einstellungen: config.jsonc-Werte setzen (Kommentare bleiben), alte Option WheelStyle stört nicht, Rufzeichen \"viper11\" -> \"Viper 1-1\", Unitname \"VICTORY 9-1\" -> \"Victory 9-1\"");
        {   // diagnostics zip: entries present, API key not anywhere in it
            var dd = Path.Combine(Path.GetTempPath(), $"DcsTheatreControl-DiagTest-{Environment.ProcessId}");
            Directory.CreateDirectory(Path.Combine(dd, "charts"));
            File.WriteAllText(Path.Combine(dd, "atc-log.txt"), "12:00:00 [ATC] test");
            File.WriteAllText(Path.Combine(dd, "atc-debug.txt"), "12:00:00.000 [START] x | {\"Volume\":0.6,\"AsrApiKey\":\"sk-secret\",\"ElevenLabsKey\":\"xi-secret\",\"AsrApiModel\":\"whisper-1\"}\r\n");
            var startLine = MaskKey(JsonSerializer.Serialize(new Config { AsrApiKey = "sk-secret", ElevenLabsKey = "xi-secret" }), "***");   // what the START trace logs
            var scrubF = Path.Combine(dd, "scrub.txt");
            File.WriteAllText(scrubF, "a sk-secret b");
            ScrubKey(scrubF, "sk-secret");
            if (startLine.Contains("xi-secret") || !startLine.Contains("\"ElevenLabsKey\":\"***\"") || MaskKey("{\"ElevenLabsKey\":\"\"}", "***") != "{\"ElevenLabsKey\":\"\"}") throw new Exception("ElevenLabs-Schlüssel im Log: " + startLine);
            if (startLine.Contains("sk-secret") || !startLine.Contains("\"AsrApiKey\":\"***\"") || MaskKey("{\"AsrApiKey\":\"\"}", "***") != "{\"AsrApiKey\":\"\"}" || File.ReadAllText(scrubF) != "a *** b")
                throw new Exception("Schlüssel im Log: " + startLine);
            File.Delete(scrubF);
            File.WriteAllText(Path.Combine(dd, "config.jsonc"), "{ \"Volume\": 0.6, \"AsrApiKey\": \"sk-geheim-123\", \"ElevenLabsKey\": \"xi-geheim-456\", \"AsrApiModel\": \"whisper-1\" }");
            File.WriteAllText(Path.Combine(dd, "charts", "charts-x.jsonc"), "{}");
            Directory.CreateDirectory(Path.Combine(dd, "models"));
            File.WriteAllText(Path.Combine(dd, "models", "ggml-small.en.bin"), "private model contents");
            var report = Settings.InstallationReport(dd);
            if (!report.Contains("ggml-small.en.bin: " + L("vorhanden", "present")) ||
                !report.Contains("piper.exe: " + L("fehlt", "missing")) ||
                report.Contains(dd) || report.Contains("private model contents") || report.Contains("sk-geheim") || report.Contains("sk-secret"))
                throw new Exception("Installationsbericht: Dateistatus oder Datenschutz");
            var sample = Path.Combine(dd, "level.wav");
            using (var level = new WaveFileWriter(sample, new WaveFormat(16000, 16, 1)))
                level.Write(new byte[] { 0, 128, 0, 0 }, 0, 4);
            if (Math.Abs(RadioCheckLevel(sample)) > 0.001) throw new Exception("Funk-Selbsttest: PCM-Spitzenpegel");
            using (var silent = new WaveFileWriter(sample, new WaveFormat(16000, 16, 1)))
                silent.Write(new byte[64], 0, 64);
            var stages = new List<string>();
            if (RadioSelfTest(dd, -1, sample, dd, "random", false, stages.Add, CancellationToken.None).GetAwaiter().GetResult() ||
                stages.Count != 4 || !stages[1].Contains(L("übersprungen", "skipped")) ||
                !stages[2].Contains(L("Fehler", "Failed")) || !stages[3].StartsWith("SRS:"))
                throw new Exception("Funk-Selbsttest: Folgeprüfungen nach stummem Eingang: " + string.Join(" | ", stages));
            File.Delete(sample);
            var checkFolder = Directory.CreateDirectory(Path.Combine(dd, "radio-check")).FullName;
            var checkFile = Path.Combine(checkFolder, "config.jsonc");
            File.WriteAllText(checkFile, "{ /* test */ \"SrsPath\":\"custom\", \"AsrGpu\":false, \"Voices\":{\"Tower\":\"sample\"}, }");
            var selected = RadioCheckConfig(checkFolder, stages.Add);
            if (selected.SrsPath != "custom" || selected.AsrGpu || selected.Voices["Tower"] != "sample" || stages.Count != 4)
                throw new Exception("Funk-Selbsttest: gespeicherte Einstellungen nicht übernommen");
            File.WriteAllText(checkFile, "{broken");
            RadioCheckConfig(checkFolder, stages.Add);
            if (stages.Count != 5 || File.ReadAllText(checkFile) != "{broken") throw new Exception("Funk-Selbsttest: defekte Konfiguration");
            var ms = new MemoryStream();
            Settings.CollectDiagnostics(dd, ms);
            var names = new System.IO.Compression.ZipArchive(new MemoryStream(ms.ToArray())).Entries.Select(e => e.FullName).OrderBy(n => n).ToArray();
            Directory.Delete(dd, true);
            if (!names.SequenceEqual(new[] { "atc-debug.txt", "atc-log.txt", "charts/charts-x.jsonc", "config.jsonc", "info.txt" }) || ms.ToArray().Length == 0)
                throw new Exception("Diagnose-Zip: " + string.Join(",", names));
            using var za = new System.IO.Compression.ZipArchive(new MemoryStream(ms.ToArray()));
            var cfgText = new StreamReader(za.GetEntry("config.jsonc")!.Open()).ReadToEnd();
            if (new[] { "atc-debug.txt", "atc-log.txt", "charts/charts-x.jsonc" }.Any(n => new StreamReader(za.GetEntry(n)!.Open()).ReadToEnd() is var rt && (rt.Contains("sk-secret") || rt.Contains("xi-secret")))) throw new Exception("Diagnose-Zip: Schlüssel im Log");
            if (cfgText.Contains("xi-geheim") || !cfgText.Contains("\"ElevenLabsKey\": \"\"")) throw new Exception("Diagnose-Zip ElevenLabs-Schlüssel: " + cfgText);
            if (cfgText.Contains("sk-geheim") || !cfgText.Contains("\"AsrApiKey\": \"\"") || !cfgText.Contains("whisper-1")) throw new Exception("Diagnose-Zip Schlüssel: " + cfgText);
            Console.WriteLine("OK   Diagnose-Zip: Log, config.jsonc, charts\\charts-x.jsonc, info.txt, API-Schlüssel geleert");
        }
        var live = Path.Combine(Path.GetTempPath(), $"DcsTheatreControl-LiveTest-{Environment.ProcessId}.jsonc");   // R392: Bahnbefeuerung gilt nach dem Speichern sofort
        File.WriteAllText(live, "{ \"RunwayLights\": \"off\" }");
        var kept = Cfg;   // ReloadLive writes into the running Cfg: work on a copy
        try
        {
            Cfg = JsonSerializer.Deserialize<Config>(JsonSerializer.Serialize(kept))!;
            Cfg.RunwayLights = "silent";
            cfgFile = live; ReloadLive();
            if (Cfg.RunwayLights != "off") throw new Exception("Einstellungen: RunwayLights nach ReloadLive " + Cfg.RunwayLights);
            var active = Cfg;
            const string invalid = "{\n  \"RunwayLights\": ]\n}";
            File.WriteAllText(live, invalid);
            var error = LoadConfig();
            if (error == null || !error.Contains(live) || !error.Contains(L("Zeile 2", "line 2")))
                throw new Exception("Einstellungen: ungültige Konfiguration ohne Pfad und Zeile");
            ReloadLive();
            if (Cfg != active || Cfg.RunwayLights != "off" || File.ReadAllText(live) != invalid)
                throw new Exception("Einstellungen: fehlerhafter Reload hat aktive Einstellungen oder die Datei verändert");
            File.WriteAllText(live, "{ \"RunwayLights\": \"dcs\" }");
            ReloadLive();
            if (Cfg.RunwayLights != "dcs") throw new Exception("Einstellungen: korrigierte Datei blieb wirkungslos");
        }
        finally { cfgFile = null; File.Delete(live); LoadConfig(); Cfg = kept; }
        Console.WriteLine("OK   Einstellungen: RunwayLights \"off\" gilt nach ReloadLive sofort (R392)");
        var srsDir = Path.Combine(Path.GetTempPath(), $"DcsTheatreControl-SrsTest-{Environment.ProcessId}");   // SRS on another drive/directory (forum 0.9.5)
        Directory.CreateDirectory(Path.Combine(srsDir, "ExternalAudio"));
        File.WriteAllText(Path.Combine(srsDir, "ExternalAudio", "DCS-SR-ExternalAudio.exe"), "");
        bool srsOk = FindSrs(srsDir) == srsDir && !SrsOk(@"Z:\gibt-es-nicht") && !SrsOk("") && SrsOk(FindSrs(@"Z:\gibt-es-nicht")) == SrsOk(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\DCS-SR-Standalone", "SRPathStandalone", null) as string);
        Directory.Delete(srsDir, true);
        if (!srsOk) throw new Exception("SRS-Ordner");
        Console.WriteLine("OK   SRS-Ordner: eingestellter Pfad gilt, falscher Pfad -> SRS-Installation aus der Registry");
        string sNew = srsDir + "-neu", sOld = srsDir + "-alt";   // SRS layouts: from 2.2 subfolders, up to 2.1 everything in the folder (forum: client did not start automatically)
        foreach (var f in new[] { @"Client\SR-ClientRadio.exe", @"Server\SRS-Server.exe", @"ExternalAudio\DCS-SR-ExternalAudio.exe", @"Client\opus.dll" }) { Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(sNew, f))!); File.WriteAllText(Path.Combine(sNew, f), ""); }
        foreach (var f in new[] { "SR-ClientRadio.exe", "SR-Server.exe", "DCS-SR-ExternalAudio.exe" }) { Directory.CreateDirectory(sOld); File.WriteAllText(Path.Combine(sOld, f), ""); }
        File.WriteAllText(Path.Combine(sNew, "Server", "server.cfg"), "[General Settings]\nLOS_ENABLED=false\n\n[Server Settings]\nSERVER_PORT = 5010\nUPNP_ENABLED=true\n");
        string Srv(string d) => SrsFile(d, "Server", "SRS-Server.exe", "SR-Server.exe") ?? "-";
        var lay = new[] {
            Srv(sNew) == Path.Combine(sNew, "Server", "SRS-Server.exe"), Srv(sOld) == Path.Combine(sOld, "SR-Server.exe"),
            SrsFile(sNew, "Client", "SR-ClientRadio.exe") == Path.Combine(sNew, "Client", "SR-ClientRadio.exe"), SrsFile(sOld, "Client", "SR-ClientRadio.exe") == Path.Combine(sOld, "SR-ClientRadio.exe"),
            SrsFile(sNew, "Client", "opus.dll") == Path.Combine(sNew, "Client", "opus.dll"), SrsFile(sOld, "Client", "opus.dll") == null, SrsFile(null, "Client", "x") == null,
            SrsOk(sNew), SrsOk(sOld), FindSrs(sOld) == sOld,   // configured: subfolder, exe, with quotation marks
            SrsRoot(Path.Combine(sNew, "Client")) == sNew, SrsRoot(Path.Combine(sNew, "Server", "SRS-Server.exe")) == sNew, SrsRoot($"  \"{sNew}\\\" ") == sNew, SrsRoot(Path.Combine(sOld, "SR-ClientRadio.exe")) == sOld, SrsRoot(" ") == null,
            SrsCfgInt(Path.Combine(sNew, "Server", "server.cfg"), "SERVER_PORT", 5002) == 5010, SrsCfgInt(Path.Combine(sNew, "Server", "server.cfg"), "DCSAutoConnectUDP", 5069) == 5069, SrsCfgInt(Path.Combine(sOld, "server.cfg"), "SERVER_PORT", 5002) == 5002,
        };
        Directory.Delete(sNew, true); Directory.Delete(sOld, true);
        if (lay.Contains(false)) throw new Exception("SRS-Layout " + string.Join(",", lay.Select((ok, i) => ok ? "" : i.ToString()).Where(x => x != "")));
        using (var rx = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))   // Auto-connect like DCS-SRSGameGUI.lua: "host:port\n" via UDP to the client
        {
            rx.Client.ReceiveTimeout = 2000;
            SendSrsConnect(((IPEndPoint)rx.Client.LocalEndPoint!).Port, 5010);
            IPEndPoint? from = null;
            if (System.Text.Encoding.UTF8.GetString(rx.Receive(ref from)) != "127.0.0.1:5010\n") throw new Exception("SRS-Auto-Connect-Nachricht");
        }
        using (var ls = new TcpListener(IPAddress.Loopback, 0))   // connected? existing TCP connection of the process to the server port
        {
            ls.Start();
            int lp = ((IPEndPoint)ls.LocalEndpoint).Port;
            using var tc = new TcpClient(); tc.Connect(IPAddress.Loopback, lp);
            using var acc = ls.AcceptTcpClient();
            if (!TcpPeers(new[] { Environment.ProcessId }).Contains(lp) || TcpPeers(new[] { -1 }).Count > 0) throw new Exception("SRS-Client-Verbindung (TCP-Tabelle)");
        }
        Console.WriteLine("OK   SRS-Layouts: Client\\/Server\\ (2.2+) und alles im Ordner (bis 2.1, SR-Server.exe), Pfad auf Unterordner/exe/mit Anführungszeichen, SERVER_PORT aus server.cfg, Auto-Connect \"127.0.0.1:5010\\n\" per UDP, Verbindung aus der TCP-Tabelle");
        if (StartInfo(@"C:\SRS\ExternalAudio\DCS-SR-ExternalAudio.exe", false).Environment["DOTNET_GCgen0size"] != "0x8000000" || StartInfo(Ffmpeg, true).Environment.ContainsKey("DOTNET_GCgen0size"))
            throw new Exception("#20 ExternalAudio ohne DOTNET_GCgen0size");
        Console.WriteLine("OK   #20 ExternalAudio startet mit 128 MB Gen0-Budget (kein GC während der Sendung, kein MMTimerProc-Absturz), andere Programme ohne");
        // Dedicated server: process DCS_server without DCS, installation with bin\DCS_server.exe, server's Saved Games (hook, installer, default names)
        var sv = Directory.CreateTempSubdirectory("dcstc-server").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(sv, "inst", "bin"));
            File.WriteAllText(Path.Combine(sv, "inst", "bin", "DCS_server.exe"), "");
            var none = ServerSavedGames(sv, null, "");
            Directory.CreateDirectory(Path.Combine(sv, "DCS.dcs_serverrelease"));
            Directory.CreateDirectory(Path.Combine(sv, "Inst1"));   // -w Inst1
            if (!ServerOnly(new[] { "DCS_server" }) || !ServerOnly(new[] { "dcs_server" }) || ServerOnly(new[] { "DCS", "DCS_server" }) || ServerOnly(new[] { "DCS" }) || ServerOnly(Array.Empty<string>())
                || !DcsExe(Path.Combine(sv, "inst")) || DcsExe(sv) || none != Path.Combine(sv, "DCS.server")
                || ServerSavedGames(sv, null, null) != Path.Combine(sv, "DCS.dcs_serverrelease") || ServerSavedGames(sv, Path.Combine(sv, "fehlt"), " ") != Path.Combine(sv, "DCS.dcs_serverrelease")
                || ServerSavedGames(sv, Path.Combine(sv, "Inst1") + "\\\r\n", Path.Combine(sv, "DCS.dcs_serverrelease")) != Path.Combine(sv, "Inst1")
                || ServerSavedGames(sv, null, Path.Combine(sv, "Inst1")) != Path.Combine(sv, "Inst1"))
                throw new Exception("Dedicated Server: Prozess-/Ordnererkennung");
            // client: Saved Games\DCS of Windows before a stale setup choice, the choice only when DCS is missing
            if (ClientSavedGames(sv, Path.Combine(sv, "Inst1")) != Path.Combine(sv, "Inst1") || ClientSavedGames(sv, null) != Path.Combine(sv, "DCS")) throw new Exception("Saved Games: Setup-Wahl ohne DCS-Ordner");
            Directory.CreateDirectory(Path.Combine(sv, "DCS.openbeta"));
            if (ClientSavedGames(sv, Path.Combine(sv, "Inst1")) != Path.Combine(sv, "DCS.openbeta")) throw new Exception("Saved Games: nur DCS.openbeta");
            Directory.CreateDirectory(Path.Combine(sv, "DCS"));
            if (ClientSavedGames(sv, Path.Combine(sv, "Inst1")) != Path.Combine(sv, "DCS")) throw new Exception("Saved Games: alte Setup-Wahl gewinnt");
            foreach (var d in new[] { "DCS", "DCS.openbeta" }) Directory.CreateDirectory(Path.Combine(sv, d, "Logs"));
            string Lg(string d) => Path.Combine(sv, d, "Logs", "dcs.log");
            File.WriteAllText(Lg("DCS"), "x"); File.WriteAllText(Lg("DCS.openbeta"), "x");
            File.SetLastWriteTimeUtc(Lg("DCS"), new DateTime(2026, 1, 1)); File.SetLastWriteTimeUtc(Lg("DCS.openbeta"), new DateTime(2026, 6, 1));
            if (ClientSavedGames(sv, null) != Path.Combine(sv, "DCS.openbeta")) throw new Exception("Saved Games: beide, DCS.openbeta-Log neuer");
            File.SetLastWriteTimeUtc(Lg("DCS.openbeta"), new DateTime(2025, 1, 1));
            if (ClientSavedGames(sv, null) != Path.Combine(sv, "DCS")) throw new Exception("Saved Games: beide, DCS-Log neuer");
        }
        finally { try { Directory.Delete(sv, true); } catch (IOException) { } }
        Console.WriteLine("OK   Dedicated Server: nur DCS_server läuft -> Hintergrundbetrieb (mit DCS nicht), bin\\DCS_server.exe zählt als DCS-Ordner, Saved Games: Hook (-w) vor Installer vor DCS.server/DCS.dcs_serverrelease; Client: Windows-Ordner DCS vor alter Setup-Wahl, bei DCS und DCS.openbeta der mit dem neueren Logs\\dcs.log");
        string Vr(string on) => $"options = {{\n\t[\"VR\"] = {{\n\t\t[\"custom_IPD_enable\"] = true,\n\t\t[\"enable\"] = {on},\n\t\t[\"pixel_density\"] = 1,\n\t}},\n\t[\"graphics\"] = {{\n\t\t[\"enable\"] = true,\n\t}},\n}}";
        const string Cl = "2026-10-08 11:44:51.233 INFO    APP (Main): Command line: \"D:\\DCS World\\bin/DCS.exe\" ";
        if (!VrOn(Vr("true"), "") || VrOn(Vr("false"), "") || VrOn("options = { [\"VR\"] = { [\"bloom\"] = true }, [\"x\"] = { [\"enable\"] = true } }", "")
            || !VrOn(Vr("false"), Cl + "--force_enable_VR --force_OpenXR\n") || VrOn(Vr("true"), Cl + "--force_disable_VR\n") || !VrOn(Vr("true"), Cl + "--restarted\n"))
            throw new Exception("VR-Erkennung (options.lua, dcs.log)");
        Console.WriteLine("OK   VR-Erkennung: options.lua VR.enable = true -> Funkrad im Spiel, false bzw. enable nur außerhalb von VR -> nicht; Startparameter --force_enable_VR/--force_disable_VR (dcs.log) gehen vor");
        var (sl, sa) = ParseSelf("S;6000.0;5800.0;180.00;1.5708;100.0;200.0;1.00;2.00;50000.000;0.1000;37040;-500;5500");
        var (so, _) = ParseSelf("S;6000.0;5800.0;180.00;1.5708;100.0;200.0;1.00;2.00;50000.000;0.0000");
        if (sl.Lock != (37040, -500, 5500) || sl.Z != 200 || sa != 0.1 || so.Lock != null) throw new Exception($"Telemetrie: {sl} / {so}");
        Console.WriteLine("OK   Telemetrie: S-Zeile mit aufgeschaltetem Ziel, ohne Lock wie bisher");
        // LIGHT-P1: lighting in every approach phase in the air (emergency jumps to ClearedLand) and from the taxi clearance, keys on the ground F3 "Request startup"
        var kf = Airfield.Kutaisi();
        Telemetry At(double nm, double agl) => new(kf.Elev + agl, agl, 0, 0, kf.X + nm * NM, kf.Z, 0, 0, 101325);
        var lk = string.Join(",", new[] { LightKind(Phase.ClearedLand, At(8, 300), kf), LightKind(Phase.Pattern, At(2, 300), kf), LightKind(Phase.Inbound, At(25, 1500), kf),
            LightKind(Phase.TaxiOut, At(0.5, 0), kf), LightKind(Phase.Parked, At(0.5, 0), kf), LightKind(Phase.ClearedLand, At(0.2, 0), kf) }.Select(k => k ?? "-"));
        var mk = string.Join(",", MenuKeys("dep", 2, 6).Select(k => k.ToString("X2")));
        if (lk != "atc,atc,-,dep,-,-" || mk != $"{Cfg.CommsKey:X2},3F,3C,3D" || MenuKeys("tanker", 1, 1).Length != 3) throw new Exception($"Befeuerung: {lk} / {mk}");
        Console.WriteLine($"OK   Befeuerung: Notfall/Platzrunde in der Luft -> Inbound, Rollfreigabe -> Request startup (Tasten {mk}), 25 NM/geparkt/Ausrollen nichts");
        // #88 (rmac7664): players without keys on the app PC (dedicated server, other players) -> the hook sends natively ("n"); the host keeps the keys, without a menu key nothing
        var (ck, rlk) = (Cfg.CommsKey, Cfg.RunwayLights);
        (Cfg.CommsKey, Cfg.RunwayLights) = (0x2B, "silent");
        var lc = $"{LightCmd("Enfield 1-1", true, "atc", 26, false)} / {LightCmd("Enfield 2-1", false, "dep", 26, true)}";
        Cfg.CommsKey = 0;
        var lc0 = $"{LightCmd("Enfield 1-1", true, "atc", 26, false) ?? "-"} / {LightCmd("Enfield 2-1", false, "atc", 26, false)}";
        (Cfg.CommsKey, Cfg.RunwayLights) = (ck, rlk);
        if (lc != "MENU;Enfield 1-1;atc;26;s / MENU;Enfield 2-1;dep;26;wsn" || lc0 != "- / MENU;Enfield 2-1;atc;26;sn") throw new Exception($"Befeuerung nativ: {lc} / {lc0}");
        Console.WriteLine("OK   Befeuerung #88: Host per Funkmenü-Tasten, andere Spieler (Dedicated Server) nativ über den Hook (n), Host ohne Taste nichts");
        // Forum (jojojung): wingman commands by voice -> recipient as in the DCS menu + message; not to a foreign callsign, not without a command
        string Wc(string s) => WingCmd(Tower.Normalize(s), "Enfield 1-1") is { } w ? $"{w.Par}:{w.Msg[10..]}" : "-";
        var wcs = string.Join(",", new[] { "Two, go trail.", "Enfield 1-3, rejoin", "Flight, engage bandits", "Four, mission and RTB", "flight, check in", "Two, attack my target",
            "Texaco 1-2, Enfield 1-1, request rejoin", "Two, unable", "flight level 240", "Kutaisi Tower, Enfield 1-1, ready for departure", "Two, echelon left", "Three, radar off" }.Select(Wc));
        if (wcs != "1:GoTrail,2:JoinUp,5:EngageBandits,3:FulfilTheTaskAndReturnToBase,5:FlightCheckIn,1:EngageMyTarget,-,-,-,-,1:EchelonLeft,2:RadarOff") throw new Exception("Wingman-Befehle: " + wcs);
        Console.WriteLine("OK   Wingman-Befehle: Two/Enfield 1-3/Flight + Befehl -> Empfaenger wie im DCS-Menue, fremdes Rufzeichen und Rottenfunk ohne Befehl nicht");
        {   // Teil D: player without keys on this PC -> exactly one .nat line per order, tanker release only with a tanker group
            var (ah, lines) = (AiHook, new List<string>());
            AiHook = lines.Add;
            var np = new Pilot { Unit = "F16-2", Callsign = "Enfield 1-1" };
            bool a1 = WingNative(np, "Two, go trail.", false), a2 = WingNative(np, "Flight, engage bandits", false), a3 = WingNative(np, "Kutaisi Tower, request taxi", false);
            np.Ops.TankerGroup = "Aerial-1";
            var rl = string.Join(",", new[] { "Texaco, abort refuel", "Texaco, Enfield 1-1, complete", "Texaco, pre-contact" }.Select(s => TankerRelease(np, "Tanker", s) ?? "-"));
            AiHook = ah;
            if (!a1 || !a2 || a3 || string.Join(",", lines) != "F16-2|1|wMsgLeaderGoTrail,F16-2|5|wMsgLeaderEngageBandits" || rl != "F16-2|Aerial-1|wMsgLeaderAbortRefueling,F16-2|Aerial-1|wMsgLeaderStopRefueling,-")
                throw new Exception($"Wingman nativ: {a1}{a2}{a3} {string.Join(",", lines)} | {rl}");
            Console.WriteLine("OK   Wingman nativ: Spieler ohne Tasten -> je Befehl eine .nat-Zeile (Empfaenger, wMsgLeader-Name), Tanker abort/complete nur mit Tanker-Gruppe");
        }
        {   // menu state reply of DcsTheatreControlWing.lua is no wingman result: sets the state, no info message
            while (SayQueue.TryTake(out _)) { }
            menuReply.Reset(); OnEvent("WING;open;MENU;state");
            var mo = menuState; var mq = SayQueue.Count;
            OnEvent("WING;no radio menu;MENU;state");
            if (mo != new MenuState(true, null, null) || !menuReply.IsSet || menuState != MenuUnknown || mq != 0 || SayQueue.Count != 0) throw new Exception($"Menue-Antwort: {mo} {menuState} {mq}");
            menuReply.Reset(); menuState = MenuUnknown;
            Console.WriteLine("OK   Funkmenue-Zustand: Antwort von DcsTheatreControlWing.lua setzt offen/unbekannt, keine Wingman-Meldung");
        }
        {   // forum (jojojung): three-word reply (menu, main/dialog, stage with spaces), old one-word reply; what to press per DCS stage
            string Ms(string r) { var s = ParseMenuState(r); return $"{s.Open}/{s.Dialog}/{s.Stage}"; }
            var ms = string.Join(",", new[] { "open dialog Pre-contact", "closed main -", "open dialog Cleared contact", "open", "closed", "no radio menu", "open main" }.Select(Ms));
            var ta = string.Join(",", new[] { ("join", (string?)null), ("precontact", null), ("cleared", null), ("intent", "-"), ("join", "Closed"), ("join", "Pre-contact"), ("precontact", "Trail"), ("intent", "Pre-contact"),
                ("cleared", "Cleared contact"), ("precontact", "Contact"), ("intent", "Fuel transfering") }.Select(t => TankerAction(t.Item1, t.Item2)));
            if (ms != "True/True/Pre-contact,False/False/-,True/True/Cleared contact,True//,False//,//,True//" || ta != "intent,precontact,none,intent,intent,none,precontact,precontact,none,none,none") throw new Exception($"Funkmenue-Stufe: {ms} | {ta}");
            Console.WriteLine("OK   Funkmenue-Stufe: Antwort mit drei Woertern (und alte mit einem) gelesen, Tanker-Taste je nach DCS-Dialogstufe (nur Ready pre-contact zur Stufe Pre-contact/Trail, nie Abort refuel)");
        }
        {   // Forum (Killg0re NL): 9-line in the game text one item per line, role JTAC/FACA only
            var nl = "Enfield one one, standby for 9-line. Line 1, IP Alpha. Line 4, elevation four niner zero zero feet. Line 5, one tank, stationary. Line 6, MGRS 38T LM 123 456. Remarks, final attack heading 270. Read back lines 4, 6 and restrictions";
            string[] want = { "Enfield 1-1, standby for 9-line.", "1. IP Alpha.", "4. Elevation 4900 feet.", "5. One tank, stationary.", "6. MGRS 38T LM 123 456.", "Remarks, final attack heading 270.", "Read back lines 4, 6 and restrictions" };
            var j = ShownText("JTAC", nl).Split('\n'); var fa = ShownText("FACA", nl).Split('\n');
            var tw = "Runway clear. Line up, wait. Line 3 is busy"; var jc = "Enfield one one, Darknight, loud and clear";
            if (!j.SequenceEqual(want) || !fa.SequenceEqual(want) || ShownText("Tower", tw) != tw || ShownText("JTAC", jc) != "Enfield 1-1, Darknight, loud and clear") throw new Exception($"9-Line Spieltext: {string.Join("<NL>", j)}");
            var gr = ShownText("JTAC", "Line 6, grid three seven tango, golf hotel, two six, two one, keypad seven. Line 7, MGRS three eight tango, lima mike, one two three, four five six.");   // #34: grid as pilots write it
            if (gr != "6. Grid 37T GH 2621 keypad 7.\n7. MGRS 38T LM 123 456.") throw new Exception($"Koordinaten im Spieltext: {gr}");
            (string In, string Out)[] dg = {
                ("Enfield one one, Marshal, case one recovery, expected BRC three five four, altimeter two niner niner two, hold angels 2, expected Charlie zero eight, report see me.", "Enfield 1-1, Marshal, case one recovery, expected BRC 354, altimeter 2992, hold angels 2, expected Charlie 08, report see me."),
                ("Runway two five in use, contact Approach two five one decimal five.", "Runway 25 in use, contact Approach 251.5."),
                ("Victory niner one, state five point niner.", "Victory 9-1, state 5.9."),
                ("Two, go trail. Fox two.", "Two, go trail. Fox two."), ("Heading zero four five, one tank.", "Heading 045, one tank."),
                ("Clouds 7000 feet. Temperature one niner. Visibility one zero kilometers.", "Clouds 7000 feet. Temperature 19. Visibility 10 kilometers.") };
            foreach (var (i, o) in dg) if (ShownText("Tower", i) != o) throw new Exception($"Zahlen im Spieltext: {ShownText("Tower", i)}");
            if (RadioLabel("Kabul Ground", 284.25) != "Kabul Ground (284.25): " || RadioLabel("Kutaisi Tower", 265.0) != "Kutaisi Tower (265.0): ") throw new Exception($"Funkrad-Label rundet die Frequenz: {RadioLabel("Kabul Ground", 284.25)} | {RadioLabel("Kutaisi Tower", 265.0)}");
            Console.WriteLine("OK   9-Line Spieltext: JTAC/FACA je Line/Remarks/Read back eine Zeile, andere Rollen und Texte ohne 9-Line unveraendert; Zahlen im Spieltext als Ziffern (Hoehenmesser, Frequenz, Rufzeichen 1-1, einzelnes Zahlwort bleibt)");
        }
        {   // jojo (Discord, F/A-18): DCS ignores the first intent right after un-muting its tanker (mission delays it 5 s, answer ~14 s later), if it never answers: intent once more (not at refusal, never Ready at join)
            var (ah0, ts0, tsl0) = (AiHook, TankerStage, TankerSleep);
            try
            {
                int Run(string step, bool intent, params string?[] stages)
                {
                    var n = 0; var q = new Queue<string?>(stages); string? last = stages[^1];
                    AiHook = l => { if (l.StartsWith("MENU;")) n++; };
                    TankerSleep = _ => { };
                    TankerStage = () => q.Count > 0 ? q.Dequeue() : last;
                    var tp = new Pilot { Unit = "TK1", Gid = 1, Id = 1 };
                    lock (TowerLock) tp.Ops.DcsIntent = intent;
                    TankerMenu(tp, step, "g").Join();
                    return n;
                }
                var tr = new[] { Run("join", true, "-"), Run("join", true, "-", "Pre-contact"), Run("join", false, "-"), Run("intent", true, "-"), Run("join", true, "-", null), Run("join", true, Enumerable.Repeat("-", 12).Append("Pre-contact").ToArray()) };
                if (string.Join(",", tr) != "2,1,1,2,1,1") throw new Exception($"Tanker-Intent erneut: {string.Join(",", tr)}");
                Console.WriteLine("OK   Tanker-Intent erneut: DCS ignoriert den ersten Intent direkt nach dem Entstummen (die Mission verzoegert ihn 5 s, Antwort nach ~14 s abwarten); antwortet der DCS-Tanker nicht (Stufe bleibt -), einmal wiederholen (auch bei join); nicht bei Mission-Ablehnung, nicht wenn er antwortet oder die Stufe unbekannt ist");
            }
            finally { (AiHook, TankerStage, TankerSleep) = (ah0, ts0, tsl0); }
        }
        {   // forum (jojojung): the flight frequency of the own AI wingmen is monitored (it was not: orders spoken there never arrived), a controller frequency is not taken twice
            var ku = Flights.Units;
            Flights.Units = new() { ["w2"] = new Flights.Unit("w2", "Enfield", "FA-18C_hornet", "Enfield12", 2, 0, 0, 6000, true, 0.8, 124, new[] { 0, 0, 0, 0, 0 }, Gid: 7),
                                    ["x1"] = new Flights.Unit("x1", "Uzi", "FA-18C_hornet", "Uzi11", 2, 0, 0, 6000, true, 0.8, 130, new[] { 0, 0, 0, 0, 0 }, Gid: 8) };
            var wh = new Pilot { Unit = "WF1", Gid = 7, Id = 3 };
            var wf = $"{string.Join(",", WingFreqs(wh, new[] { 251.0 }))}/{WingFreqs(wh, new[] { 124.0 }).Length}/{WingFreqs(null, new[] { 251.0 }).Length}/{WingChatter(124, wh, "Two, go trail")}";
            Flights.Units = ku;
            if (wf != "124/0/0/False") throw new Exception("Wingman-Frequenz: " + wf);
            Console.WriteLine("OK   Wingman-Frequenz: Flight-Frequenz der eigenen KI-Wingmen wird abgehoert, Lotsenfrequenz nicht doppelt");
        }
        {   // Warbirds (WWII) part 4: SCR-522 crystals per pilot: Ch A home Tower, Ch B arrival Tower, Ch C Fighter Control, Ch D flight; a jet on the same frequency keeps the normal routing
            var (wf0, wc0, wm0) = (Fields, Warbirds.Cry, Warbirds.Mode);
            Warbirds.Mode = "auto";
            var wh = Airfield.Kutaisi(); var wa = new Airfield { Name = "Azeville" }; var wd = new Airfield { Name = "Cherbourg" };
            Fields = new() { wh, wa, wd };
            var wx = Warbirds.ParseX("X;WB1;P-51D;Kutaisi;Cherbourg;105.000;124.500;122.000;131.000".Split(';'));
            Warbirds.Cry = new() { ["WB1"] = wx! };
            var p51 = new Pilot { Unit = "WB1", Callsign = "Enfield 1-1", Type = "P-51D", Gid = 7, Id = 3 }; var f16 = new Pilot { Unit = "JET", Callsign = "Uzi 1-1", Type = "F-16C", Gid = 8, Id = 4 };
            string Rt(Pilot p, double f) => CrystalRoute(p, f) is { } r ? $"{r.Via?.Name ?? "-"}/{r.Role ?? "-"}" : "none";
            var rt = string.Join(" ", new[] { Rt(p51, 105), Rt(p51, 124.5), Rt(p51, 122), Rt(p51, 131), Rt(p51, 251), Rt(f16, 105), Rt(f16, 124.5), Rt(f16, 122) });
            var cc0 = CrystalCall(p51, "Enfield 1-1, check crystals")?.Text; var ccJ = CrystalCall(f16, "check crystals");
            var cb = CrystalCall(p51, "Enfield 1-1, channel B Azeville"); var rtB = Rt(p51, 124.5);
            var cc1 = CrystalCall(p51, "radio card")?.Text; var cn = CrystalCall(p51, "channel B nowhere");
            bool chat = WingChatter(131, p51, "nice weather") && !WingChatter(131, f16, "nice weather");   // Ch D: flight chatter, no controller
            var wa0 = Tower.All; Tower.All = new List<Airfield> { wh };
            p51.Tel = new Telemetry(600, 600, 60, 4.7, wh.X + 20 * NM, wh.Z, 0, 0, 101325);
            Request(p51, "Kutaisi Approach, Enfield 1-1, mayday mayday mayday, engine failure", "T", false, wh);   // the mayday names the nearest field: Ch B goes there
            var wmt = new List<Tx>(); while (SayQueue.TryTake(out var wq)) wmt.Add(wq);
            Tower.All = wa0; Warbirds.Cry = wc0; Warbirds.Mode = wm0; Fields = wf0;
            if (rt != "Kutaisi/- Cherbourg/- -/AWACS -/Flight none none none none" || cc0 != "Radio crystals: Channel A Kutaisi Tower, Channel B Cherbourg Tower, Channel C Fighter Control, Channel D Flight." || ccJ != null
                || cb?.Text != "Enfield one one, Channel B set to Azeville Tower." || p51.Arrival != "Kutaisi" || rtB != "Azeville/-" || cn != null || !(cc1 ?? "").Contains("Channel B Azeville Tower")
                || !chat || !wmt.Any(t => t.Text.Contains("Switch to Channel B."))
                || Wheel.WbAll.First(i => i.Label == "General").Sub!.Select(i => i.Label + "/" + i.Text).Where(s => s.Contains("Crystals") || s.Contains("Arrival")).Count() != 2)
                throw new Exception($"Warbirds Kristalle: {rt} | {cc0} | {cb?.Text} | {p51.Arrival} | {cc1} | {cn?.Text} | {string.Join(" / ", wmt.Select(t => t.Text))}");
            Console.WriteLine("OK   Warbirds Kristalle: P-51 auf Ch A -> Heimat-Tower, Ch B -> Zielplatz (\"channel B Azeville\"), Ch C -> Fighter Control, Ch D -> Flight; F-16 auf denselben Frequenzen unveraendert; Karte; Mayday setzt Ch B");
        }
        {   // Warbirds #71 (boatmpls, Cardonville): the crystal beats the airfield frequencies: Ch A shared with another field, idle UHF radio, replies on the crystal, Ch B/C/D heard, Ch A = Ch B
            var (wf0, wc0, wm0, ws0) = (Fields, Warbirds.Cry, Warbirds.Mode, Srs);
            Warbirds.Mode = "auto";
            var car = new Airfield { Name = "Cardonville", Uhf = 250.05, Vhf = 118.1, X = 0, Z = 0 };
            var abb = new Airfield { Name = "Abbeville Drucat", Uhf = 253.5, Vhf = 118.05, X = 20000, Z = 0 };
            var fun = new Airfield { Name = "Funtington", Uhf = 251.0, Vhf = 119.15, X = 25000, Z = 5000 };
            var aze = new Airfield { Name = "Azeville", Uhf = 252.0, Vhf = 119.0, X = -60000, Z = 0 };
            foreach (var wfx in new[] { car, abb, fun, aze }) wfx.Ends = Airfield.Kutaisi().Ends;
            Fields = new() { car, abb, fun, aze };
            Warbirds.Cry = new() { ["BOAT"] = Warbirds.ParseX("X;BOAT;P-51D;Cardonville;Azeville;118.05;124.0;131.0;122.0".Split(';'))!, ["SAME"] = Warbirds.ParseX("X;SAME;P-51D;Cardonville;Azeville;118.05;118.05;131.0;122.0".Split(';'))! };
            Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
            var boat = new Pilot { Unit = "BOAT", Callsign = "Boat 1-1", Type = "P-51D", Gid = 7, Id = 3, Tel = new Telemetry(10, 0, 0, 0, 4000, 0, 0, 0, 101325) };
            var same = new Pilot { Unit = "SAME", Callsign = "Same 1-1", Type = "P-51D", Gid = 8, Id = 4, Tel = new Telemetry(10, 0, 0, 0, 4000, 0, 0, 0, 101325) };
            var jet = new Pilot { Unit = "JET", Callsign = "Uzi 1-1", Type = "F-16C", Gid = 9, Id = 5, Tel = new Telemetry(10, 0, 0, 0, 4000, 0, 0, 0, 101325) };
            string WbCl(uint unit, params int[] hz) => $$$"""{"ClientGuid":"g{{{unit}}}","Name":"x{{{unit}}}","RadioInfo":{"unitId":{{{unit}}},"radios":[{{{string.Join(",", hz.Select(h => $"{{\"freq\":{h}}}"))}}}]}}""";
            void WbTune(uint unit, params int[] hz) => Srs.OnServerMessage($$$"""{"MsgType":1,"Clients":[{{{WbCl(unit, hz)}}}]}""");
            string WbPk(Pilot p) { p.Active = null; p.Pinned = null; p.Fresh = null; p.LastFq = null; p.Towers.Clear(); return Pick(p, null)?.F.Name ?? "-"; }
            WbTune(3, 118050000, 251000000); var pA = WbPk(boat);   // Ch A + idle UHF 251.0 (= Funtington): home field, not Abbeville (same VHF) and not Funtington
            WbTune(3, 124000000, 251000000); var pB = WbPk(boat);   // Ch B: arrival
            WbTune(3, 251000000); var pU = WbPk(boat);   // only the idle UHF radio: no field by frequency, the nearest is Cardonville
            WbTune(5, 118050000, 251000000); var pJ = WbPk(jet);   // a jet keeps the frequency lookup (Abbeville on 118.05 and Funtington on 251.0, the nearer one)
            boat.Active = TowerFor(boat, car); jet.Active = TowerFor(jet, car); boat.CalledOn = 118.05; var txA = ToTx(boat, new Msg("Tower", "x")).Freqs; var txJ = ToTx(jet, new Msg("Tower", "x")).Freqs;
            boat.CalledOn = 124.0; var txB = ToTx(boat, new Msg("Tower", "x")).Freqs; boat.CalledOn = 131.0; boat.Active = TowerFor(boat, aze); var txAz = ToTx(boat, new Msg("Tower", "x")).Freqs;
            var lf = ListenFreqs(new List<Pilot> { boat }).Take(20).ToList();
            same.Tel = new Telemetry(500, 500, 0, 0, 20 * NM, 0, 0, 0, 101325); var rAir = CrystalRoute(same, 118.05)?.Via?.Name;   // Ch A = Ch B: airborne far from home -> Ch B (arrival)
            same.Tel = new Telemetry(10, 0, 0, 0, 100, 0, 0, 0, 101325); var rGnd = CrystalRoute(same, 118.05)?.Via?.Name;
            var wbHeard = CrystalCall(boat, "Boat 1-1, set channel B to Asville")?.Text; var wbHeardTo = boat.Arrival; var wbNo = CrystalCall(boat, "set channel B to nowhere");   // misheard name: edit distance fallback, no hit for a stranger
            Warbirds.Cry = wc0; Warbirds.Mode = wm0; Fields = wf0; Srs = ws0;
            string Fs(double[]? a) => string.Join("/", a ?? Array.Empty<double>());
            var wbErr = new List<string>();
            if (pA != "Cardonville" || pB != "Azeville" || pU != "Cardonville" || pJ != "Abbeville Drucat")
                wbErr.Add($"Warbirds Kristall vor Platzfrequenz (Pick): Ch A {pA} (soll Cardonville), Ch B {pB} (Azeville), nur UHF-Funk {pU} (Cardonville), Jet {pJ}");
            if (Fs(txA) != "118.05" || Fs(txB) != "124" || Fs(txAz) != "124" || Fs(txJ) != "250.05/118.1")
                wbErr.Add($"Warbirds Antwort auf dem Kristall (ToTx): Ch A {Fs(txA)} (soll 118.05), Ch B {Fs(txB)} (124), Azeville ohne Ruf auf A/B {Fs(txAz)} (124), Jet {Fs(txJ)}");
            if (!lf.Contains(124.0) || !lf.Contains(131.0) || !lf.Contains(122.0))
                wbErr.Add($"Warbirds Abhoeren: Ch B/C/D fehlen in {string.Join(", ", lf)}");
            if (rAir != "Azeville" || rGnd != "Cardonville")
                wbErr.Add($"Warbirds Ch A = Ch B: in der Luft {rAir} (soll Azeville), am Boden {rGnd} (Cardonville)");
            {   // Ch B picker: Nearest (8) plus alphabetical pages with every airfield of the map (88 on Normandy), at most 9 entries per wheel page
                var (nr0, al0, cr0) = (Wheel.Near, Wheel.AllPlaces, Wheel.Crystals);
                var wbNames = Enumerable.Range(0, 88).Select(i => $"{(char)('A' + i * 7 % 26)}field{i:00}").ToArray();
                Wheel.Near = () => wbNames.Take(8).ToArray(); Wheel.AllPlaces = () => wbNames; Wheel.Crystals = () => true;
                var pl = Wheel.Places(); Wheel.Crystals = () => false; var plJet = Wheel.Places(); (Wheel.Near, Wheel.AllPlaces, Wheel.Crystals) = (nr0, al0, cr0);
                bool Ok9(Wheel.Item[] xs) => xs.Length <= 9 && xs.All(i => i.Sub == null || Ok9(i.Sub));
                var named = new HashSet<string>(); void Walk(Wheel.Item[] xs) { foreach (var i in xs) if (i.Sub != null) Walk(i.Sub); else named.Add(i.Label); } Walk(pl);
                if (!Ok9(pl) || pl[0].Label != "Nearest" && pl[0].Label != "Nächste" || named.Count != 88 || plJet.Length != 8)
                    wbErr.Add($"Warbirds Ch B Platzwahl: {pl.Length} Eintraege oben, alle Seiten <= 9 {Ok9(pl)}, {named.Count} von 88 Plaetzen erreichbar, ohne Kristalle {plJet.Length} (soll 8)");
            }
            if (wbHeardTo != "Azeville" || wbNo != null || wbHeard == null) wbErr.Add($"Warbirds \"set channel B to Asville\": Ziel {wbHeardTo ?? "-"} (soll Azeville), \"nowhere\" {(wbNo == null ? "keine Antwort" : wbNo.Text)}");
            if (wbErr.Count > 0) throw new Exception("Warbirds #71: " + string.Join(" || ", wbErr));
            Console.WriteLine("OK   Warbirds Kristall vor Platzfrequenz (#71): Ch A -> Heimatplatz trotz Abbeville auf derselben Frequenz, idle UHF-Funk ohne Platz, Ch B -> Ziel; Antwort auf dem Kristall; Ch B/C/D im Abhoeren; Ch A = Ch B -> Ziel in der Luft");
        }
        {   // Warbirds (WWII) part 6: SCR-522 sound for transmissions to a warbird pilot (not a jet, not with RadioFx off), 1944 voices, kneeboard pages
            var (wmo0, wth0, wfx0, wpl0) = (Warbirds.Mode, Airfield.Theatre, Cfg.RadioFx, Pilots.ToDictionary(k => k.Key, k => k.Value));
            try
            {
                (Warbirds.Mode, Airfield.Theatre, Cfg.RadioFx) = ("auto", "Caucasus", true);
                Pilots.Clear(); Pilots["WB1"] = new Pilot { Unit = "WB1", Type = "P-51D", Gid = 7, Id = 3 }; Pilots["JET"] = new Pilot { Unit = "JET", Type = "F-16C", Gid = 8, Id = 4 };
                bool WP(int gid) => WarbirdTx(new Tx("x", "Tower", "Kutaisi Tower", gid));
                var wscr = GraphFor("", false, WP(7)); var wjet = GraphFor("", false, WP(8)); Cfg.RadioFx = false; var woff = GraphFor("", false, WP(7)); Cfg.RadioFx = true;
                if (!WP(7) || WP(8) || !wscr.Contains("highpass=f=420,lowpass=f=2350") || !wscr.Contains("tremolo=f=6.5") || !wscr.Contains("afade") || wjet.Contains("tremolo=f=6.5") || woff.Contains("highpass"))
                    throw new Exception($"Warbirds SCR-522: P-51 {WP(7)}, F-16 {WP(8)} | {wscr} | {woff}");
                var winst = new[] { "en_GB-alan-medium", "en_US-ryan-medium", "en_US-bryce-medium" }; var wcv = new Config().Voices; var wown = new Dictionary<string, string>(wcv) { ["Tower"] = "en_US-joe-medium" };
                var wtw = new[] { "Azeville Tower", "Cherbourg Tower" }.Select(s => Warbirds.Voice("Tower", s, wcv, winst)).ToList();
                if (Warbirds.Voice("AWACS", "Fighter Control", wcv, winst) != "en_GB-alan-medium" || Warbirds.Voice("AWACS", "Fighter Control", wcv, new[] { "en_US-ryan-medium" }) != null
                    || wtw.Any(v => v is not ("en_US-ryan-medium" or "en_US-bryce-medium")) || wtw.Distinct().Count() != 2 || Warbirds.Voice("Tower", "Azeville Tower", wown, winst) != null || Warbirds.Voice("Tanker", "x", wcv, winst) != null)
                    throw new Exception("Warbirds Stimmen: " + string.Join(",", wtw));
                var wkb = Directory.CreateTempSubdirectory("dcstc-wbkb").FullName;
                try
                {
                    var wsrc = Path.Combine(wkb, "wsrc"); Directory.CreateDirectory(wsrc); foreach (var (s, _) in Kneeboard.WarbirdPages) File.WriteAllBytes(Path.Combine(wsrc, s + ".png"), new byte[] { 1 });
                    string[] K(string? ws) => Kneeboard.Write(Path.Combine(wkb, "out"), new(), new Config(), ws).Select(Path.GetFileName).ToArray()!;
                    Airfield.Theatre = "Normandy";
                    var wnorm = K(Warbirds.WwiiMap ? wsrc : null);
                    Airfield.Theatre = "Caucasus";
                    var wjetK = K(Warbirds.Is("F-16C") ? wsrc : null); var wwbK = K(Warbirds.Is("P-51D") ? wsrc : null);
                    if (!wnorm.Contains("ATC-0a-Radio.png") || !wnorm.Contains("ATC-0c-Voice.png") || wjetK.Any(f => f.StartsWith("ATC-0")) || wwbK.Length != wjetK.Length + 3 || !Kneeboard.Names.Contains("ATC-0b-Flight"))
                        throw new Exception("Warbirds Kneeboard: " + string.Join(" ", wnorm) + " | " + string.Join(" ", wjetK) + " | " + string.Join(" ", wwbK));
                }
                finally { Directory.Delete(wkb, true); }
            }
            finally { (Warbirds.Mode, Airfield.Theatre, Cfg.RadioFx) = (wmo0, wth0, wfx0); Pilots.Clear(); foreach (var kv in wpl0) Pilots[kv.Key] = kv.Value; }
            Console.WriteLine("OK   Warbirds Ton: SCR-522-Filter (420-2350 Hz) fuer P-51-Tx, nicht fuer F-16, keiner bei RadioFx aus; Stimmen Fighter Control alan / Tower ryan oder bryce nur mit Modell und ohne eigene Stimme; Kneeboard-Seiten auf Normandy und fuer P-51, nicht fuer F-16 auf dem Kaukasus");
        }
        // Debug log: format "HH:mm:ss.fff [KAT] Text", via TraceMax to .old.txt, off/tests (SimLog) without a line
        var (tp, tm, to, sl0) = (TracePath, TraceMax, TraceOn, SimLog);
        var dir = Directory.CreateTempSubdirectory("dcstc-trace").FullName;
        try
        {
            (TracePath, TraceMax, TraceOn, SimLog) = (Path.Combine(dir, "atc-debug.txt"), 60, true, null);
            Trace("A", "eins"); Trace("B", "zwei");   // 2 × 23 bytes, below the limit
            Trace("C", "drei");                       // previously 46 -> stays
            Trace("D", "vier");                       // previously 69 > 60 -> rotated
            using (File.Open(Path.Combine(dir, "atc-debug.old.txt"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { TraceMax = 0; Trace("G", "offen"); }   // .old locked: append instead of losing
            TraceOn = false; Trace("E", "aus");
            (TraceOn, SimLog) = (true, new()); Trace("F", "test");
            var cur = File.ReadAllLines(TracePath);
            var old = File.ReadAllLines(Path.Combine(dir, "atc-debug.old.txt"));
            if (cur.Length != 2 || !Regex.IsMatch(cur[0], @"^\d\d:\d\d:\d\d\.\d{3} \[D\] vier$") || !cur[1].EndsWith(" [G] offen") || old.Length != 3 || !old[2].EndsWith(" [C] drei"))
                throw new Exception($"Debug-Log: {string.Join(" | ", cur)} / {string.Join(" | ", old)}");
        }
        finally { (TracePath, TraceMax, TraceOn, SimLog) = (tp, tm, to, sl0); try { Directory.Delete(dir, true); } catch (IOException) { } }   // Virus scanner holds the file: do not fail the test because of that
        Console.WriteLine("OK   Debug-Log: Zeile \"HH:mm:ss.fff [KAT] Text\", über der Grenze nach atc-debug.old.txt, aus bzw. im Test keine Zeile");
        // FI2: lat/lon grid bilinear (linear data exactly, outside linear from the edge cell); position only with grid, setting, radio and a known station
        var (llg0, sp0, fl0) = (LlGrid, Cfg.StationPositions, Fields);
        try
        {
            LlGrid = (from i in Enumerable.Range(0, 3) from j in Enumerable.Range(0, 3) select (i * 100000.0, j * 100000.0, 40.0 + i, 40.0 + 2 * j)).ToArray();
            var (pIn, pOut) = (LatLonOf(150000, 50000), LatLonOf(-50000, 250000));
            bool Near((double Lat, double Lon)? v, double la, double lo) => v is { } q && Math.Abs(q.Lat - la) < 1e-9 && Math.Abs(q.Lon - lo) < 1e-9;
            Cfg.StationPositions = true;
            Fields = Airfield.Load(Path.Combine(Root, "airfields.txt"));
            var f0 = Fields.First();
            var (aTw, aAtis, aCen, aIc) = (PosArgs(f0.StationOf("Tower"), 265), PosArgs(f0.Name + "ATIS", 263.5), PosArgs("Nowhere Control", 268.5), PosArgs(f0.StationOf("Tower"), -1));
            Cfg.StationPositions = false;
            var aOff = PosArgs(f0.StationOf("Tower"), 265);
            Cfg.StationPositions = true; LlGrid = Array.Empty<(double, double, double, double)>();
            var aNoGrid = PosArgs(f0.StationOf("Tower"), 265);
            if (!Near(pIn, 41.5, 41.0) || !Near(pOut, 39.5, 45.0) || aTw.Length != 3 || !aTw[2].StartsWith("--altitude=") || aAtis.Length != 3 || aCen.Length + aIc.Length + aOff.Length + aNoGrid.Length != 0)
                throw new Exception($"FI2 Senderposition: {pIn} {pOut} | {string.Join(" ", aTw)} | {aAtis.Length} {aCen.Length} {aIc.Length} {aOff.Length} {aNoGrid.Length}");
        }
        finally { (LlGrid, Cfg.StationPositions, Fields) = (llg0, sp0, fl0); }
        Console.WriteLine("OK   FI2: Lat/Lon aus dem Missionsraster, Platz und ATIS mit Position, Center, Intercom, ohne Raster oder Einstellung ohne");
        // #15: lat/lon -> x/z on any map (inverse of the grid), sector by Lat/Lon outside Caucasus; GCI sector: name/frequency like the AWACS, not a Center, own frequency -> AWACS
        var (th0, cs0) = (Airfield.Theatre, Tower.CenterSectors);
        try
        {
            LlGrid = (from i in Enumerable.Range(0, 3) from j in Enumerable.Range(0, 3) select (i * 100000.0, j * 100000.0, 40.0 + i, 40.0 + 2 * j)).ToArray();
            Airfield.Theatre = "GermanyCW";
            var xz = XzOf(41.5, 43.0);
            var crc = new CenterSector { Name = "Backlight", Freq = 262.1, Lat = 40.5, Lon = 41.0, RadiusNm = 60, Gci = true, Side = "blue" };
            var cen = new CenterSector { Name = "Langen Radar", Freq = 269.0, X = 50000, Z = 50000, RadiusNm = 60 };
            Tower.CenterSectors = new() { crc, cen };
            var me = new Ops.Me("Enfield 1-1", new Telemetry(5000, 0, 0, 0, 60000, 60000, 0, 0, 0), "F-16C", 2);
            var (gName, gFreq, cFor, role, red) = (Ops.AwacsName(null, me), Ops.AwacsFreqOf(null, me), Tower.CenterFor(2, 60000, 60000), SrsRole(null, 262.1), Ops.GciOf(me with { Coalition = 1 }));
            var tuned = new Ops().MyAwacs(new List<Traffic>(), me with { Freq = 262.1 });
            if (xz is not { } p || Math.Abs(p.X - 150000) > 1 || Math.Abs(p.Z - 150000) > 1 || Math.Abs(crc.Pos.X - 50000) > 1 || Math.Abs(crc.Pos.Z - 50000) > 1
                || gName != "Backlight" || gFreq != 262.1 || cFor?.Name != "Langen Radar" || role != "AWACS" || red != null || tuned != null || Tower.IsCenterCall("Backlight, Enfield 1-1, checking in"))
                throw new Exception($"#15: {xz} {crc.Pos} | {gName} {gFreq} {cFor} {role} {red?.Name}");
        }
        finally { (LlGrid, Airfield.Theatre, Tower.CenterSectors) = (llg0, th0, cs0); }
        Console.WriteLine("OK   #15: Lat/Lon auf jeder Karte aus dem Raster, GCI-Sektor mit Name und Frequenz wie das AWACS, kein Center");
    }

    static void DebriefArchiveTest()
    {
        var root = Directory.CreateTempSubdirectory("DcsTheatreControl-Debrief-").FullName;
        var dir = Path.Combine(root, "debrief");
        var backup = Path.Combine(root, "pending");
        var archive = new DebriefArchive(root, backup);
        var end = new DateTime(2026, 1, 2, 12, 34, 0);
        var oldLog = SimLog;
        try
        {
            SimLog = new();
            // Concurrent flights can have the same sanitized callsign and minute. Keep both, even if their text matches.
            Parallel.Invoke(() => archive.Save(end, "A B", "one"), () => archive.Save(end, "AB", "two"));
            var normal = Path.Combine(dir, "2026-01-02_1234_AB");
            if (!new[] { File.ReadAllText(normal + ".txt"), File.ReadAllText(normal + "-2.txt") }.Order().SequenceEqual(new[] { "one", "two" }))
                throw new Exception("Debriefing: Namenskollision");
            Directory.Move(dir, dir + "-previous");
            File.WriteAllText(dir, "blocked");
            var pilot = new Pilot { Callsign = "AZ", Name = "Test", Type = "Trainer", Airborne = Clock.AddMinutes(-10) };
            pilot.Ops.Debrief.Add("archived marker");
            var notice = DebriefTx(pilot, true, archive).Text;
            if (!notice.Contains(L("zwischengespeichert", "queued")) || pilot.Airborne != null || pilot.Ops.Debrief.Count != 0 || SimLog.Count == 0)
                throw new Exception("Debriefing: fehlende Rückmeldung oder Flug nicht abgeschlossen");
            var pending = Directory.GetFiles(backup, "*.pending").Single();
            string report = File.ReadAllText(pending), ledger = File.ReadAllText(Path.Combine(root, "logbook.json"));
            using var book = JsonDocument.Parse(ledger);
            if (!report.Contains("archived marker") || book.RootElement.GetProperty("Test").GetProperty("Flights").GetInt32() != 1)
                throw new Exception("Debriefing: Bericht oder Logbuch fehlt");
            var restarted = new DebriefArchive(root, backup);
            if (restarted.Retry() != 0 || !File.Exists(pending)) throw new Exception("Debriefing: Wartedatei verloren");
            File.Delete(dir);
            if (restarted.Retry() != 1 || File.ReadAllText(Directory.GetFiles(dir).Single()) != report || File.Exists(pending))
                throw new Exception("Debriefing: Wiederherstellung nach Neustart");
            File.WriteAllText(pending, report);   // interruption after publish but before deleting the pending copy
            restarted.Retry();
            if (File.Exists(pending) || Directory.GetFiles(dir, "*.txt").Length != 1 || File.ReadAllText(Path.Combine(root, "logbook.json")) != ledger)
                throw new Exception("Debriefing: Bericht oder Flug doppelt gezählt");

            Directory.Move(dir, dir + "-recovered");
            File.WriteAllText(dir, "blocked");
            Directory.Delete(backup);
            File.WriteAllText(backup, "blocked");
            if (archive.Save(end, "A", "in memory")?.Contains(L("Arbeitsspeicher", "in memory")) != true)
                throw new Exception("Debriefing: kein Hinweis auf fehlende Speicherung");
            File.Delete(backup);
            archive.Retry();   // recovery storage comes back before the normal output directory
            File.Delete(dir);
            if (new DebriefArchive(root, backup).Retry() != 1 || File.ReadAllText(Directory.GetFiles(dir).Single()) != "in memory")
                throw new Exception("Debriefing: Bericht aus dem Arbeitsspeicher verloren");
        }
        finally { SimLog = oldLog; Directory.Delete(root, true); }
        Console.WriteLine("OK   Debriefing: Kollision, Schreibfehler, Neustart und Wiederholung ohne doppelten Flug");
    }

    /// Self-test: airfield frequencies from Radio.lua (only if DCS is installed).
    static void RadioTest()
    {
        Kneeboard.SelfTest();
        Logbook.SelfTest();
        DebriefArchiveTest();
        Checkride.SelfTest();
        Csar.SelfTest();
        Lagebild.SelfTest();
        AsrApi.SelfTest();
        ElevenLabs.SelfTest();
        AsrServer.SelfTest();
        if (!JsonSerializer.Serialize(MapState()).Contains("\"fields\":")) throw new Exception("FI7: MapState");
        if (Tag("Träger LSO: (OK) 3-wire", "Case III", null, "Nacht") != "Träger LSO (Case III, Nacht): (OK) 3-wire" || Tag("Verstoß: x", null) != "Verstoß: x") throw new Exception("FI3: Debrief-Kennzeichen");
        // Etappe 1 (PLATZVERFAHREN-PLAN.md): Kutaisi from charts/caucasus.jsonc, CRPs as printed within 5 m of the old hand values, entries/exits/hand as before
        var kc = Airfield.Kutaisi();
        var oldCrp = new Dictionary<string, (double X, double Z)> { ["north"] = (-274941.1, 684425.5), ["south"] = (-292546.7, 688832.8), ["west"] = (-291835.5, 669472.3), ["east"] = (-280476.7, 697687.8) };
        double crpErr = oldCrp.Max(o => Math.Sqrt(Math.Pow(kc.Crp[o.Key].X - o.Value.X, 2) + Math.Pow(kc.Crp[o.Key].Z - o.Value.Z, 2)));
        if (crpErr > 5 || kc.PatternFt != 2000 || kc.MaxFt != 2200 || kc.Hand("07") != "right hand" || kc.Hand("25") != "left hand" || kc.Ramps.Length != 6 ||
            string.Join(",", kc.Entry["07"].Select(e => e.Crp + "/" + e.Via)) != "north/overhead,south/initial,west/initial" || string.Join(",", kc.Exit["25"]) != "west,north,south")
            throw new Exception($"Kartendaten Kutaisi: CRP {crpErr:F1} m, {kc.PatternFt}/{kc.MaxFt}, {kc.Ramps.Length} Vorfeldpunkte");
        Console.WriteLine($"OK   Kartendaten Kutaisi: CRPs aus caucasus.jsonc ({crpErr:F1} m), Einflug/Ausflug/Platzrunde wie bisher");
        // Paths: Known Folder Saved Games with environment variable, Steam libraries from libraryfolders.vdf
        var home = Environment.GetEnvironmentVariable("USERPROFILE");
        var libs = SteamLibraries("\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"\n\t\t\"label\"\t\t\"\"\n\t}\n}").ToList();
        if (ShellFolder(@"%USERPROFILE%\Saved Games") != home + @"\Saved Games" || ShellFolder("") != null
            || string.Join("|", libs) != @"C:\Program Files (x86)\Steam|D:\SteamLibrary")
            throw new Exception($"Pfade: {ShellFolder(@"%USERPROFILE%\Saved Games")} / {string.Join("|", libs)}");
        Console.WriteLine($"OK   Pfade: %USERPROFILE%\\Saved Games -> {home}\\Saved Games, Steam-Bibliotheken {string.Join(", ", libs)}");
        var ret = "dofile('Scripts/ScriptingSystem.lua')\n\n-- local function sanitizeModule(name)\n-- do\n-- \tsanitizeModule('os')\n-- end\n";
        if (WithMissionLine(ret) is not { } rp || !rp.EndsWith(MissionLine + "\r\n") || !rp.StartsWith(ret.TrimEnd()) || WithMissionLine(rp) != null)
            throw new Exception("Retribution-Vorlage: Zeile nicht am Ende oder doppelt");
        {   // line of the old name: only that line goes (with its line ending), "missing" is judged by the new name
            const string oldLine = "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsAtc/DcsAtcMission.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS-ATC (Mod)";
            if (WithMissionLine($"a\r\nb\r\n{oldLine}\r\nc\r\n") != $"a\r\nb\r\nc\r\n\r\n{MissionLine}\r\n" || WithMissionLine($"a\nb\n{oldLine}\nc") != $"a\nb\nc\r\n\r\n{MissionLine}\r\n"
                || WithMissionLine($"a\r\n{oldLine}") != $"a\r\n\r\n{MissionLine}\r\n")
                throw new Exception("Alte Zeile (DcsAtcMission) wird nicht entfernt: " + WithMissionLine($"a\r\nb\r\n{oldLine}\r\nc\r\n")?.Replace("\r", "\\r").Replace("\n", "\\n"));
        }
        if (!string.Equals(ExePath(Environment.ProcessId), Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) throw new Exception($"ExePath: {ExePath(Environment.ProcessId)}");
        Console.WriteLine("OK   Retribution/Liberation-Vorlage: DCS-Theatre-Control-Zeile am Ende, kein zweites Mal; Exe-Pfad über die eingeschränkte Abfrage");
        {   // #69: UHF/VHF missing in Radio.lua come from the R lines of the stands file (DCS.getATCradiosData); Radio.lua wins, other map = stale
            var rf = Path.Combine(Path.GetTempPath(), "DcsTheatreControl-RTest.txt");
            var th0 = Airfield.Theatre;
            try
            {
                Airfield.Theatre = "PersianGulf";
                File.WriteAllText(rf, "M;PersianGulf\nS;4;3;F 3\nR;4;126500000;251100000;38900000;4300000\nR;5;119200000;243000000\nR;6;30000000\n");
                var (a, b, c) = (new Airfield { Name = "A", Id = 4, Vhf = 126.5 }, new Airfield { Name = "B", Id = 5, Uhf = 250.0, Vhf = 119.2 }, new Airfield { Name = "C", Id = 6 });
                bool ch = Airfield.LoadStands(new[] { a, b, c }, rf);
                if (a.Uhf != 251.1 || a.Vhf != 126.5 || b.Uhf != 250.0 || b.Vhf != 119.2 || c.HasFreq || !ch || a.Stands[3] != "F 3")
                    throw new Exception($"R-Zeilen: A {a.Uhf}/{a.Vhf}, B {b.Uhf}/{b.Vhf}, C {c.Uhf}/{c.Vhf}");
                var d = new Airfield { Name = "D", Id = 4 };   // not in Radio.lua: both from the file
                Airfield.LoadStands(new[] { d }, rf);
                Airfield.Theatre = "Caucasus";
                var e2 = new Airfield { Name = "E", Id = 4 };
                if (d.Uhf != 251.1 || d.Vhf != 126.5 || Airfield.LoadStands(new[] { e2 }, rf) || e2.HasFreq) throw new Exception($"R-Zeilen: D {d.Uhf}/{d.Vhf}, andere Karte E {e2.Uhf}/{e2.Vhf}");
            }
            finally { Airfield.Theatre = th0; File.Delete(rf); }
            Console.WriteLine("OK   Platzfrequenzen aus den R-Zeilen: fehlendes UHF/VHF ergänzt, Radio.lua-Werte bleiben, Platz ohne Radio.lua bekommt beide, Datei einer anderen Karte ändert nichts");
        }
        var kut = new Airfield { Name = "Kutaisi", Id = 25 };
        Airfield.LoadRadio(new[] { kut }, DcsDir());
        if (!File.Exists(Path.Combine(DcsDir(), "Mods", "terrains", "Caucasus", "Radio.lua"))) { Console.WriteLine("--   Radio.lua: DCS nicht gefunden"); return; }
        if (kut.Uhf != 263.0 || kut.Vhf != 134.0) throw new Exception($"Radio.lua: Kutaisi {kut.Uhf}/{kut.Vhf}, erwartet 263/134");
        Console.WriteLine($"OK   Radio.lua: Kutaisi {kut.Uhf}/{kut.Vhf}");
        // K3/K6: all airfields (Id 12–32): no default function frequency on an airfield frequency (old AWACS 251.0; Tower 265.0 = Nalchik does not count), call name nato/common
        var all = Enumerable.Range(12, 21).Select(i => new Airfield { Name = i switch { 13 => "Krasnodar-Center", 19 => "Krasnodar-Pashkovsky", 23 => "Senaki-Kolkhi", _ => $"#{i}" }, Id = i }).ToList();
        Airfield.LoadRadio(all, DcsDir());
        var clash = FreqClashes(all, new Config().Frequencies).Concat(FreqClashes(all, new() { ["AWACS"] = 251.0, ["Tower"] = 265.0 })).ToList();
        if (clash.Count != 1 || clash[0] != "AWACS 251.0 = Krasnodar-Center UHF" || all[1].Callsign != "Krasnodar" || all[7].Callsign != "Pashkovsky"
            || all[11].StationOf("Tower") != "Kolkhi Tower" || all[14].Callsign != "Minvody")
            throw new Exception($"Radio.lua: {string.Join(" | ", clash)} / {string.Join(",", all.Select(f => f.Callsign))}");
        Console.WriteLine($"OK   Radio.lua: Standardfrequenzen frei (alt: {clash[0]}), Rufname Kolkhi/Pashkovsky/Minvody statt ussr");
        // Beacons.lua: Batumi (Id 22) ILS 110.30 on runway 13 (localizer behind the end of 31), TACAN 16X
        var bat = Airfield.FromDcs("Batumi", -356437.2, 618210.9, 10, new[] { ("31", 0.95013, -355810.7, 617386.2, 2070.0) });
        bat.Id = 22;
        Airfield.LoadBeacons(new[] { bat }, DcsDir());
        if (bat.NavText() != "ILS 13 110.30 ILU, TACAN 16X BTM, NDB LU 430") throw new Exception($"Beacons.lua: Batumi \"{bat.NavText()}\"");
        Console.WriteLine($"OK   Beacons.lua: Batumi {bat.NavText()}");
        // K16: NDB (far/near homer, airfield homer): Anapa AP 443 / P 215 and AN 443 / N 215 (far and near homer at each runway end); loading again duplicates nothing
        var ana = new Airfield { Name = "Anapa", Id = 12 };
        Airfield.LoadBeacons(new[] { ana }, DcsDir());
        Airfield.LoadBeacons(new[] { ana }, DcsDir());
        if (ana.NdbText() != "AP 443 / P 215 / AN 443 / N 215") throw new Exception($"Beacons.lua: Anapa NDB \"{ana.NdbText()}\"");
        Console.WriteLine($"OK   Beacons.lua: Anapa NDB {ana.NdbText()}");
        // Projection (charts/caucasus.jsonc): all Caucasus beacons, position vs. positionGeo
        var geo = Regex.Matches(File.ReadAllText(Path.Combine(DcsDir(), "Mods", "terrains", "Caucasus", "Beacons.lua")),
            @"position = \{ ([-\d.]+), [-\d.]+, ([-\d.]+) \};[\s\S]*?positionGeo = \{ latitude = ([-\d.]+), longitude = ([-\d.]+) \}");
        double G(Match m, int i) => double.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
        double projErr = geo.Max(m => Airfield.Ll2Xz(G(m, 3), G(m, 4)) is var (x, z) ? Math.Sqrt(Math.Pow(x - G(m, 1), 2) + Math.Pow(z - G(m, 2), 2)) : 0);
        if (geo.Count < 100 || projErr > 5) throw new Exception($"Projektion: {geo.Count} Baken, max. {projErr:F1} m");
        Console.WriteLine($"OK   Projektion Kaukasus: {geo.Count} Baken aus Beacons.lua, max. {projErr:F1} m");
        // Forum 0.20: fitted projection of every installed map (charts.jsonc on any map); Caucasus must hit the fixed values
        foreach (var dir in Directory.GetDirectories(Path.Combine(DcsDir(), "Mods", "terrains")))
        {
            var fit = Airfield.FitProj(Path.Combine(dir, "Beacons.lua"));
            var map = Path.GetFileName(dir);
            if (fit is not { } q || q.Err > 5 || map == "Caucasus" && (q.Lon0 != 33 || Math.Abs(q.Dx + 4998115) > 2 || Math.Abs(q.Dz + 99517) > 2))
                throw new Exception($"Projektion {map}: {fit}");
            Console.WriteLine($"OK   Projektion {map}: Mittelmeridian {q.Lon0}°, max. {q.Err:F1} m");
        }
        var th = Airfield.Theatre;
        if (!File.Exists(Path.Combine(Airfield.TerrainDir(DcsDir(), "Syria"), "Beacons.lua"))) Console.WriteLine("SKIP Ll2Xz Syria: Karte nicht installiert");
        else
        try
        {
            Airfield.Theatre = "Syria";
            var (sx, sz) = Airfield.Ll2Xz(35.228286, 35.957919);   // Beacons.lua Syria: BANIAS homer
            if (Math.Abs(sx - 22735.7) > 5 || Math.Abs(sz - 5935.4) > 5) throw new Exception($"Ll2Xz Syria: {sx:F0}, {sz:F0}");
        }
        finally { Airfield.Theatre = th; }
    }

    /// ChartTest (PLATZVERFAHREN-PLAN.md Etappe 2): every entry of charts/caucasus.jsonc fits the DCS data in airfields.txt.
    static void ChartTest()
    {
        var file = Path.Combine(Root, "airfields.txt");
        if (!File.Exists(file)) throw new FileNotFoundException("ChartTest: airfields.txt fehlt", file);
        var all = Airfield.Load(file);
        var err = new List<string>();
        var hints = new List<string>();
        foreach (var c in Airfield.Chart.EnumerateObject())
        {
            var f = all.FirstOrDefault(f => f.Name == c.Name);
            if (f == null) { err.Add($"{c.Name}: nicht in airfields.txt"); continue; }
            var ends = f.Ends.Select(e => e.Name).ToHashSet();
            void Chk(bool ok, string what) { if (!ok) err.Add($"{f.Name}: {what}"); }
            double Nm(double x, double z) => Math.Sqrt((x - f.X) * (x - f.X) + (z - f.Z) * (z - f.Z)) / 1852;
            double ctrTop = c.Value.TryGetProperty("ctr_top_ft", out var ct) ? ct.GetDouble() : double.MaxValue;
            Chk(f.PatternFt < f.MaxFt && f.MaxFt <= ctrTop, $"Höhen {f.PatternFt}/{f.MaxFt}/{ctrTop}");
            if (c.Value.TryGetProperty("rwy", out var rwy))
                foreach (var r in rwy.EnumerateObject())
                {
                    Chk(ends.Contains(r.Name), $"Bahn {r.Name} nicht in DCS ({string.Join(",", ends)})");
                    if (r.Value.TryGetProperty("initial_nm", out var ini)) Chk(ini.GetDouble() is >= 1.5 and <= 6, $"initial_nm {r.Name}");
                    foreach (var leg in new[] { "entry", "exit" })
                        if (r.Value.TryGetProperty(leg, out var l))
                            foreach (var x in l.EnumerateObject()) Chk(x.Value.TryGetProperty("crs", out var crs) && crs.GetDouble() is >= 1 and <= 360, $"{leg} {r.Name} {x.Name}: crs");
                }
            Chk(f.HandOf.Values.All(h => h is "left hand" or "right hand"), "hand");
            foreach (var (k, p) in f.Crp) Chk(Nm(p.X, p.Z) is >= 3 and <= 11, $"CRP {k} {Nm(p.X, p.Z):F1} NM vom Platz");
            if (f.Charted) foreach (var e in ends) Chk(f.Entry.ContainsKey(e) && f.Exit.ContainsKey(e) && f.InitialNm.ContainsKey(e), $"Bahn {e} ohne entry/exit/initial_nm");
            foreach (var (rw, l) in f.Entry)
                foreach (var (crp, via, wp) in l)
                {
                    Chk(f.Crp.ContainsKey(crp) && via is "initial" or "overhead", $"entry {rw} {crp}/{via}");
                    Chk(!f.ExitOnly.Contains(crp), $"entry {rw}: {crp} ist exit_only");
                    if (wp is { } w) Chk(Nm(w.X, w.Z) is >= 0.5 and <= 11, $"entry {rw} {crp}: wp {Nm(w.X, w.Z):F1} NM vom Platz");
                }
            foreach (var x in f.ExitOnly) Chk(f.Crp.ContainsKey(x), $"exit_only {x} ohne crp");
            foreach (var (rw, l) in f.Exit) foreach (var crp in l) Chk(f.Crp.ContainsKey(crp), $"exit {rw} {crp}");
            // holding points beside a runway (DCS runways can be shorter than charted: Batumi 2070 m vs. 2455 m)
            foreach (var (k, h) in f.Holds)
                Chk(h.Rwy.Length > 0 && h.Rwy.All(ends.Contains) && f.Ends.Any(e => Math.Abs((h.X - e.CX) * e.Dx + (h.Z - e.CZ) * e.Dz) < e.Len / 2 + 400 && Math.Abs((h.X - e.CX) * e.Dz - (h.Z - e.CZ) * e.Dx) < 400), $"Rollhalt {k}");
            foreach (var r in f.Ramps)
            {
                Chk(Nm(r.X, r.Z) < 2, $"Vorfeld {r.Name} {Nm(r.X, r.Z):F1} NM vom Platz");
                Chk(ends.All(r.To.ContainsKey) && r.To.Keys.Concat(r.Hold.Keys).Concat(r.Vacate.Keys).Concat(r.In.Keys).All(k => k == "*" || ends.Contains(k)), $"Vorfeld {r.Name}: Bahnschlüssel");
                Chk(r.Hold.Values.All(f.Holds.ContainsKey), $"Vorfeld {r.Name}: Rollhalt unbekannt");
                Chk(r.Note.Keys.Concat(r.InNote.Keys).All(k => k == "*" || ends.Contains(k)), $"Vorfeld {r.Name}: Hinweis-Bahnschlüssel");
                // K33/K34: Vacate and return route per runway; missing one is only a hint (the text then falls back to the general wording)
                foreach (var e in ends)
                {
                    if (!r.Vacate.ContainsKey(e)) hints.Add($"{f.Name} {r.Name} {e}: kein vacate");
                    if (!r.In.ContainsKey(e) && !r.In.ContainsKey("*")) hints.Add($"{f.Name} {r.Name} {e}: kein in");
                }
            }
            foreach (var (st, nm) in f.StandChart) Chk(nm.Any(char.IsAsciiLetterOrDigit), $"Stand {st}: Name {nm}");
        }
        // Etappe 6: every holding point of the chart lies near an edge of the DCS taxi network (needs the DCS installation; outliers only reported, the data stays).
        // Runway edges do not count: a holding point is about 50 m from the runway anyway.
        if (!Directory.Exists(Path.Combine(DcsDir(), "Mods", "terrains", Airfield.Theatre, "AirfieldsTaxiways"))) Console.WriteLine("--   Rollnetz: DCS fehlt");
        else
        {
            Rollnetz.LoadAll(all, DcsDir());
            var rn = all.Where(f => f.Net != null).SelectMany(f => f.Holds.Select(h => (f, h.Key, d: f.Net!.EdgeDist(h.Value.X, h.Value.Z, f.AlongRunway)))).ToList();
            var far = rn.Where(x => x.d > Rollnetz.HoldTol).ToList();
            Console.WriteLine($"OK   Rollnetz: {all.Count(f => f.Net != null)} Plätze mit DCS-Rollnetz, {rn.Count - far.Count} von {rn.Count} Warteplätzen liegen höchstens {Rollnetz.HoldTol:0} m von einer Rollwegkante");
            if (far.Count > 0) Console.WriteLine("--   Rollnetz Hinweis (Warteplatz weit von der DCS-Rollwegkante, Daten prüfen): " + string.Join("; ", far.Select(x => $"{x.f.Name} {x.Key} {x.d:0} m")));
        }
        if (err.Count > 0) throw new Exception("ChartTest: " + string.Join(" | ", err));
        Console.WriteLine($"OK   ChartTest: {Airfield.Chart.EnumerateObject().Count()} Plätze aus caucasus.jsonc passen zu airfields.txt");
        if (hints.Count > 0) Console.WriteLine($"--   ChartTest Hinweis (Daten ergänzen): {string.Join("; ", hints)}");
        // Forum 0.15: own charts.jsonc replaces the built-in airfield; a faulty one is ignored (built-in data stay)
        var ownF = Path.Combine(Path.GetTempPath(), "dcstc-charts-test.jsonc");
        File.WriteAllText(ownF, "// eigene\n{ \"Kutaisi\": { \"pattern_ft\": 1234, \"crp\": { \"x\": [1, 2] }, }, }");
        var ownOk = OwnChart(ownF);
        Airfield.OwnChart = ownOk;
        var ownK = Airfield.Kutaisi();
        File.WriteAllText(ownF, "{ \"Kutaisi\": { \"crp\": { \"x\": \"kaputt\" } } }");
        var ownBad = OwnChart(ownF);
        // Discussion #46 (Marianas): wrong value type (text instead of object) names file, entry, key and line, not only "requires an element of type 'Object'"
        File.WriteAllText(ownF, "{\n \"Saipan Intl\": {\n  \"pattern_ft\": 1500,\n  \"crp\": \"oops\"\n }\n}");
        var (sl0, bad46) = (SimLog, new List<string>());
        SimLog = bad46;
        try { if (OwnChart(ownF) != null) throw new Exception("charts.jsonc: Text statt Objekt nicht erkannt"); }
        finally { SimLog = sl0; }
        if (!bad46.Any(x => x.Contains(Path.GetFileName(ownF)) && x.Contains("\"Saipan Intl\"") && x.Contains("\"crp\"") && x.Contains(" 4)")))
            throw new Exception("charts.jsonc: Fehlermeldung nennt Datei, Eintrag, Schlüssel und Zeile nicht: " + string.Join(" | ", bad46));
        Console.WriteLine("OK   charts.jsonc: falscher Werttyp (Discussion #46) meldet Datei, Eintrag, Schlüssel und Zeile");
        Airfield.OwnChart = null;
        File.Delete(ownF);
        {   // forum (Lt_Jaeger): several files (charts.jsonc first, then charts*.jsonc by name), first entry of an airfield wins, a faulty file is skipped; ramp_only per airfield
            var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "dcstc-charts-dir")).FullName;
            File.WriteAllText(Path.Combine(dir, "charts.jsonc"), "{ \"Kutaisi\": { \"pattern_ft\": 1111 } }");
            File.WriteAllText(Path.Combine(dir, "charts-a.jsonc"), "{ \"Kutaisi\": { \"pattern_ft\": 2222 }, \"Senaki-Kolkhi\": { \"pattern_ft\": 3333, \"ground\": { \"ramp_only\": true } } }");
            File.WriteAllText(Path.Combine(dir, "charts-b.jsonc"), "{ \"Batumi\": { \"crp\": { \"x\": \"kaputt\" } } }");
            var sub = Directory.CreateDirectory(Path.Combine(dir, "charts")).FullName;   // #41: charts\ folder: user files by the same pattern after the root ones, the shipped caucasus.jsonc is not one
            File.WriteAllText(Path.Combine(sub, "caucasus.jsonc"), "{ \"Gudauta\": { \"pattern_ft\": 7777 } }");
            File.WriteAllText(Path.Combine(sub, "charts-c.jsonc"), "{ \"Kutaisi\": { \"pattern_ft\": 5555 }, \"Gudauta\": { \"pattern_ft\": 4444 } }");
            Airfield.OwnChart = OwnChart(Path.Combine(dir, "charts.jsonc"));
            var (mk, ms, mb) = (Airfield.Kutaisi(), new Airfield { Name = "Senaki-Kolkhi" }.ApplyChart(), Airfield.OwnChart?.TryGetProperty("Batumi", out _));
            var gp = Airfield.OwnChart?.TryGetProperty("Gudauta", out var gu) == true && gu.TryGetProperty("pattern_ft", out var gf) ? gf.GetInt32() : 0;
            Airfield.OwnChart = null;
            Directory.Delete(dir, true);
            if (gp != 4444) throw new Exception($"Karten-Dateien im Ordner charts: Gudauta {gp}");
            if (mk.PatternFt != 1111 || ms.PatternFt != 3333 || !ms.RampOnly || mk.RampOnly || mb != false) throw new Exception($"Mehrere Karten-Dateien: {mk.PatternFt} {ms.PatternFt} {ms.RampOnly} {mb}");
            Console.WriteLine("OK   Mehrere Karten-Dateien (charts*.jsonc), ramp_only je Platz");
        }
        if (ownOk == null || ownK.PatternFt != 1234 || !ownK.Crp.ContainsKey("x") || ownK.Crp.ContainsKey("north") || ownBad != null || Airfield.Kutaisi().PatternFt == 1234)
            throw new Exception($"Eigene charts.jsonc: {ownOk != null} {ownK.PatternFt} {string.Join(",", ownK.Crp.Keys)} {ownBad != null}");
        Console.WriteLine("OK   Eigene charts.jsonc ersetzt den Platz, fehlerhafte wird ignoriert");
        {   // #77 (LtJaeger): a departure name twice in one object (IFR block, VFR block) keeps both; "after" error names the departure that holds it
            var d77 = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "dcstc-charts-77")).FullName;
            File.WriteAllText(Path.Combine(d77, "charts.jsonc"), """
                { "Zeta": { "departures": {
                    "ONE": [ { "rwy": ["09"], "ifr": true, "pts": [ { "fix": "A", "pos": [1, 2] } ] } ],
                    "ONE": [ { "rwy": ["09"], "ifr": false, "pts": [ { "fix": "B", "pos": [3, 4] } ] } ],
                    "TWO": [ { "rwy": ["09"], "after": "NOPE", "pts": [ { "fix": "C", "pos": [5, 6] } ] } ] } } }
                """);
            var (sl77, log77) = (SimLog, new List<string>());
            SimLog = log77;
            try { OwnChart(Path.Combine(d77, "charts.jsonc")); } finally { SimLog = sl77; }
            File.WriteAllText(Path.Combine(d77, "charts.jsonc"), """
                { "Zeta": { "departures": {
                    "ONE": [ { "rwy": ["09"], "ifr": true, "pts": [ { "fix": "A", "pos": [1, 2] } ] } ],
                    "ONE": [ { "rwy": ["09"], "ifr": false, "pts": [ { "fix": "B", "pos": [3, 4] } ] } ] } } }
                """);
            Airfield.OwnChart = OwnChart(Path.Combine(d77, "charts.jsonc"));
            var z77 = new Airfield { Name = "Zeta" }.ApplyChart();
            Airfield.OwnChart = null;
            Directory.Delete(d77, true);
            if (!log77.Any(x => x.Contains("departures TWO:")) || z77.Departures.Values.Count(d => d.Name == "ONE") != 2 || !z77.Departures.Values.Any(d => d.Name == "ONE" && d.Ifr == true))
                throw new Exception($"#77 charts.jsonc: doppelter Name / Fehlermeldung: {string.Join(" | ", log77)} | {z77.Departures.Count}");
            Console.WriteLine("OK   charts.jsonc #77: doppelter Abflugname behält beide Blöcke, \"after\"-Fehler nennt den Abflug");
        }
        // Forum 0.20 (Lt_Jaeger): charts.jsonc on another map, lat/lon over the fitted projection; the built-in Caucasus data stay off there
        {   // F7 (review no. 9), without DCS maps
            var af = ownF + ".f7.txt";
            var th9 = Airfield.Theatre;
            try
            {
                // F7 (review no. 9): a Kutaisi entry with a wrong runway stopped the start (Kutaisi is built outside the try in Load); a wrong coordinate came
                // without airfield and line; a runway name that does not exist ("7L" for "07L") was ignored silently
                File.WriteAllText(ownF, """{ "Kutaisi": { "land_rwy": "99" } }""");
                Airfield.OwnChart = OwnChart(ownF);
                File.WriteAllText(af, "M;Caucasus\nA;Kutaisi;-284889.06;683853.75;45\nR;07;0;-284889.06;683853.75;2500\n");
                List<Airfield>? lk = null; string kerr = "";
                try { lk = Airfield.Load(af); } catch (Exception e) { kerr = e.Message; }
                var kFault = Airfield.ChartFaults.Any(x => x.Name == "Kutaisi");
                var kPattern = lk?[0].PatternFt;   // without chart data: default pattern, not the 2000 ft of caucasus.jsonc
                var sim = SimLog; SimLog = new();
                try
                {
                    File.WriteAllText(ownF, "{\n  \"Banias\": {\n    \"crp\": { \"TEST\": \"33x12'N 35x40'E\" }\n  }\n}");
                    var bad = OwnChart(ownF);
                    var msg = string.Join(" | ", SimLog);
                    SimLog.Clear();
                    File.WriteAllText(ownF, """{ "Banias": { "rwy": { "9": { "hand": "left" }, "09": { "hand": "right" } } } }""");
                    Airfield.OwnChart = OwnChart(ownF);
                    File.WriteAllText(af, "M;Syria\nA;Banias;22735.7;5935.4;8\nR;09;0;22735.7;5935.4;2000\n");
                    var lb = Airfield.Load(af);
                    var cnotes = string.Join(" | ", Airfield.ChartNotes);
                    if (lk == null || kerr != "" || !kFault || lk[0].Name != "Kutaisi" || kPattern == 2000 || bad != null || !msg.Contains("\"Banias\"") || !msg.Contains("TEST") || !msg.Contains("3")
                        || !cnotes.Contains("Banias") || !cnotes.Contains("\"9\"") || cnotes.Contains("\"09\"") || lb.First(x => x.Name == "Banias").Hand("09") != "right hand")
                        throw new Exception($"F7 Karten: Kutaisi falsche Bahn ({kerr}, {kFault}, {kPattern}) / Koordinate: {msg} / Bahnname: {cnotes}");
                }
                finally { SimLog = sim; File.Delete(af); }
                Console.WriteLine("OK   F7 charts.jsonc: Kutaisi mit falscher Bahn startet ohne Verfahren, falsche Koordinate mit Platz/Schlüssel/Zeile, unbekannter Bahnname gemeldet");
            }
            finally { (Airfield.OwnChart, Airfield.Theatre) = (null, th9); File.Delete(ownF); }
        }
        var th = Airfield.Theatre;
        try
        {
            if (!File.Exists(Path.Combine(Airfield.TerrainDir(DcsDir(), "Syria"), "Beacons.lua"))) { Console.WriteLine("SKIP charts.jsonc auf Syrien (Kontrollzone, Routen, F10-Karte, Editor): Karte nicht installiert"); return; }   // last block of ChartTest; finally resets
            Airfield.Theatre = "Syria";
            File.WriteAllText(ownF, "{ \"Banias\": { \"ctr_top_ft\": 3500, \"crp\": { \"north\": \"35°18.000'N 035°57.475'E\" } } }");
            Airfield.OwnChart = OwnChart(ownF);
            var rw = new[] { ("09", 0.0, 22735.7, 5935.4, 2000.0) };
            var (sy, bat) = (Airfield.FromDcs("Banias", 22735.7, 5935.4, 8, rw).ApplyChart(), Airfield.FromDcs("Batumi", 0, 0, 10, rw).ApplyChart());
            if (!sy.Charted || sy.CtrTopFt != 3500 || Math.Abs(sy.CtrNm - 4.8) > 0.1 || bat.Charted)
                throw new Exception($"charts.jsonc Syrien: {sy.Charted} {sy.CtrTopFt} {sy.CtrNm:F2} {bat.Charted}");
            Console.WriteLine($"OK   charts.jsonc auf Syrien: Kontrollzone {sy.CtrNm:F1} NM bis {sy.CtrTopFt} ft aus eigenem CRP, Kaukasus-Daten nicht übernommen");
            // #28: "Nellis AFB" = DCS "Nellis", exact name before partial ("Tonopah Test Range" not also "Tonopah"), other maps listed; typo in "via" = faulty file
            var notes = new List<string>();
            var al = ChartAlias(new[] { "Nellis AFB", "Tonopah Test Range", "Buechel AB" }, new[] { "Nellis", "North Las Vegas", "Tonopah", "Tonopah Test Range", "Creech" }, notes);
            File.WriteAllText(ownF, "{ \"Banias\": { \"crp\": { \"n\": [1, 2] }, \"rwy\": { \"09\": { \"entry\": { \"n\": { \"crs\": 90, \"via\": \"inital\" } } } } } }");
            var typo = OwnChart(ownF);
            var de = ChartAlias(new[] { "Buechel AB", "Nörvenich", "Fassberg" }, new[] { "Buchel", "Norvenich", "Faßberg", "Bruggen" }, new());
            if (al.Count != 2 || al.GetValueOrDefault("Nellis") != "Nellis AFB" || al.GetValueOrDefault("Tonopah Test Range") != "Tonopah Test Range" || !notes.Any(x => x.Contains("Buechel AB")) || typo != null
                || de.Count != 3 || de.GetValueOrDefault("Buchel") != "Buechel AB" || de.GetValueOrDefault("Norvenich") != "Nörvenich" || de.GetValueOrDefault("Faßberg") != "Fassberg")
                throw new Exception($"charts.jsonc Namen/Prüfung: {string.Join(", ", al)} | {string.Join(" | ", notes)} | {typo != null} | {string.Join(", ", de)}");
            Console.WriteLine("OK   charts.jsonc: \"Nellis AFB\" = DCS \"Nellis\", \"Buechel AB\" = DCS \"Buchel\", fremde Karten gemeldet, Tippfehler in \"via\" erkannt");
            // Forum (Lt_Jaeger): one route name with a variant per runway ("STRYK": [ {...}, {...} ])
            File.WriteAllText(ownF, """
                { "Banias": { "land_rwy": "27", "dep_rwy": "09", "tailwind_kt": 10, "crp": { "north": [1, 2], "APEX": [3, 4] }, "rwy": { "09": { "entry": { "north": { "via": "overhead" } } }, "27": { "entry": { "APEX": { "via": "initial" } } } },
                  "routes": { "STRYK": [ { "rwy": ["09"], "to": "north", "pts": [ { "fix": "STRYK", "pos": [5, 6], "above": 9500 } ] },
                                         { "rwy": ["27"], "to": "APEX", "pts": [ { "fix": "STRYK", "pos": [5, 6] }, { "fix": "GASS_PEAK", "pos": [7, 8], "above": 8500 } ] } ] } } }
                """);
            Airfield.OwnChart = OwnChart(ownF);
            var bn = Airfield.FromDcs("Banias", 22735.7, 5935.4, 8, rw).ApplyChart();
            var st = bn.Routes.Values.Where(r => r.Name == "STRYK").ToList();
            if (st.Count != 2 || st[0].Rwy[0] != "09" || st[0].To != "north" || st[1].Rwy[0] != "27" || st[1].To != "APEX" || st[1].Pts.Length != 2 || bn.LandRwy != "27" || bn.DepRwy != "09" || bn.TailwindKt != 10)
                throw new Exception($"charts.jsonc Routenvarianten: {string.Join(" | ", st.Select(r => $"{r.Name} {string.Join(",", r.Rwy)} {r.To} {r.Pts.Length}"))} land {bn.LandRwy} dep {bn.DepRwy}");
            // F10 map: zone circle with label, CRPs, route fixes and legs once each (STRYK is in both variants), arrival ends at its CRP; Kutaisi placeholder on another map not drawn
            var dl = DrawLine(new[] { Airfield.Kutaisi(), bn }).Split('|');
            string[] want = { "T;1;1;2;CRP north", "T;1;3;4;APEX", "T;2;5;6;STRYK", "T;2;7;8;GASS PEAK", "L;2;5;6;1;2", "L;2;5;6;7;8", "L;2;7;8;3;4" };
            if (!dl[0].StartsWith("DRAW;C;1;22736;5935;") || !dl[1].EndsWith($";Banias CTR {bn.CtrTopFt:0} ft") || want.Any(w => dl.Count(p => p == w) != 1) || dl.Length != 2 + 4 * 2 + 3)
                throw new Exception($"F10-Zeichnung: {string.Join(" | ", dl)}");
            Console.WriteLine($"OK   F10-Karte: Kontrollzone, CRPs, Route STRYK mit beiden Varianten ohne doppelte Punkte ({dl.Length} Zeichnungen)");
            // Chart editor: its data (airfield as loaded plus the entry as written, no Kutaisi placeholder), and an entry as the page writes it is read
            var cs = JsonSerializer.Serialize(ChartState(new[] { Airfield.Kutaisi(), bn }));
            if (!cs.StartsWith("{\"theatre\":\"Syria\",\"fields\":[{\"name\":\"Banias\",\"key\":\"Banias\",") || !cs.Contains("\"crp\":{\"north\":[1,2],\"APEX\":[3,4]}") || !cs.Contains("\"raw\":{\"land_rwy\":\"27\"") || cs.Contains("Kutaisi"))
                throw new Exception($"Verfahrens-Editor: {cs}");
            File.WriteAllText(ownF, """
                { "Banias": { "crp": { "TEST": [1, 2] }, "rwy": { "09": { "entry": { "TEST": { "via": "initial" } }, "exit": { "TEST": {} } } },
                  "routes": { "MINTT": { "rwy": ["09"], "to": "TEST", "pts": [ { "fix": "ALPHA", "pos": [5, 6], "above": 15000 }, { "fix": "BRAVO", "pos": [7, 8] } ] } },
                  "departures": { "FLEX": { "rwy": ["09"], "pts": [ { "fix": "DELTA", "pos": [9, 10], "below": 5000 }, { "fix": "ECHO", "pos": [11, 12], "above": 5000, "below": 7000 } ] },
                                  "MUTE": { "rwy": ["09"], "pts": [ { "fix": "DELTA", "pos": [9, 10], "at": 3000 }, { "fix": "FOXTROT", "pos": [13, 14], "at": 6000, "silent": true } ] },
                                  "VAR": [ { "rwy": ["09"], "ifr": true, "pts": [ { "fix": "ECHO", "pos": [11, 12] } ] }, { "rwy": ["09"], "ifr": false, "pts": [ { "fix": "DELTA", "pos": [9, 10] } ] }, { "rwy": ["09"], "pts": [ { "fix": "ALPHA", "pos": [5, 6] } ] } ],
                                  "LONG": { "rwy": ["09"], "after": "flex", "pts": [ { "fix": "GOLF", "pos": [15, 16] } ] },
                                  "LEGS": { "rwy": ["09"], "pts": [ { "hdg": 90, "until": 5800 }, { "hdg": 240, "turn": "left", "untilNm": 12 }, { "fix": "ECHO", "pos": [11, 12] } ] } } } }
                """);   // forum Lt_Jaeger 2026-12-01: "ifr" per variant
            Airfield.OwnChart = OwnChart(ownF);
            var ed = Airfield.FromDcs("Banias", 22735.7, 5935.4, 8, rw).ApplyChart();
            if (Airfield.OwnChart == null || ed.Entry["09"][0] != ("TEST", "initial", null) || ed.Exit["09"][0] != "TEST" || ed.Routes["MINTT"].Pts.Length != 2 || ed.Routes["MINTT"].Pts[0].Cross != "at or above" || ed.Departures["FLEX"].Pts[0].Ft != 5000)
                throw new Exception("Verfahrens-Editor: Eintrag der Seite wird nicht gelesen");
            if (ed.Departures["VAR"].Ifr != true || ed.Departures["VAR#1"].Ifr != false || ed.Departures["VAR#2"].Ifr != null || ed.Departures["FLEX"].Ifr != null)
                throw new Exception("charts.jsonc: \"ifr\" der Abflugvariante nicht gelesen");
            // #73 (LtJaeger): "after": the points of an earlier departure come first, then the own ones
            if (!ed.Departures["LONG"].Pts.Select(q => q.Fix).SequenceEqual(new[] { "DELTA", "ECHO", "GOLF" }))
                throw new Exception("charts.jsonc: \"after\": " + string.Join(",", ed.Departures["LONG"].Pts.Select(q => q.Fix)));
            // #31 (LtJaeger): "above" + "below" on one fix = between: parsed, spoken, kneeboard row
            var bt = ed.Departures["FLEX"];
            if (bt.Pts[1] != ("ECHO", 11.0, 12.0, 5000.0, "between", 7000.0) || !Tower.CrossTxt(bt).EndsWith("Echo between 5000 and 7000") || !Kneeboard.RouteLines(new[] { ed }).Any(l => l.Contains("ECHO 5000-7000")))
                throw new Exception("Hoehe between: " + Tower.CrossTxt(bt));
            // #57 (LtJaeger): "silent": true = flown, not spoken; the name gets a "_" prefix, the kneeboard lists it without
            var mu = ed.Departures["MUTE"];
            if (mu.Pts[1].Fix != "_FOXTROT" || Tower.CrossTxt(mu) != "Delta at 3000" || !Kneeboard.RouteLines(new[] { ed }).Any(l => l.Contains("FOXTROT 6000")) || Kneeboard.RouteLines(new[] { ed }).Any(l => l.Contains("_FOXTROT")))
                throw new Exception($"silent: {mu.Pts[1].Fix} / {Tower.CrossTxt(mu)}");
            // #73 (LtJaeger): heading legs { "hdg", "until" | "untilNm", "turn" }: silent leg point 30 NM out on that (true = magnetic + variation) heading, from the field, then from the leg before
            var lg = ed.Departures["LEGS"].Pts;
            double legB = (90 + ed.MagVar) * Math.PI / 180, legD = Math.Sqrt(Math.Pow(lg[0].X - ed.X, 2) + Math.Pow(lg[0].Z - ed.Z, 2));
            if (lg.Length != 3 || lg[0].Fix != "_HDG 90" || lg[0].Cross != "hdg" || lg[0].Ft != 5800 || lg[1].Fix != "_HDG 240 left" || lg[1].Ft2 != 12 || lg[2].Fix != "ECHO" || Math.Abs(legD - 30 * 1852) > 1
                || Math.Abs(lg[0].X - ed.X - 30 * 1852 * Math.Cos(legB)) > 1 || Tower.CrossTxt(ed.Departures["LEGS"]) != "")
                throw new Exception($"hdg-Strecke: {string.Join(" | ", lg)}");
            // #73: F10 map: a heading leg is a 5 NM stub on its heading, labelled, the line goes on from the stub end (no 30 NM line)
            {
                string Nn(double v) => v.ToString("0", CultureInfo.InvariantCulture);
                var (s1x, s1z) = (ed.X + 5 * 1852 * Math.Cos(legB), ed.Z + 5 * 1852 * Math.Sin(legB));
                double legB2 = (240 + ed.MagVar) * Math.PI / 180;
                var (s2x, s2z) = (s1x + 5 * 1852 * Math.Cos(legB2), s1z + 5 * 1852 * Math.Sin(legB2));
                var dd = DrawLine(new[] { ed }).Split('|');
                string[] wl = { $"T;3;{Nn(s1x)};{Nn(s1z)};HDG 090 until 5800", $"T;3;{Nn(s2x)};{Nn(s2z)};HDG 240 left until 12 NM", $"L;3;{Nn(ed.X)};{Nn(ed.Z)};{Nn(s1x)};{Nn(s1z)}", $"L;3;{Nn(s1x)};{Nn(s1z)};{Nn(s2x)};{Nn(s2z)}", $"L;3;{Nn(s2x)};{Nn(s2z)};11;12" };
                if (wl.Any(w => !dd.Contains(w)) || dd.Any(q => q.Contains(Nn(lg[0].X))))
                    throw new Exception($"F10-Zeichnung hdg-Strecke: {string.Join(" | ", dd.Where(q => q.Contains("HDG") || q.StartsWith("L;3")))}");
            }
            File.WriteAllText(ownF, """{ "Banias": { "crp": { "TEST": [1, 2] }, "rwy": { "09": { "entry": { "TEST": { "via": "initial" } }, "exit": { "TEST": {} } } }, "departures": { "FLEX": { "rwy": ["09"], "pts": [ { "hdg": 90 } ] } } } }""");
            if (OwnChart(ownF) != null) throw new Exception("hdg-Strecke ohne until nicht erkannt");
            File.WriteAllText(ownF, """{ "Banias": { "crp": { "TEST": [1, 2] }, "rwy": { "09": { "entry": { "TEST": { "via": "initial" } }, "exit": { "TEST": {} } } }, "departures": { "FLEX": { "rwy": ["09"], "pts": [ { "fix": "ECHO", "pos": [11, 12], "above": 7000, "below": 5000 } ] } } } }""");
            if (OwnChart(ownF) != null) throw new Exception("Hoehe between: above > below nicht erkannt");   // OwnChart reports format errors and drops the file
            Console.WriteLine("OK   Verfahrens-Editor: Platzdaten als JSON mit dem Eintrag wie geschrieben, Eintrag der Seite (Punkt, An- und Abflugroute) wird gelesen");
            File.WriteAllText(ownF, """{ "Banias": { "land_rwy": "28" } }""");
            Airfield.OwnChart = OwnChart(ownF);
            try { Airfield.FromDcs("Banias", 22735.7, 5935.4, 8, rw).ApplyChart(); throw new Exception("charts.jsonc: land_rwy 28 auf Banias nicht erkannt"); }
            catch (FormatException fe) when (fe.Message.Contains("\"land_rwy\": \"28\"")) { }
            Console.WriteLine("OK   charts.jsonc: Route STRYK mit je einer Variante für 09 und 27, land_rwy/dep_rwy gelesen, unbekannte Bahn gemeldet");
            // #48 (LtJaeger): land_rwy that is not a runway of the real airfield only fails in Load; the airfield stays (without chart data), the others keep theirs
            File.WriteAllText(ownF, """{ "Banias": { "land_rwy": "99" }, "Damascus": { "ctr_top_ft": 3500 } }""");
            Airfield.OwnChart = OwnChart(ownF);
            var af = ownF + ".txt";
            File.WriteAllText(af, "M;Syria\nA;Banias;22735.7;5935.4;8\nR;09;0;22735.7;5935.4;2000\nA;Damascus;0;0;600\nR;09;0;0;0;2000\n");
            var lf = Airfield.Load(af);
            File.Delete(af);
            if (!lf.Any(x => x.Name == "Banias") || Airfield.ChartFaults.Count != 1 || Airfield.ChartFaults[0].Name != "Banias" || lf.First(x => x.Name == "Damascus").CtrTopFt != 3500)
                throw new Exception($"charts.jsonc fehlerhafter Eintrag beim Laden: {lf.Count} {string.Join(" | ", Airfield.ChartFaults)}");
            Console.WriteLine("OK   charts.jsonc: Bahn aus land_rwy gibt es nicht - Platz bleibt ohne Verfahren, Fehler gemerkt, anderer Platz behält seinen Eintrag");
        }
        finally { (Airfield.OwnChart, Airfield.Theatre) = (null, th); File.Delete(ownF); }
    }

    /// Radio: confidence from Whisper JSON, priorities, "stand by" only on an occupied frequency (AI radio does not count).
    static void FunkTest()
    {
        var js = """{"transcription":[{"tokens":[{"text":"[_BEG_]","p":0.9},{"text":" bottom","p":0.07},{"text":"y","p":0.86},{"text":" approach","p":0.98},{"text":",","p":0.1}]}]}""";
        double c = Confidence(js);   // "bottomy" = weakest token 0.07, "approach" 0.98, comma does not count
        if (Math.Abs(c - 0.525) > 0.001) throw new Exception($"Sicherheit {c}");
        if (PrioOf(new Tx("Enfield one one, go around, I say again, go around", "Tower", "", 0)) != 0 || PrioOf(new Tx("cleared to land", "Tower", "", 0, Prio: 2)) != 2 ||
            new[] { "runway two five, wind calm, cleared to land, emergency services standing by", "check wheels down!", "low altitude alert, check your altitude immediately", "hold position!" }   // A24: safety warnings
                .Any(s => PrioOf(new Tx("Enfield one one, " + s, "Tower", "", 0)) != 0))
            throw new Exception("Prioritäten");
        // LK16: rank on the frequency – defending > fox/pitbull/splash > threat/leaker > commit > picture > AI chatter; a long picture no longer holds up pitbull (AI radio prio 2)
        Tx Fl(string s, int pr) => new(s, "Flight", "Ford one one", 0, true, Prio: pr);
        Tx Aw(string s, int pr = 1) => new(s, "AWACS", "Overlord", 1, Prio: pr);
        var picLk = Aw("Enfield one one, Overlord, picture, 2 groups azimuth 10. East group, bullseye 040, 60, 26 thousand, track west, hostile, two contacts, Flanker.");
        var rk = new[] { Fl("Ford one one, launch north, defending.", 0), Fl("Ford one one, fox three, north group.", 1), Fl("Ford one one, pitbull.", 2), Fl("Ford one one, splash one.", 1),
                         Aw("Enfield one one, Overlord, threat, north group BRAA three five four, 20, 20 thousand, hot."), Aw("Overlord, leaker, north group, bullseye zero four zero, 20, 15 thousand, track east, hostile."),
                         Aw("Ford one, Overlord, commit west group, BRAA two nine zero, 35, 25 thousand, hot.", 2), picLk, Aw("Overlord, new group, bullseye zero three zero, 45, 20 thousand, track south, hostile, single."),
                         Fl("Overlord, Ford one, on station, angels 25.", 2), Fl("Ford one one, joker.", 2), Fl("Ford one, committing.", 2) }.Select(RankOf).ToArray();
        if (!rk.SequenceEqual(new[] { 0, 1, 1, 1, 2, 2, 3, 4, 4, 4, 4, 3 }) || new[] { picLk, Fl("Ford one one, pitbull.", 2) }.MinBy(RankOf)!.Role != "Flight"
            || AwacsRow("Enfield one one, Overlord, north group merged.") is not { Fresh: true } || AwacsRow("Overlord, furball, bullseye three five four, 20.") is not { Fresh: true })
            throw new Exception("LK16 Rang: " + string.Join(",", rk));
        Item Ld3(int r) => new("", "", () => { }, Clock, 0, 1, 1, 45, 0, r);   // LD3: after fox/defending rank 3/4 wait, urgent (≤ 2) does not
        HotUntil.Clear(); HotOn(251.5);   // earlier tests (player fox) may have left a window open
        bool hot3 = Hot(251.5, new[] { Ld3(3), Ld3(4) }), hot2 = Hot(251.5, new[] { Ld3(4), Ld3(2) }), hotTw = Hot(265, new[] { Ld3(3) });   // F3: fox on the AWACS frequency does not hold up the tower
        HotOn(0); bool hotAll = Hot(265, new[] { Ld3(3) });   // frequency unknown (menu): all frequencies
        HotUntil.Clear();
        if (!hot3 || hot2 || hotTw || !hotAll || Hot(251.5, new[] { Ld3(3) })) throw new Exception($"LD3/F3 Funkpause je Frequenz: {hot3} {hot2} {hotTw} {hotAll}");
        // F3 (#85): several synth workers, per frequency one at a time; a tower reply does not wait for a running AWACS synthesis
        Tx Fq(string st, string role, double f, int pr = 1) => new($"{st} call", role, st, 0, Prio: pr, Freqs: new[] { f });
        var awP = Fq("Overlord", "AWACS", 251.5, 2); var awP2 = Fq("Overlord", "AWACS", 251.5, 2); var twR = Fq("Kutaisi Tower", "Tower", 265); var twR2 = Fq("Kutaisi Tower", "Tower", 265);
        var pf1 = PickFree(new() { awP2, twR }, new HashSet<double> { 251.5 });   // worker 1 synthesizes the picture: worker 2 takes the tower
        var pf2 = PickFree(new() { twR2, awP }, new HashSet<double> { 265 });     // tower busy: its next call waits (order), the picture goes
        var pf3 = PickFree(new() { twR2, awP }, new HashSet<double> { 265, 251.5 });
        var pf4 = PickFree(new() { Fq("Kutaisi Tower", "Tower", 265), Fq("Kutaisi Tower", "Ground", 264), awP }, new HashSet<double> { 265 });   // same station waits behind its busy call
        var pf5 = PickFree(new() { awP, awP2, twR }, new HashSet<double>());   // nothing busy: the reply first, as with one worker
        if (pf1 != twR || pf2 != awP || pf3 != null || pf4 != awP || pf5 != twR || SynthKey(twR) != 265)
            throw new Exception($"F3 Synth-Worker: {pf1?.Station} {pf2?.Station} {pf3?.Station} {pf4?.Station}/{pf4?.Role} {pf5?.Station}");
        // A19: LSO calls to players prio 0 (no "stand by"), valid 2 s or wave off/bolter 4 s; AI radio from Paddles stays prio 2, Marshal normal
        var lsoP = new Pilot { Unit = "LSO1", Gid = 7 };
        Tx Lx(string st, string text) => OpsTx(lsoP, new Ops.Call("Carrier", st, text, 127.5));
        var lsoQ = new List<Tx> { Lx("Paddles", "Power.") };
        AddStandby(lsoP, lsoQ);
        if (PrioOf(Lx("Paddles", "Power.")) != 0 || Lx("Paddles", "Power.").MaxAge != 2 || Lx("Paddles", "Wave off, wave off.").MaxAge != 4 || Lx("Paddles", "Bolter, bolter, bolter.").MaxAge != 4
            || Lx("Paddles", "Roger ball.").MaxAge < 5 || Lx("Paddles", "Enfield one one, call the ball.").MaxAge < 5   // Acknowledgement/prompt: do not discard behind the own ball call (pilot voice)
            || PrioOf(new Tx("Roger ball.", "Carrier", "Paddles", 0, Prio: 2)) != 2 || PrioOf(Lx("Marshal", "Enfield one one, Marshal, roger.")) != 1 || Lx("Marshal", "x").MaxAge != 0 || lsoQ[0].Standby != null)
            throw new Exception("A19: LSO-Prio/MaxAge");
        lock (TowerLock)   // A26: unknown SRS sender -> player via the spoken callsign
        {
            Pilots["t1"] = new Pilot { Callsign = "Enfield 1-1" }; Pilots["t2"] = new Pilot { Callsign = "Colt 2-1", SlotCallsign = "Uzi 3-1" };
            var a = ByCallsign("Enfeld 1-1, request taxi"); var b = ByCallsign("Kutaisi Tower, Uzi 3-1, inbound"); var n = ByCallsign("Station, say again");
            var g = ByCallsign("Enfield 1-1, Magic, BRAA 270/30, 20 thousand, hostile");   // Addressee, not sender
            Fields.Add(new Airfield { Name = "Kutaisi" }); var k = ByCallsign("Enfield one one, Kutaisi Tower, cleared to land"); Fields.RemoveAt(Fields.Count - 1);
            Pilots.Remove("t1"); Pilots.Remove("t2");
            if (a?.Callsign != "Enfield 1-1" || b?.Callsign != "Colt 2-1" || n != null || g != null || k != null) throw new Exception($"Rufzeichen -> Spieler (Adressat zählt nicht): {g?.Callsign} {k?.Callsign}");
            // Mission data stalls (6 s, log Dubai 17:00:53 "jetzt Dubai Intl" during rollout): the mission player keeps flying, no solo with a new tower
            var (st0, ses0, sr0, tel0, tt0) = (stateTime, session, sessionRead, Tel, TelTime);
            var me = Pilots["t1"] = new Pilot { Name = "Me", Callsign = "Dagger 1-1", Seen = Clock };
            (stateTime, session, sessionRead, Tel, TelTime) = (Clock.AddSeconds(-6), new[] { "", "Me" }, Clock, new Telemetry(50, 0, 20, 0, 1, 2, 0, 0, 760), Clock);
            var (ap, host) = (ActivePilots(), Host());
            (stateTime, session, sessionRead, Tel, TelTime) = (st0, ses0, sr0, tel0, tt0);
            Pilots.Remove("t1");
            if (ap.Count != 1 || ap[0] != me || host != me || me.Tel?.X != 1) throw new Exception($"Missionsdaten stocken: {ap.FirstOrDefault()?.Unit} statt Missions-Spieler");
            // R358: only one player: a call from an unknown unit is not his (call sign decides, A26), an SRS client without unit is
            var (pb358, st358) = (Pilots.ToList(), stateTime);
            Pilots.Clear(); var one = Pilots["U1"] = new Pilot { Id = 1, Callsign = "Enfield 1-1" }; stateTime = Clock;
            SrsListener.Transmission Sx(uint unit) => new(Array.Empty<short>(), 251, unit, "x");
            var (x99, x0, x1, xf) = (PilotFor(Sx(99)), PilotFor(Sx(0)), PilotFor(Sx(1)), ByCallsign("Kutaisi Tower, Colt 2-1, inbound"));
            // Forum (Killg0re NL, 2026-11-28): MOOSE message from ExternalAudio unit 1000 naming a player is no player call; a unit-0 client is still found by call sign
            Pilots["U2"] = new Pilot { Id = 16780546, Callsign = "Springfield 1-1" };
            var (sc1000, scPilot, sc0) = (IsScriptSender(new(Array.Empty<short>(), 250.4, 1000, "CAS Kabul")), IsScriptSender(new(Array.Empty<short>(), 250.4, 16780546, "Springfield")), IsScriptSender(new(Array.Empty<short>(), 250.4, 0, "Springfield")));
            var byCs = ByCallsign("Springfield 1-1, request taxi");
            Pilots.Clear(); foreach (var kv in pb358) Pilots[kv.Key] = kv.Value; stateTime = st358;
            if (!sc1000 || scPilot || sc0 || byCs?.Callsign != "Springfield 1-1") throw new Exception($"Forum Killg0re: Skript-Sender unit 1000 ignoriert={sc1000}, Spieler={scPilot}, unit 0={sc0}, Rufzeichen={byCs?.Callsign}");
            if (x99 != null || xf != null || x0 != one || x1 != one) throw new Exception($"R358: einziger Spieler nur ohne Unit-ID: {x99?.Callsign} {xf?.Callsign} {x0?.Callsign} {x1?.Callsign}");
        }
        var ch = Channels[999] = new Chan();   // without sender thread
        ch.FreeAt = Clock.AddSeconds(30);   // running call does not count (A86)
        double running = Backlog(999);
        ch.Q.Add(new Item("", "", () => { }, Clock, 0, 2, 8, 45));
        double ai = Backlog(999);
        ch.Q.Add(new Item("", "", () => { }, Clock, 0, 1, 8, 45));
        double busy = Backlog(999);
        Channels.TryRemove(999, out _);
        if (running != 0 || ai != 0 || busy < StandbySec) throw new Exception($"Wartezeit {running} / {ai} / {busy}");
        // A86: "stand by" at the first Tx, only before a normal reply, with the callsign of the reply (flight), otherwise that of the player
        var sp = new Pilot { Callsign = "Enfield 1-2" };
        var rep = new Tx("Enfield one one flight, runway two five, cleared for takeoff.", "Tower", "Kutaisi Tower", 0, Freqs: new[] { 998.0, 997.0 });
        var withCall = new List<Tx> { new("Kutaisi Tower, Enfield one two, ready.", "Tower", "Enfield 1-2", 0, true, Prio: 0), rep };
        var onlyRep = new List<Tx> { rep };
        var urgent = new List<Tx> { rep with { Text = "Enfield one one, roger, go around." } };
        var mayday = new List<Tx> { rep with { Text = "Enfield one one, roger mayday, emergency services are on the way." } };
        var atis = new List<Tx> { rep with { Text = "Kutaisi information Alpha, wind calm." } };
        var infoOnly = new List<Tx> { new("Hinweis", "Info", "", 0) };
        var emgNoWord = new List<Tx> { rep with { Text = "Enfield one one, Kutaisi Approach, roger, all traffic is holding.", Prio = 0 } };   // R359: Request marks emergency replies Prio 0
        foreach (var l in new[] { withCall, onlyRep, urgent, mayday, atis, infoOnly, emgNoWord }) AddStandby(sp, l);
        if (withCall[0].Standby is not { Text: "Enfield one one flight, stand by.", Prio: 0 } sb || FreqOf(sb) != 998 || withCall[1].Standby != null
            || onlyRep[0].Standby?.Text != "Enfield one one flight, stand by."
            || urgent[0].Standby != null || mayday[0].Standby != null || emgNoWord[0].Standby != null || RankOf(emgNoWord[0]) != 0 || RankOf(rep) != 3
            || atis[0].Standby?.Text != "Enfield one two, stand by." || infoOnly[0].Standby != null)
            throw new Exception("stand by: Rufzeichen/Reihenfolge/dringend");
        // Issue #49 (log 2026-11-30): AI aspect update (prio 2) comes after a player's AWACS answer/"stand by" (rank 3), one key per flight; player-addressed call is no aspect update
        var asp = new Tx("Springfield one, Focus, single group, flank north.", "AWACS", "Focus", 0, Prio: 2, MaxAge: 5);
        var awAns = new Tx("Chevy three one, Focus, stand by.", "AWACS", "Focus", 7);
        if (RankOf(asp) <= RankOf(awAns) || AspectKey(asp) != "aspect:Springfield one" || AspectKey(awAns) != null || AspectKey(asp with { Text = "Springfield one, Focus, north group, hot." }) != "aspect:Springfield one")
            throw new Exception($"AWACS aspect: Rang {RankOf(asp)} vs Antwort {RankOf(awAns)}, Key {AspectKey(asp)}");
        string mig = "\"AWACS\": \"en_US-joe-medium@1.1|en_US-ljspeech-medium\", \"Carrier\": \"en_US-ryan-medium@0.97|en_US-joe-medium@1.02\", \"SpeechRate\": 1.0,", own = "\"AWACS\": \"en_US-joe-medium@0.9\", \"SpeechRate\": 1.1,", own2 = own;   // 1.1 = pace from the settings, stays
        foreach (var (o, n) in ConfigMigrations) { mig = mig.Replace(o, n); own2 = own2.Replace(o, n); }
        if (mig != "\"AWACS\": \"en_GB-alan-medium|en_US-ljspeech-medium\", \"Carrier\": \"en_US-ryan-medium@0.97|en_GB-alan-medium@1.02\", \"SpeechRate\": 0.85," || own2 != own || PickVoice("en_GB-gibtsnicht-medium", "X") != "en_US-ryan-medium"
            || Enumerable.Range(0, 64).Any(i => AiVoiceFor("Viper " + i).StartsWith("en_GB-alan")))
            throw new Exception($"AWACS-Stimme: Migration {mig} / eigener Wert {own2} / fehlendes Modell / KI-Pilot mit alan");
        var (keepVoices, keepUnits) = (aiVoices, Flights.Units);   // KF71: one voice per AI flight
        aiVoices = AiPool(_ => true); aiSlot.Clear();
        Flights.Unit fu(string n, string g, string cs) => new(n, g, "FA-18C_hornet", cs, 2, 0, 0, 6000, true, 0.8, 251, new[] { 0, 0, 0, 0, 0 });
        Flights.Units = new[] { fu("a1", "A", "Enfield11"), fu("a2", "A", "Enfield12"), fu("b1", "B", "Uzi11"), fu("c1", "C", "Ford11") }.ToDictionary(x => x.Name);
        string va1 = AiVoiceFor("a1"), va2 = AiVoiceFor("a2"), vb1 = AiVoiceFor("b1"), vc1 = AiVoiceFor("c1");
        if (aiVoices.Length < 2 || va1 == vb1 || va1 == va2 || va1 != AiVoiceFor("a1") || vb1 != AiVoiceFor("b1") || (aiVoices.Length > 2 && new[] { va1, vb1, vc1 }.Distinct().Count() < 3)
            || new[] { va1, va2, vb1, vc1 }.Any(v => v.Contains('@') || v.StartsWith("en_GB-alan")) || aiVoices[0] == Cfg.PilotVoice.Split('@')[0])
            throw new Exception($"KI-Stimmen je Flight: {string.Join(", ", aiVoices)} / {va1} {va2} {vb1} {vc1}");
        var inst = new[] { "a", "b", "joe" };   // "random": all installed without the pilot's voice, pitch kept; unknown models drop out; settings window writes voices back as they were
        if (string.Join(",", VoicePool("random@0.9", inst, "joe")) != "a@0.9,b@0.9" || string.Join(",", VoicePool("b|x|random", inst, "")) != "b,a,b,joe" || VoicePool("x", inst, "")[0] != "en_US-ryan-medium"
            || new Config().Voices.Values.Append("random").Append("a@1.1|b@0.9").Any(v => Settings.VoiceText(Settings.VoiceParts(v)) != v))
            throw new Exception("Stimmen: random / Hin- und Rueckweg");
        {   // A6: every ground radar station has its own voice, fixed per name; before 1970 its calls get the tube radio filter, an AWACS in the air and the pilot do not
            var (keepInst, keepSt, keepYear) = (installed, Ops.Stations, Ops.Year);
            try
            {
                installed = new[] { "en_x1", "en_x2", "en_x3" };
                Ops.Stations = new() { [2] = new() { new("EWR-1", "FPS-117", 0, 0, true, 0, new()) { Name = "Magic" }, new("EWR-2", "FPS-117", 0, 0, true, 0, new()) { Name = "Moscow" } } };
                string vm = GciVoice("Magic"), vo = GciVoice("Moscow");
                var station = new Tx("Enfield one one, Magic, radar contact.", "AWACS", "Magic", 7);
                Ops.Year = 1962; bool old = StationTx(station) && Ops.Early, oldAwacs = StationTx(station with { Station = "Overlord" }) || StationTx(station with { Pilot = true });
                Ops.Year = 1991; bool modern = StationTx(station) && Ops.Early;
                if (vm == vo || vm != GciVoice("Magic") || vo != GciVoice("Moscow") || !installed.Contains(vm.Split('@')[0]) || !old || oldAwacs || modern)
                    throw new Exception($"A6 Stationsstimme/Ära: {vm} {vo} | alt {old} Overlord/Pilot {oldAwacs} | 1991 {modern}");
            }
            finally { (installed, Ops.Stations, Ops.Year) = (keepInst, keepSt, keepYear); }
            Console.WriteLine("OK   A6: Stimme je Bodenstation (zwei Stationen, zwei Stimmen, fest), Röhrenfunk nur vor 1970 und nur für Stationen");
        }
        (aiVoices, Flights.Units) = (keepVoices, keepUnits); aiSlot.Clear();
        var keepPilot = Cfg.PilotVoice; Cfg.PilotVoice = "";   // oz555 (0.23.21): PilotVoice "" gave "@0.92" -> piper crashed, AI flight calls silent
        try
        {
            string e1 = PilotVoiceFor("Texaco11"), e2 = PilotVoiceFor("Viper21"), e3 = AiPool(_ => false)[0];
            if (e1.Split('@')[0] == "" || e2.Split('@')[0] == "" || e3 == "" || SafeVoice("@0.92") != "en_US-joe-medium@0.92" || SafeVoice("") != "en_US-joe-medium" || SafeVoice("en_US-ryan-medium@1.04") != "en_US-ryan-medium@1.04")
                throw new Exception($"Stimme leer: Pilot '{e1}' '{e2}', KI-Pool '{e3}'");
        }
        finally { Cfg.PilotVoice = keepPilot; }
        Tx ki(string t, string role = "Tower", int prio = 2) => new(t, role, "Kutaisi Tower", 0, Prio: prio);   // A134: display duration in the .out line
        int d1 = ShowSec(ki("Enfield one one, cleared to land."), ""), d2 = ShowSec(ki(new string('x', 100)), ""), d3 = ShowSec(ki(new string('x', 52), "Flight", 1), ""),
            d4 = ShowSec(ki("Enfield one one, roger.", "Tower", 1), "Kutaisi Tower (265.0): "), d5 = ShowSec(ki(new string('x', 400), "Tower", 1), "");
        if (d1 != 6 || d2 != 8 || d3 != 7 || d4 != 20 || d5 != 50) throw new Exception($"Anzeigedauer {d1} {d2} {d3} {d4} {d5}");
        Console.WriteLine($"OK   Funk: Sicherheit {c:0.00}, go around dringend, LSO-Calls Prio 0 ohne stand by (2/4 s), KI-Funk und laufender Spruch zählen nicht, Antwort hinter 8 s Spruch -> stand by (Rufzeichen der Antwort, nicht vor dringender/Notfall-Antwort), AWACS-Stimme alan (kein KI-Pilot), KI-Stimme je Flight (Lead fest, Flügelmann anders, ohne Tonhöhe)");
        var model = Path.Combine(Root, "models", "en_US-ryan-medium.onnx");
        if (!File.Exists(model)) { Console.WriteLine("--   Piper: Stimme fehlt"); return; }
        var wav = Path.Combine(Path.GetTempPath(), "DcsTheatreControl-piper.wav");
        var sw = Stopwatch.StartNew();
        bool ok = PiperWarm(model, "1", "0.2", "radio check", wav) && PiperWarm(model, "1", "0.2", "Enfield one one, Kutaisi Tower, cleared for takeoff.", wav);
        if (!ok || new FileInfo(wav).Length < 20000 || Pipers.Count != 1) throw new Exception("Piper warm");
        Console.WriteLine($"OK   Piper warm: 2 Sprüche, ein Prozess, {sw.ElapsedMilliseconds} ms");
        // Synth cache: the same short phrase (LSO) the second time without Piper/ffmpeg
        Directory.CreateDirectory(Path.Combine(Root, "tmp"));
        string m1 = Path.Combine(Root, "tmp", "cachetest1.mp3"), m2 = Path.Combine(Root, "tmp", "cachetest2.mp3");
        sw.Restart(); double s1 = Synth("Roger ball.", "en_US-ryan-medium", m1); long t1 = sw.ElapsedMilliseconds;
        sw.Restart(); double s2 = Synth("Roger ball.", "en_US-ryan-medium", m2); long t2 = sw.ElapsedMilliseconds;
        if (!File.Exists(m2) || new FileInfo(m2).Length != new FileInfo(m1).Length || s1 != s2 || t2 > 100) throw new Exception($"Synth-Cache {t1}/{t2} ms");
        Console.WriteLine($"OK   Synth-Cache: \"Roger ball.\" {t1} ms, danach {t2} ms");
        File.Delete(wav);
    }

    /// F2 (#81): call not understood -> LLM picks a wheel entry, the reply is that of the entry; no pick / off -> "say again" as before.
    static void LlmRequestTest()
    {
        var (fs0, log0, all0, on0, ask0, sync0) = (Fields, SimLog, Tower.All, Cfg.LlmFallback, LlmFallback.Asker, LlmFallback.Sync);
        var kut = Airfield.Kutaisi();
        List<Tx> Take() { var l = new List<Tx>(); while (SayQueue.TryTake(out var t)) l.Add(t); return l; }
        int asked = 0; string? answer = null; string sys = "";
        try
        {
            (SimLog, Fields) = (new(), new() { kut });
            Tower.All = Fields;
            Take();
            (LlmFallback.Sync, LlmFallback.Asker) = (true, (s, u) => { asked++; sys = s; var m = Regex.Match(s, @"(\d+)\. request startup \(Ground\)"); return answer == null ? null : answer.Replace("N", m.Groups[1].Value); });
            Pilot P(string unit) => new() { Unit = unit, Callsign = "Enfield 1-1", Gid = 3, Coalition = 2, Tel = new Telemetry(kut.Elev, 0, 0, 0, kut.X + 300, kut.Z + 300, 0, 0, 0) };
            const string call = "Kutaisi Ground, Enfield 1-1, flibber wobble bogidobe";
            Cfg.LlmFallback = false;
            var p0 = P("L0"); Request(p0, call, "T", false); var off = Take().Where(t => t.Role != "Info").ToList();
            Cfg.LlmFallback = true; answer = "{\"entry\": N, \"confidence\": 0.9}";
            var p1 = P("L1"); Request(p1, call, "T", false); var hit = Take().Where(t => t.Role != "Info").ToList();
            answer = null;
            var p2 = P("L2"); Request(p2, call, "T", false); var none = Take().Where(t => t.Role != "Info").ToList();
            Request(P("L3"), "Kutaisi Ground, Enfield 1-1, request startup", "T", false); Take();   // understood: not asked
            var w = new Pilot { Unit = "L4" }; Request(w, "Ground: request startup", "RAD", true); Take();   // wheel: never asked
            bool SayAgain(List<Tx> l) => l.Count == 1 && l[0].Text.EndsWith(", say again.");
            if (!SayAgain(off) || hit.Count == 0 || hit.Any(t => t.Pilot || t.Text.EndsWith("say again.")) || hit[0].Role != "Ground" || !SayAgain(none) || asked != 2 || !sys.Contains("request startup (Ground)") || sys.Contains("(Range)"))
                throw new Exception($"F2 LLM im Ablauf: aus {string.Join(" | ", off.Select(t => t.Text))} / Treffer {string.Join(" | ", hit.Select(t => $"{t.Role} {t.Pilot}: {t.Text}"))} / keine {string.Join(" | ", none.Select(t => t.Text))} / gefragt {asked}");
            Console.WriteLine($"OK   F2 LLM-Fallback im Ablauf: aus = say again, Zuordnung -> Antwort wie vom Funkrad ohne Pilotenstimme ({hit[0].Text}), keine Zuordnung = say again, verstandener Ruf und Funkrad fragen nicht");
        }
        finally { (Fields, SimLog, Tower.All, Cfg.LlmFallback, LlmFallback.Asker, LlmFallback.Sync) = (fs0, log0, all0, on0, ask0, sync0); }
    }

    /// Self-test N1/A133: hostile airfield without air traffic control (select airfield, pick, switch, call, clearance, all red, capture via W line), controllers transmit with the side of the airfield.
    static void SideTest()
    {
        var (fs0, log0, all0) = (Fields, SimLog, Tower.All);
        var kut = Airfield.Kutaisi();
        Airfield Fs(string name, double nm, int side) { var a = Airfield.FromDcs(name, kut.X + nm * NM, kut.Z, 20, new[] { ("13", 0.0, kut.X + nm * NM, kut.Z, 2500.0) }); a.Side = side; return a; }
        var (red, blue, neu) = (Fs("Maykop", 5, 1), Fs("Krymsk", 30, 2), Fs("Senaki", 60, 0));
        List<Tx> Take() { var l = new List<Tx>(); while (SayQueue.TryTake(out var t)) l.Add(t); return l; }
        try
        {
            (SimLog, Fields) = (new(), new() { red, blue, neu });
            Tower.All = Fields;
            Take();
            var p = new Pilot { Unit = "S1", Callsign = "Enfield 1-1", Gid = 3, Tel = new Telemetry(2000, 1500, 150, 0, kut.X, kut.Z, 0, 0, 0) };
            var (np, pick) = (string.Join(",", NearPlaces(p.Tel, 2)), Pick(p, null)?.F.Name);
            Request(p, "switch Maykop", "RAD", true);
            Request(p, "Maykop Approach, Enfield 1-1, inbound for landing", "T", false);   // second attempt: no second notice, no reply
            var hint = Take();
            var pg = new Pilot { Unit = "S2", Callsign = "Enfield 1-2", Gid = 4, Tel = new Telemetry(blue.Elev, 0, 0, 0, blue.X, blue.Z, 0, 0, 0) };
            Request(pg, "Krymsk Ground, Enfield 1-2, request IFR clearance to Maykop", "T", false);
            var clr = Take().Where(t => t.Role != "Info").ToList();
            var rp = new Pilot { Unit = "S3", Callsign = "Dodge 1-1", Gid = 5, Coalition = 1, Tel = p.Tel };
            Request(rp, "Maykop Tower, Dodge 1-1, radio check", "T", false);
            var rt = Take().Where(t => t.Role != "Info").ToList();
            pg.Active = TowerFor(pg, blue);
            FieldSide("Krymsk", 1);   // captured (W line): side new, tower stays, only Senaki left
            var (conq, pickC) = (blue.Side == 1 && pg.Towers.ContainsKey("Krymsk") && pg.Active != null, Pick(pg, null)?.F.Name);
            Fields = new() { red, blue };   // all red: no airfield, no crash
            Request(p, "Tower: radio check", "RAD", true);
            var none = Take();
            if (np != "Krymsk,Senaki" || pick != "Krymsk" || p.Pinned != null || hint.Count != 1 || hint[0].Role != "Info" || !hint[0].Text.Contains("Maykop") || !hint[0].Text.Contains("Krymsk") || !hint[0].Text.Contains("/30 NM")
                || clr.Count == 0 || !clr[^1].Text.EndsWith("unable clearance to Maykop, say alternate destination.") || clr.Any(t => t.Side != 2)
                || rt.Count == 0 || rt.Any(t => t.Side != 1) || !conq || pickC != "Senaki" || none.Count != 1 || none[0].Role != "Info")
                throw new Exception($"Koalition: {np} / {pick} / {p.Pinned?.F.Name} / {string.Join(" | ", hint.Select(t => t.Text))} / {string.Join(" | ", clr.Select(t => $"{t.Side}:{t.Text}"))} / " +
                                    $"{string.Join(" | ", rt.Select(t => $"{t.Side}:{t.Text}"))} / {conq} {pickC} / {string.Join(" | ", none.Select(t => t.Text))}");
            Console.WriteLine($"OK   Koalition (N1/A133): Platz wählen {np}, Pick Krymsk statt Maykop, switch/Ruf Maykop nur ein Hinweis ({hint[0].Text}), Clearance nach Maykop \"unable\", roter Lotse sendet als Rot, Eroberung per W-Zeile, alle rot ohne Absturz");
            // R356: text "to all" only for the coalition that hears the audio: blue Gid 3 and red Gid 4 both on Guard and 251.0
            var (pb356, srs356) = (Pilots.ToList(), Srs);
            try
            {
                Pilots.Clear();
                (Pilots["B"], Pilots["R"]) = (new Pilot { Unit = "B", Gid = 3, Id = 9, Coalition = 2 }, new Pilot { Unit = "R", Gid = 4, Id = 8, Coalition = 1 });
                Srs = null;
                var noSrs = string.Join(",", ShowTo(0, 251.0, 0, 2));   // without SRS: gid 0, Show -> coalition text
                Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
                string Cl(int unit) => $$$"""{"ClientGuid":"g{{{unit}}}","Name":"x{{{unit}}}","RadioInfo":{"unitId":{{{unit}}},"radios":[{"freq":243000000},{"freq":251000000}]}}""";
                Srs.OnServerMessage($$$"""{"MsgType":1,"Clients":[{{{Cl(9)}}},{{{Cl(8)}}}]}""");
                var (gRed, aBlue, all, own) = (string.Join(",", ShowTo(0, Flights.Guard, Flights.GuardVhf, 1)), string.Join(",", ShowTo(0, 251.0, 0, 2)),
                                               string.Join(",", ShowTo(0, 251.0, 0).OrderBy(g => g)), string.Join(",", ShowTo(3, Flights.Guard, Flights.GuardVhf, 1)));
                if (noSrs != "0" || gRed != "4" || aBlue != "3" || all != "3,4" || own != "3")
                    throw new Exception($"R356 Text nach Koalition: ohne SRS {noSrs}, rote Mayday auf Guard {gRed}, blaue AWACS-Zeile {aBlue}, ohne Seite {all}, an die eigene Gruppe {own}");
                Console.WriteLine("OK   R356: Text an alle nur für die Koalition (rote Mayday auf Guard nur Gid 4, blaue AWACS-Zeile nicht an Rot, ohne SRS Koalitionstext)");
            }
            finally { Srs = srs356; Pilots.Clear(); foreach (var kv in pb356) Pilots[kv.Key] = kv.Value; }
        }
        finally { (SimLog, Fields, Tower.All) = (log0, fs0, all0); Take(); }
    }

    /// Self-test forum request AirfieldFrequencies: config.jsonc (name tolerant, number or list), invalid ignored, airfield and controller by called frequency,
    /// Ground replies on its frequency, ATIS names the own tower, unchanged without an entry. Handovers (Tower, Departure): Tower.SelfTest.
    static void FreqTest()
    {
        var (fs0, log0, all0) = (Fields, SimLog, Tower.All);
        var kut = Airfield.Kutaisi();
        Airfield Fs(string name, double nm, double uhf, double vhf) { var a = Airfield.FromDcs(name, kut.X + nm * NM, kut.Z, 570, new[] { ("21", 0.0, kut.X + nm * NM, kut.Z, 3000.0) }); (a.Uhf, a.Vhf) = (uhf, vhf); return a; }
        var (nel, nlv, cre) = (Fs("Nellis", 0, 327.0, 132.55), Fs("North Las Vegas", 10, 360.75, 125.7), Fs("Creech", 30, 360.6, 118.3));
        List<Tx> Take() { var l = new List<Tx>(); while (SayQueue.TryTake(out var t)) l.Add(t); return l; }
        var (cfg, cfgErr) = OwnFreqs("""
            // Kopf
            {
              "nellis": { "ATIS": 270.1, "Ground": 275.8, "Tower": 327.0, "Departure": 273.55, "Approach": 379.0 },   // Groß/Klein egal, ohne Abschnitt: jede Karte
              // ===== Caucasus =====
              "Kutaisi": { "Tower": 999 },   // andere Karte: nicht gelesen, keine Meldung
              // ===== Nevada =====
              "north-las vegas": { "tower": [125.7, 257.95] },   // id 4
              // "Creech": { "Tower": 1.0 },   // id 2
              "Creech": { "Tower": 3270, "Clearance": 251.0 },
              "Groom Lake": { "Tower": 250.0 },
            }
            """, "Nevada");
        try
        {
            (SimLog, Fields) = (new(), new() { nel, nlv, cre });
            Tower.All = Fields;
            Take();
            var bad = ApplyFreqs(Fields, cfg);
            var (gnd, dep, map) = (FreqRoute(275.8, null), FreqRoute(273.55, null), FreqRoute(360.6, null));
            var p = new Pilot { Unit = "F1", Callsign = "Enfield 1-1", Gid = 3, CalledOn = 275.8, Tel = new Telemetry(nel.Elev, 0, 0, 0, nel.X, nel.Z, 0, 0, 0) };
            Request(p, "Ground: Nellis Ground, Enfield 1-1, radio check", "SRS", false, gnd.Via);
            var rc = Take().Where(t => t.Role != "Info").ToList();
            p.Tel = p.Tel with { AltMsl = nel.Elev + 600, Agl = 600, Ias = 130 };
            p.Active!.Load(p.Active.Save() with { Phase = Phase.Away, HandedOff = true }, p.Tel, 1);   // after the handover in departure: radio wheel "Approach: …" calls Departure on its frequency
            Request(p, "Approach: request flight following", "Menu", true);
            var ff = Take().Where(t => t.Role != "Info").ToList();
            var atis = new Tower(nel, "x").AtisText("K", new Telemetry(nel.Elev + 2, 0, 0, 0, nel.X, nel.Z, 0, 0, 760), 15, false, 0, 9999);
            if (cfgErr != null || bad.Count != 3 || !bad.Any(b => b.Contains("Groom Lake")) || !bad.Any(b => b.Contains("3270")) || !bad.Any(b => b.Contains("Clearance")) || nel.Own.Count != 5 || cre.Own.Count != 0
                || nlv.FreqsOf("Tower") is not [125.7, 257.95] || nlv.FreqsOf("Ground") is not [360.75, 125.7] || FieldFreqs(nel, "ATIS") is not [270.1] || FieldFreqs(cre, "Departure") is not [360.6, 118.3]
                || gnd != (nel, "Ground") || dep != (nel, "Departure") || map != (cre, null)
                || rc.Count != 1 || rc[0].Role != "Ground" || rc[0].Station != "Nellis Ground" || rc[0].Freqs is not [275.8] || !atis.Contains("Tower three two seven decimal zero. ")
                || ff.Count != 2 || ff.Any(t => t.Role != "Departure" || t.Freqs is not [273.55]) || !ff[0].Text.StartsWith("Nellis Departure, Enfield 1 1"))
                throw new Exception($"AirfieldFrequencies: {string.Join(" | ", bad)} / Own {nel.Own.Count} {cre.Own.Count} / {gnd} {dep} {map} / {string.Join(" | ", rc.Concat(ff).Select(t => $"{t.Role} {t.Station} {Fq(t.Freqs)}: {t.Text}"))} / {atis}");
            Console.WriteLine($"OK   AirfieldFrequencies: frequencies.jsonc mit Abschnitten (Kutaisi unter Caucasus nicht gelesen), Komma am Ende, Nellis 5 Lotsen, North Las Vegas Liste, Creech 3270/Clearance und Groom Lake ignoriert, 275.8 -> Ground ({rc[0].Text}), 273.55 -> Departure, Funkrad nach der Übergabe an Departure 273.55, ATIS nennt Tower 327.0, Creech wie Karte");
            // duplicate: Nellis Ground = map frequency Creech, North Las Vegas Tower = Creech Ground (both own) -> no warning since #101 (the pilot decides, SharedField); without a known sender the first (FreqRoute)
            var dup = ApplyFreqs(Fields, OwnFreqs("""{ "Nellis": { "Ground": 360.6 }, "North Las Vegas": { "Tower": 275.0 }, "Creech": { "Ground": 275.0, "ATIS": 327.0 } }""", "Nevada").Own);
            if (dup.Count != 0
                || FreqRoute(360.6, null).Via != nel || FreqRoute(275.0, null).Via != nlv)
                throw new Exception("AirfieldFrequencies doppelt: " + string.Join(" | ", dup));
            Console.WriteLine("OK   AirfieldFrequencies doppelt: keine Warnung, ohne bekannten Sender der erste Platz");
            // #13: "Carrier" = own frequency per carrier station (all carriers), unknown station / no frequency -> one line each; listened to and routed as Carrier (with a carrier)
            var cvBad = ApplyFreqs(Fields, OwnFreqs("""{ "Carrier": { "Marshal": 285.0, "tower": [308.0], "CATCC": 282.0, "Paddles": 900 } }""", "Nevada").Own);
            var (cvSf, boats0) = (new Dictionary<string, double>(Carrier.StationFreqs), Carrier.Boats);
            Carrier.Boats = new() { new Carrier.Boat("CVN-73", "CVN", "CVN_73", 0, 0, 0, 10, 2, 127.5, "73X", "11") };
            var (cvRole, cvListen) = (SrsRole(null, 285.0), ListenFreqs(new()).Contains(308.0));
            Carrier.Boats = boats0;
            ApplyFreqs(Fields, new());
            if (cvSf.Count != 2 || cvSf["Marshal"] != 285.0 || cvSf["Tower"] != 308.0 || cvBad.Count != 2 || !cvBad[0].Contains("\"CATCC\"") || !cvBad[1].Contains("900") || cvRole != "Carrier" || !cvListen || Carrier.StationFreqs.Count != 0)
                throw new Exception($"#13 Trägerfrequenzen: {string.Join(",", cvSf)} | {string.Join(" | ", cvBad)} | {cvRole} {cvListen}");
            Console.WriteLine("OK   #13: frequencies.jsonc \"Carrier\" je Station, Fehler je Zeile, abgehört und als Träger erkannt");
            // #18: the examples work uncommented (above all headings = every map), "Carrier" also under an own heading, Red Crown before the mission frequency,
            // CenterSectors added to config.jsonc and errors per entry, invalid file points to the examples
            var ex = Regex.Replace(FreqFile(null, new SortedDictionary<string, Dictionary<int, (double Uhf, double Vhf, string Cs, string Name)>>(), "Nevada", new()), @"(?m)^(\s*)// (?=\s*(\{ ""Name""|""Carrier""|""CenterSectors""))", "$1");
            var (exOwn, exErr) = OwnFreqs(ex, "Nevada");
            var exBad = ApplyFreqs(Fields, exOwn);
            var (exSf, exCs, rs0) = (new Dictionary<string, double>(Carrier.StationFreqs), Tower.CenterSectors.ToList(), Carrier.RadarShips);
            Carrier.RadarShips = new() { new("CG-60", "CVN", "TICONDEROG", 0, 0, 2, 300.0) };
            var (exRc, exRole) = (Carrier.RedCrownFor(2, null)?.Freq, SrsRole(null, 252.5));
            Carrier.RadarShips = rs0;
            var hd = OwnFreqs("{\n  // ===== Nevada =====\n  \"Nellis\": { \"Tower\": 327.0 },\n  // ===== Carrier CVN =====\n  \"Carrier\": { \"Marshal\": 285.0 },\n  // ===== Sinai =====\n  \"Ramon\": { \"Tower\": 251.0 },\n}", "Nevada").Own;
            var csBad = ApplyFreqs(Fields, OwnFreqs("""{ "CenterSectors": [ { "Erndtebrück": "Loneship", "Freq": 276.75 }, { "Name": "X", "Freq": 1000 }, { "name": "Y", "freq": 270.0, "x": 1000, "z": 2000 } ] }""", "Nevada").Own);
            var csY = Tower.CenterSectors.LastOrDefault();
            var csBad2 = ApplyFreqs(Fields, OwnFreqs("""{ "CenterSectors": { "Name": "X" } }""", "Nevada").Own);
            var bad18 = OwnFreqs("{\n  \"Nellis\": { \"Tower\": 327.0 },\n  {\"Erndtebrück\": \"Loneship\", \"Freq\": 276.75 }\n}", "Nevada");
            ApplyFreqs(Fields, new());
            if (exErr != null || exBad.Count != 0 || exSf.Count != 7 || exSf["RedCrown"] != 252.5 || exCs.Count != Cfg.CenterSectors.Count + 2 || !exCs[^1].Gci || exCs[^1].Lat != 50.58 || exRc != 252.5 || exRole != "Carrier"
                || hd.Count != 2 || !hd.ContainsKey("Nellis") || !hd.ContainsKey("Carrier") || csBad.Count != 3 || !csBad[0].Contains("\"Erndtebrück\"") || !csBad[1].Contains("\"Name\"") || !csBad[2].Contains("30–400") || csY is not { Name: "Y", Freq: 270.0, X: 1000, Z: 2000 }
                || csBad2.Count != 1 || bad18.Error == null || bad18.Own.Count != 0 || Tower.CenterSectors.Count != Cfg.CenterSectors.Count || Carrier.StationFreqs.Count != 0)
                throw new Exception($"#18 Beispiele: {exErr} | {string.Join(" | ", exBad)} | {string.Join(",", exSf)} | {exCs.Count} {exRc} {exRole} | {string.Join(",", hd.Keys)} | {string.Join(" | ", csBad.Concat(csBad2))}\r\n{ex}");
            Console.WriteLine("OK   #18: Beispiele in frequencies.jsonc gehen ohne // (7 Trägerstationen mit Red Crown, Center und GCI), \"Carrier\" unter eigener Überschrift, CenterSectors-Fehler je Eintrag, kaputte Datei nennt die Beispiele");
            // OnlyListed: off -> all on; on with Nellis + North Las Vegas listed -> Creech Off (no pick, no wheel entry, call to it silent), listed field answers; back -> all on; none listed -> all Off
            string[] Offs() => Fields.Where(f => f.Off).Select(f => f.Name).ToArray();
            Take();
            var onOff = ApplyFreqs(Fields, OwnFreqs("""{ "Nellis": { "Tower": 327.0 } }""", "Nevada").Own);
            var offNone = Offs();
            var onBad = ApplyFreqs(Fields, OwnFreqs("""{ "OnlyListed": true, "Nellis": { "Tower": 327.0 }, "North Las Vegas": { "Tower": 360.75 } }""", "Nevada").Own);
            var offTwo = Offs();
            var lowOver = new Pilot { Unit = "O1", Callsign = "Enfield 1-1", Gid = 3, Tel = new Telemetry(cre.Elev + 150, 0, 0, 0, cre.X, cre.Z, 0, 0, 0) };
            var (pickOff, wheelOff) = (Pick(lowOver, null)?.F.Name, string.Join(",", NearPlaces(lowOver.Tel, 0)));
            Request(lowOver, "Creech Tower, Enfield 1-1, low pass", "T", false);
            var callOff = Take();
            Request(lowOver, "Nellis Tower, Enfield 1-1, radio check", "T", false);
            var callOn = Take();
            var onBack = ApplyFreqs(Fields, OwnFreqs("""{ "OnlyListed": false, "Nellis": { "Tower": 327.0 } }""", "Nevada").Own);
            var offBack = Offs();
            var onNone = ApplyFreqs(Fields, OwnFreqs("""{ "OnlyListed": true }""", "Nevada").Own);
            var offAll = Offs();
            var onBadVal = ApplyFreqs(Fields, OwnFreqs("""{ "OnlyListed": "yes" }""", "Nevada").Own);
            var offBadVal = Offs();
            ApplyFreqs(Fields, new());
            if (onOff.Count != 0 || offNone.Length != 0 || onBad.Count != 1 || !onBad[0].Contains("OnlyListed") || !onBad[0].Contains("Nellis, North Las Vegas") || !onBad[0].Contains("2 of 3") && !onBad[0].Contains("2 von 3")
                || offTwo is not ["Creech"] || pickOff != "North Las Vegas" || wheelOff.Contains("Creech") || callOff.Count != 0 || callOn.Count == 0 || onBack.Count != 0 || offBack.Length != 0
                || onNone.Count != 1 || offAll.Length != 3 || onBadVal.Count != 1 || offBadVal.Length != 0 || Fields.Any(f => f.Off))
                throw new Exception($"OnlyListed: {string.Join(",", offTwo)} / {string.Join(" | ", onBad)} / {pickOff} {wheelOff} / {callOff.Count} {callOn.Count} / {offBack.Length} {offAll.Length} {offBadVal.Length} / {string.Join(" | ", onNone.Concat(onBadVal))}");
            Console.WriteLine($"OK   OnlyListed: aus = alles an, mit zwei Plätzen Creech Off (kein Pick, nicht im Funkrad, Ruf bleibt stumm), gelisteter Platz antwortet, zurück = alles an, kein Platz gelistet = alle Off, Wert \"yes\" ignoriert ({onBad[0]})");
            // create frequencies.jsonc (test Radio.lua: name from comment or beacon, config without UHF), uncomment a line, add without changing user lines
            var dir = Path.Combine(Path.GetTempPath(), "DcsTheatreControl-FreqTest");
            Directory.CreateDirectory(Path.Combine(dir, "Mods", "terrains", "TestMap"));
            File.WriteAllText(Path.Combine(dir, "Mods", "terrains", "TestMap", "Radio.lua"), "radio = {\r\n\t{\r\n\t\t-- Alpha_Field\r\n\t\tradioId = 'airfield1_0';\r\n" +
                "\t\tcallsign = {{[\"common\"] = {_(\"Alpha\"), \"Alpha\"}}};\r\n\t\tfrequency = {[UHF] = {MODULATIONTYPE_AM, 250000000.000000}, [VHF_HI] = {MODULATIONTYPE_AM, 121000000.000000}};\r\n\t};\r\n" +
                "\t{\r\n\t\tradioId = 'airfield2_0';\r\n\t\tcallsign = {{[\"common\"] = {_(\"OMXX\"), \"OMXX\"}}};\r\n\t\tfrequency = {[VHF_HI] = {MODULATIONTYPE_AM, 118750000.000000}};\r\n\t};\r\n};\r\n");
            File.WriteAllText(Path.Combine(dir, "Mods", "terrains", "TestMap", "Beacons.lua"), "beacons = {\r\n\t{\r\n\t\tdisplay_name = _('Bravo-Intl');\r\n\t\tbeaconId = 'airfield2_0';\r\n\t};\r\n};\r\n");
            var tab = Airfield.RadioTable(dir, "TestMap");
            File.WriteAllText(Path.Combine(dir, "Mods", "terrains", "TestMap", "entry.lua"), "local self_ID = \"TestMapTheatre\";\r\ndeclare_plugin(self_ID, theatre);\r\n");   // #19: mission SinaiMap, folder Sinai
            var (tabTh, dirTh) = (Airfield.RadioTable(dir, "TestMapTheatre").Count, Path.GetFileName(Airfield.TerrainDir(dir, "TestMapTheatre")));
            Directory.Delete(dir, true);
            var maps = new SortedDictionary<string, Dictionary<int, (double Uhf, double Vhf, string Cs, string Name)>> { ["TestMap"] = tab };
            var gen = FreqFile(null, maps, "Caucasus", new());
            var atisMhz = Cfg.Frequencies["ATIS"].ToString("0.0##", CultureInfo.InvariantCulture);
            var alpha = $"  // \"Alpha Field\": {{ \"ATIS\": {atisMhz}, \"Ground\": [250.0, 121.0], \"Tower\": [250.0, 121.0], \"Departure\": [250.0, 121.0], \"Approach\": [250.0, 121.0] }},   // id 1";
            var user = gen.Replace(alpha, alpha.Replace("  // \"Alpha Field\"", "  \"Alpha Field\"").Replace("\"Tower\": [250.0, 121.0]", "\"Tower\": 255.5"));
            var (rd, rdErr) = OwnFreqs(user, "TestMap");
            (maps["TestMap"] = new(tab))[3] = (260.0, 0, "", "Charlie");
            maps["NewMap"] = new() { [5] = (270.0, 0, "", "Delta") };
            var upd = FreqFile(user, maps, "TestMap", new() { [2] = "Bravo International" });
            var ul = upd.Split("\r\n").ToList();
            if (tab.Count != 2 || tabTh != 2 || dirTh != "TestMap" || OwnFreqs(user, "TestMapTheatre", dirTh).Own.Count != 1 || tab[1] != (250.0, 121.0, "Alpha", "Alpha Field") || tab[2] != (0, 118.75, "", "Bravo-Intl")
                || !gen.StartsWith("// DCS Theatre Control") || !gen.Contains("\r\n{\r\n" + string.Join("\r\n", OnlyExamples) + "\r\n" + string.Join("\r\n", FreqExamples) + "\r\n  // ===== TestMap =====\r\n" + alpha + "\r\n  // \"Bravo-Intl\": { \"ATIS\": " + atisMhz + ", \"Ground\": [118.75], \"Tower\": [118.75],") || !gen.EndsWith("\r\n}\r\n")
                || rdErr != null || rd.Count != 1 || rd["Alpha Field"].GetProperty("Tower").GetDouble() != 255.5 || OwnFreqs(user, "NewMap").Own.Count != 0
                || !ul.Contains(user.Split("\r\n").First(l => l.Contains("255.5"))) || !upd.Contains("  // \"Bravo International\": ") || upd.Contains("Bravo-Intl")
                || ul.FindIndex(l => l.Contains("// id 3")) is not (> 0 and var i3) || i3 > ul.FindIndex(l => l.Contains("===== NewMap")) || ul.FindIndex(l => l.Contains("// id 5")) < 0
                || FreqFile(upd, maps, "TestMap", new() { [2] = "Bravo International" }) != upd || OwnFreqs(upd, "TestMap").Own.Count != 1)
                throw new Exception($"frequencies.jsonc: {string.Join(";", tab)} / {rdErr} {rd.Count}\r\n{gen}\r\n{upd}");
            // Airfield with VHF only in Radio.lua (Golf, OMAA 119.2): transmits/listens on its VHF (Ground/Tower/Approach together), not on the general config frequencies
            var vhf = Fs("Abu Dhabi Intl", 60, 0, 119.2);
            Fields.Add(vhf);
            ApplyFreqs(Fields, new());
            var vp = new Pilot { Unit = "V1", Tel = new Telemetry(vhf.Elev + 600, 0, 0, 0, vhf.X, vhf.Z, 0, 0, 0) };
            var vAtis = new Tower(vhf, "x").AtisText("K", new Telemetry(vhf.Elev + 2, 0, 0, 0, vhf.X, vhf.Z, 0, 0, 760), 15, false, 0, 9999);
            if (vhf.FreqsOf("Tower") is not [119.2] || vhf.FreqsOf("Departure") is not [119.2] || FreqRoute(119.2, null) != (vhf, null) || !ListenFreqs(new() { vp }).Contains(119.2)
                || !vAtis.Contains("Tower one one niner decimal two. ") || SpokenFreq(vhf, vp) != 119.2)
                throw new Exception($"VHF-Platz: {Fq(vhf.FreqsOf("*"))} / {FreqRoute(119.2, null)} / {string.Join(",", ListenFreqs(new() { vp }))} / {vAtis}");
            Console.WriteLine("OK   Platz nur mit VHF (Abu Dhabi 119.2): Lotsen auf 119.2, Ruf darauf erreicht ihn, SRS hört mit, ATIS nennt Tower 119.2");
            Console.WriteLine("OK   frequencies.jsonc: aus Radio.lua erzeugt (Name aus Kommentar/Funkfeuer, nur VHF als [VHF]), entkommentierte Zeile mit Komma am Ende gelesen, Ergänzen: neue Karte und neuer Platz, Nutzerzeile unverändert, unveränderte Zeile bekommt den Missionsnamen, #19 Missionskarte über entry.lua im Kartenordner (SinaiMap in Sinai)");        }
        finally { (SimLog, Fields, Tower.All) = (log0, fs0, all0); Take(); }
    }

    /// Self-test R47 (Departure/Flight Following keeps the airfield until logout, then pin released) and N40 (airfield captured: diversion on approach, AI DIVERT).
    static void CaptureTest()
    {
        var (fs0, log0, all0, ai0, ss0, st0) = (Fields, SimLog, Tower.All, Ai, SimSec, stateTime);
        var kut = Airfield.Kutaisi();
        kut.Side = 2;
        var sen = Airfield.FromDcs("Senaki", kut.X - 20 * NM, kut.Z, 20, new[] { ("09", 0.0, kut.X - 20 * NM, kut.Z, 2500.0) });
        sen.Side = 2;
        Telemetry At(double nm, double hdg = 0) => new(1500, 1400, 150, hdg, kut.X + nm * NM, kut.Z, 0, 0, 0);
        List<Tx> Take() { var l = new List<Tx>(); while (SayQueue.TryTake(out var t)) l.Add(t); return l; }
        var cmds = new List<string>();
        try
        {
            (SimLog, Fields) = (new(), new() { kut, sen });
            Tower.All = Fields;
            Take();
            // R47: Flight Following at Kutaisi, 12 NM away and Senaki closer -> Kutaisi stays; from 25 NM not; after logout pin released, then Senaki
            var p = new Pilot { Unit = "C1", Callsign = "Enfield 1-1", Gid = 6, Tel = At(-12, Math.PI) };
            var kt = TowerFor(p, kut);
            p.Active = kt;
            kt.OnTranscript("Kutaisi Approach, Enfield 1-1, request flight following", p.Tel, Array.Empty<Traffic>(), 1);
            var keep = Pick(p, null)?.F.Name;
            p.Tel = At(-26, Math.PI);
            var far = Pick(p, null)?.F.Name;
            (p.Tel, p.Pinned) = (At(-12, Math.PI), kt);
            kt.OnTranscript("Kutaisi Approach, Enfield 1-1, cancel flight following", p.Tel, Array.Empty<Traffic>(), 2);
            var rel = Pick(p, null)?.F.Name;
            if (keep != "Kutaisi" || far != "Senaki" || rel != "Senaki" || p.Pinned != null)
                throw new Exception($"R47 Pick: Flight Following {keep}, 26 NM {far}, nach der Abmeldung {rel} (Pin {p.Pinned?.F.Name})");
            Console.WriteLine("OK   R47: Flight Following behält Kutaisi bis zur Abmeldung (Senaki näher), höchstens 25 NM, Abmeldung löst den Pin");

            // Forum: Funkgerät 2 auf die AWACS-Frequenz, die zugleich Platzfrequenz ist (Krasnodar 251.0) -> kein Platzwechsel
            var uhf0 = (kut.Uhf, sen.Uhf);
            (kut.Uhf, sen.Uhf) = (263, 251);
            var pa = new Pilot { Unit = "C2", Callsign = "Enfield 2-1", Gid = 7, Id = 77, Tel = At(-12, Math.PI) };
            Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
            void Tune(string b) => Srs.OnServerMessage($$$"""{"MsgType":1,"Clients":[{"ClientGuid":"g","Name":"x","RadioInfo":{"unitId":77,"radios":[{"freq":263000000},{"freq":{{{b}}}}]}}]}""");
            Tune("0"); Pick(pa, null);
            Ops.AwacsFreq["AwacsTest"] = 251;
            Tune("251000000");
            var awacs = Pick(pa, null)?.F.Name;
            Ops.AwacsFreq.Remove("AwacsTest");
            (pa.LastFq, pa.Fresh) = (null, null);
            Tune("0"); Pick(pa, null); Tune("251000000");
            var field = Pick(pa, null)?.F.Name;
            (Srs, kut.Uhf, sen.Uhf) = (null, uhf0.Item1, uhf0.Item2);
            if (awacs != "Kutaisi" || field != "Senaki") throw new Exception($"Pick AWACS auf Platzfrequenz: {awacs}, ohne AWACS {field}");
            Console.WriteLine("OK   Pick: AWACS-Frequenz auf Funkgerät 2 wechselt den Platz nicht, auch wenn ein Platz dieselbe Frequenz hat");

            // #79 (Lt_Jaeger 2026-12-13): Nellis Tower -> "contact Nellis Departure 385.4", that is also Creech Approach (closer): the departure stays at Nellis
            var own0 = (new Dictionary<string, double[]>(kut.Own), new Dictionary<string, double[]>(sen.Own));
            (kut.Own["Tower"], kut.Own["Departure"], sen.Own["Approach"]) = (new[] { 327.0 }, new[] { 385.4 }, new[] { 385.4 });
            var pd = new Pilot { Unit = "C4", Callsign = "Raider 1-1", Gid = 9, Id = 79, Tel = At(-12, Math.PI) };
            Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
            void TuneD(string b) => Srs.OnServerMessage($$$"""{"MsgType":1,"Clients":[{"ClientGuid":"d","Name":"d","RadioInfo":{"unitId":79,"radios":[{"freq":{{{b}}}}]}}]}""");
            var kd = TowerFor(pd, kut);
            void SetPh(Tower t, Phase ph) => typeof(Tower).GetProperty(nameof(Tower.Phase))!.SetValue(t, ph);
            pd.Active = kd; SetPh(kd, Phase.Departing);
            TuneD("327000000"); Pick(pd, null);
            TuneD("385400000");
            var dep79 = Pick(pd, null)?.F.Name;
            SetPh(kd, Phase.Away);   // flight over: the tuned frequency decides again (nearest)
            (pd.LastFq, pd.Fresh) = (null, null);
            TuneD("327000000"); Pick(pd, null); TuneD("385400000");
            var away79 = Pick(pd, null)?.F.Name;
            // #79 (Lt_Jaeger, log 18:08 "jetzt Creech"): on the flight plan before its handover the departure stays with the flight beyond 25 NM, even when another airfield on the same frequency is closer
            var fpF = typeof(Tower).GetField("fplan", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            fpF.SetValue(kd, (new FlightPlans.Plan("GATE 1", "IFR", "Kutaisi", "Kutaisi", "A..*B*", 200, "Blackjack", 377.8, Array.Empty<string>()),
                              new FlightPlans.Leg(null, new[] { "A", "B" }, "B", Array.Empty<string>(), null, Array.Empty<string>(), Array.Empty<string>())));
            pd.Tel = new(6000, 6000, 200, 0, kut.X + 0.9 * (sen.X - kut.X), kut.Z + 0.9 * (sen.Z - kut.Z), 0, 0, 0);
            pd.Active = kd; (pd.LastFq, pd.Fresh) = (new[] { 385.4 }, null);
            var plan79 = Pick(pd, null)?.F.Name;
            fpF.SetValue(kd, null);
            var noPlan79 = Pick(pd, null)?.F.Name;
            // #79 (Lt_Jaeger, diagnostics 2026-12-13 22:26): handed over at the marker, back on 385.4 (also the nearer airfield's Approach): the plan's destination, not the nearer airfield
            FlightPlans.Active["Raider 1-1"] = (new FlightPlans.Plan("GATE 1", "IFR", "Kutaisi", "Kutaisi", "A..*B*", 200, "Blackjack", 377.8, Array.Empty<string>()),
                                                new FlightPlans.Leg(null, new[] { "A", "B" }, "B", Array.Empty<string>(), null, Array.Empty<string>(), Array.Empty<string>()));
            FlightPlans.Returning.Add("Raider 1-1");
            (pd.LastFq, pd.Fresh) = (null, null);
            TuneD("377800000"); Pick(pd, null); TuneD("385400000");
            var back79 = Pick(pd, null)?.F.Name;
            FlightPlans.Returning.Remove("Raider 1-1"); FlightPlans.Active.Remove("Raider 1-1");
            Srs = null;
            (kut.Own, sen.Own) = own0;
            if (dep79 != "Kutaisi" || away79 != "Senaki") throw new Exception($"#79 Pick: Departure-Frequenz = Approach eines näheren Platzes: im Abflug {dep79}, danach {away79}");
            Console.WriteLine("OK   #79 Pick: Übergabe an die eigene Departure-Frequenz (zugleich Approach eines näheren Platzes) bleibt beim Abflugplatz");
            if (plan79 != "Kutaisi" || noPlan79 != "Senaki") throw new Exception($"#79 Pick: auf dem Flugplan vor der Übergabe, 30 NM entfernt: {plan79}, ohne Flugplan {noPlan79}");
            Console.WriteLine("OK   #79 Pick: auf dem Flugplan bleibt der Abflugplatz bis zur Übergabe zuständig, auch jenseits von 25 NM");
            if (back79 != "Kutaisi") throw new Exception($"#79 Pick: nach der Übergabe zurück auf der Frequenz des Zielplatzes (zugleich Approach eines näheren Platzes): {back79}");
            Console.WriteLine("OK   #79 Pick: nach der Übergabe am Marker führt die Rückkehr-Frequenz zum Zielplatz des Flugplans");

            // geteilte Frequenz (Platz = AWACS): ohne Stationsnamen Rückfrage, Name entscheidet und gilt für weitere Sprüche ohne Namen
            Take();
            var ps = new Pilot { Unit = "C3", Callsign = "Enfield 3-1", Gid = 7, Id = 78, Tel = At(-12, Math.PI) };
            var s1 = SharedChoice(ps, 251, "Enfield 3-1, radio check", sen, "AWACS");
            var ask = Take().FirstOrDefault()?.Text ?? "-";
            var s2 = SharedChoice(ps, 251, "Overlord, Enfield 3-1, picture", sen, "AWACS");
            var s3 = SharedChoice(ps, 251, "Enfield 3-1, say again", sen, "AWACS");
            var s4 = SharedChoice(ps, 251, "Senaki Approach, Enfield 3-1, inbound for landing", sen, "AWACS");
            var s5 = SharedChoice(ps, 251, "Enfield 3-1, say again", sen, "AWACS");
            var s6 = SharedChoice(ps, 252, "Enfield 3-1, say again", sen, "AWACS");
            Take();
            if (s1 != null || !ask.Contains("Senaki") || s2 != false || s3 != false || s4 != true || s5 != true || s6 != null)
                throw new Exception($"Geteilte Frequenz: {s1} '{ask}' {s2} {s3} {s4} {s5} {s6}");
            // #23: Platz auf seiner Frequenz beim Namen gerufen -> Platz, auch mit Tankernamen im Spruch (ARCOE-Recovery); ohne Platznamen oder ohne Platzfrequenz wie bisher nach Inhalt
            var o23 = new[] { OpsByContent(ps, "Senaki Approach, Enfield 3-1 inbound. Full landing. Request Arco.", sen), OpsByContent(ps, "Senaki Approach, Enfield 3-1 inbound. Full landing. Request Arco.", null),
                              OpsByContent(ps, "Arco, Enfield 3-1, request rejoin", sen), OpsByContent(ps, "Enfield 3-1, request picture", sen),
                              OpsByContent(ps, "324 decimal 4, Darkstar for Enfield 3-1. Have a good one. Good day.", sen), OpsByContent(ps, "324 decimal 4, Darkstar for Enfield 3-1. Have a good one. Good day.", null),
                              OpsByContent(ps, "Darkstar, Enfield 3-1, checking in on 324 decimal 4", sen) };
            if (!o23.SequenceEqual(new[] { null, "Tanker", "Tanker", "AWACS", null, "AWACS", "AWACS" })) throw new Exception("#23 Station nach Inhalt auf Platzfrequenz: " + string.Join(",", o23.Select(x => x ?? "Platz")));
            Console.WriteLine("OK   Geteilte Frequenz (Platz = AWACS): Rückfrage ohne Stationsnamen, Name entscheidet und bleibt");
            var boats13 = Carrier.Boats;   // #13: carrier frequency = airfield frequency (Nevatim 225.0): "Marshal" names the carrier
            Carrier.Boats = new() { new Carrier.Boat("CVN-73", "CVN", "CVN_73", 0, 0, 0, 10, 2, 225, "73X", "11", Wx: 10) };
            var pc = new Pilot { Unit = "C4", Callsign = "Uzi 1-1", Gid = 8, Id = 79, Tel = At(-12, Math.PI) };
            var c13 = SharedChoice(pc, 225, "Marshal 010, marking MOMS 160443, Angel 31, state 14.7.", sen, "Carrier");
            Carrier.Boats = boats13;
            Take();
            if (c13 != false) throw new Exception($"#13 geteilte Trägerfrequenz: Marshal -> {c13}");
            Console.WriteLine("OK   #13 Geteilte Frequenz (Platz = Träger): \"Marshal ...\" geht an den Träger");

            // N2: watcher per DCS group: lead with controller contact 2 min ago -> wingman with own flow silent; armed after 5 min without contact; helicopters silent; seconds since takeoff at the player
            SimSec = 6000;
            var ld = new Pilot { Unit = "W1", Callsign = "Enfield 2-1", Gid = 9, Tel = At(8, Math.PI), Airborne = Clock.AddMinutes(-5), AtcAt = Now() - 120 };
            var wg = new Pilot { Unit = "W2", Callsign = "Enfield 2-2", Gid = 9, Tel = At(4, Math.PI), Airborne = Clock.AddMinutes(-5) };
            var hp = new Pilot { Unit = "W3", Callsign = "Hawk 1-1", Gid = 10, Tel = At(4, Math.PI), Airborne = Clock.AddMinutes(-5), Heli = true };
            (Pilots["W1"], Pilots["W2"], Pilots["W3"]) = (ld, wg, hp);
            var wt = wg.Active = TowerFor(wg, kut);
            Prep(wg, wt, new() { ld, wg });
            bool lead2 = wt.Exempt;
            ld.AtcAt = Now() - 301;
            Prep(wg, wt, new() { ld, wg });
            bool lead5 = wt.Exempt;
            TowerFor(ld, kut).Following = true;   // Flow from before the reconnect: in formation it runs via the lead (not ticked), does not count
            ld.Lead = wg; Prep(wg, wt, new() { wg });
            bool joined = wt.Exempt;
            ld.Lead = null; Prep(wg, wt, new() { ld, wg });
            bool own = wt.Exempt;
            var ht = hp.Active = TowerFor(hp, kut);
            Prep(hp, ht, new() { hp });
            foreach (var u in new[] { "W1", "W2", "W3" }) Pilots.Remove(u);
            if (!lead2 || lead5 || joined || !own || !ht.Exempt || Math.Abs(wt.Aloft - 300) > 1)
                throw new Exception($"N2 Gruppe: Lead-Kontakt vor 2 min {lead2}, vor 5 min {lead5}, alter Ablauf im Verband {joined}, eigener {own}, Hubschrauber {ht.Exempt}, Aloft {wt.Aloft}");
            Console.WriteLine("OK   N2: Lotsenkontakt des Leads gilt für die Gruppe (5 min), alter Ablauf eines Wingman im Verband nicht, Hubschrauber still, Abheben je Spieler");

            // N3: pass-through of the lead (contact over 5 min ago) keeps the wingman's watcher silent, keeps Kutaisi (Senaki closer), players in the pattern hear it once
            var tl = new Pilot { Unit = "T1", Callsign = "Enfield 3-1", Gid = 11, Tel = At(-12), Airborne = Clock.AddMinutes(-5), AtcAt = Now() - 400, Type = "F-16C_50" };
            var tg = new Pilot { Unit = "T2", Callsign = "Enfield 3-2", Gid = 11, Tel = At(-8), Airborne = Clock.AddMinutes(-5), AtcAt = Now() - 400 };
            var tp = new Pilot { Unit = "T3", Callsign = "Enfield 4-1", Gid = 12, Tel = At(1, Math.PI) };
            (Pilots["T1"], Pilots["T2"], Pilots["T3"]) = (tl, tg, tp);
            var ttw = tl.Active = TowerFor(tl, kut);
            ttw.OnTranscript("Kutaisi Approach, Enfield 3-1, request zone transit northbound", tl.Tel, Array.Empty<Traffic>(), Now());
            var tgw = tg.Active = TowerFor(tg, kut);
            Prep(tg, tgw, new() { tl, tg });
            var keepT = Pick(tl, null)?.F.Name;
            (tp.Active = TowerFor(tp, kut)).OnTranscript("Kutaisi Tower, Enfield 4-1, inbound for landing", tp.Tel, Array.Empty<Traffic>(), Now());
            var notes = TransitNotes(tl, ttw, new() { tl, tg, tp }).Concat(TransitNotes(tl, ttw, new() { tl, tg, tp })).ToList();
            foreach (var u in new[] { "T1", "T2", "T3" }) Pilots.Remove(u);
            if (!tgw.Exempt || keepT != "Kutaisi" || notes.Count != 1 || notes[0].Gid != 12 || notes[0].Role != "Tower" || notes[0].Text != "Enfield four one, traffic, Viper crossing overhead northbound, 3000 feet.")
                throw new Exception($"N3 Durchflug: Wingman still {tgw.Exempt}, Platz {keepT}, Verkehrsinfo {string.Join(" | ", notes.Select(x => $"{x.Gid}:{x.Text}"))}");
            Console.WriteLine("OK   N3: Durchflug des Leads gilt für die Gruppe als Kontakt, Kutaisi bleibt aktiv, Platzrunde hört ihn einmal");

            // N51: unknown until the first request (tower watcher); carrier without check-in: call once, after 60 s under 2 NM a second time, then silent; departing, checked in,
            // hostile ship, AirspaceWatch off: silent; armed again only over 10 NM; after a request with callsign
            var (boats0, watch0, sky0, sun0, clock0) = (Carrier.Boats, Cfg.AirspaceWatch, Carrier.Sky, Carrier.Sun, Carrier.Clock);
            (Carrier.Sky, Carrier.Sun, Carrier.Clock) = ((false, 0, 80000), double.NaN, 10 * 3600);   // R249: Case I by day
            try
            {
                double bx = kut.X + 60 * NM;
                Carrier.Boats = new() { new("CVN-75", "CV", "CVN_75", bx, kut.Z, 0, 0, 2, 127.5, "75X", "11"), new("Kuznetsov", "RU", "KUZNECOW", bx, kut.Z + 0.5 * NM, 0, 0, 1, 0, "", "") };
                Telemetry B(double nm, double hdg = 0) => new(457, 450, 150, hdg, bx + nm * NM, kut.Z, 0, 0, 0);   // 1500 ft
                var bp = new Pilot { Unit = "B1", Callsign = "Enfield 6-1", Gid = 13, Tel = At(4, Math.PI), Airborne = Clock.AddMinutes(-5) };
                Pilots["B1"] = bp;
                var uw = bp.Active = TowerFor(bp, kut);
                Prep(bp, uw, new() { bp });
                bool unk = uw.Unknown;
                bp.Tel = B(-4);
                var b1 = BoatWatch(bp);
                var b1b = BoatWatch(bp);
                var bq = new Pilot { Unit = "B2", Callsign = "Enfield 6-2", Gid = 13, Tel = B(-20), Airborne = Clock.AddMinutes(-5) };   // separated flight over 10 NM: no new call per tick
                Pilots["B2"] = bq;
                BoatWatch(bq);
                var b1c = BoatWatch(bp);
                Pilots.Remove("B2");
                SimSec += 61; bp.Tel = B(-1.5);
                var b2 = BoatWatch(bp);
                SimSec += 61;
                var b3 = BoatWatch(bp);
                bp.Tel = B(-11); BoatWatch(bp);
                bp.Tel = new Telemetry(610, 610, 150, Math.PI / 2, bx, kut.Z + 4 * NM, 0, 0, 0);   // N51b: lateral 4 NM, 2000 ft, flying away (astern low now counts as recovery sector)
                var away = BoatWatch(bp);
                bp.Tel = new Telemetry(305, 305, 150, Math.PI / 2, bx - 8 * NM, kut.Z, 0, 0, 0);   // N51b: 8 NM astern, 1000 ft, abeam: recovery sector
                var ast = BoatWatch(bp);
                bp.Tel = B(-11); BoatWatch(bp);
                bp.Boat.Stage = 1; bp.Tel = B(-4);
                var inn = BoatWatch(bp);
                bp.Boat.Stage = 0; Cfg.AirspaceWatch = false;
                var off = BoatWatch(bp);
                Cfg.AirspaceWatch = true;
                uw.Following = true;   // Flight following: contact
                var ff = BoatWatch(bp);
                uw.Following = false;
                Request(bp, "Kutaisi Tower, Enfield 6-1, request zone transit", "T", false);
                Take();
                Prep(bp, uw, new() { bp });
                bool unk2 = uw.Unknown;
                SimSec += 301;
                var b4 = BoatWatch(bp);
                SimSec += 61; bp.Tel = B(0) with { Agl = 0 };   // landed on deck, catapult launch: no second call
                var deck = BoatWatch(bp);
                bp.Tel = B(1);
                deck.AddRange(BoatWatch(bp));
                Pilots.Remove("B1");
                var g1 = b1.Count == 1 ? Flights.OnGuard(b1[0].Text, b1[0].Station, 127.5) : "";
                // R249: Case I/II Tower (Air Boss), Case III Approach; unknowns with the warship's warning formula, own "carrier control zone … say intentions"
                // Review l7: warning formula on Guard without appended "Contact Tower …" (station without airfield, reply on Guard)
                Carrier.Sky = (true, 200, 20000);
                var c3 = Carrier.WarshipCall(Carrier.Boats[0], B(-4), "Enfield six one", false, 0);
                if (!unk || unk2 || b1.Count != 1 || !Regex.IsMatch(b1[0].Text, @"^Unidentified aircraft 4 miles south of the carrier, heading \w+ \w+ \w+, 1500 feet, this is US Navy warship, you are approaching a US Navy warship, turn left heading \w+ \w+ zero, remain clear 5 miles, identify yourself and state your intentions\.$")
                    || ast.Count != 1 || !Regex.IsMatch(ast[0].Text, @"^Unidentified aircraft 8 miles south of the carrier, heading \w+ \w+ \w+, 1000 feet, this is US Navy warship, you are approaching a US Navy warship, turn right heading \w+ \w+ zero, remain clear 5 miles, identify yourself and state your intentions\.$")
                    || b1[0].Freqs?[0] != 127.5 || b1[0].Station != "Tower" || !g1.Contains("this is US Navy warship, you are approaching") || g1.Contains("Contact") || b1b.Count != 0 || b1c.Count != 0 || b2.Count != 1 || !b2[0].Text.EndsWith(", this is US Navy warship, remain clear 5 miles, identify yourself and state your intentions.")
                    || b3.Count != 0 || away.Count != 0 || inn.Count != 0 || off.Count != 0 || ff.Count != 0 || deck.Count != 0 || b4.Count != 1 || !Regex.IsMatch(b4[0].Text, @"^Enfield six one, Tower, you are inside the carrier control zone, turn left heading \w+ \w+ zero, remain clear 5 miles, say intentions\.$")
                    || c3.Station != "Approach" || !c3.Text.StartsWith("Enfield six one, Approach, you are inside the carrier control zone, "))
                    throw new Exception($"N51: unbekannt {unk}/{unk2}, {string.Join(" | ", b1.Concat(b1b).Concat(ast).Concat(b1c).Concat(b2).Concat(b3).Concat(away).Concat(inn).Concat(off).Concat(ff).Concat(b4).Concat(deck).Select(x => x.Text))} / {g1} / {c3.Text}");
            }
            finally { (Carrier.Boats, Cfg.AirspaceWatch, Carrier.Sky, Carrier.Sun, Carrier.Clock) = (boats0, watch0, sky0, sun0, clock0); boatWarn.Clear(); Pilots.Remove("B1"); Pilots.Remove("B2"); }
            Console.WriteLine("OK   N51: unbekannt bis zur ersten Anfrage, Träger ohne Check-in einmal mit Umleitung (zweiter Ruf unter 2 NM nach 60 s), achtern tief im Recovery-Sektor, still seitlich abfliegend/eingecheckt/Flight Following/feindlich/Wächter aus/getrennte Rotte/Katapultstart, Rearm über 10 NM, danach mit Rufzeichen");

            // R293: MAYDAY of the flight member in formation: own flow, reply to his callsign, emergency at him (not at the lead), FormFlights does not attach him again
            Take();
            var rl = new Pilot { Unit = "R1", Callsign = "Enfield 5-1", Gid = 13, Tel = At(12, Math.PI) };
            var rg = new Pilot { Unit = "R2", Callsign = "Enfield 5-2", Gid = 13, Tel = At(12.2, Math.PI) };
            (Pilots["R1"], Pilots["R2"]) = (rl, rg);
            FormFlights(new() { rl, rg });
            bool inFlight = rg.Lead == rl;
            Request(rl, "Kutaisi Approach, Enfield 5-1 flight, inbound for landing", "T", false);
            Take();
            Request(rg, "Mayday mayday mayday, Kutaisi Approach, Enfield 5-2, engine failure", "T", false);
            var rmay = Take().Where(t => t.Role != "Info").ToList();
            FormFlights(new() { rl, rg });
            Pilots.Remove("R1"); Pilots.Remove("R2");
            if (!inFlight || rg.Lead != null || rmay.Count == 0 || !rmay[0].Text.StartsWith("Enfield five two, Kutaisi Approach, roger mayday") || rg.Active?.Emergency != true || rl.Active?.Emergency == true || rl.FlightSize != 1)
                throw new Exception($"R293 Notruf Rottenflieger: im Flug {inFlight}, Lead {rg.Lead?.Callsign}, {string.Join(" | ", rmay.Select(t => t.Text))}, Notfall 5-2 {rg.Active?.Emergency} 5-1 {rl.Active?.Emergency}");
            Console.WriteLine($"OK   R293: MAYDAY des Rottenfliegers -> eigener Ablauf ({rmay[0].Text[..48]}…), Lead ohne Notfall, bleibt getrennt");
            // R360: "May day" as transcribed from the wingman -> own flow as well; R359: "declaring emergency" without signal word -> reply with priority 0 (no "stand by")
            Take();
            var ml = new Pilot { Unit = "R3", Callsign = "Enfield 6-1", Gid = 14, Tel = At(12, Math.PI) };
            var mg = new Pilot { Unit = "R4", Callsign = "Enfield 6-2", Gid = 14, Tel = At(12.2, Math.PI) };
            var de = new Pilot { Unit = "R5", Callsign = "Enfield 7-1", Gid = 15, Tel = At(14, Math.PI) };
            (Pilots["R3"], Pilots["R4"]) = (ml, mg);
            FormFlights(new() { ml, mg });
            bool mIn = mg.Lead == ml;
            Request(mg, "May day, may day, may day, Kutaisi Approach, Enfield 6-2, engine failure", "T", false);
            var rmd = Take().Where(t => t.Role != "Info").ToList();
            Pilots.Remove("R3"); Pilots.Remove("R4");
            Request(de, "Kutaisi Approach, Enfield 7-1, declaring emergency, engine failure", "T", false);
            var rde = Take().Where(t => t.Role != "Info").ToList();
            if (!mIn || mg.Lead != null || mg.Active?.Emergency != true || rmd.Count == 0 || !rmd[0].Text.StartsWith("Enfield six two, Kutaisi Approach, roger mayday")
                || rde.Count == 0 || !rde[0].Text.Contains("roger, all traffic is holding") || rde[0].Prio != 0 || RankOf(rde[0]) != 0)
                throw new Exception($"R360/R359 May day Rottenflieger / declaring emergency: im Flug {mIn}, Lead {mg.Lead?.Callsign}, {string.Join(" | ", rmd.Concat(rde).Select(t => $"{t.Prio}:{t.Text}"))}");
            Console.WriteLine($"OK   R360/R359: \"May day\" des Rottenfliegers -> eigener Ablauf, \"declaring emergency\" mit Vorrang ({rde[0].Text[..48]}…)");

            // N40: Kutaisi goes red on approach -> diversion to Senaki on the old frequency (side Blue), order free, Senaki expects him
            Take();
            var q = new Pilot { Unit = "C2", Callsign = "Enfield 1-2", Gid = 7, Tel = At(10, Math.PI) };
            Request(q, "Kutaisi Approach, Enfield 1-2, inbound for landing", "T", false);
            UpdateQueues(new() { q });
            var inQ = ArrQueue.TryGetValue("Kutaisi", out var kq) && kq.Contains("p:C2");
            Take();
            FieldSide("Kutaisi", 1);
            var cap = Captured(q).ToList();
            if (Pick(q, null) is { } pt) Switch(q, pt);
            UpdateQueues(new() { q });
            var outQ = !ArrQueue.TryGetValue("Kutaisi", out var kq2) || !kq2.Contains("p:C2");
            Request(q, "Senaki Approach, Enfield 1-2", "T", false);
            var call = Take().Where(t => t.Role != "Info").ToList();
            if (!inQ || cap.Count != 1 || !cap[0].Text.StartsWith("Enfield one two, Kutaisi Approach, Kutaisi is closed, divert Senaki, fly heading") || !cap[0].Text.Contains("contact Senaki Approach")
                || cap[0].Side != 2 || q.Active?.F != sen || q.Pinned?.F != sen || !outQ || call.Count == 0 || !call[^1].Text.Contains("identified") || call[^1].Text.Contains("Station calling"))
                throw new Exception($"N40 Umleitung: {inQ}/{outQ} {string.Join(" | ", cap.Select(t => $"{t.Side}:{t.Text}"))} / {q.Active?.F.Name} / {string.Join(" | ", call.Select(t => t.Text))}");
            Console.WriteLine($"OK   N40: Platz erobert im Anflug -> \"{cap[0].Text}\", Senaki erwartet den Flug ({call[^1].Text[..40]}…)");
            // R360: "Pan-pan" as transcribed (hyphens) on the frequency of the now hostile Kutaisi: emergency to an own airfield, not only the hint
            var q360 = new Pilot { Unit = "C3", Callsign = "Enfield 1-3", Gid = 8, Tel = At(10, Math.PI) };
            Request(q360, "Pan-pan, pan-pan, pan-pan, Kutaisi Approach, Enfield 1-3, hydraulic failure", "SRS", false, kut);
            var r360 = Take().Where(t => t.Role != "Info").ToList();
            if (q360.Active?.F != sen || q360.Active?.Emergency != true || r360.Count == 0 || !r360[0].Text.Contains("roger pan pan"))
                throw new Exception($"R360 Pan-pan am Feindplatz: {q360.Active?.F.Name}, {string.Join(" | ", r360.Select(t => t.Text))}");
            Console.WriteLine($"OK   R360: \"Pan-pan\" auf der Frequenz des Feindplatzes -> {sen.Name} ({r360[0].Text[..40]}…)");

            // N40 AI: approach to captured Kutaisi -> not in the sequence, DIVERT once, no radio from Kutaisi
            (SimSec, stateTime, AiHook) = (5000, Clock, cmds.Add);
            aiStage.Clear(); aiSent.Clear(); ArrQueue.Clear();
            aiStage["D1"] = "inbound";
            Ai = new() { new Traffic("D1".GetHashCode(), "F-16C_50", kut.X + 6 * NM, kut.Z, 1000, Math.PI, 120, "D1", "arr:Kutaisi", true, 2) };
            var aq = new List<Tx>();
            UpdateQueues(new());
            ControlAi(new(), aq);
            ControlAi(new(), aq);
            if (ArrQueue.ContainsKey("Kutaisi") || cmds.Count(c => c == "DIVERT;D1") != 1 || aq.Count != 0 || aiStage.ContainsKey("D1"))
                throw new Exception($"N40 KI: {string.Join(",", cmds)} / {string.Join(" | ", aq.Select(t => t.Text))}");
            Console.WriteLine("OK   N40 KI: Anflug zum eroberten Platz nicht in der Reihenfolge, einmal DIVERT, kein Funk des feindlichen Platzes");
        }
        finally { (SimLog, Fields, Tower.All, Ai, SimSec, stateTime, AiHook) = (log0, fs0, all0, ai0, ss0, st0, null); aiStage.Clear(); aiSent.Clear(); ArrQueue.Clear(); Take(); }
    }

    /// Landing sequence: three AI approaches by distance, low fuel moves to the front.
    static void QueueTest()
    {
        var fld = Airfield.Kutaisi();
        Fields = new() { fld };
        Traffic Arr(string g, double nm) => new(g.GetHashCode(), "F-16C_50", fld.X + nm * NM, fld.Z, 1500, 0, 150, g, "arr:Kutaisi");
        Ai = new() { Arr("A3", 18), Arr("A1", 10), Arr("A2", 14) };
        UpdateQueues(new());
        var q = string.Join(",", ArrQueue["Kutaisi"]);
        if (q != "ai:A1,ai:A2,ai:A3") throw new Exception("Reihenfolge: " + q);
        AiFuel["A3"] = 0.15;   // R298: minimum fuel, no priority
        UpdateQueues(new());
        if (string.Join(",", ArrQueue["Kutaisi"]) != "ai:A1,ai:A2,ai:A3") throw new Exception("KI mit minimum fuel vorgezogen (R298): " + string.Join(",", ArrQueue["Kutaisi"]));
        AiFuel["A3"] = 0.08;   // MAYDAY FUEL
        UpdateQueues(new());
        q = string.Join(",", ArrQueue["Kutaisi"]);
        if (q != "ai:A3,ai:A1,ai:A2") throw new Exception("Spritmangel vorziehen: " + q);
        Console.WriteLine($"OK   Landereihenfolge {q} (A3 Spritmangel vorgezogen)");
        // A29: player with empty tank does not move up silently, not even after "minimum fuel" (emergency only)
        var pel = new Telemetry(1500, 1500, 100, 0, fld.X + 12 * NM, fld.Z, 0, 0, 0);
        var twP = new Tower(fld, "Enfield 1-1");
        twP.Load(new Tower.State(Phase.Inbound, "25", null, false, false, 0, null, "", false, false, false, false, null, 0, 0, null, true, false, null, null, 0, true), pel, 0);
        var plP = new Pilot { Unit = "P1", Fuel = 0.05, Active = twP, Tel = pel };
        UpdateQueues(new() { plP });
        var qp = ArrQueue["Kutaisi"];
        if (qp.IndexOf("p:P1") < qp.IndexOf("ai:A1")) throw new Exception("Spieler ohne Meldung vorgezogen: " + string.Join(",", qp));
        twP.OnTranscript("Kutaisi Approach, Enfield 1-1, minimum fuel", pel, Array.Empty<Traffic>(), 1);
        UpdateQueues(new() { plP });
        qp = ArrQueue["Kutaisi"];
        if (qp.IndexOf("p:P1") < qp.IndexOf("ai:A1")) throw new Exception("Spieler mit minimum fuel vorgezogen (kein Vorrang, AIM 5-5-15): " + string.Join(",", qp));
        twP.OnTranscript("Kutaisi Approach, Enfield 1-1, mayday mayday mayday fuel", pel, Array.Empty<Traffic>(), 2);
        UpdateQueues(new() { plP });
        qp = ArrQueue["Kutaisi"];
        if (qp.IndexOf("p:P1") > qp.IndexOf("ai:A1")) throw new Exception("Spieler mit Notfall nicht vorgezogen: " + string.Join(",", qp));
        // R37: MAYDAY in the air -> other players at the airfield hold (with the emergency's distance), PAN priority only in the sequence
        {
            var twO = new Tower(fld, "Enfield 1-2");
            var plO = new Pilot { Unit = "P2", Active = twO, Tel = pel with { X = fld.X - 20 * NM } };
            Prep(plO, twO, new() { plP, plO });
            var may = (twO.OtherEmergency, Math.Round(twO.EmergencyNm));
            twP.OnTranscript("Kutaisi Approach, Enfield 1-1, pan pan, pan pan, pan pan, hydraulic failure", pel, Array.Empty<Traffic>(), 3);
            Prep(plO, twO, new() { plP, plO });
            UpdateQueues(new() { plP });
            qp = ArrQueue["Kutaisi"];
            if (may != (true, 12) || twO.OtherEmergency || qp.IndexOf("p:P1") > qp.IndexOf("ai:A1"))
                throw new Exception($"Mayday/Pan für andere: Mayday {may}, Pan hält andere {twO.OtherEmergency}, Reihenfolge {string.Join(",", qp)}");
            // Emergency: nearest own airfield with runway from 1800 m (foreign closer and own with short runway not), call with distress signal, position, altitude, heading (A30)
            var fs0 = Fields;
            Airfield Fld(string name, double nm, int side, double len)
            {
                var f = Airfield.Kutaisi();
                (f.Name, f.X, f.Side, f.Ends) = (name, fld.X + nm * NM, side, f.Ends.Select(e => e with { Len = len }).ToList());
                return f;
            }
            Fields = new() { Fld("Red", 5, 1, 2500), Fld("Short", 10, 2, 1000), Fld("Blue", 30, 2, 2500), Fld("Neutral", 40, 0, 2500) };
            var ef = EmergencyField(pel with { X = fld.X }, 2)?.Name;
            Fields = fs0;
            var call = PilotCall(fld, "Approach", new Pilot { Callsign = "Enfield 1-1", Tel = plP.Tel, Type = "F-16C_50", Fuel = 0.3 }, "mayday mayday mayday, engine failure, request immediate landing");   // R244: type, fuel, persons
            if (ef != "Blue" || !Regex.IsMatch(call, @"^MAYDAY MAYDAY MAYDAY, Kutaisi Approach, Enfield 1 1, Viper, engine failure, 12 miles north of Kutaisi, \d+ feet, heading \d{3}, 25 minutes fuel, one soul on board, request immediate landing\.$"))
                throw new Exception($"Notfall-Platz {ef} / Spruch {call}");
            var gcall = PilotCall(fld, "Ground", new Pilot { Callsign = "Enfield 1-1", Tel = new Telemetry(fld.Elev, 0, 0, 0, fld.X, fld.Z, 0, 0, 0), Type = "F-16C_50" }, "mayday mayday mayday, engine failure, request immediate landing");
            if (gcall != "MAYDAY MAYDAY MAYDAY, Kutaisi Ground, Enfield 1 1, engine failure, shutting down.") throw new Exception("R300 Boden-Notruf: " + gcall);
            Console.WriteLine($"OK   Notfall: MAYDAY hält andere ({may.Item2} NM), PAN nur Vorrang, nächster eigener Platz {ef}, \"{call}\"");
            // R275: first call to Departure/Approach with altitude or position and altitude (FAA JO 7110.65 5-2-17, AIM 4-1-13)
            var pc1 = PilotCall(fld, "Departure", new Pilot { Callsign = "Enfield 1-1", Tel = plP.Tel }, "airborne, climbing"); var pc2 = PilotCall(fld, "Approach", new Pilot { Callsign = "Enfield 1-1", Tel = plP.Tel }, "inbound for landing");
            if (!Regex.IsMatch(pc1, @"^Kutaisi Departure, Enfield 1 1, airborne, passing \d+ feet, climbing\.$") || !Regex.IsMatch(pc2, @"^Kutaisi Approach, Enfield 1 1, 12 miles north, \d+ feet, inbound for landing\.$")) throw new Exception($"Erstanruf mit Höhe: {pc1} / {pc2}");
            Console.WriteLine($"OK   Erstanruf mit Höhe: \"{pc1}\" / \"{pc2}\"");
        }
        // Newcomers by distance before waiting aircraft with holding point further out, never before approaching ones; then fixed order
        AiFuel.Clear(); ArrQueue.Clear();
        Ai = new() { Arr("A1", 10), Arr("A2", 14), Arr("A3", 18) };
        UpdateQueues(new());
        Holds["ai:A3"] = (fld.X + 18 * NM, fld.Z, 4000);   // A3 circles
        Ai.Add(Arr("A4", 16));
        UpdateQueues(new());
        var q1 = string.Join(",", ArrQueue["Kutaisi"]);
        Holds["ai:A4"] = (fld.X + 20 * NM, fld.Z, 3000);   // A4 circles further out than A3: stays ahead anyway
        Ai.Add(Arr("A5", 5));   // closer than A1, A2 (already approaching): behind them
        UpdateQueues(new());
        var q2 = string.Join(",", ArrQueue["Kutaisi"]);
        Holds.Clear();
        if (q1 != "ai:A1,ai:A2,ai:A4,ai:A3" || q2 != "ai:A1,ai:A2,ai:A5,ai:A4,ai:A3") throw new Exception($"Reihenfolge: {q1} / {q2}");
        Console.WriteLine($"OK   Reihenfolge: {q1}, dann {q2}");
        // R46: player predecessor vectored to final: no. 2 far enough behind -> radar vectoring instead of holding, close behind stays in holding; Heavy detected
        {
            Ai = new(); ArrQueue.Clear();
            Telemetry At(double nm) => new(1500, 1500 - fld.Elev, 128, 0, fld.X + nm * NM, fld.Z, 0, 0, 0);
            var twL = new Tower(fld, "Enfield 1-1");
            var plL = new Pilot { Unit = "L1", Type = "KC-135", Active = twL, Tel = At(12) };   // without break: instrument approach
            var twF = new Tower(fld, "Enfield 1-2");
            var plF = new Pilot { Unit = "F1", Type = "FA-18C_hornet", Active = twF, Tel = At(45) };
            var two = new List<Pilot> { plL, plF };
            Prep(plL, twL, two); twL.Tick(plL.Tel, Array.Empty<Traffic>(), 0);
            twL.OnTranscript("Kutaisi Approach, Enfield 1-1, inbound for landing", plL.Tel, Array.Empty<Traffic>(), 1);
            UpdateQueues(two);
            Prep(plF, twF, two);
            var (spFar, ahead, hv) = (twF.Spaced, twF.AheadR, twF.AheadHeavy);
            plF.Tel = At(13);
            Prep(plF, twF, two);
            var spNear = twF.Spaced;
            plF.Tel = At(45);
            Prep(plF, twF, two); twF.Tick(plF.Tel, Array.Empty<Traffic>(), 0);
            var inb = twF.OnTranscript("Kutaisi Approach, Enfield 1-2, inbound for landing", plF.Tel, Array.Empty<Traffic>(), 1)[0].Text;
            ArrQueue.Clear();
            if (!spFar || spNear || ahead < 10 * NM || !hv || inb.Contains("hold") || !twF.Vectoring)
                throw new Exception($"R46 Staffelung hinter Spieler: 45 NM gestaffelt {spFar}, 13 NM {spNear}, Vordermann {ahead / NM:0.0} NM Heavy {hv}: {inb}");
            Console.WriteLine($"OK   R46 Nr. 2 hinter Spieler im Anflug ({ahead / NM:0} NM Weg, Heavy): aus 45 NM Radarführung, aus 13 NM Warteschleife");
        }
        // own AI flight member (same DCS group ID) is not traffic ("give way to the FA-18C" while taxiing)
        var st = stateTime; stateTime = Clock;
        Ai = new() { Arr("Ford", 0.01), Arr("Other", 0.02) }; AiGid["Ford"] = 7;
        var tf = TrafficFor(new Pilot { Gid = 7 });
        stateTime = st; AiGid.Clear();
        if (tf.Count != 1 || tf[0].Group != "Other") throw new Exception("KI-Rottenflieger als Verkehr: " + string.Join(",", tf.Select(a => a.Group)));
        Console.WriteLine("OK   eigener KI-Rottenflieger ist kein Verkehr");
        {   // Escort detection: 60 s streak in formation, short gaps tolerated, ground/crossing/high traffic never
            double D2R = Math.PI / 180;
            Telemetry Me(double agl = 900) => new(agl + 100, agl, 120, 90 * D2R, 0, 0, 0, 0, 0);
            Traffic Pt(double behindNm, double hdgDeg = 90, double upFt = 0) => new(5, "F-15C", 0, -behindNm * NM, 100 + 900 + upFt * 0.3048, hdgDeg * D2R, 130);
            HashSet<int> Run(Dictionary<int, (double Since, double Last)> f, int from, int to, Func<int, Traffic> pt, Telemetry? me = null)
            {
                var r = new HashSet<int>();
                for (int s = from; s <= to; s++) r = Escorts(f, me ?? Me(), new[] { pt(s) }, s);
                return r;
            }
            var form = new Dictionary<int, (double Since, double Last)>();
            var r59 = Run(form, 0, 59, _ => Pt(1)); var r60 = Run(form, 60, 60, _ => Pt(1));
            var fGap = new Dictionary<int, (double Since, double Last)>();   // turns 60 deg away for 10 s (gap), then back
            var rGap = Run(fGap, 0, 100, s => s is >= 30 and < 40 ? Pt(1, 150) : Pt(1));
            var fFar = new Dictionary<int, (double Since, double Last)>();
            var rFar0 = Run(fFar, 0, 70, _ => Pt(1)); var rFar1 = Run(fFar, 71, 95, _ => Pt(4)); var rFar2 = Run(fFar, 96, 130, _ => Pt(1)); var rFar3 = Run(fFar, 131, 156, _ => Pt(1));
            var rCross = Run(new(), 0, 120, _ => Pt(1, 180)); var rHigh = Run(new(), 0, 120, _ => Pt(1, 90, 3000));
            var rGnd = Run(new(), 0, 120, _ => Pt(1), Me(0));
            if (r59.Count != 0 || !r60.Contains(5) || !rGap.Contains(5) || !rFar0.Contains(5) || rFar1.Count != 0 || rFar2.Count != 0 || !rFar3.Contains(5) || rCross.Count != 0 || rHigh.Count != 0 || rGnd.Count != 0)
                throw new Exception($"Eskorte erkannt: 59 s {r59.Count}, 60 s {r60.Count}, Kurslücke {rGap.Count}, 4 NM weg {rFar1.Count}, neuer Streak {rFar2.Count}/{rFar3.Count}, Kreuzer {rCross.Count}, 3000 ft höher {rHigh.Count}, am Boden {rGnd.Count}");
            Console.WriteLine("OK   Eskorte: 60 s im Verband, kurze Lücken (<20 s) egal, 4 NM weg/Kreuzer/3000 ft höher/am Boden nie");
        }
        // A121: tanker turn to everyone (Gid 0), otherwise to the player's group
        var (txAll, txOwn) = (OpsTx(new Pilot { Gid = 7 }, new("Tanker", "Texaco", "Texaco, turning right.", All: true)), OpsTx(new Pilot { Gid = 7 }, new("Tanker", "Texaco", "x")));
        if (txAll.Gid != 0 || txOwn.Gid != 7) throw new Exception($"Tanker-Kurve an alle: Gid {txAll.Gid} / {txOwn.Gid}");
        Console.WriteLine("OK   Tanker-Kurve an alle");
        // A114/N46: threat behind a threat (~8 s) still spoken; "radar contact" after check-in (takeoff, "splash one") no second check-in, after check-out again
        {
            var ap = new Pilot();
            Ops.Call Aw(string s) => new("AWACS", "Overlord", $"Enfield one one, Overlord, {s}.");
            foreach (var s in new[] { "radar contact, picture clean", "radar contact, picture clean", "threat, group BRAA zero nine zero, 20 miles, hot, Flanker", "radar contact, picture clean", "copy checking out, good day", "radar contact, picture clean" }) AwacsNote(ap, Aw(s));
            var rows = string.Join(" | ", ap.Ops.Debrief.Select(d => d[16..]));
            if (OpsTx(ap, Aw("threat, group BRAA zero nine zero, 20 miles, hot, Flanker")).MaxAge < 10 || rows != "check-in | threat BRAA zero nine zero, 20 miles, hot, Flanker | check-out | check-in")
                throw new Exception($"AWACS MaxAge {OpsTx(ap, Aw("threat, group BRAA zero nine zero, 20 miles, hot, Flanker")).MaxAge} / Debriefing {rows}");
        }
        Console.WriteLine("OK   AWACS Threat-Alter und ein Check-in");
        // R15: Ops.MagVar follows the map (Caucasus 6, otherwise mean of the airfields without the Kutaisi placeholder)
        {
            var th = Airfield.Theatre;
            var rw13 = new[] { ("13", -131 * Math.PI / 180, 0.0, 0.0, 2400.0) };
            Airfield.Theatre = "Caucasus"; var mc = new[] { Airfield.Kutaisi(), Airfield.FromDcs("Batumi", 0, 0, 10, rw13) };
            Airfield.Theatre = "Syria"; var ms = new[] { Airfield.Kutaisi(), Airfield.FromDcs("Hatay", 0, 0, 10, rw13), Airfield.FromDcs("Aleppo", 0, 0, 10, rw13) };
            ms[1].MagVar = 2; ms[2].MagVar = 4; // with the Kutaisi placeholder it would be (6+2+4)/3 = 4
            var (vc, vs, v0) = (MapMagVar(mc), MapMagVar(ms), MapMagVar(new[] { Airfield.Kutaisi() }));
            Airfield.Theatre = th;
            if (vc != 6 || vs != 3 || v0 != 6) throw new Exception($"Missweisung je Karte: {vc} {vs} {v0}");
            Console.WriteLine("OK   Ops.MagVar je Karte: Kaukasus 6, Syrien 3 (Mittel 2/4, Kutaisi-Platzhalter nicht mitgezählt)");
        }
        {   // Pace per voice: every bundled voice is calibrated (new voice: measure duration, enter factor 11.5 s / duration)
            var dir = Path.Combine(Root, "models");
            var miss = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.onnx").Select(Path.GetFileNameWithoutExtension).Where(m => !VoicePace.ContainsKey(m!)).ToList() : new();
            if (miss.Count > 0) throw new Exception("Stimme ohne Tempo-Faktor (VoicePace): " + string.Join(", ", miss));
            Console.WriteLine("OK   Tempo je Stimme eingemessen");
        }
        Carrier.Boats = new() { new("CVN-75", "CV", "CVN_75", 0, 0, 0, 0, 2, 127.5, "75X", "11"), new("Kuznetsov", "RU", "KUZNECOW", 0, 0, 0, 0, 1, 0, "", "") };
        var np = string.Join(",", NearPlaces(null, 2));
        var ci = CheckIn(new Pilot { Type = "FA-18C_hornet", Fuel = 0.6, Tel = new Telemetry(18000 * 0.3048, 0, 150, 0, 0, 35 * NM, 0, 0, 0) });
        // R24: no land tower on the deck: "Ground: request startup" from the wheel -> hint from the carrier only, no airfield, no Ground; Enter without suggestion
        var dp = new Pilot { Unit = "U9", Callsign = "Enfield 3-1", Type = "FA-18C_hornet", Tel = new Telemetry(20, 0, 10, 0, 50, 0, 0, 0, 0) };
        dp.Boat.Tick(MeOf(dp), 0);
        while (SayQueue.TryTake(out _)) { }
        Request(dp, "Ground: request startup", "RAD", true);
        var dtx = new List<Tx>();
        while (SayQueue.TryTake(out var dt)) dtx.Add(dt);
        var dsl = dp.Boat.Suggest(dp.Tel);
        // Case III after the catapult: radio wheel "Approach: airborne, climbing" goes to the carrier's Departure, not to the land Approach
        Carrier.Sky = (true, 200, 20000);
        dp.Tel = new Telemetry(150, 150, 120, 0, 2 * NM, 0, 0, 0, 0);
        dp.Boat.Tick(MeOf(dp), 1);
        Request(dp, "Approach: airborne, climbing", "RAD", true);
        Carrier.Sky = (false, 0, 80000);
        var atx = new List<Tx>();
        while (SayQueue.TryTake(out var at)) atx.Add(at);
        dp.Boat.Leave();
        Carrier.Boats = new();
        if (dp.Active != null || dsl != null || !dtx.Any(t => t.Role == "Info" && t.Text.Contains("Deckcrew")) || dtx.Any(t => !t.Pilot && t.Role != "Info")
            || !atx.Any(t => t.Role == "Carrier" && t.Text.Contains("Departure, radar contact")))
            throw new Exception($"R24 Deck: {dp.Active?.F.Name} {string.Join(" | ", dtx.Concat(atx).Select(t => $"{t.Role}:{t.Text}"))}");
        Console.WriteLine("OK   R24: auf dem Deck kein Land-Tower (Funkrad \"Ground: request startup\" -> Hinweis Deckcrew)");
        if (ci != $"checking in, mother's {90 - Ops.MagVar:000} for 35, angels 18, state 6.5") throw new Exception("Check-in Funkrad: " + ci);
        Console.WriteLine("OK   Funkrad-Check-in: " + ci);
        // R28: ball call of the pilot voice with type and fuel, without station in front; station only at check-in
        var bcs = CarrierCall("Paddles", "Enfield 1-1", BallCall(new Pilot { Type = "FA-18C_hornet", Fuel = 0.48 }, "ball")) + " | " + CarrierCall("Marshal", "Enfield 1-1", "checking in, angels 18")
                  + " | " + BallCall(new Pilot { Type = "F-16C_50" }, "Clara");
        if (bcs != "Enfield 1 1, Hornet ball, 5.2. | Marshal, Enfield 1 1, checking in, angels 18. | F-16C Clara, 7.2") throw new Exception("Ball-Call Pilotenstimme: " + bcs);
        Console.WriteLine("OK   R28 Ball-Call: " + bcs);
        // Save session: holding at the airfield, carrier stack, AWACS, debriefing -> new app takes over; 5 NM away (mission restart) not
        var (sf, sp) = (SessionFile, new Pilot { Unit = "U1", Callsign = "Ford 5-1", Tel = new Telemetry(1500, 1500, 100, 0, 1000, 2000, 0, 0, 0) });
        SessionFile = Path.Combine(Path.GetTempPath(), "DcsTheatreControl-Session-test.json");
        sp.Active = TowerFor(sp, Fields[0]);
        sp.Active.Load(new Tower.State(Phase.Inbound, "25", null, false, true, 4000, new[] { 1.0, 2.0 }, "CRP", false, true, false, false, null, 0, 0, null, true, false, null, null, 1, true), sp.Tel, 0);
        sp.Boat.Load(new Carrier.State(1, 1, 3, 500, "CVX", "Ford five one", 0, false, false));
        sp.Ops.Debrief.Add("Träger LSO: (OK) 3-wire");
        var (ms21, at21) = (missionSec, Atis.ToDictionary(a => a.Key, a => a.Value));
        (missionSec, Atis[Fields[0].Name]) = (500, new AtisInfo { Letter = 'N' });   // LA21: mission run time and identifier at saving
        Pilots["U1"] = sp; (savedAt, saved) = (-99, new()); SaveSession(); Pilots.Remove("U1"); sp.Boat.Leave(); saved = null;
        var (rp, far) = (new Pilot { Unit = "U1", Callsign = "Ford 5-1", Tel = sp.Tel with { X = 1500 } }, new Pilot { Unit = "U1", Tel = sp.Tel with { X = 5 * NM } });
        Atis.Clear(); missionSec = 20;   // LA21: restarted mission (run time smaller), same spot: nothing taken over
        var rs = new Pilot { Unit = "U1", Callsign = "Ford 5-1", Tel = sp.Tel with { X = 1500 } }; RestoreSession(rs); saved = null;
        bool restart = rs.Active == null && rs.Ops.Debrief.Count == 0 && Atis.Count == 0;
        missionSec = 510;
        RestoreSession(far); saved = null;
        RestoreSession(rp); saved = null;
        File.Delete(SessionFile); SessionFile = sf;
        bool restored = rp.Active?.Phase == Phase.Inbound && rp.Active.HoldInfo?.Ft == 4000 && rp.Active.Following && rp.Boat.Stage == 1 && rp.Ops.Debrief.Count == 1;
        restored &= restart && Atis.TryGetValue(Fields[0].Name, out var n21) && n21.Letter == 'N';   // LA21: identifier N stays after the app restart
        missionSec = ms21; Atis.Clear(); foreach (var (k21, v21) in at21) Atis[k21] = v21;
        var vt = new Tower(Fields[0], "Ford 5-1");   // Radar vectoring was running (not in holding): re-plan instead of radio silence
        vt.Load(new Tower.State(Phase.Inbound, "25", null, false, false, 0, null, "", false, false, false, false, null, 0, 0, null, true, false, null, null, 0, true, Vectoring: true),
                new Telemetry(1500, 1200, 120, Math.PI, Fields[0].X + 15 * NM, Fields[0].Z, 0, 0, 0), 0);
        restored &= vt.Vectoring;
        rp.Boat.Leave();
        if (!restored || far.Active != null || far.Boat.Stage != 0) throw new Exception($"Sitzung: {rp.Active?.Phase}/{rp.Boat.Stage}/{rp.Ops.Debrief.Count}, weit weg {far.Active?.Phase}, Neustart {restart}");
        Console.WriteLine("OK   Sitzung: Phase, Holding, Träger-Stack, Debriefing, ATIS-Kennung nach Neustart übernommen; Missions-Neustart (Ort oder Laufzeit) nicht");
        if (np != "CVN-75,Kutaisi") throw new Exception("Platz wählen mit Träger: " + np);
        Console.WriteLine("OK   Platz wählen: eigener Träger in der Liste");
        if (AoaDeg(8.1) != 8.1 || Math.Abs(AoaDeg(0.1414) - 8.1) > 0.01) throw new Exception("AoA Grad/rad");
        Console.WriteLine("OK   AoA: 8.1 bleibt Grad, 0.1414 rad -> 8.1°");
        Ai = new(); AiFuel.Clear(); ArrQueue.Clear(); Fields = new();
        // A3: called airfield only as station (start of call, before Tower …), not "clearance to Batumi"/"contact …"; on an airfield frequency this airfield applies
        var kut = Airfield.Kutaisi();
        Airfield Af(string name, double nm) => new() { Name = name, X = kut.X + nm * NM, Z = kut.Z };
        var (bat, kc, kp) = (Af("Batumi", 50), Af("Krasnodar-Center", 300), Af("Krasnodar-Pashkovsky", 310));
        Fields = new() { kut, bat, kc, kp };
        var nearKp = new Telemetry(0, 0, 0, 0, kut.X + 320 * NM, kut.Z, 0, 0, 0);
        var called = new[] { Called("Ground, Enfield 1-1, request IFR clearance to Batumi", nearKp, null), Called("Contact Kutaisi Approach two six six decimal five, Enfield 1-1", nearKp, null),
                             Called("Kutaisi Tower, Enfield 1-1, ready for departure", nearKp, bat), Called("Tower: Batumi Tower, Enfield 1-1", nearKp, null),
                             Called("Enfield 1-1, Krasnodar Tower, inbound", nearKp, kc), Called("Krasnodar Tower, Enfield 1-1", nearKp, null), Called("Krasnodar Center Approach, Enfield 1-1", nearKp, null) };
        SimLog = new();   // Request without log file
        var pk = new Pilot { Unit = "U9", Callsign = "Enfield 1-1", Tel = new Telemetry(kut.Elev, 0, 0, 0, kut.X, kut.Z, 0, 0, 0) };
        Request(pk, "Ground, Enfield 1-1, request IFR clearance to Batumi", "T", false);
        var clr = SayQueue.TryTake(out var tc) ? tc.Text : "";
        bool stays = pk.Active?.F == kut;
        Request(pk, "Batumi Tower, Enfield 1-1, ready for departure", "T", false, kut);   // on the Kutaisi frequency
        var hint = SayQueue.TryTake(out tc) ? tc.Text : "";
        stays &= pk.Active?.F == kut && pk.Pinned?.F == kut;
        while (SayQueue.TryTake(out _)) { }
        (SimLog, Fields) = (null, new());
        if (called[0] != null || called[1] != null || called[2] != kut || called[3] != bat || called[4] != kc || called[5] != kp || called[6] != kc || !stays
            || !clr.StartsWith("Enfield one one, Kutaisi Ground, cleared") || hint != "Enfield one one, this is Kutaisi Tower, you are on Kutaisi frequency, contact Batumi Tower two six five decimal zero.")
            throw new Exception($"Gerufener Platz: {string.Join(",", called.Select(f => f?.Name ?? "-"))} / {pk.Active?.F.Name} / {clr} / {hint}");
        Console.WriteLine("OK   Gerufener Platz: nur als Station; Clearance nach Batumi antwortet Kutaisi, Batumi auf Kutaisi-Frequenz -> Frequenzhinweis");
        // #76: "Rota, Hawk 1-1" (whisper hearing "Roger, Hawk 1-1") is an acknowledgement, not a call to Rota Intl; real calls to Rota stay calls
        var rota = Af("Rota Intl", 50);
        Fields = new() { kut, rota };
        SimLog = new();
        var pr76 = new Pilot { Unit = "U10", Callsign = "Hawk 1-1", Tel = new Telemetry(kut.Elev, 0, 0, 0, kut.X, kut.Z, 0, 0, 0) };
        Request(pr76, "Kutaisi Tower, Hawk 1-1, request taxi", "T", false);
        while (SayQueue.TryTake(out _)) { }
        string Say76(string t) { Request(pr76, t, "T", false, kut); return SayQueue.TryTake(out var q) ? q.Text : ""; }
        var (r76a, r76b, r76c) = (Say76("Rota, Hawk 1-1."), Say76("Rota Approach, Hawk 1-1, request landing."), Say76("Rota Tower, Hawk 1-1, ready for departure."));
        var r76d = Called("Rota, Hawk 1-1, request landing", null, kut);
        while (SayQueue.TryTake(out _)) { }
        (SimLog, Fields) = (null, new());
        if (r76a.Contains("contact Rota") || !r76b.Contains("contact Rota") || !r76c.Contains("contact Rota") || r76d != rota)
            throw new Exception($"Rota-Bestätigung: [{r76a}] [{r76b}] [{r76c}] {r76d?.Name}");
        Console.WriteLine("OK   Marianen (#76): \"Rota, Hawk 1-1\" ist eine Bestätigung, \"Rota Approach/Tower\" und \"Rota, ... request landing\" bleiben Anrufe");
        // Center: "Tbilisi Control, ..." is a call to the Center, not to an airfield Tbilisi (its Approach stays one); the name changes with the map
        var tbi = Af("Tbilisi", 60);
        Fields = new() { kut, tbi, bat };
        var nearTbi = new Telemetry(0, 0, 0, 0, tbi.X, tbi.Z, 0, 0, 0);
        var cenCalls = new[] { Called("Tbilisi Control, Enfield 1-1, checking in", nearTbi, null), Called("Rostov Control, Enfield 1-1, request direct Batumi", nearTbi, null), Called("Tbilisi Approach, Enfield 1-1", nearTbi, null),
                               Called("Enfield 1-1, contact Tbilisi Control two six eight decimal five", nearTbi, null) };
        var thCen = Airfield.Theatre;
        Airfield.Theatre = "Nevada";
        var cenNv = Called("Los Angeles Center, Enfield 1-1, checking in", nearTbi, null);
        Airfield.Theatre = thCen;
        Fields = new();
        if (cenCalls[0] != null || cenCalls[1] != null || cenCalls[2] != tbi || cenCalls[3] != null || cenNv != null)
            throw new Exception($"Center-Anruf: {string.Join(",", cenCalls.Append(cenNv).Select(f => f?.Name ?? "-"))}");
        Console.WriteLine("OK   Center: \"Tbilisi Control\" / \"Rostov Control\" / \"Los Angeles Center\" rufen keinen Platz, \"Tbilisi Approach\" schon");
        // Whole multi-part name (Golf, real data, --mptest crash): "Ras Al Khaimah Intl Approach" matched only "intl", the nearer Fujairah Intl replied with its runway 29
        var rak = Airfield.FromDcs("Ras Al Khaimah Intl", -62870.9, -30497.6, 21.6, new[] { ("35", 0.25816, -61624.5, -30795.6, 2562.0) });
        var fuj = Airfield.FromDcs("Fujairah Intl", -118114.8, 9254.5, 18.5, new[] { ("29", 1.17453, -117532.0, 7939.3, 2877.0) });
        Fields = new() { rak, fuj };
        var nearFuj = new Telemetry(3000, 3000, 150, 0, rak.X + 30 * NM * Math.Cos(110 * Math.PI / 180), rak.Z + 30 * NM * Math.Sin(110 * Math.PI / 180), 0, 0, 0);   // 21 NM from Fujairah
        var gulf = new[] { Called("Ras Al Khaimah Intl Approach, Colt 1-1, inbound for landing", nearFuj, null), Called("Ras Al Khaimah Approach, Colt 1-1", nearFuj, null),
                           Called("Fujairah Intl Approach, Colt 1-1", nearFuj, null), Called("Colt 1-1, contact Ras Al Khaimah Intl Approach", nearFuj, null) };
        if (gulf[0] != rak || gulf[1] != rak || gulf[2] != fuj || gulf[3] != null)
            throw new Exception("Gerufener Platz mit mehrteiligem Namen: " + string.Join(",", gulf.Select(f => f?.Name ?? "-")));
        Console.WriteLine("OK   Gerufener Platz: \"Ras Al Khaimah Intl Approach\" ist Ras Al Khaimah, nicht das nähere Fujairah Intl");
        // K6: whole call name (Radio.lua) beats name parts, "Krasnodar Tower" -> Center, although Pashkovsky is nearer; "Minvody Approach" (Called and Addressed)
        var mv = Airfield.FromDcs("Mineralnye Vody", kut.X + 330 * NM, kut.Z, 320, new[] { ("12", 0.0, kut.X + 330 * NM, kut.Z, 3000.0) });
        (kc.Callsign, kp.Callsign, mv.Callsign) = ("Krasnodar", "Pashkovsky", "Minvody");
        Fields = new() { kut, bat, kc, kp, mv };
        var k6 = new[] { Called("Krasnodar Tower, Enfield 1-1", nearKp, null), Called("Pashkovsky Tower, Enfield 1-1", nearKp, null), Called("Minvody Approach, Enfield 1-1", nearKp, null) };
        var sa = new Tower(mv, "Enfield 1-1").SayAgain("Minvody Approach, Enfield 1-1, inbound for landing", 0)[0];
        Fields = new();
        if (k6[0] != kc || k6[1] != kp || k6[2] != mv || sa.Role != "Approach" || sa.Text != "Enfield one one, Minvody Approach, say again.")
            throw new Exception($"Rufname: {string.Join(",", k6.Select(f => f?.Name ?? "-"))} / {sa.Role}: {sa.Text}");
        Console.WriteLine("OK   Rufname: \"Krasnodar Tower\" -> Center, \"Pashkovsky Tower\" -> Pashkovsky, \"Minvody Approach\" -> Mineralnye Vody");
        // K2/K4: spoken airfield frequency: called (without SRS data), tuned (last called first, deselected does not count), otherwise VHF; request names it
        var kr = Airfield.Kutaisi(); (kr.Uhf, kr.Vhf) = (263, 134);
        var pf = new Pilot { Unit = "U8", Callsign = "Enfield 1-1", Id = 9, CalledOn = 263, Tel = new Telemetry(kr.Elev, 0, 0, 0, kr.Ramps[0].X, kr.Ramps[0].Z, 0, 0, 0) };
        var spk = new List<double> { SpokenFreq(kr, pf), SpokenFreq(kr, new Pilot()), SpokenFreq(new Airfield { Uhf = 263 }, new Pilot()), SpokenFreq(kut, pf), SpokenFreq(kr, pf, "AWACS") };
        Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
        string Radios(string a, string b) => $$$"""{"MsgType":1,"Clients":[{"ClientGuid":"g","Name":"x","RadioInfo":{"unitId":9,"radios":[{"freq":{{{a}}}},{"freq":{{{b}}}}]}}]}""";
        Srs.OnServerMessage(Radios("134000000", "263000000"));
        spk.Add(SpokenFreq(kr, pf));
        pf.CalledOn = 251.5; spk.Add(SpokenFreq(kr, pf));
        Srs.OnServerMessage(Radios("251500000", "134000000"));
        pf.CalledOn = 263; spk.Add(SpokenFreq(kr, pf));
        Srs.OnServerMessage(Radios("261000000", "251500000")); spk.Add(SpokenFreq(kr, pf));   // SRS state still from the old airfield: the called one
        Srs = null;
        (SimLog, Fields) = (new(), new() { kr });
        Request(pf, "Kutaisi Tower, Enfield 1-1, request startup", "T", false, kr);
        var k2 = SayQueue.TryTake(out tc) ? tc.Text : "";
        while (SayQueue.TryTake(out _)) { }
        (SimLog, Fields) = (null, new());
        // R104: Ground and Tower on the same map frequency -> Ground replies directly (earlier "contact Kutaisi Ground two six three decimal zero"), the heard frequency arrives at the Tower
        if (!spk.SequenceEqual(new double[] { 263, 134, 263, 0, 0, 263, 134, 134, 263 }) || pf.Active?.HeardOn != 263 || !k2.Contains("Kutaisi Ground, start up approved") || k2.Contains("contact"))
            throw new Exception($"Gesprochene Frequenz: {string.Join(" ", spk)} / {pf.Active?.HeardOn} / {k2}");
        Console.WriteLine("OK   Gesprochene Frequenz: gerufen 263.0, sonst VHF 134.0, gerastet (abgewählte UHF zählt nicht, ohne gerastete Platzfrequenz die gerufene); Tower angerufen, Ground antwortet auf derselben Frequenz");
        {   // LA10 (log Nellis): expected next call below 0.65 is accepted from 0.50 ("Overhead." 0.60 after "report overhead" -> join), below 0.50 or unexpected -> say again;
            // LA11: the SRS frequency of the call picks the controller ("Join fire." 0.23 on 385.4 after the handover to the Tower -> Approach)
            var k10 = Airfield.Kutaisi();
            (k10.Own["Ground"], k10.Own["Tower"], k10.Own["Approach"], k10.Own["Departure"]) = (new[] { 275.8 }, new[] { 327.0 }, new[] { 385.4 }, new[] { 385.4 });
            var p10 = new Pilot { Unit = "U10", Callsign = "Trident 5-1", Id = 10, Tel = new Telemetry(k10.Elev + 900, 900, 150, 254 * Math.PI / 180, k10.X, k10.Z, 0, 0, 0) };
            (SimLog, Fields) = (new(), new() { k10 });
            var r10 = new List<string>();
            foreach (var (said, c10, fq) in new[] { ("Tower: Kutaisi Tower, Trident 5-1. Overhead.", 0.60, 327.0), ("Tower: Kutaisi Tower, Trident 5-1. Overhead.", 0.45, 327.0),
                                                    ("Tower: Trident 5-1, request startup.", 0.60, 327.0), ("Join fire.", 0.23, 385.4) })
            {
                var t10 = TowerFor(p10, k10);
                t10.Load(t10.Save() with { Phase = Phase.Entering, NavName = "overhead", Nav = new[] { k10.X, k10.Z } }, p10.Tel, Now());
                (p10.Expect, p10.CalledOn) = (("Tower", "report overhead", Now() + 300), fq);
                Request(p10, said, "SRS", false, k10, c10);
                r10.Add(string.Join(" | ", SayQueue.Select(x => $"{x.Role}: {x.Text}")));
                while (SayQueue.TryTake(out _)) { }
            }
            (SimLog, Fields) = (null, new());
            if (!r10[0].Contains("join") || !r10[0].Contains("downwind") || r10[0].Contains("say again") || !r10[1].EndsWith("say again.") || !r10[2].EndsWith("say again.")
                || r10[3] != "Approach: Trident five one, Kutaisi Approach, say again.")
                throw new Exception("LA10/LA11 Schwelle/Frequenz: " + string.Join(" || ", r10));
            Console.WriteLine("OK   LA10 erwarteter Spruch ab 0.50 (\"Overhead.\" 0.60 -> Pattern), darunter oder unerwartet say again; LA11 \"Join fire.\" auf 385.4 -> Approach");
        }
        // wrongfreq (forum log 0.9.4): ground requests on tanker/AWACS/carrier frequency (mission presets) -> no DCS tanker menu, no "say again", hint to Kutaisi Ground; real tanker request continues
        {
            var (wCk, wAi, wSs, wSt, wAh, wPb) = (Cfg.CommsKey, Ai, SimSec, stateTime, AiHook, Pilots.ToList());
            var menu = new List<string>();
            var wp = new Pilot { Unit = "U6", Callsign = "Enfield 1-1", Id = 6, Type = "F-14B", Tel = new Telemetry(kr.Elev, 0, 0, 0, kr.Ramps[0].X, kr.Ramps[0].Z, 0, 0, 0) };
            var wr = new List<string>(); var wTel = wp.Tel;
            try
            {
                Pilots.Clear(); Pilots[wp.Unit] = wp;
                (Cfg.CommsKey, SimSec, SimLog, Fields, AiHook) = (0x2B, 6000, new(), new() { kr }, menu.Add);
                stateTime = Clock;
                Ai = new() { new Traffic(77, "KC135MPRS", kr.X + 30 * NM, kr.Z, 6700, 0, 140, "Aerial-1", "", true, 2), new Traffic(78, "E-3A", kr.X - 60 * NM, kr.Z, 9000, 0, 150, "Overlord", "", true, 2) };
                foreach (var (to, f, said) in new[] { ("Tanker", 255.5, "Request startup."), ("AWACS", 251.5, "Liquid startup."), ("AWACS", 251.5, "Request taxi to runway."), ("Carrier", 127.5, "Request taxi to active."),
                                                      ("Tanker", 255.5, "Request radar vectors."), ("AWACS", 251.5, "Enfield 1-1, bingo fuel, request vectors to Kutaisi for full stop."),
                                                      ("Tanker", 255.5, "Enfield 1-1, request tanking."), ("Tanker", 255.5, "Texaco, Enfield 1-1, request rejoin") })
                {
                    while (SayQueue.TryTake(out _)) { }
                    wp.Tel = said.Contains("bingo") ? wTel with { AltMsl = kr.Elev + 900, Agl = 900, Ias = 150 } : wTel;   // R51: on the ground it would say "check in airborne"
                    wp.CalledOn = f;
                    Request(wp, $"{to}: {said}", "SRS", false, null, 0.84);
                    wr.Add($"{string.Join(" ", menu)}#{string.Join(" | ", SayQueue.Select(x => x.Role + ":" + x.Text))}");
                    menu.Clear();
                }
            }
            finally
            {
                (Cfg.CommsKey, Ai, SimSec, stateTime, AiHook, SimLog, Fields) = (wCk, wAi, wSs, wSt, wAh, null, new());
                Pilots.Clear(); foreach (var kv in wPb) Pilots[kv.Key] = kv.Value;
                while (SayQueue.TryTake(out _)) { }
            }
            string Hint(string on, string mhz) => $"#Info:{L($"Du funkst auf {on} {mhz}. ", $"You are transmitting on {on} {mhz}. ")}Kutaisi Ground: 263.0 / 134.0";
            if (wr[0] != Hint("Tanker", "255.5") || wr[1] != Hint("AWACS", "251.5") || wr[2] != Hint("AWACS", "251.5") || wr[3] != Hint("Carrier", "127.5") || !wr[4].StartsWith("#Tanker:") || !wr[4].EndsWith("say again.")
                || !wr[5].StartsWith("#AWACS:") || !wr[5].Contains("Kutaisi bears") || !wr[6].StartsWith("#Tanker:") || !wr[7].StartsWith("#Tanker:") || !wr[7].Contains("continue")
                || !wr[7].EndsWith("report visual."))   // TP6: the request presses no DCS menu (only the join), TP1: the second request does not restart
                throw new Exception("Falsche Frequenz: " + string.Join(" || ", wr));
            Console.WriteLine("OK   Falsche Frequenz: \"Request startup\" auf Tanker 255.5 (AWACS/Träger ebenso) -> kein DCS-Tankermenü, kein \"say again\", Hinweis \"Kutaisi Ground: 263.0 / 134.0\"; unbekanntes \"request …\" -> \"say again\" ohne Tankermenü; \"request rejoin\" ohne Menüdruck (erst beim Join, TP6), zweiter Request -> \"continue\" (TP1)");
        }
        {   // issue #45: dedicated server / no DCS key -> the player presses the DCS tanker menu himself, the app only un-mutes the (muted) tanker: LOUD instead of MENU
            var (lCk, lAi, lSs, lSt, lAh, lPb) = (Cfg.CommsKey, Ai, SimSec, stateTime, AiHook, Pilots.ToList());
            var lc = new List<string>();
            try
            {
                var lp = new Pilot { Unit = "U7", Callsign = "Enfield 1-1", Id = 7, Type = "F-14B", Tel = new Telemetry(6700, 6000, 140, 0, kr.X, kr.Z - 2 * NM, 0, 0, 0) };
                Pilots.Clear(); Pilots[lp.Unit] = lp;
                (Cfg.CommsKey, SimSec, SimLog, Fields, AiHook) = (0, 6000, new(), new() { kr }, lc.Add);   // CommsKey 0: no TankerMenu even for the host
                stateTime = Clock;
                Ai = new() { new Traffic(77, "KC135MPRS", kr.X, kr.Z, 6700, 0, 140, "Aerial-1", "", true, 2) };
                lp.CalledOn = 255.5;
                foreach (var said in new[] { "Texaco, Enfield 1-1, request rejoin", "Texaco, Enfield 1-1, visual" })
                    Request(lp, $"Tanker: {said}", "SRS", false, null, 0.84);
                lp.Ops.DcsIntent = true;   // DCS has the intent: the next step is Ready pre-contact
                Request(lp, "Tanker: Texaco, Enfield 1-1, pre-contact", "SRS", false, null, 0.84);
            }
            finally
            {
                (Cfg.CommsKey, Ai, SimSec, stateTime, AiHook, SimLog, Fields) = (lCk, lAi, lSs, lSt, lAh, null, new());
                Pilots.Clear(); foreach (var kv in lPb) Pilots[kv.Key] = kv.Value;
                while (SayQueue.TryTake(out _)) { }
            }
            if (lc.Count(c => c == "LOUD;Aerial-1") != 2 || lc.Any(c => c.StartsWith("MENU;")) || lc.Count(c => c == "U7|Aerial-1|4125") != 1 || lc.Count(c => c.EndsWith("|4127")) != 1 || lc.Any(c => c.EndsWith("|none"))) throw new Exception("Tanker LOUD (#45): " + string.Join(" | ", lc));
            Console.WriteLine("OK   Tanker LOUD (#45): ohne TankerMenu (Dedicated Server, anderer Spieler, CommsKey 0) entstummt die App den DCS-Tanker per LOUD;Gruppe, kein MENU");
        }
        // Frequency selects the airfield (radio wheel/F10, without via): without SRS the nearest; only Batumi tuned -> Batumi despite nearer Kobuleti; two tuned -> running flow (not parked/logged out), otherwise the nearest;
        // selecting an airfield overrides that; called on Batumi (SRS state still old) applies until tuned away from the airfield
        Airfield Fq(string name, double nm, double u, double v) { var a = Airfield.FromDcs(name, kut.X + nm * NM, kut.Z, 20, new[] { ("13", 0.0, kut.X + nm * NM, kut.Z, 2500.0) }); (a.Uhf, a.Vhf) = (u, v); return a; }
        var (kob, ba, sen) = (Fq("Kobuleti", 5, 262, 133), Fq("Batumi", 20, 260, 131), Fq("Senaki", 40, 261, 132));
        (SimLog, Fields) = (new(), new() { kob, ba, sen });
        var pr = new Pilot { Unit = "U7", Callsign = "Enfield 1-1", Id = 9, Tel = new Telemetry(2000, 1500, 150, 0, kut.X, kut.Z, 0, 0, 0) };
        var fw = new List<string> { Pick(pr, null)!.F.Name };
        Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
        Srs.OnServerMessage(Radios("260000000", "251500000"));
        Request(pr, "radio check", "RAD", true); fw.Add(pr.Active!.F.Name);
        Srs.OnServerMessage(Radios("262000000", "261000000")); fw.Add(Pick(pr, null)!.F.Name);   // Batumi flow not tuned: the nearest
        pr.Active = TowerFor(pr, sen); fw.Add(Pick(pr, null)!.F.Name);   // Senaki only parked (no flow): the nearest
        Request(pr, "Senaki Approach, Enfield 1-1, inbound for landing", "T", false); fw.Add(Pick(pr, null)!.F.Name + pr.Active!.Phase);
        pr.Boat.Stage = 1;   // in the Marshal stack, then bingo: selecting an airfield leaves the carrier (otherwise Enter would stay with the carrier)
        Request(pr, "switch Batumi", "RAD", true); fw.Add(Pick(pr, null)!.F.Name + (pr.Boat.Stage > 0 ? "Träger" : ""));
        pr.Pinned = null;   // landed
        Request(pr, "Batumi Tower, Enfield 1-1, radio check", "T", false, ba); fw.Add(pr.Active!.F.Name);
        Srs.OnServerMessage(Radios("262000000", "261000000")); fw.Add(Pick(pr, null)!.F.Name);
        Srs.OnServerMessage(Radios("260000000", "262000000")); fw.Add(Pick(pr, null)!.F.Name);   // SRS state arrives later: Batumi tuned, stays despite nearer Kobuleti
        Srs.OnServerMessage(Radios("262000000", "251500000")); fw.Add(Pick(pr, null)!.F.Name);
        Request(pr, "Kobuleti Approach, Enfield 1-1, inbound for landing", "T", false); fw.Add(Pick(pr, null)!.F.Name + pr.Active!.Phase);
        Srs.OnServerMessage(Radios("262000000", "260000000")); fw.Add(Pick(pr, null)!.F.Name);   // Approach Kobuleti, second radio newly on Batumi: the new one wins
        // R304: after the tanker menu DCS tunes the tanker frequency itself (here 261 = Senaki): no airfield change, our tanker talks there too; tuned in later applies again
        pr.TankMenuAt = Now();
        Srs.OnServerMessage(Radios("262000000", "261000000"));
        var r304 = $"{Pick(pr, null)!.F.Name} {pr.TankFq} {Program.Fq(OpsTx(pr, new("Tanker", "Texaco", "x")).Freqs)}";
        pr.TankMenuAt = Now() - 10;
        Srs.OnServerMessage(Radios("262000000", "260000000")); Pick(pr, null);
        Srs.OnServerMessage(Radios("262000000", "261000000")); r304 += " " + Pick(pr, null)!.F.Name;
        if (r304 != "Kobuleti 261 255.5/261.0 Senaki") throw new Exception("R304 Tankerfrequenz: " + r304);
        Console.WriteLine("OK   R304: Frequenzwechsel durch DCS binnen 3 s nach dem Tankermenü wählt keinen Platz, Tanker spricht auch dort; später eingedreht wieder");
        // R387: tanker frequency tuned by DCS is monitored and belongs to the Tanker role of its sender (before the airfield frequency, which is equal here); "complete" resets it
        pr.TankFq = 261.0;
        var r387 = $"{SrsRole(pr, 261.0)} {SrsRole(null, 261.0) ?? "-"}";
        pr.TankFq = 263.0;
        var r387l = ListenFreqs(new() { pr }).Contains(263.0);
        Request(pr, "Tanker: Texaco, Enfield 1-1, complete", "RAD", true);
        if (r387 != "Tanker -" || !r387l || pr.TankFq != 0 || ListenFreqs(new() { pr }).Contains(263.0)) throw new Exception($"R387 Tanker-Missionsfrequenz: {r387} / hört {r387l} / nach complete {pr.TankFq}");
        Console.WriteLine("OK   R387: vom DCS eingestellte Tankerfrequenz wird abgehört und dem Tanker des Senders zugeordnet, nach 'complete' zurückgesetzt");
        // #79 (LtJaeger 2026-12-16): many range frequencies must not push the mission AWACS and the flight plan agency out of the 20 monitored frequencies
        {
            var (keepR, keepAw) = (Ops.Ranges, Ops.AwacsFreq);
            Ops.Ranges = Enumerable.Range(0, 25).Select(i => new Ops.Zone($"R{i}", i, i, 1000, 300.0 + i)).ToList();
            Ops.AwacsFreq = new() { ["Magic"] = 377.8 };
            var keepSec = Tower.CenterSectors;
            Tower.CenterSectors = new() { new() { Name = "Joshua Control", Freq = 280.5, X = 0, Z = 0, RadiusNm = 80 } };   // Discord (Jaeger 2026-12-17): own Center sector on NTTR
            FlightPlans.Active["Raider 1-1"] = (new FlightPlans.Plan("P", "IFR", "", "", "", 0, "Blackjack", 377.85, Array.Empty<string>()), FlightPlans.Parse("", Fields[0], Fields[0], Fields));
            var top = ListenFreqs(new() { pr }).Distinct().Take(SrsListener.Max).ToList();
            FlightPlans.Active.Clear(); (Ops.Ranges, Ops.AwacsFreq, Tower.CenterSectors) = (keepR, keepAw, keepSec);
            if (!top.Contains(377.8) || !top.Contains(377.85)) throw new Exception("#79 Abhören: AWACS/Planstelle fehlen in den ersten 20: " + string.Join(",", top));
            if (!top.Contains(280.5)) throw new Exception("Center-Sektor (Joshua Control) fehlt in den ersten 20: " + string.Join(",", top));
            Console.WriteLine("OK   #79: Missions-AWACS, Stelle des Flugplans und eigener Center-Sektor bleiben trotz vieler Range-Frequenzen unter den 20 abgehörten");
        }
        // #56: own frequency of a range zone: Range role, monitored; Z line with and without a name
        var keepRz = Ops.Ranges;
        var rz0 = $"{SrsRole(null, 271.7) ?? "-"} {ListenFreqs(new()).Contains(271.7)}";
        var zl = new List<Ops.Zone>();
        zl.Add(ZoneLine("Z;20000;0;3000".Split(';'), zl)); zl.Add(ZoneLine("Z;1;2;3000;Range 62 271.7".Split(';'), zl)); zl.Add(ZoneLine("Z;3;4;1000;Range-3".Split(';'), zl));
        Ops.Ranges = zl;
        var rz1 = $"{SrsRole(null, 271.7) ?? "-"} {ListenFreqs(new()).Contains(271.7)}";
        Ops.Ranges = keepRz;
        if (rz0 != "- False" || rz1 != "Range True" || zl[0] != new Ops.Zone("Range Alpha", 20000, 0, 3000, 0) || zl[1] != new Ops.Zone("Range 62", 1, 2, 3000, 271.7) || zl[2].Name != "Range Bravo")
            throw new Exception($"#56 Range-Zonen: {rz0} / {rz1} / {string.Join(" | ", zl)}");
        Console.WriteLine("OK   #56: Range-Zone mit eigener Frequenz ist Range-Rolle und wird abgehört, Z-Zeile mit/ohne Namen");
        // TP7: tanker frequency from the mission (F line with "t") is monitored, belongs to the Tanker role, the tanker answers there too (also "Name#002" spawned from the template)
        Ops.TankerFreq["Aerial-1"] = 225.0; pr.Ops.TankerGroup = "Aerial-1#002";
        var tp7 = $"{SrsRole(null, 225.0)} {ListenFreqs(new() { pr }).Contains(225.0)} {Program.Fq(OpsTx(pr, new("Tanker", "Bloodhound", "x")).Freqs)}";
        Ops.TankerFreq.Clear(); pr.Ops.TankerGroup = "";
        if (tp7 != "Tanker True 255.5/225.0") throw new Exception("TP7 Tanker-Missionsfrequenz: " + tp7);
        Console.WriteLine("OK   TP7: Tankerfrequenz aus der Mission wird abgehört, dem Tanker zugeordnet, Antwort auch dort");
        // Issue #3: AWACS and tanker on one frequency (Instant Action): the station name decides and is remembered for unnamed calls; a pure AWACS frequency stays AWACS
        (Ops.AwacsFreq["I3-AW"], Ops.TankerFreq["I3-TK"], Ops.AwacsFreq["I3-AW2"]) = (230.0, 230.0, 240.0);
        var i3 = string.Join(" ", new[] { "Enfield 1-1, radio check", "Texaco, Enfield 1-1, request rejoin", "Enfield 1-1, ready pre-contact", "Overlord, Enfield 1-1, request picture", "Enfield 1-1, say again" }
                                  .Select(s => OpsPick(pr, 230.0, s, SrsRole(pr, 230.0)!)).Append(OpsPick(pr, 240.0, "Texaco, Enfield 1-1, request rejoin", "AWACS")));
        Ops.AwacsFreq.Remove("I3-AW"); Ops.AwacsFreq.Remove("I3-AW2"); Ops.TankerFreq.Clear(); pr.OpsPick = null;
        if (i3 != "AWACS Tanker Tanker AWACS AWACS AWACS") throw new Exception("Issue #3 AWACS und Tanker auf einer Frequenz: " + i3);
        Console.WriteLine("OK   Issue #3: AWACS und Tanker auf einer Frequenz, der Stationsname entscheidet und gilt für Rufe ohne Namen");
        // Issue #17 (log): recovery tanker on the carrier frequency (Instant Action) -> the Marshal call went to the tanker ("no tanker airborne"); carrier words decide like station names
        var boats17 = Carrier.Boats;
        Carrier.Boats = new() { new Carrier.Boat("CVN-73", "CVN", "CVN_73", 0, 0, 0, 10, 2, 225.0, "73X", "11") };
        Ops.TankerFreq["I17-TK"] = 225.0;
        var i17 = string.Join(" ", new[] { "Marshall 103, marking Moms 145 for 32, engines 18, state 9.7.", "103, see you at 2", "Arco, Enfield 1-1, request rejoin", "Enfield 1-1, ready pre-contact", "Marshal, 103, checking in" }
                                   .Select(s => OpsPick(pr, 225.0, s, SrsRole(pr, 225.0)!)));
        Carrier.Boats = boats17; Ops.TankerFreq.Clear(); pr.OpsPick = null;
        if (i17 != "Carrier Carrier Tanker Tanker Carrier") throw new Exception("Issue #17 Träger und Tanker auf einer Frequenz: " + i17);
        Console.WriteLine("OK   Issue #17: Träger und Tanker auf einer Frequenz, Marshal/Mother/Ball entscheiden für den Träger, Tankername für den Tanker");
        // Forum (jojojung): AWACS/tanker named on the JTAC or range frequency: the named station answers, a JTAC call stays with the JTAC
        var onm = string.Join(" ", new[] { ("Overlord, Enfield 1-1, airborne", "JTAC"), ("Texaco 1-1, Enfield 1-1, ready for contact", "JTAC"), ("Axeman, Enfield 1-1, request picture", "JTAC"),
                                           ("Enfield 1-1, in hot", "Range"), ("Overlord, Enfield 1-1, picture", "AWACS") }.Select(t => OpsNamed(pr, t.Item1, t.Item2)));
        if (onm != "AWACS Tanker JTAC Range AWACS") throw new Exception("Forum jojojung AWACS/Tanker auf JTAC-Frequenz: " + onm);
        Console.WriteLine("OK   Forum jojojung: AWACS oder Tanker mit Namen auf der JTAC-/Range-Frequenz antwortet die genannte Station, nicht der JTAC");
        // R393: "say again" without a station goes to the controller who spoke last (ops role within 5 minutes), otherwise to the airfield (which clears it)
        pr.LastOps = ("Tanker", Now());
        Request(pr, "Enfield 1-1, say again", "RAD", false);
        var r393 = pr.LastOps?.Role ?? "-";
        pr.LastOps = ("Tanker", Now() - 400);
        Request(pr, "Enfield 1-1, say again", "RAD", false);
        r393 += " " + (pr.LastOps?.Role ?? "-");
        if (r393 != "Tanker -") throw new Exception("R393 say again ohne Station: " + r393);
        Console.WriteLine("OK   R393: say again ohne Stationsnamen geht an den zuletzt sprechenden Tanker/Range/AWACS (binnen 5 min), sonst an den Platz");
        Srs = null;
        // Emergency without called airfield: nearest suitable (Kobuleti); with "Platz wählen" (e.g. bingo alternate) the selected one stays
        const string May = "mayday mayday mayday, fuel emergency, request immediate landing";
        var pm = new Pilot { Unit = "U6", Callsign = "Enfield 1-2", Id = 10, Tel = pr.Tel };
        Request(pm, May, "RAD", true); fw.Add(pm.Active!.F.Name);
        Request(pr, "switch Batumi", "RAD", true); Request(pr, May, "RAD", true); fw.Add(pr.Active!.F.Name);
        // A15: MAYDAY on the AWACS frequency (here GCI) -> AWACS names the nearest suitable airfield, it is selected and its Approach handles the emergency
        var pa = new Pilot { Unit = "U5", Callsign = "Enfield 1-3", Id = 11, Coalition = 2, Tel = pr.Tel, OnBoat = "CVN-71" };   // from the carrier: afterwards the airfield applies, no longer Marshal
        Ops.Gci.Add(2);
        while (SayQueue.TryTake(out _)) { }
        Request(pa, "AWACS: mayday mayday mayday, Magic, Enfield 1-3, engine fire", "SRS", false);
        Ops.Gci.Remove(2);
        var a15 = new List<Tx>(); while (SayQueue.TryTake(out var t15)) a15.Add(t15);
        fw.Add(pa.Pinned?.F.Name + (pa.Active?.Emergency == true ? "!" : "") + string.Join("/", a15.Select(t => t.Role)) + pa.OnBoat);
        while (SayQueue.TryTake(out _)) { }
        // #49 (Log Nellis): "Disregard" / "Correction" withdraw the last call (no reply, no "say again", every controller); "Judy" / "Defending" at 0.57-0.62 are not asked back, other weak calls still are
        var pd = new Pilot { Unit = "U7", Callsign = "Victory 9-1", Id = 12, Coalition = 2, Tel = pr.Tel };
        Ops.Gci.Add(2);
        List<string> Said49(string text, double conf = 1) { while (SayQueue.TryTake(out _)) { } Request(pd, text, "SRS", false, null, conf); var l = new List<string>(); while (SayQueue.TryTake(out var t49)) if (t49.Role != "Info") l.Add(t49.Text); return l; }
        var d49 = new[] { Said49("AWACS: Disregard.", 0.87), Said49("AWACS: Correction, Victory 9-1.", 0.93), Said49("AWACS: Showtime, Victory 9-1, disregard.", 0.9), Said49("Tower: Nellis Tower, Victory 9-1, disregard", 0.9) };
        var j49 = new[] { Said49("AWACS: Victory 9-1, Judy.", 0.62), Said49("AWACS: Victory 9-1. Defending.", 0.57) };
        var j49b = Said49("AWACS: Victory 9-1. Defending.", 0.9);   // reference: same call, sure recognition
        var u49 = Said49("AWACS: Victory 9-1, request picture.", 0.62);
        // #49 (oz555 logs 2026-11-17/21/23, issue thread): harmless AWACS calls must not get "say again": weak "bogey dope"/"check in", thanks, "stay again" (Whisper for "say again"), leaving the frequency, resetting, time on station
        var rep49 = Said49("AWACS: Victory 9-1, request picture.");   // sure recognition: something to repeat
        var w49 = new[] { Said49("AWACS: Request Bogey dope.", 0.64), Said49("AWACS: Check in.", 0.64), Said49("AWACS: Showtime, Overlord 3-1. Checking in.", 0.63) };
        var th49 = Said49("AWACS: Bogey, thank you.", 0.87);
        var gb49 = Said49("AWACS: Victory 9-1, wibble wobble.");   // not understood -> "say again", which is not the call to repeat
        var st49 = Said49("AWACS: Stay again.", 0.86);
        var lv49 = new[] { Said49("AWACS: Victory 9-1 switching.", 0.83), Said49("AWACS: Showtime, Victory 9-1, pushing Nellis control.", 0.9) };
        Said49("AWACS: Victory 9-1, checking in.");   // checked in again after leaving
        var rs49 = new[] { Said49("AWACS: Victory 9-1, resetting.", 0.9), Said49("AWACS: Victory 9-1, 20 minutes time on station.", 0.9), Said49("AWACS: Victory 9-1, on station.", 0.9) };
        string J49(List<string> l) => string.Join(" | ", l);
        bool NoAsk(List<string> l) => l.Count == 1 && !l[0].Contains("say again");
        foreach (var (nm, l) in new[] { ("bogey dope 0.64", w49[0]), ("check in 0.64", w49[1]), ("checking in 0.63", w49[2]) })
            if (!NoAsk(l)) throw new Exception($"#49 weak harmless call '{nm}' still asked back: {J49(l)}");
        if (th49.Count != 0) throw new Exception("#49 'Bogey, thank you' got a reply: " + J49(th49));
        if (!gb49.Any(s => s.Contains("say again")) || J49(st49) != J49(w49[2])) throw new Exception($"#49 'Stay again' does not repeat the last call: {J49(st49)} | expected {J49(w49[2])}");
        if (lv49.Any(l => !(NoAsk(l) && l[0].Contains("checking out")))) throw new Exception("#49 leaving the frequency (switching / pushing Nellis control): " + string.Join(" || ", lv49.Select(J49)));
        if (rs49.Any(l => !(NoAsk(l) && l[0].EndsWith("copy.")))) throw new Exception("#49 resetting / time on station / on station not copied: " + string.Join(" || ", rs49.Select(J49)));
        Console.WriteLine("OK   #49: schwach erkannt 'bogey dope'/'check in' beantwortet, 'thank you' still, 'stay again' wiederholt den letzten Spruch (auch nach eigenem say again), switching/pushing Nellis control jederzeit verabschiedet, resetting/time on station -> copy");
        Ops.Gci.Remove(2);
        while (SayQueue.TryTake(out _)) { }
        if (d49.Any(l => l.Count > 0) || j49[0].Any(s => s.Contains("say again")) || string.Join("|", j49[1]) != string.Join("|", j49b) || !u49.Any(s => s.Contains("say again")))
            throw new Exception("#49 disregard/judy: " + string.Join(" || ", d49.Concat(j49).Append(u49).Select(l => string.Join(" | ", l))));
        Console.WriteLine("OK   #49: disregard/correction ohne Antwort bei jedem Lotsen, Judy/Defending bei schwacher Erkennung nicht nachgefragt, sonstige schwache AWACS-Rufe weiter");
        (SimLog, Fields) = (null, new());
        if (!fw.SequenceEqual(new[] { "Kobuleti", "Batumi", "Kobuleti", "Kobuleti", "SenakiInbound", "Batumi", "Batumi", "Batumi", "Batumi", "Kobuleti", "KobuletiInbound", "Batumi", "Kobuleti", "Batumi", "Kobuleti!AWACS" }))
            throw new Exception("Frequenz wählt den Platz: " + string.Join(",", fw));
        Console.WriteLine("OK   Frequenz wählt den Platz: ohne SRS Kobuleti (nächster), gerastet Batumi trotz näherem Kobuleti, zwei gerastet -> Ablauf bzw. nächster (geparkter Senaki zählt nicht), Platz wählen schlägt das (und verlässt den Träger-Stack), auf Batumi gerufen gilt bis zum Wegdrehen, neu eingedrehter Platz schlägt den laufenden Ablauf auf dem anderen Gerät; A15 MAYDAY beim AWACS -> Kobuleti gewählt (auch vom Träger), Approach hat den Notfall vorgemerkt und schweigt bis zum Erstanruf (R250)");
        // R136: SRS packet with two frequencies (simultaneous transmit): an unmonitored one in first position must not discard the packet
        byte[] VoicePkt(string sender, params double[] mhz)
        {
            var pk = new byte[6 + 3 + 10 * mhz.Length + 13 + 44];
            BitConverter.GetBytes((ushort)pk.Length).CopyTo(pk, 0); BitConverter.GetBytes((ushort)3).CopyTo(pk, 2); BitConverter.GetBytes((ushort)(10 * mhz.Length)).CopyTo(pk, 4);
            for (int i = 0; i < mhz.Length; i++) BitConverter.GetBytes(mhz[i] * 1e6).CopyTo(pk, 9 + 10 * i);
            System.Text.Encoding.ASCII.GetBytes(sender.PadRight(22, 'x')).CopyTo(pk, pk.Length - 44);
            return pk;
        }
        var sv = new SrsListener(5002, new[] { 263.0 }, _ => false, _ => { });
        sv.OnVoice(VoicePkt("a", 243.0, 263.0)); sv.OnVoice(VoicePkt("b", 263.0, 243.0)); sv.OnVoice(VoicePkt("c", 243.0, 251.0));
        var svf = sv.OpenFreqs();
        if (svf.Length != 2 || svf.Any(f => f != 263.0)) throw new Exception("SRS-Paket mit zwei Frequenzen: " + string.Join(",", svf));
        string SrsClient(string id, string name, int unit) => $"{{\"MsgType\":1,\"Client\":{{\"ClientGuid\":\"{id}\",\"Name\":\"{name}\",\"RadioInfo\":{{\"unitId\":{unit}}}}}}}";
        sv.OnServerMessage(SrsClient("a", "DCS Theatre Control", 0)); sv.OnServerMessage(SrsClient("b", "Tower", 100000)); sv.OnServerMessage(SrsClient("o", "DCS-ATC", 0));   // old-name client of another player still on the old version
        bool svAlone = !sv.HasPlayers;
        sv.OnServerMessage(SrsClient("c", "Tony", 16778752));
        if (!svAlone || !sv.HasPlayers) throw new Exception("SRS HasPlayers: DCS Theatre Control/ExternalAudio zählen nicht, ein Spieler schon");
        Console.WriteLine("OK   SRS-Simultansenden: Paket [243.0, 263.0] mit Abhörfrequenz 263.0 -> Rx auf 263.0, [263.0, 243.0] ebenso, [243.0, 251.0] verworfen");
        {   // A22: SRS monitoring: active airfield before taxi and mission AWACS (9 of them), over 10 frequencies as secFreq of the radios
            var aw0 = Ops.AwacsFreq;
            (Ops.AwacsFreq, Fields) = (Enumerable.Range(0, 9).ToDictionary(i => "AW" + i, i => 240.0 + i), new() { sen, kob, ba });
            var pl = new Pilot { Unit = "U5", Callsign = "Colt 1-1", Id = 11, Tel = new Telemetry(2000, 1500, 150, 0, kut.X, kut.Z, 0, 0, 0) };
            pl.Active = TowerFor(pl, sen);
            var lf = ListenFreqs(new() { pl }).Distinct().ToList();
            var msg = new SrsListener(5002, lf, _ => false, _ => { }).Message(3);
            (Ops.AwacsFreq, Fields) = (aw0, new());
            if (lf.Count <= 10 || lf[0] != 261 || lf[1] != 132 || !lf.Contains(262) || !msg.Contains("\"freq\":261000000,") || !msg.Contains($"\"secFreq\":{lf[10] * 1e6},") || !msg.Contains($"\"secFreq\":{lf[^1] * 1e6},"))
                throw new Exception($"A22 SRS-Abhören: {string.Join(",", lf)}");
            Console.WriteLine($"OK   SRS-Abhören (A22): aktiver Platz zuerst, {lf.Count} Frequenzen (über 10 als secFreq): {string.Join(",", lf)}");
            // #65: ARC-182/ARC-210 are FM-only in 30-88 and 156-174 MHz -> SRS listen radios and ExternalAudio use FM there
            {
                var m65 = new SrsListener(5002, new List<double> { 251.0, 173.3, 40.0 }, _ => false, _ => { }).Message(3);
                var rad = System.Text.Json.JsonDocument.Parse(m65).RootElement.GetProperty("Client").GetProperty("RadioInfo").GetProperty("radios");
                int Mod(int i) => rad[i].GetProperty("modulation").GetInt32();
                if (Mod(1) != 0 || Mod(2) != 1 || Mod(3) != 1 || Mod(4) != 3) throw new Exception($"#65 SRS-Modulation: {Mod(1)},{Mod(2)},{Mod(3)},{Mod(4)}");
                if (Modulations(173.3, 0, null) != "FM" || Modulations(173.3, 251.0, null) != "FM,AM" || Modulations(251.0, 0, "FM") != "FM" || Modulations(251.0, 173.3, "FM") != "FM,FM" || Modulations(251.0, 0, null) != Cfg.Modulation)
                    throw new Exception($"#65 ExternalAudio-Modulation: {Modulations(173.3, 0, null)} {Modulations(173.3, 251.0, null)} {Modulations(251.0, 0, "FM")}");
                Console.WriteLine("OK   #65 SRS-Hörfunkgeräte: 251.0 AM, 173.3 und 40.0 FM; ExternalAudio 173.3 FM, 173.3+251.0 FM,AM, JTAC-FM bleibt");
            }
            // #63: short PTT press without speech -> Whisper hallucinates "You"/"Thanks for watching" -> must count as noise, real calls not
            {
                var bad = new[] { "[BLANK_AUDIO]", "You", " you.", "Thank you for watching!", "Thanks for watching.", "Subs by www.zeoranger.co.uk", "Subtitles by the Amara.org community" }.Where(t => !Noise(t))
                    .Concat(new[] { "Thank you.", "Overlord, Reaper 3-1, picture", "Kallax Approach, request landing.", "Tower, Viper 1-1, ready for departure." }.Where(Noise)).ToList();
                if (bad.Count > 0) throw new Exception($"#63 Whisper-Stille: {string.Join(" | ", bad)}");
                Console.WriteLine("OK   #63 Whisper-Stille: [BLANK_AUDIO], You, Thanks for watching = Rauschen; Thank you und echte Rufe nicht");
            }
            // failed Piper = no mp3: never transmit it (ExternalAudio would block the frequency for ~10 min)
            {
                var tmp = Path.Combine(Path.GetTempPath(), "sendable-test.mp3");
                File.WriteAllBytes(tmp, new byte[] { 1 });
                try
                {
                    if (Sendable(Path.Combine(Path.GetTempPath(), "sendable-missing.mp3"), 3) || Sendable(tmp, 0) || !Sendable(tmp, 3))
                        throw new Exception("Sendable: fehlende Datei oder 0 s darf nicht gesendet werden, vorhandene schon");
                }
                finally { File.Delete(tmp); }
                Console.WriteLine("OK   Sendable: ohne Sprachdatei oder 0 s nur Text, mit Datei gesendet");
            }
            // K4: SRS server with COALITION_AUDIO_SECURITY forwards voice only within the coalition -> listen as blue and (second connection) red
            var cs = new SrsListener(5002, lf, _ => false, _ => { });
            string F(int conn, string k) => System.Text.RegularExpressions.Regex.Match(cs.Message(3, conn), $"\"{k}\":\"?([^\",]*)").Groups[1].Value;
            string c0 = F(0, "Coalition");
            cs.OnServerMessage("""{"MsgType":2,"Clients":[],"ServerSettings":{"COALITION_AUDIO_SECURITY":"true","SPECTATORS_AUDIO_DISABLED":"false"}}""");
            string c1 = F(0, "Coalition") + F(1, "Coalition");
            cs.OnServerMessage("""{"MsgType":4,"ServerSettings":{"COALITION_AUDIO_SECURITY":"False"}}""");
            string c2 = F(0, "Coalition");
            if (c0 != "0" || c1 != "12" || c2 != "0" || F(0, "ClientGuid").Length != 22 || F(0, "ClientGuid") == F(1, "ClientGuid"))
                throw new Exception($"K4 Coalition Security: {c0} {c1} {c2}");
            Console.WriteLine("OK   SRS Coalition Security (K4): ohne Koalition 0 (Zuschauer), mit Security Blau + zweite Verbindung Rot (eigene GUID), aus -> wieder 0");
            {   // Discord (Jaeger 2026-12-17): more than 20 frequencies (NTTR ranges, CWG airfields) -> further connections with the next 20 each
                var many = Enumerable.Range(0, 45).Select(i => 300.0 + i).ToList();
                var bk = new SrsListener(5002, many, _ => false, _ => { });
                string Fr(int conn) => string.Join(",", System.Text.RegularExpressions.Regex.Matches(bk.Message(3, conn), "\"(?:freq|secFreq)\":(\\d+)").Select(m => m.Groups[1].Value).Where(v => v != "1").Select(v => (double.Parse(v) / 1e6).ToString(System.Globalization.CultureInfo.InvariantCulture)).OrderBy(v => v));
                string Gd(int conn) => System.Text.RegularExpressions.Regex.Match(bk.Message(3, conn), "\"ClientGuid\":\"([^\"]*)").Groups[1].Value;
                var (b0, b1, b2) = (Fr(0), Fr(2), Fr(4));
                string Want(int from, int n) => string.Join(",", Enumerable.Range(from, n).Select(i => (300.0 + i).ToString(System.Globalization.CultureInfo.InvariantCulture)).OrderBy(v => v));
                if (SrsListener.Max < 40 || b0 != Want(0, 20) || b1 != Want(20, 20) || b2 != Want(40, 5) || new[] { Gd(0), Gd(1), Gd(2), Gd(4) }.Distinct().Count() != 4)
                    throw new Exception($"SRS über 20 Frequenzen: Bank 0 {b0} / Bank 1 {b1} / Bank 2 {b2}");
                Console.WriteLine($"OK   SRS über 20 Frequenzen: 45 auf drei Verbindungen verteilt (20/20/5, eigene GUIDs), höchstens {SrsListener.Max}");
            }
            // SPECTATORS_AUDIO_DISABLED: the server drops audio SENT by coalition-0 clients; we only listen, so we stay a spectator (no red connection)
            var nsl = new SrsListener(5002, lf, _ => false, _ => { });
            string G(int conn) => System.Text.RegularExpressions.Regex.Match(nsl.Message(3, conn), "\"Coalition\":\"?([^\",]*)").Groups[1].Value;
            nsl.OnServerMessage("""{"MsgType":2,"Clients":[],"ServerSettings":{"COALITION_AUDIO_SECURITY":"false","SPECTATORS_AUDIO_DISABLED":"True"}}""");
            string s1 = G(0);
            nsl.OnServerMessage("""{"MsgType":4,"ServerSettings":{"SPECTATORS_AUDIO_DISABLED":"false"}}""");
            string s2 = G(0);
            if (s1 != "0" || s2 != "0")
                throw new Exception($"SRS Zuschauer-Audio gesperrt: erwartet 0 und 0, war {s1} und {s2}");
            // Own player client in coalition 0 (real message shape): the server drops what it sends -> warn once per client
            string Msg(string name, int coal, string spec) => """{"MsgType":2,"Clients":[{"ClientGuid":"p1","Name":"@NAME","Coalition":@SIDE,"RadioInfo":{"unitId":16881664,"radios":[]}}],"ServerSettings":{"COALITION_AUDIO_SECURITY":"false","SPECTATORS_AUDIO_DISABLED":"@SPEC"}}""".Replace("@NAME", name).Replace("@SIDE", coal.ToString()).Replace("@SPEC", spec);
            int Warns(params string[] msgs)
            {
                var w = new List<string>();
                var sl = new SrsListener(5002, lf, _ => false, _ => { }) { Warned = w.Add };
                foreach (var m in msgs) sl.OnServerMessage(m);
                return w.Count;
            }
            int w1 = Warns(Msg("player", 0, "True")), w2 = Warns(Msg("player", 0, "True"), Msg("player", 0, "True")), w3 = Warns(Msg("player", 2, "True")), w4 = Warns(Msg("DCS Theatre Control", 0, "True"), Msg("DCS-ATC", 0, "True")), w5 = Warns(Msg("player", 0, "false")),
                w6 = Warns(Msg("player", 0, "false"), """{"MsgType":4,"ServerSettings":{"SPECTATORS_AUDIO_DISABLED":"True"}}""");
            if (w1 != 1 || w2 != 1 || w3 != 0 || w4 != 0 || w5 != 0 || w6 != 1)
                throw new Exception($"SRS Zuschauer-Warnung: erwartet 1 1 0 0 0 1, war {w1} {w2} {w3} {w4} {w5} {w6}");
            Console.WriteLine("OK   SRS Spectators audio disabled: wir bleiben Zuschauer (keine rote Verbindung); eigener Client in Koalition 0 -> genau eine Warnung, keine bei Koalition 2/DCS Theatre Control/Einstellung aus, auch wenn die Einstellung später kommt");
        }
        // Neighboring airfield: 4000 ft at the point, 5000 ft 1 km beside -> 5 NM away next free 6000; 15 NM away free; own does not count
        Holds["ai:X"] = (0, 0, 4000);
        Holds["p:Y"] = (0, 1000, 5000);
        double f1 = FreeLevel("p:Z", 5 * NM, 0, 4000), f2 = FreeLevel("p:Z", 15 * NM, 0, 4000), f3 = FreeLevel("ai:X", 0, 0, 4000);
        if (f1 != 6000 || f2 != 4000 || f3 != 4000) throw new Exception($"Höhenstaffel: {f1} {f2} {f3}");
        Console.WriteLine("OK   Warteschleifen platzübergreifend gestaffelt (4000/5000 belegt -> 6000)");
        Holds.Clear();
        // Runway like DCS: up to 3.5 m/s main runway (also with tailwind), above that headwind; AI landing in light wind corrects the main runway
        var kb = Airfield.Kutaisi();
        var e25 = kb.End("25");
        string calm = kb.BestRunway(3 * e25.Dx, 3 * e25.Dz), windy = kb.BestRunway(4 * e25.Dx, 4 * e25.Dz);
        Fields = new() { kb };
        var lander = new Traffic(1, "F-16C_50", kb.X, kb.Z, 100, kb.End("07").Hdg * Math.PI / 180, 70, "L1", "arr:Kutaisi");
        LearnMain(new() { lander }, new() { lander with { InAir = false } }, new() { ["Kutaisi"] = (1.0, 0.0, 15.0, 100000.0) });
        Fields = new();
        if (calm != "25" || windy != "07" || kb.Main != "07") throw new Exception($"Bahnwahl wie DCS: {calm} {windy} gelernt {kb.Main}");
        Console.WriteLine("OK   Bahn wie DCS (3 m/s Rückenwind -> Hauptbahn 25, 4 m/s -> 07, KI-Landung lehrt 07)");
        // Forum (RedeyeStorm, log Nellis): AI lands on one end and departs on the other end of the same strip: landing and departure runway are learned separately and stay put
        var kn = Airfield.Kutaisi();
        Fields = new() { kn };
        var light = new Dictionary<string, (double, double, double, double)> { ["Kutaisi"] = (1.0, 0.0, 15.0, 100000.0) };
        var land = new Traffic(2, "F-16C_50", kn.X, kn.Z, 100, kn.End("07").Hdg * Math.PI / 180, 70, "L2", "arr:Kutaisi");
        var dpt = new Traffic(3, "F-16C_50", kn.X, kn.Z, 0, kn.End("25").Hdg * Math.PI / 180, 70, "D2", "dep:Kutaisi", false);
        for (int i = 0; i < 3; i++)
        {
            LearnMain(new() { land }, new() { land with { InAir = false } }, light);
            LearnMain(new() { dpt }, new() { dpt with { InAir = true } }, light);
        }
        Fields = new();
        string nl = kn.BestRunway(0, 0), nd = kn.BestRunway(0, 0, dep: true), nw = kn.BestRunway(4 * e25.Dx, 4 * e25.Dz, dep: true), nwl = kn.BestRunway(4 * e25.Dx, 4 * e25.Dz);
        var same = Airfield.Kutaisi();   // landing and takeoff on the same end: after the landing departures stay on the old main runway until the AI takeoff moves them too
        same.Main = "25";
        Fields = new() { same };
        LearnMain(new() { land }, new() { land with { InAir = false } }, light);
        string sd0 = same.BestRunway(0, 0, dep: true);   // after the landing only: departure runway has not jumped along
        LearnMain(new() { dpt with { Hdg = same.End("07").Hdg * Math.PI / 180 } }, new() { dpt with { Hdg = same.End("07").Hdg * Math.PI / 180, InAir = true } }, light);
        Fields = new();
        if (kn.Main != "07" || kn.DepMain != "25" || nl != "07" || nd != "25" || nw != "07" || nwl != "07" || sd0 != "25" || same.BestRunway(0, 0) != "07" || same.BestRunway(0, 0, dep: true) != "07" || same.DepMain != "07")
            throw new Exception($"Lande-/Startbahn getrennt: {kn.Main}/{kn.DepMain} {nl} {nd} Wind {nw} {nwl}; gleiche Richtung {sd0} {same.BestRunway(0, 0)} {same.BestRunway(0, 0, dep: true)} [{same.DepMain}]");
        Console.WriteLine("OK   Lande- und Startbahn getrennt gelernt (KI landet 07, startet 25: stabil, Starkwind -> Gegenwind 07; gleiche Richtung wie bisher)");
    }

}
