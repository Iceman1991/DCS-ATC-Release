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
    // ------------------------------------------------------------ Airfields (data from the mission script, Kutaisi from the map)
    static string AirfieldFile => Path.Combine(Tmp, "DcsTheatreControl-Airfields.txt");
    static DateTime airfieldStamp;
    static string StandFile => Path.Combine(Tmp, "DcsTheatreControl-Stands.txt");   // stand names (DcsTheatreControlHook.lua)
    static DateTime standStamp;
    /// Test modes (--selftest, --anflugtest, --mptest, --asr-test, --srs-test): only the repo airfields.txt. Otherwise a test read the airfield data of the
    /// running mission (Persian Gulf instead of Caucasus, different results depending on the last mission) and thereby overwrote the checked-in airfields.txt.
    internal static bool TestRun;
    static bool MissionFields => !TestRun && File.Exists(AirfieldFile);
    static string? FieldsFile;   // --replay: airfields.txt of the reporter's map next to his log

    /// #28: charts.jsonc name -> DCS airfield of this map: same name (case, spaces, hyphens irrelevant), else the only airfield whose name contains it or is contained in it
    /// ("Nellis AFB" = "Nellis"). Result DCS name -> charts.jsonc name; notes: renamed, ambiguous, not on this map (for the log).
    internal static Dictionary<string, string> ChartAlias(IEnumerable<string> keys, IEnumerable<string> names, List<string> notes)
    {
        // #28 (log): "Buechel AB" is the DCS airfield "Buchel": ü/ue, ö/oe, ä/ae and ß/ss count as u, o, a, s on both sides
        static string N(string s) => Regex.Replace(Regex.Replace(s.ToLowerInvariant().Replace("ü", "u").Replace("ö", "o").Replace("ä", "a").Replace("ß", "s"), "([uoa])e", "$1").Replace("ss", "s"), "[^a-z0-9]", "");
        var (map, all, off) = (new Dictionary<string, string>(), names.Distinct().ToList(), new List<string>());
        foreach (var k in keys)
        {
            var hit = all.Where(n => N(n) == N(k)).ToList();
            if (hit.Count == 0) hit = all.Where(n => N(n).Length >= 4 && N(k).Length >= 4 && (N(n).Contains(N(k)) || N(k).Contains(N(n)))).ToList();
            if (hit.Count == 1) { map[hit[0]] = k; if (hit[0] != k) notes.Add(L($"[Karten] charts.jsonc: \"{k}\" = DCS-Platz \"{hit[0]}\"", $"[Charts] charts.jsonc: \"{k}\" = DCS airfield \"{hit[0]}\"")); }
            else if (hit.Count > 1) notes.Add(L($"[Karten] charts.jsonc: \"{k}\" nicht eindeutig ({string.Join(", ", hit)}), Namen wie in DCS schreiben – ignoriert",
                                                $"[Charts] charts.jsonc: \"{k}\" is ambiguous ({string.Join(", ", hit)}), write the name as in DCS – ignored"));
            else off.Add(k);
        }
        if (off.Count > 0) notes.Add(L($"[Karten] charts.jsonc: nicht auf dieser Karte ({Airfield.Theatre}): {string.Join(", ", off)}", $"[Charts] charts.jsonc: not on this map ({Airfield.Theatre}): {string.Join(", ", off)}"));
        return map;
    }

    /// Forum 0.15: own procedures in charts.jsonc (DCS Theatre Control folder), format like the built-in charts/caucasus.jsonc; an airfield in there replaces the built-in entry.
    /// Faulty file: message, the built-in data stay.
    /// Forum (Lt_Jaeger): besides charts.jsonc every charts*.jsonc next to it ("charts-nevada.jsonc", one file per map or author). An airfield counts from the
    /// first file that has it, charts.jsonc first, then by name; a faulty file is skipped as a whole, the others stay.
    /// #41: the same charts*.jsonc pattern in the charts subfolder, after the ones next to charts.jsonc (the shipped caucasus.jsonc there does not match).
    /// #95: charts*.jsonc in the map folder (maps\<map>\) come first: an airfield there wins over the shared files.
    internal static JsonElement? OwnChart(string path, string? mapDir = null)
    {
        var all = new Dictionary<string, string>();   // name -> entry text as written (#77: a JsonObject would drop the first of two equal keys)
        string[] Find(string d) => Directory.Exists(d) ? Directory.GetFiles(d, "charts*.jsonc").Where(f => !f.Equals(path, StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray() : Array.Empty<string>();
        var dir = Path.GetDirectoryName(path)!;
        foreach (var f in (mapDir != null ? Find(mapDir) : Array.Empty<string>()).Append(path).Concat(Find(dir)).Concat(Find(Path.Combine(dir, "charts"))).Where(File.Exists))
        {
            var name = Path.GetFileName(f);
            try
            {
                var text = File.ReadAllText(f);
                var own = JsonDocument.Parse(text, Airfield.ChartOpts).RootElement;
                Airfield.OwnChart = own;
                foreach (var a in own.EnumerateObject())   // checks every entry once
                    try { new Airfield { Name = a.Name }.ApplyChart(); }
                    catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or FormatException) { throw new FormatException(ChartWhere(text, own, a, e)); }   // F7 (review no. 9): FormatException (coordinate, "via") also with airfield and line
                foreach (var a in own.EnumerateObject()) all.TryAdd(a.Name, a.Value.GetRawText());
                Log(L($"[Karten] eigene Verfahren aus {name}: {string.Join(", ", own.EnumerateObject().Select(a => a.Name))}", $"[Charts] own procedures from {name}: {string.Join(", ", own.EnumerateObject().Select(a => a.Name))}"));
            }
            catch (Exception e)
            {
                Log(L($"[Karten] {name} fehlerhaft, die Datei wird nicht benutzt: {e.Message}", $"[Charts] {name} is faulty, the file is not used: {e.Message}"));
            }
            finally { Airfield.OwnChart = null; }
        }
        return all.Count == 0 ? null : JsonDocument.Parse("{" + string.Join(",", all.Select(kv => JsonSerializer.Serialize(kv.Key) + ":" + kv.Value)) + "}", Airfield.ChartOpts).RootElement;
    }

    /// Discussion #46: a wrong value type (text where an object is expected) only says "requires an element of type 'Object'": add entry, key (the first key of the
    /// entry that fails on its own) and the line of the key in the file.
    static string ChartWhere(string text, JsonElement own, JsonProperty entry, Exception e)
    {
        string key = "";
        if (entry.Value.ValueKind == JsonValueKind.Object)
            foreach (var k in entry.Value.EnumerateObject())
            {
                Airfield.OwnChart = JsonDocument.Parse($"{{{JsonSerializer.Serialize(entry.Name)}:{{{JsonSerializer.Serialize(k.Name)}:{k.Value.GetRawText()}}}}}").RootElement;
                try { new Airfield { Name = entry.Name }.ApplyChart(); }
                catch (Exception x) when (x is InvalidOperationException or KeyNotFoundException or FormatException) { key = k.Name; break; }
            }
        Airfield.OwnChart = own;
        int at = Math.Max(0, text.IndexOf($"\"{entry.Name}\"", StringComparison.Ordinal));
        if (key != "" && text.IndexOf($"\"{key}\"", at, StringComparison.Ordinal) is >= 0 and var kp) at = kp;
        int line = text.Take(at).Count(c => c == '\n') + 1;
        bool fmt = e is FormatException;   // F7: coordinate, "via", "hand" with a wrong value (not a wrong type)
        return L($"Eintrag \"{entry.Name}\"{(key == "" ? "" : $", Schlüssel \"{key}\"")} (Zeile {line}): {(fmt ? "Wert fehlerhaft" : "Wert hat den falschen Typ (z. B. Text statt Objekt { })")}: {e.Message}",
                 $"entry \"{entry.Name}\"{(key == "" ? "" : $", key \"{key}\"")} (line {line}): {(fmt ? "faulty value" : "value has the wrong type (e.g. text where an object { } is expected)")}: {e.Message}");
    }

    /// Forum 0.15: kneeboard pages into Saved Games\DCS\Kneeboard (shown in every aircraft) on a new mission, with its frequencies, for every map and in
    /// the language of the interface. DCS reads the page list when the mission loads, before the mission data reach us: pages deleted now show
    /// MISSINGTEXTURE, pages written now only appear from the next mission. So a page this mission does not use (another map: Kutaisi, more table
    /// pages; KneeboardPages off) gets a note now and is deleted when the mission ends (app exit).
    static void WriteKneeboard()
    {
        var dir = Path.Combine(SavedGamesDcs(), "Kneeboard");
        try
        {
            var done = Cfg.KneeboardPages ? Kneeboard.Write(dir, Fields.Where(f => !f.Off).ToList(), Cfg, Warbirds.Is(TypeOf(new Tx("", "", "", 0))) ? Path.Combine(Root, "kneeboard", "warbirds") : null) : new();
            boardDrop = Kneeboard.Owned(dir).Except(done, StringComparer.OrdinalIgnoreCase).Where(File.Exists).ToList();
            Kneeboard.Note(boardDrop);
        }
        catch (Exception e) { Log(L($"[Kneeboard] Seiten nicht geschrieben: {e.Message}", $"[Kneeboard] pages not written: {e.Message}")); }
    }
    static List<string> boardDrop = new();

    /// A6: "GCI" kneeboard page once the mission data name the stations of the pilot's side (the page was listed with a note at the mission start).
    static string gciShown = "";
    static void WriteGciPage()
    {
        if (TestRun || Dedicated || !Cfg.KneeboardPages || !On("gci") || Host() is not { } h || Kneeboard.GciLines(Ops.Stations.GetValueOrDefault(h.Coalition) ?? new()) is not { } lines) return;
        var text = string.Join("\n", lines);
        if (text == gciShown) return;   // the mission data come every second: only a change is written
        try
        {
            var file = Path.Combine(SavedGamesDcs(), "Kneeboard", "ATC-5d-GCI.png");
            Kneeboard.GciPage(file, lines);
            gciShown = text;
            if (!boardDrop.Contains(file, StringComparer.OrdinalIgnoreCase)) boardDrop.Add(file);   // goes with the others when the mission ends
        }
        catch (Exception e) { Log(L($"[Kneeboard] GCI-Seite nicht geschrieben: {e.Message}", $"[Kneeboard] GCI page not written: {e.Message}")); }
    }

    static void DeleteBoardPages()
    {
        try { foreach (var p in boardDrop) File.Delete(p); }
        catch (Exception) { }
    }

    static void LoadFields()
    {
        var copy = Path.Combine(Root, "airfields.txt");   // last known data, in case DCS has not run yet
        if (MissionFields)
        {
            airfieldStamp = File.GetLastWriteTime(AirfieldFile);
            try { File.Copy(AirfieldFile, copy, true); } catch (IOException) { }
        }
        Tower.Freqs = Cfg.Frequencies;
        var file = FieldsFile ?? (MissionFields ? AirfieldFile : copy);
        if (File.Exists(file) && File.ReadLines(file).FirstOrDefault() is { } m && m.StartsWith("M;")) Airfield.Theatre = m[2..];   // charts.jsonc check with the projection of this map
        if (!TestRun) Airfield.OwnChart = OwnChart(Path.Combine(Root, "charts.jsonc"), MapFolder.Dir());
        if (Airfield.OwnChart is { } oc && File.Exists(file))   // #28: charts.jsonc names like "Nellis AFB" for the DCS airfield "Nellis"
        {
            var notes = new List<string>();
            Airfield.OwnAlias = ChartAlias(oc.EnumerateObject().Select(a => a.Name), File.ReadLines(file).Where(l => l.StartsWith("A;")).Select(l => l.Split(';')[1]), notes);
            foreach (var n in notes) Log(n);
        }
        Fields = Airfield.Load(file);
        foreach (var (n, m0) in Airfield.ChartFaults)
        {
            var msg = m0.StartsWith(n + ": ") ? m0[(n.Length + 2)..] : m0;   // ApplyChart's own messages start with the airfield name
            Log(L($"[Karten] {n}: Eintrag fehlerhaft, wird nicht benutzt: {msg}", $"[Charts] {n}: chart entry is faulty and not used: {msg}"));
        }
        foreach (var n in Airfield.ChartNotes) Log(L("[Karten] ", "[Charts] ") + n);   // F7 (review no. 9)
        standStamp = default;   // new airfield objects: stand names again (TickAll)
        Tower.All = Fields;
        Ops.MagVar = MapMagVar(Fields);
        var dcs = DcsDir();
        if (!DcsExe(dcs))
            Log(L("[DCS] DCS-Installation nicht gefunden: Frequenzen aus Ersatzdaten", "[DCS] DCS installation not found: frequencies from fallback data"));
        Airfield.LoadRadio(Fields, dcs);
        Airfield.LoadBeacons(Fields, dcs);
        Rollnetz.LoadAll(Fields, dcs);
        SetNotams();
        if (!TestRun) { WriteFreqFile(FreqPath); ApplyOwnFreqs(); }   // new map: extend frequencies.jsonc, own frequencies (also ATIS transmitters) of these airfields
        if (!TestRun && !Dedicated) WriteKneeboard();
        foreach (var p in Pilots.Values.Append(Solo)) { p.Towers.Clear(); p.Active = null; p.Pinned = null; p.OnBoat = null; }
        Console.WriteLine(L("Plätze", "Airfields") + $" ({Fields.Count}): {string.Join(", ", Fields.Select(f => f.Name))}");
        foreach (var c in FreqClashes(Fields, Cfg.Frequencies))   // also old config.jsonc (the installer does not overwrite it)
            Console.WriteLine(L($"⚠ config.jsonc: {c} – Anrufe an den Platz gehen dorthin, Frequenz ändern", $"⚠ config.jsonc: {c} – calls to the airfield go there, change the frequency"));
        foreach (var c in AtisClashes(Fields, Cfg.AtisFreqs, Cfg.Frequencies))   // A35
            Console.WriteLine(L($"⚠ config.jsonc: {c} – Frequenz ändern", $"⚠ config.jsonc: {c} – change the frequency"));
    }

    static DateTime drawnStamp;   // airfield file whose drawing went to the mission (TickAll): once per mission start, again after an app restart
    /// F10 map (Config.F10Drawings): control zone, reporting points and named routes of every airfield as one command for DcsTheatreControlMission.lua (draw):
    /// parts "C;style;x;z;r", "T;style;x;z;text", "L;style;x1;z1;x2;z2"; style 1 zone/reporting point, 2 arrival route (ends at its CRP), 3 departure route.
    /// A point or leg shared by several routes is drawn once. Kutaisi on another map is only the placeholder of Airfield.Load.
    internal static string DrawLine(IEnumerable<Airfield> fields)
    {
        var parts = new List<string>();
        var seen = new HashSet<string>();
        static string N(double v) => v.ToString("0", CultureInfo.InvariantCulture);
        void Point(int style, string k, double x, double z, string? text = null)
        {
            string name = (text ?? Airfield.Label(k)).Replace(';', ' ').Replace('|', ' ');
            if (!seen.Add($"{name};{N(x)};{N(z)}")) return;
            parts.Add($"C;{style};{N(x)};{N(z)};300");
            parts.Add($"T;{style};{N(x)};{N(z)};{name}");
        }
        foreach (var f in fields.Where(f => f.Ends.Count > 0 && f.OnMap))
        {
            double r = f.CtrNm * 1852;
            parts.Add($"C;1;{N(f.X)};{N(f.Z)};{N(r)}");
            parts.Add($"T;1;{N(f.X + r)};{N(f.Z)};{f.Name.Replace('|', ' ')} CTR {N(f.CtrTopFt)} ft");   // x = north: label on top of the circle
            foreach (var (k, p) in f.Crp) Point(1, k, p.X, p.Z);
            foreach (var (style, routes) in new[] { (2, f.Routes), (3, f.Departures) })
                foreach (var rt in routes.Values)
                {
                    var pts = new List<(double X, double Z)>();
                    for (int i = 0; i < rt.Pts.Length; i++)
                    {
                        var p = rt.Pts[i];
                        if (p.Cross != "hdg") { Point(style, p.Fix, p.X, p.Z); pts.Add((p.X, p.Z)); continue; }
                        // #73: a heading leg is a 5 NM stub on its heading from the point before (the field), labelled with its end; the route goes on from the stub end
                        var m = System.Text.RegularExpressions.Regex.Match(p.Fix, @"HDG (\d+)(?: (\w+))?");
                        var from = i > 0 ? pts[^1] : (f.X, f.Z);
                        if (i == 0) pts.Add(from);
                        double b = (int.Parse(m.Groups[1].Value) + f.MagVar) * Math.PI / 180;
                        var end = (X: from.Item1 + 5 * 1852 * Math.Cos(b), Z: from.Item2 + 5 * 1852 * Math.Sin(b));
                        pts.Add(end);
                        Point(style, "", end.X, end.Z, $"HDG {int.Parse(m.Groups[1].Value):000}{(m.Groups[2].Success ? " " + m.Groups[2].Value : "")} until {(p.Ft > 0 ? N(p.Ft) : N(p.Ft2) + " NM")}");
                    }
                    if (rt.To != "" && f.Crp.TryGetValue(rt.To, out var to)) pts.Add(to);
                    for (int i = 1; i < pts.Count; i++)
                        if (seen.Add($"L;{N(pts[i - 1].X)};{N(pts[i - 1].Z)};{N(pts[i].X)};{N(pts[i].Z)}"))
                            parts.Add($"L;{style};{N(pts[i - 1].X)};{N(pts[i - 1].Z)};{N(pts[i].X)};{N(pts[i].Z)}");
                }
        }
        return "DRAW;" + string.Join('|', parts);
    }

    /// Chart editor (Lagebild "/chart"): every airfield of the map with its runways and its procedures as loaded, plus its chart entry as written
    /// (charts.jsonc or built in; key = its name there), which the page extends with new points and routes.
    internal static object ChartState(IEnumerable<Airfield> fields)
    {
        static object Rt(Airfield.Route r) => new { name = r.Name, to = r.To, pts = r.Pts.Select(p => new { fix = p.Fix, x = p.X, z = p.Z }) };
        return new
        {
            theatre = Airfield.Theatre,
            fields = fields.Where(f => f.Ends.Count > 0 && f.OnMap).OrderBy(f => f.Name).Select(f => new
            {
                name = f.Name, key = Airfield.OwnAlias.GetValueOrDefault(f.Name, f.Name), x = f.X, z = f.Z, mv = f.MagVar,
                ends = f.Ends.Select(e => new { n = e.Name, x = e.ThrX, z = e.ThrZ, x2 = e.ThrX + e.Len * e.Dx, z2 = e.ThrZ + e.Len * e.Dz }),
                crp = f.Crp.ToDictionary(c => c.Key, c => new[] { c.Value.X, c.Value.Z }),
                routes = f.Routes.Values.Select(Rt), deps = f.Departures.Values.Select(Rt),
                raw = f.ChartEntry(),
            }),
        };
    }

    /// R15: magnetic variation of the map for Ops (bearings mag): mean of the airfields (Kutaisi appears on other maps only as a placeholder), Caucasus fixed 6 (FromDcs).
    internal static double MapMagVar(IEnumerable<Airfield> fields) =>
        Math.Round(fields.Where(f => f.Name != "Kutaisi" || Airfield.Theatre == "Caucasus").Select(f => f.MagVar).DefaultIfEmpty(6).Average());

    /// Forum request: apply frequencies.jsonc (OwnFreqs) to the airfields (Airfield.OwnChart). Airfield name as in DCS or Radio.lua name (RadioName), case, hyphen/space irrelevant, a unique partial name suffices;
    /// per controller (ATIS, Ground, Tower, Departure, Approach) one frequency or a list (UHF, VHF), 30–400 MHz. Invalid: entry dropped, one line per error (return value, for the log);
    /// duplicate controller frequency (two airfields, also the map frequency of another): stays, one warning line.
    static readonly HashSet<string> SectorKeys = new() { "name", "freq", "lat", "lon", "x", "z", "radiusnm", "side", "gci" };
    internal static List<string> ApplyFreqs(List<Airfield> fields, Dictionary<string, JsonElement>? cfg)
    {
        var bad = new List<string>();
        // #28 (log): "Buechel AB" is the DCS airfield "Buchel": ü/ue, ö/oe, ä/ae and ß/ss count as u, o, a, s on both sides
        static string N(string s) => Regex.Replace(Regex.Replace(s.ToLowerInvariant().Replace("ü", "u").Replace("ö", "o").Replace("ä", "a").Replace("ß", "s"), "([uoa])e", "$1").Replace("ss", "s"), "[^a-z0-9]", "");
        foreach (var f in fields) { f.Own.Clear(); f.Names.Clear(); f.Off = false; }
        Carrier.StationFreqs.Clear();
        OwnSectors = new();
        bool only = false;
        foreach (var (name, roles) in cfg ?? new())
        {
            if (N(name) == "onlylisted")   // squadron request: DCS Theatre Control silent at every airfield without an entry in this file
            {
                if (roles.ValueKind is JsonValueKind.True or JsonValueKind.False) only = roles.GetBoolean();
                else bad.Add(L("[ATC] frequencies.jsonc: OnlyListed muss true oder false sein – ignoriert", "[ATC] frequencies.jsonc: OnlyListed must be true or false – ignored"));
                continue;
            }
            if (N(name) == "centersectors")   // #18: Center/GCI sectors as in config.jsonc, in addition to those
            {
                List<CenterSector>? cs = null;
                try { cs = roles.Deserialize<List<CenterSector>>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }
                // #95 (LtJaeger diagnostics 18.12.): "pos": [x, z] was dropped without a word (centre 0/0, sector far away), "Gci": true without module gci is never listened to
                if (roles.ValueKind == JsonValueKind.Array)
                    foreach (var e in roles.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object))
                        if (e.EnumerateObject().Select(x => x.Name).Where(k => !SectorKeys.Contains(N(k))).ToList() is { Count: > 0 } unk)
                        {
                            var sn = e.EnumerateObject().FirstOrDefault(x => N(x.Name) == "name").Value is { ValueKind: JsonValueKind.String } nv ? nv.GetString() : "";
                            bad.Add(L($"[ATC] frequencies.jsonc: CenterSectors \"{sn}\": unbekannt {string.Join(", ", unk.Select(k => $"\"{k}\""))}, ignoriert. Mitte als \"Lat\"/\"Lon\" (Dezimalgrad, West und Süd negativ) oder \"X\"/\"Z\" (DCS-Meter)",
                                      $"[ATC] frequencies.jsonc: CenterSectors \"{sn}\": unknown {string.Join(", ", unk.Select(k => $"\"{k}\""))}, ignored. Centre as \"Lat\"/\"Lon\" (decimal degrees, west and south negative) or \"X\"/\"Z\" (DCS metres)"));
                        }
                foreach (var s in cs ?? new())
                    if (s.Name.Trim() != "" && s.Freq is >= 30 and <= 400)
                    {
                        OwnSectors.Add(s);
                        if (s is { Lat: 0, Lon: 0, X: 0, Z: 0 }) bad.Add(L($"[ATC] frequencies.jsonc: CenterSectors \"{s.Name}\" ohne Mitte (\"Lat\"/\"Lon\" oder \"X\"/\"Z\"), sie liegt bei 0/0 auf der Karte",
                                                                      $"[ATC] frequencies.jsonc: CenterSectors \"{s.Name}\" has no centre (\"Lat\"/\"Lon\" or \"X\"/\"Z\"), it sits at 0/0 on the map"));
                        if (s.Gci && !On("gci")) bad.Add(L($"[ATC] frequencies.jsonc: CenterSectors \"{s.Name}\" hat \"Gci\": true, aber das Modul gci ist aus (modules.txt): {s.Freq:0.0##} wird nicht abgehört. \"Gci\" weglassen (dann ein Center) oder gci einschalten",
                                                           $"[ATC] frequencies.jsonc: CenterSectors \"{s.Name}\" has \"Gci\": true, but module gci is off (modules.txt): {s.Freq:0.0##} is not listened to. Leave out \"Gci\" (then it is a Center) or switch gci on"));
                    }
                    else bad.Add(L($"[ATC] frequencies.jsonc: CenterSectors \"{s.Name}\" – {(s.Name.Trim() == "" ? "ohne \"Name\"" : "keine Frequenz 30–400 MHz")}, ignoriert",
                                   $"[ATC] frequencies.jsonc: CenterSectors \"{s.Name}\" – {(s.Name.Trim() == "" ? "without \"Name\"" : "no frequency 30–400 MHz")}, ignored"));
                if (cs == null) bad.Add(L("[ATC] frequencies.jsonc: CenterSectors ist keine Liste [ { \"Name\": …, \"Freq\": … } ] – ignoriert", "[ATC] frequencies.jsonc: CenterSectors is not a list [ { \"Name\": …, \"Freq\": … } ] – ignored"));
                continue;
            }
            if (N(name) == "carrier" && roles.ValueKind == JsonValueKind.Object)   // #13: own frequency per carrier station (all carriers)
            {
                foreach (var x in roles.EnumerateObject())
                {
                    var st = Carrier.Stations.FirstOrDefault(s => s.Equals(x.Name, StringComparison.OrdinalIgnoreCase));
                    var mhz = x.Value.ValueKind == JsonValueKind.Number ? x.Value.GetDouble() : x.Value.ValueKind == JsonValueKind.Array && x.Value.GetArrayLength() > 0 && x.Value[0].ValueKind == JsonValueKind.Number ? x.Value[0].GetDouble() : 0;
                    if (st != null && mhz is >= 30 and <= 400) Carrier.StationFreqs[st] = mhz;
                    else bad.Add(L($"[ATC] frequencies.jsonc: Carrier \"{x.Name}\": {x.Value} – {(st == null ? "unbekannte Station (" + string.Join(", ", Carrier.Stations) + ")" : "keine Frequenz 30–400 MHz")}, ignoriert",
                                   $"[ATC] frequencies.jsonc: Carrier \"{x.Name}\": {x.Value} – {(st == null ? "unknown station (" + string.Join(", ", Carrier.Stations) + ")" : "no frequency 30–400 MHz")}, ignored"));
                }
                continue;
            }
            var hit = fields.Where(f => N(f.Name) == N(name) || f.RadioName != "" && N(f.RadioName) == N(name)).ToList();   // RadioName: generated line without mission data
            if (hit.Count == 0 && N(name) != "") hit = fields.Where(f => N(f.Name).Contains(N(name))).ToList();
            if (hit.Count != 1 || roles.ValueKind != JsonValueKind.Object)
            {
                bad.Add(L($"[ATC] frequencies.jsonc: Platz \"{name}\" {(hit.Count == 0 ? "nicht auf dieser Karte" : hit.Count > 1 ? "nicht eindeutig (" + string.Join(", ", hit.Select(f => f.Name)) + ")" : "ohne { \"Tower\": … }")} – ignoriert",
                          $"[ATC] frequencies.jsonc: airfield \"{name}\" {(hit.Count == 0 ? "not on this map" : hit.Count > 1 ? "ambiguous (" + string.Join(", ", hit.Select(f => f.Name)) + ")" : "without { \"Tower\": … }")} – ignored"));
                continue;
            }
            foreach (var (role, v) in roles.EnumerateObject().Select(x => (x.Name, x.Value)))
            {
                if (role.Equals("Names", StringComparison.OrdinalIgnoreCase))   // Discord (Jaeger): own station names ("Approach": "Nellis Control")
                {
                    if (v.ValueKind != JsonValueKind.Object) { bad.Add(L($"[ATC] frequencies.jsonc: {hit[0].Name} \"Names\" ist kein {{ \"Approach\": \"Nellis Control\" }} – ignoriert", $"[ATC] frequencies.jsonc: {hit[0].Name} \"Names\" is not {{ \"Approach\": \"Nellis Control\" }} – ignored")); continue; }
                    foreach (var x in v.EnumerateObject())
                    {
                        var nr = Airfield.Roles.FirstOrDefault(y => y.Equals(x.Name, StringComparison.OrdinalIgnoreCase));
                        var nm = x.Value.ValueKind == JsonValueKind.String ? Regex.Replace(x.Value.GetString()!, @"\s+", " ").Trim() : "";
                        if (nr != null && Regex.IsMatch(nm, "^[A-Za-z][A-Za-z0-9 '-]{1,39}$")) { hit[0].Names[nr] = nm; continue; }
                        bad.Add(L($"[ATC] frequencies.jsonc: {hit[0].Name} Names \"{x.Name}\": {x.Value} – {(nr == null ? "unbekannter Lotse (Ground, Tower, Approach, Departure)" : "kein Name (Buchstaben, 2–40 Zeichen)")}, ignoriert",
                                  $"[ATC] frequencies.jsonc: {hit[0].Name} Names \"{x.Name}\": {x.Value} – {(nr == null ? "unknown controller (Ground, Tower, Approach, Departure)" : "no name (letters, 2–40 characters)")}, ignored"));
                    }
                    continue;
                }
                var r = Airfield.Roles.Append("ATIS").FirstOrDefault(x => x.Equals(role, StringComparison.OrdinalIgnoreCase));
                var mhz = v.ValueKind == JsonValueKind.Number ? new[] { v.GetDouble() }
                        : v.ValueKind == JsonValueKind.Array && v.EnumerateArray().All(x => x.ValueKind == JsonValueKind.Number) ? v.EnumerateArray().Select(x => x.GetDouble()).ToArray() : null;
                if (r != null && mhz is { Length: > 0 } && mhz.All(x => x is >= 30 and <= 400)) { hit[0].Own[r] = mhz; continue; }
                bad.Add(L($"[ATC] frequencies.jsonc: {hit[0].Name} \"{role}\": {v} – {(r == null ? "unbekannter Lotse (ATIS, Ground, Tower, Departure, Approach)" : "keine Frequenz 30–400 MHz")}, ignoriert",
                          $"[ATC] frequencies.jsonc: {hit[0].Name} \"{role}\": {v} – {(r == null ? "unknown controller (ATIS, Ground, Tower, Departure, Approach)" : "no frequency 30–400 MHz")}, ignored"));
            }
        }
        Tower.CenterSectors = Cfg.CenterSectors.Concat(OwnSectors).Concat(missionSectors).ToList();
        if (only)
        {
            foreach (var f in fields) f.Off = f.Own.Count == 0;
            var on = fields.Where(f => !f.Off).Select(f => f.Name).ToList();
            bad.Add(L($"[ATC] frequencies.jsonc: OnlyListed – DCS Theatre Control nur an {(on.Count == 0 ? "keinem Platz dieser Karte" : string.Join(", ", on))} ({on.Count} von {fields.Count} Plätzen)",
                      $"[ATC] frequencies.jsonc: OnlyListed – DCS Theatre Control active only at {(on.Count == 0 ? "no airfield of this map" : string.Join(", ", on))} ({on.Count} of {fields.Count} airfields)"));
        }
        // Own controller frequency at two airfields or = map frequency of another: FreqRoute takes the first airfield with own frequencies, the others only on the ground there (#96) or by name (#97) (warning only)
        var order = fields.OrderBy(f => f.Own.Count == 0).ToList();
        foreach (var x in fields.SelectMany(f => f.Own.Where(o => o.Key != "ATIS").SelectMany(o => o.Value)).Distinct())
            if (order.Where(g => g.FreqsOf("*")?.Any(y => Math.Abs(y - x) < 0.01) == true).ToList() is { Count: > 1 } onF && onF.Select(g => StationsOn(g, x)).Distinct().Count() > 1   // Discord (Jaeger): same own station name = one radar for several fields, no warning
                && onF.Any(g => Airfield.Roles.Any(r => r != "Ground" && g.FreqsOf(r)?.Any(y => Math.Abs(y - x) < 0.01) == true))   // #96: only Ground at all of them: the field the caller stands at answers, no warning
                && onF.Select(g => g.Name).ToList() is var on)
            {
                var (mhz, rest) = (x.ToString("0.0##", CultureInfo.InvariantCulture), string.Join(", ", on.Skip(1)));
                bad.Add(L($"[ATC] frequencies.jsonc: {mhz} MHz bei {string.Join(" und ", on)} – ein Ruf darauf erreicht {on[0]}, {rest} nur am Boden dort oder mit dem Platznamen im Ruf",
                          $"[ATC] frequencies.jsonc: {mhz} MHz at {string.Join(" and ", on)} – a call on it reaches {on[0]}, {rest} only on the ground there or when the call names it"));
            }
        return bad;
    }

    /// Station names of the controllers of f on mhz ("Nellis Control"), the key for one radar serving several fields.
    internal static string StationsOn(Airfield f, double mhz) =>
        string.Join("|", Airfield.Roles.Where(r => f.FreqsOf(r)?.Any(y => Math.Abs(y - mhz) < 0.01) == true).Select(f.StationOf).Distinct().Order());

    /// Discord (Jaeger, 2026-12-08): own station name in a call ("Nellis Control, Enfield 1-1, inbound") -> the map station name of the field it belongs to ("Creech Approach, …"),
    /// so routing and the controller logic work as for "Creech Approach". Several fields with that name: the called frequency's field, the player's current field, then the nearest.
    /// Not after "contact" (readback of a handover). Longest name first.
    /// One station name for several airfields ("Nellis Control" = Approach of Nellis and Creech): the airfield whose route the call names (#95: "request strike recovery"
    /// = Nellis STRYK, also near Creech), then the airfield of the frequency (via), the current one, the nearest.
    /// #96: an own name that is the map name of another field's controller ("Nellis Ground" for Creech Ground) also stands for that field: at Nellis it stays Nellis Ground.
    internal static string OwnNames(string text, Telemetry? tel, Airfield? via, Airfield? cur)
    {
        var all = Fields.SelectMany(f => Airfield.Roles.Select(r => (F: f, R: r, N: f.NameOf(r)))).Where(x => x.N != null).ToList();
        if (all.Count == 0) return text;
        all.AddRange(Fields.Where(f => !f.Off).SelectMany(f => Airfield.Roles.Where(r => f.NameOf(r) == null).Select(r => (F: f, R: r, N: (string?)f.DefaultStation(r))))
                           .Where(x => all.Any(o => o.N!.Equals(x.N, StringComparison.OrdinalIgnoreCase))).ToList());
        foreach (var (f, role, name) in all.OrderByDescending(x => x.N!.Length).ThenBy(x => !Tower.NamesRoute(x.F, text)).ThenBy(x => x.F != via).ThenBy(x => x.F != cur).ThenBy(x => tel == null ? 0 : Dist(tel.X, tel.Z, x.F.X, x.F.Z)))
        {
            var rx = StationRx(name!);
            if (Regex.IsMatch(text, rx, RegexOptions.IgnoreCase)) return Regex.Replace(text, rx, f.DefaultStation(role), RegexOptions.IgnoreCase);
        }
        return text;
    }

    /// Station name in a call ("Nellis Control"), any separators between its words, not after "contact".
    static string StationRx(string name) => $@"(?<!\bcontact\W+)\b{string.Join(@"\W+", Regex.Split(name.ToLowerInvariant(), "[^a-z0-9]+").Where(w => w != "").Select(Regex.Escape))}\b";

    // ------------------------------------------------------------ frequencies.jsonc: own airfield frequencies (server setting, separate from config.jsonc)
    internal static string FreqPath => Path.Combine(Root, "frequencies.jsonc");
    static DateTime freqAt;   // State of frequencies.jsonc (live reload)
    static List<CenterSector> OwnSectors = new();   // #18: "CenterSectors" from frequencies.jsonc (this map), added to config.jsonc

    /// Read frequencies.jsonc and apply to the map's airfields (under TowerLock or when loading the airfields), update ATIS transmitters. File currently locked: next second.
    static void ApplyOwnFreqs()
    {
        string text;
        try { text = File.Exists(FreqPath) ? File.ReadAllText(FreqPath) : ""; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }
        freqAt = FreqStamp();
        var (own, err) = OwnFreqs(text, Airfield.Theatre, Path.GetFileName(Airfield.TerrainDir(DcsDir(), Airfield.Theatre)));   // #19: heading = folder of the map (Sinai for SinaiMap)
        if (err != null) Log(err);
        foreach (var (k, v) in MapFreqs()) own[k] = v;   // #95: maps\<map>\frequencies.jsonc wins over the shared file
        foreach (var w in ApplyFreqs(Fields, own)) Log(w);
        Tower.All = Fields.Where(f => !f.Off).ToList();   // OnlyListed: not a destination, alternate or emergency field either
        foreach (var p in Pilots.Values.Append(Solo))   // switched on the fly: flights at a field that is now off lose it (no "captured" message)
        {
            if (p.Active?.F.Off == true) p.Active = null;
            if (p.Pinned?.F.Off == true) (p.Pinned, p.PinFreqs) = (null, null);
            foreach (var k in p.Towers.Where(t => t.Value.F.Off).Select(t => t.Key).ToList()) p.Towers.Remove(k);
        }
        if (atisOn.Count > 0) StartAtis();
    }

    /// #95: change time of frequencies.jsonc and of the map folder's frequencies.jsonc together (live reload of either).
    internal static DateTime FreqStamp() => new[] { File.Exists(FreqPath) ? File.GetLastWriteTimeUtc(FreqPath) : DateTime.MinValue, MapFolder.Stamp("frequencies.jsonc") }.Max();

    /// #95: entries of maps\<map>\frequencies.jsonc (same format, no "// ===== map =====" heading needed: the whole file is for this map); empty without the file.
    internal static Dictionary<string, JsonElement> MapFreqs()
    {
        if (MapFolder.File("frequencies.jsonc") is not { } f || !File.Exists(f)) return new();
        string text;
        try { text = File.ReadAllText(f); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(); }
        var (own, err) = OwnFreqs(text, Airfield.Theatre, Path.GetFileName(Airfield.TerrainDir(DcsDir(), Airfield.Theatre)));
        if (err != null) Log(err.Replace("frequencies.jsonc", MapFolder.Rel(f)));
        else if (own.Count > 0) Log(L($"[ATC] {MapFolder.Rel(f)}: {string.Join(", ", own.Keys)}", $"[ATC] {MapFolder.Rel(f)}: {string.Join(", ", own.Keys)}"));
        return own;
    }

    /// Entries of frequencies.jsonc (comments, trailing comma allowed): under "// ===== Karte =====" only for this map, without a section for all. Invalid: none, with message.
    internal static (Dictionary<string, JsonElement> Own, string? Error) OwnFreqs(string text, params string[] map)
    {
        var own = new Dictionary<string, JsonElement>();
        if (text.Trim() == "") return (own, null);
        var heads = Regex.Matches(text, @"^[ \t]*// ===== (.+?) =====", RegexOptions.Multiline)
                         .Select(m => (At: (long)System.Text.Encoding.UTF8.GetByteCount(text.AsSpan(0, m.Index)), Map: m.Groups[1].Value)).ToList();
        var r = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(text), new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        try
        {
            if (!r.Read() || r.TokenType != JsonTokenType.StartObject) throw new JsonException("{ … }");
            while (r.Read() && r.TokenType == JsonTokenType.PropertyName)
            {
                var (name, at) = (r.GetString()!, r.TokenStartIndex);
                r.Read();
                var v = JsonElement.ParseValue(ref r);
                var sec = heads.LastOrDefault(h => h.At < at).Map;
                if (sec == null || map.Contains(sec, StringComparer.OrdinalIgnoreCase)) own[name] = v;
                else if (name.Equals("Carrier", StringComparison.OrdinalIgnoreCase)) own.TryAdd(name, v);   // #18: carrier stations on every map, also under an own heading
            }
        }
        catch (JsonException e)
        {
            return (new(), L($"[ATC] frequencies.jsonc: Fehler ({e.Message}) – keine eigenen Frequenzen, Beispiele oben in der Datei", $"[ATC] frequencies.jsonc: error ({e.Message}) – no own frequencies, see the examples at the top of the file"));
        }
        return (own, null);
    }

    /// Create or extend frequencies.jsonc: all installed maps (Radio.lua, also server installation), one commented-out line per airfield with today's values.
    static void WriteFreqFile(string path)
    {
        try
        {
            var maps = new SortedDictionary<string, Dictionary<int, (double Uhf, double Vhf, string Cs, string Name)>>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in DcsDirs().Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d!.Trim()).Where(d => Directory.Exists(Path.Combine(d, "Mods", "terrains"))))
                foreach (var m in Directory.GetDirectories(Path.Combine(d, "Mods", "terrains")).Select(x => Path.GetFileName(x)))
                    if (!maps.ContainsKey(m) && Airfield.RadioTable(d, m) is { Count: > 0 } t) maps[m] = t;
            if (maps.TryGetValue(Path.GetFileName(Airfield.TerrainDir(DcsDir(), Airfield.Theatre)), out var cur))   // running map: also what DCS added (UHF missing in Radio.lua)
                foreach (var f in Fields.Where(f => f.Id > 0 && f.HasFreq).GroupBy(f => f.Id).Select(g => g.First()))
                    cur[f.Id] = (f.Uhf, f.Vhf, cur.TryGetValue(f.Id, out var r) ? r.Cs : "", cur.TryGetValue(f.Id, out r) ? r.Name : f.Name);
            var old = File.Exists(path) ? File.ReadAllText(path) : null;
            var text = FreqFile(old, maps, Path.GetFileName(Airfield.TerrainDir(DcsDir(), Airfield.Theatre)), Fields.Where(f => f.Id > 0).GroupBy(f => f.Id).ToDictionary(g => g.Key, g => g.First().Name));
            if (text != old) File.WriteAllText(path, text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log($"[ATC] frequencies.jsonc: {e.Message}"); }
    }

    static readonly string FreqHeader = """
        // DCS Theatre Control: own airfield frequencies / eigene Platzfrequenzen
        // EN: Remove the // in front of an airfield line and change the numbers; the lines show what DCS Theatre Control uses today (DCS map, ATIS and config.jsonc).
        //     Name as in DCS (upper/lower case, hyphens, spaces do not matter); controllers ATIS, Ground, Tower, Departure, Approach; one frequency in MHz or a list [UHF, VHF]; "Names" = own station names.
        //     Lines under "// ===== Map =====" apply on that map only. On a server they apply to all players. Applied right after saving; errors are listed in atc-log.txt.
        //     New maps and airfields are added as commented lines, your lines are never changed.
        // DE: Vor einer Platzzeile die // entfernen und die Zahlen ändern; die Zeilen zeigen, was DCS Theatre Control heute nutzt (DCS-Karte, ATIS und config.jsonc).
        //     Name wie in DCS (Groß/Klein, Bindestrich, Leerzeichen egal); Lotsen ATIS, Ground, Tower, Departure, Approach; eine Frequenz in MHz oder eine Liste [UHF, VHF]; "Names" = eigene Stationsnamen.
        //     Zeilen unter "// ===== Karte =====" gelten nur auf dieser Karte. Auf einem Server gelten sie für alle Spieler. Gilt sofort nach dem Speichern; Fehler stehen in atc-log.txt.
        //     Neue Karten und Plätze werden als auskommentierte Zeilen ergänzt, deine Zeilen bleiben unverändert.
        {
        }
        """;

    /// #18: commented examples for carrier stations, Red Crown and Center/GCI sectors, after the opening {
    static readonly string[] FreqExamples =
    {
        "  // EN: Carrier stations (all carriers) and Red Crown: remove the // and keep only the stations you need. Works under any heading.",
        "  // DE: Trägerstationen (alle Träger) und Red Crown: // entfernen, nur die gewünschten Stationen behalten. Gilt unter jeder Überschrift.",
        "  // \"Carrier\": { \"Marshal\": 264.0, \"Approach\": 265.0, \"Tower\": 266.0, \"Paddles\": 267.0, \"Departure\": 268.0, \"Strike\": 269.0, \"RedCrown\": 252.5 },",
        "  // EN: Own Center and GCI/CRC (same as config.jsonc CenterSectors): Lat/Lon of the centre, nearest centre within RadiusNm wins, Side blue/red/empty,",
        "  //     \"Gci\": true = radar controller like the AWACS instead of a Center. Above all map headings it applies on every map, under \"// ===== Map =====\" on that map only.",
        "  // DE: Eigenes Center und GCI/CRC (wie CenterSectors in config.jsonc): Lat/Lon der Mitte, die nächste Mitte im RadiusNm gewinnt, Side blue/red/leer,",
        "  //     \"Gci\": true = Radarlotse wie das AWACS statt Center. Über allen Karten-Überschriften gilt es auf jeder Karte, unter \"// ===== Karte =====\" nur dort.",
        "  // \"CenterSectors\": [ { \"Name\": \"Langen Radar\", \"Freq\": 270.0, \"Lat\": 50.03, \"Lon\": 8.57, \"RadiusNm\": 120, \"Side\": \"blue\" },",
        "  //                    { \"Name\": \"Loneship\", \"Freq\": 276.75, \"Lat\": 50.58, \"Lon\": 8.16, \"RadiusNm\": 150, \"Side\": \"blue\", \"Gci\": true } ],",
        "",
    };

    /// Commented example for "OnlyListed", also added to files that already have the other examples
    static readonly string[] OnlyExamples =
    {
        "  // EN: DCS Theatre Control only at the airfields listed in this file, all others silent (above all map headings on every map, under \"// ===== Map =====\" on that map only):",
        "  // DE: DCS Theatre Control nur an den Plätzen, die in dieser Datei stehen, alle anderen stumm (über allen Kartenüberschriften auf jeder Karte, unter \"// ===== Karte =====\" nur dort):",
        "  // \"OnlyListed\": true,   // DCS Theatre Control only at the airfields listed in this file",
        "",
    };

    /// Discord (Jaeger): commented example for own station names, also added to older files
    static readonly string[] NamesExamples =
    {
        "  // EN: Own station names per controller (Ground, Tower, Approach, Departure), e.g. Creech has only a Tower and Nellis Control does Approach/Departure.",
        "  //     Departure without its own name and frequency uses the Approach name. Same name and frequency at several airfields = one radar: a call goes to the caller's airfield.",
        "  // DE: Eigene Stationsnamen je Lotse (Ground, Tower, Approach, Departure), z. B. hat Creech nur einen Tower und Nellis Control macht Approach/Departure.",
        "  //     Departure ohne eigenen Namen und eigene Frequenz nutzt den Approach-Namen. Gleicher Name und gleiche Frequenz an mehreren Plätzen = ein Radar: ein Ruf geht an den Platz des Rufenden.",
        "  // \"Creech\": { \"Tower\": 360.6, \"Approach\": 385.4, \"Names\": { \"Approach\": \"Nellis Control\" } },",
        "",
    };

    /// Content of frequencies.jsonc: add missing maps (section) and airfields (line with "// id N"), change nothing else; only an unchanged generated line
    /// of the running map gets the exact DCS name from the mission (exact), Radio.lua does not always know it.
    internal static string FreqFile(string? old, IDictionary<string, Dictionary<int, (double Uhf, double Vhf, string Cs, string Name)>> maps, string theatre, Dictionary<int, string> exact)
    {
        string F(double x) => x.ToString("0.0##", CultureInfo.InvariantCulture);
        string Line(string map, int id, string? name = null)
        {
            var r = maps[map][id];
            name ??= map.Equals(theatre, StringComparison.OrdinalIgnoreCase) && exact.TryGetValue(id, out var n) ? n : r.Name;
            string Lf(string role) => r.Uhf > 0 || r.Vhf > 0 ? $"[{string.Join(", ", new[] { r.Uhf, r.Vhf }.Where(x => x > 0).Select(F))}]" : F(Cfg.Frequencies[role]);   // without airfield frequency: config per controller (Airfield.FreqsOf)
            return $"  // \"{name}\": {{ \"ATIS\": {F(AtisFreq(name))}, \"Ground\": {Lf("Ground")}, \"Tower\": {Lf("Tower")}, \"Departure\": {Lf("Approach")}, \"Approach\": {Lf("Approach")} }},   // id {id}";
        }
        var lines = (old ?? FreqHeader).Replace("\r\n", "\n").TrimEnd('\n').Split('\n').ToList();
        if (!lines.Any(l => l.Contains("\"CenterSectors\"")) && lines.FindIndex(l => l.Trim() == "{") is >= 0 and var o) lines.InsertRange(o + 1, FreqExamples);   // #18: also into older files
        if (!lines.Any(l => l.Contains("\"OnlyListed\"")) && lines.FindIndex(l => l.Trim() == "{") is >= 0 and var o2) lines.InsertRange(o2 + 1, OnlyExamples);
        if (!lines.Any(l => l.Contains("\"Names\"")) && lines.FindIndex(l => l.Trim() == "{") is >= 0 and var o3) lines.InsertRange(o3 + 1, NamesExamples);   // Discord (Jaeger): own station names
        bool Head(string l) => Regex.IsMatch(l, @"^\s*// ===== .+ =====");
        int Close() => lines.FindLastIndex(l => l.TrimStart().StartsWith('}')) is >= 0 and var c ? c : lines.Count;
        foreach (var (map, ids) in maps)
        {
            int h = lines.FindIndex(l => l.Trim().Equals($"// ===== {map} =====", StringComparison.OrdinalIgnoreCase));
            if (h < 0)
            {
                int c = Close();
                lines.InsertRange(c, (c > 0 && lines[c - 1].Trim() is "{" or "" ? Array.Empty<string>() : new[] { "" }).Append($"  // ===== {map} =====")
                                     .Concat(ids.OrderBy(x => Line(map, x.Key)).Select(x => Line(map, x.Key))).Append(""));
                continue;
            }
            int end = lines.FindIndex(h + 1, Head) is >= 0 and var e ? e : Close();
            var have = new HashSet<int>();
            for (int i = h + 1; i < end; i++)
                if (Regex.Match(lines[i], @"//\s*id\s+(\d+)\s*$") is { Success: true } m && int.TryParse(m.Groups[1].Value, out var id))
                {
                    have.Add(id);
                    if (maps[map].ContainsKey(id) && lines[i] == Line(map, id, maps[map][id].Name)) lines[i] = Line(map, id);   // generated unchanged: exact name
                }
            while (end - 1 > h && lines[end - 1].Trim() == "") end--;
            lines.InsertRange(end, ids.Keys.Where(id => !have.Contains(id)).OrderBy(id => Line(map, id)).Select(id => Line(map, id)));
        }
        return string.Join("\r\n", lines) + "\r\n";
    }

    /// A35: ATIS frequency of the airfield (AtisFreqs), otherwise the shared one.
    static double AtisFreq(string field) => Cfg.AtisFreqs.GetValueOrDefault(field, Cfg.Frequencies["ATIS"]);

    /// A35: own ATIS frequency on an airfield frequency or on a function frequency (range, AWACS, tanker, carrier, Ground/Tower/Approach).
    internal static IEnumerable<string> AtisClashes(IEnumerable<Airfield> fields, Dictionary<string, double> atis, Dictionary<string, double> freqs) =>
        FreqClashes(fields, atis.ToDictionary(kv => "ATIS " + kv.Key, kv => kv.Value)).Concat(
            from kv in atis from r in freqs where r.Key != "ATIS" && Math.Abs(kv.Value - r.Value) < 0.005
            select FormattableString.Invariant($"ATIS {kv.Key} {kv.Value:0.0##} = {r.Key}"));

    /// K3: function frequency on an airfield frequency ("AWACS 251.0 = Krasnodar-Center UHF"): OnSrs checks the config first, the airfield never answers.
    /// Not Ground/Tower/Approach, there the airfield frequency wins.
    internal static IEnumerable<string> FreqClashes(IEnumerable<Airfield> fields, Dictionary<string, double> freqs) =>
        from kv in freqs where kv.Key is not ("Ground" or "Tower" or "Approach")
        from f in fields
        from b in new[] { ("UHF", f.Uhf), ("VHF", f.Vhf) }
        where b.Item2 > 0 && Math.Abs(kv.Value - b.Item2) < 0.005
        select FormattableString.Invariant($"{kv.Key} {kv.Value:0.0##} = {f.Name} {b.Item1}");

    /// Bug reports: the AI stations of the mission as one line per kind ("[ATC] Tanker: Texaco 251.0, Shell 252.5") and a warning for each one on an
    /// airfield frequency of the map (FreqClashes: "Tanker Texaco 251.0 = Krasnodar-Center UHF").
    internal static IEnumerable<string> StationLines(IEnumerable<Airfield> fields, IEnumerable<(string Kind, string Cs, double Freq)> stations)
    {
        var st = stations.Where(s => s.Freq > 0).ToList();
        foreach (var g in st.GroupBy(s => s.Kind))
            yield return $"[ATC] {g.Key}: " + string.Join(", ", g.Select(s => FormattableString.Invariant($"{s.Cs} {s.Freq:0.0##}")));
        foreach (var s in st)
            foreach (var c in FreqClashes(fields, new() { [$"{s.Kind} {s.Cs}"] = s.Freq }))
                yield return "[ATC] Frequency clash: " + c;
    }

    static double stationsAt;   // Now() at which StationLines of the new mission is logged (state data of tankers/AWACS needs a few seconds), 0 = done
    static void LogStations()
    {
        if (stationsAt <= 0 || Now() < stationsAt) return;
        stationsAt = 0;
        string Cs(string g) => Ops.Callsigns.GetValueOrDefault(g, g);
        foreach (var l in StationLines(Fields, Ops.AwacsFreq.Select(a => ("AWACS", Cs(a.Key), a.Value))
                     .Concat(Ops.TankerFreq.Select(t => ("Tanker", Cs(t.Key), Ops.TankerFreqOf(t.Key))))
                     .Concat(Ops.Leaders.Where(l => l.Alive).Select(l => (l.Kind == "faca" ? "FAC(A)" : "JTAC", l.Cs, l.Freq > 0 ? l.Freq : Ops.DefFreq)))
                     .Concat(Ops.Tasks.Count > 0 ? new[] { ("OCS", Ops.OcsName, Ops.OcsFreq) } : Array.Empty<(string, string, double)>())))   // #66
            Log(l);
        if (Ops.Tasks.Count > 0) Log("[OCS] Aufgaben: " + string.Join(", ", Ops.Tasks.Select(t => $"{t.Label}{(t.Side == 0 ? "" : t.Side == 1 ? " (rot)" : " (blau)")}{(t.On ? "" : " (inaktiv)")}")));
    }

    /// Bug reports: one line at mission start (event SESSION;map;mission;easy from DcsTheatreControlMission.lua): map, mission, Easy Communication,
    /// plus the settings that change what the player sees (only when off) and the mode.
    internal static string SessionLine(string[] e, Config cfg, bool dedicated) =>
        $"[ATC] Session: map {e[1]}{(e.Length > 2 && e[2] != "" ? $", mission \"{e[2]}\"" : "")}, Easy Communication {(e.Length > 3 && e[3] == "0" ? "off" : "on")}, mode {(dedicated ? "dedicated" : cfg.Mode)}"
        + (cfg.RadioText ? "" : ", RadioText off") + (cfg.HintText ? "" : ", HintText off");

    static Tower TowerFor(Pilot p, Airfield f)
    {
        if (!p.Towers.TryGetValue(f.Name, out var t)) p.Towers[f.Name] = t = new Tower(f, p.Callsign);
        return t;
    }

    /// LoGetAngleOfAttack: per docs rad, in the game (Hornet) degrees -> unambiguous on approach (about 8°): above 0.6 (34° in rad) it is degrees.
    static double AoaDeg(double v) => Math.Abs(v) > 0.6 ? v : v * 180 / Math.PI;

    /// Radio wheel "Marshal check in" as in reality: position to the carrier (mag), angels, fuel in 1000 lbs.
    static string? CheckIn(Pilot p)
    {
        if (p.Tel is not { } t || Carrier.Boats.Where(b => b.Coalition == p.Coalition).MinBy(b => Dist(t.X, t.Z, b.X, b.Z)) is not { } b) return null;
        int brg = (int)Math.Round((Math.Atan2(t.Z - b.Z, t.X - b.X) * 180 / Math.PI - Ops.MagVar + 720) % 360);
        double lbs = Carrier.CvType(p.Type).Lb;   // internal fuel only for carrier types, otherwise without state
        return FormattableString.Invariant($"checking in, mother's {(brg == 0 ? 360 : brg):000} for {Dist(t.X, t.Z, b.X, b.Z) / NM:0}, angels {t.AltMsl / 0.3048 / 1000:0}")
               + (lbs > 0 ? FormattableString.Invariant($", state {p.Fuel * lbs / 1000:0.0}") : "");
    }

    /// R28: ball call as in reality with type and fuel in 1000 lb ("Hornet ball, 5.2"), type without fuel figure without fuel.
    static string BallCall(Pilot p, string w)
    {
        var (kind, lb) = Carrier.CvType(p.Type);
        return $"{kind} {w}" + (lb > 0 ? FormattableString.Invariant($", {p.Fuel * lb / 1000:0.0}") : "");
    }
    /// R28: pilot voice at the carrier: station only on check-in, otherwise call sign first ("Enfield 1 1, Hornet ball, 5.2.").
    static string CarrierCall(string station, string callsign, string spoken) =>
        $"{(spoken.StartsWith("checking ") ? station + ", " : "")}{callsign.Replace('-', ' ')}, {spoken}.";

    /// Radio wheel "Platz wählen": the 8 nearest airfields and own carrier.
    static string[] NearPlaces(Telemetry? t, int coalition)
    {
        double D(double x, double z) => t == null ? 0 : Dist(t.X, t.Z, x, z);
        return Carrier.Boats.Where(b => b.Coalition == coalition).Select(b => (b.Unit, D: D(b.X, b.Z)))
                     .Concat(Fields.Where(f => Served(coalition, f)).Select(f => (Unit: f.Name, D: D(f.X, f.Z)))).OrderBy(x => x.D).Take(8).Select(x => x.Unit).ToArray();   // N1: without enemy airfields
    }

    /// Airfield for the radio call: the called (Called), otherwise the selected, the tuned (SRS: the current, otherwise the next), the current, the nearest.
    /// Without via (radio wheel, F10, microphone) and every second (TickAll): the radio wheel title and Untuned thus show the airfield the wheel is talking to.
    /// N1: own and neutral airfields only; none (e.g. all red for Blue) -> null.
    static Tower? Pick(Pilot p, string? text)
    {
        var tel = p.Tel;
        double D(Airfield f) => tel == null ? 0 : Dist(tel.X, tel.Z, f.X, f.Z);
        bool Ok(Airfield f) => Served(p.Coalition, f);
        var fq = Srs?.TunedFreqs(p.Id);
        // #71: a warbird pilot with crystals: his tuned Ch A / Ch B decides (home / arrival field, other fields on the same frequency do not count), UHF is not his radio
        var cry = CryOf(p);
        var cryF = cry == null || fq == null ? new List<Airfield>() : fq.Select(m => CryField(p, cry, CryChan(p, cry, m))).OfType<Airfield>().ToList();
        if (cry != null) fq = fq?.Where(m => m < 200).ToArray();
        bool Has(double[]? fs, double[] ms) => fs != null && fs.Any(x => ms.Any(m => Math.Abs(m - x) < 0.005));
        var fa = fq?.Where(m => SrsRole(null, m) is not ("AWACS" or "Tanker" or "Range" or "Carrier" or "JTAC" or "Center") || p.SharedPick is { Field: true } sp && Math.Abs(sp.Mhz - m) < 0.01).ToArray();   // AWACS/tanker/carrier/Center on the other radio is no airfield, even on an airfield frequency (Krasnodar 251.0 = AWACS 251.0), unless the airfield was called there; R304: the DCS tanker frequency (TankFq) still counts
        bool On(Airfield f) => cryF.Count > 0 ? cryF.Contains(f) : fa != null && Has(FieldFreqs(f, "*"), fa);
        // SRS does not know the selected radio: a newly tuned airfield wins over the running flow on the other radio
        // R304: within 3 s of the DCS tanker menu, DCS (Easy Comms) itself tunes the tanker's mission frequency (log: 255.5 -> 261.0 = also Senaki UHF): no new airfield, our tanker talks there too
        if (fq != null && p.LastFq is { } lf && !fq.SequenceEqual(lf))
            if (Now() - p.TankMenuAt < 3) p.TankFq = fq.Except(lf).FirstOrDefault(p.TankFq);
            else if (p.Active is { Phase: not (Phase.Parked or Phase.Away) } ac && Ok(ac.F) && Has(FieldFreqs(ac.F, "*"), fq.Except(lf).ToArray())) p.Fresh = null;   // #79 (Lt_Jaeger): handover within the running airfield (Nellis Tower -> Nellis Departure 385.4, also Creech Approach): stays there
            else p.Fresh = Fields.Where(f => Ok(f) && On(f) && !Has(FieldFreqs(f, "*"), lf)).OrderBy(f => !(tel != null && !Tower.OnGround(tel) && f.Name == p.DepField)).ThenBy(D).FirstOrDefault() ?? p.Fresh;   // #97: airborne, a newly tuned frequency of several fields = the departure field (as below)
        p.LastFq = fq ?? p.LastFq;
        if (text != null && Called(text, tel, null) is { } cf && Ok(cf)) { p.Fresh = null; return TowerFor(p, cf); }
        if (p.PinFreqs != null && fq != null && !fq.SequenceEqual(p.PinFreqs) && !(p.Pinned != null && On(p.Pinned.F))) (p.Pinned, p.PinFreqs) = (null, null);   // chosen by call: tuned away from the airfield -> the frequency applies again
        if (p.Active is { Released: true } ra) { ra.Released = false; if (p.Pinned == ra) (p.Pinned, p.PinFreqs) = (null, null); }   // R47: signed off -> pin released
        if (p.Pinned != null && Ok(p.Pinned.F)) return p.Pinned;
        // SRS lacks the selected radio (PlayerRadioInfoBase without "selected"): several tuned -> running flow, otherwise the next one
        // Logged out/parked does not run (otherwise the start airfield on radio 2 would stay forever); R47: Departure/Flight Following keeps the flight until logout, at most 25 NM
        var run = p.Active != null && Ok(p.Active.F) && (tel == null || p.Active.Phase is not (Phase.Parked or Phase.Away) || p.Active.Phase == Phase.Away && (p.Active.Radar && D(p.Active.F) < 25 * NM || p.Active.Center || p.Active.OnPlan));   // Center: en route, no distance limit; #79: flight plan until its handover
        var tuned = Fields.Where(f => Ok(f) && On(f)).ToList();
        // #79 (Lt_Jaeger, diagnostics 2026-12-13 22:26): handed over at the plan's marker, then back on a frequency that also serves the plan's destination (Nellis Control 385.4 = Creech Approach too):
        // the destination of the plan, not the nearest airfield on that frequency (vectors to Creech instead of the Nellis recovery)
        if (tel != null && !Tower.OnGround(tel) && (FlightPlans.ReturnField(Fields, p.Active?.Callsign ?? p.Callsign) ?? FlightPlans.ReturnField(Fields, p.Callsign)) is { } rf && Ok(rf) && (tuned.Contains(rf) || tuned.Count == 0 && p.Active?.F == rf)) { p.Fresh = null; return TowerFor(p, rf); }
        // #97 (Lt_Jaeger diag 20261221-1526): airborne on a frequency of several fields (Nellis Control 385.4 = Creech too), not in a running flow there: the field he departed from, not the nearest
        var home = tel != null && !Tower.OnGround(tel) && tuned.Count > 1 ? tuned.FirstOrDefault(f => f.Name == p.DepField) : null;
        if (tuned.Count > 0) return p.Fresh is { } fr && tuned.Contains(fr) ? TowerFor(p, fr) : run && tuned.Contains(p.Active!.F) ? p.Active! : TowerFor(p, home ?? Near(tuned)!);
        if (run) return p.Active!;
        return Near(Fields.Where(Ok)) is { } nf ? TowerFor(p, nf) : null;

        // LA18 (log: F-14 "now Kandahar Heliport", Nevada flight switching Creech/Groom Lake/Lincoln County/Mesquite every minute): fixed-wing only airfields
        // with a runway of at least 800 m (none: all); in the air the nearest changes only once the new one is 2 NM closer
        Airfield? Near(IEnumerable<Airfield> fs)
        {
            var c = fs.Where(f => p.Heli || f.Ends.Any(e => e.Len >= 800)).ToList() is { Count: > 0 } l ? l : fs.ToList();
            var (best, cur) = (c.MinBy(D), p.Active?.F);
            if (best == null || cur == null || !c.Contains(cur) || tel == null || Tower.OnGround(tel)) return best;
            return D(best) > D(cur) - 2 * NM ? cur : best;
        }
    }

    /// Called airfield: name word at the start of the call or before ground/tower/approach/departure/radar ("Kutaisi Tower, …", "Enfield 1-1, Kutaisi Tower"),
    /// not "clearance to Batumi" or "contact Kutaisi Approach" (also "contact Ras Al Khaimah Intl Approach": up to three name words before it).
    /// Same number of name words: own (airfield frequency), otherwise the nearest. null = none.
    static Airfield? Called(string text, Telemetry? tel, Airfield? own)
    {
        if (Tower.IsCenterCall(text)) return null;   // "Tbilisi Control, …" is the Center, not the airfield Tbilisi
        var n = Regex.Replace(text.ToLowerInvariant(), "[^a-z ]", " ");
        var hit = Tower.ByName(Fields.OrderBy(f => f != own).ThenBy(f => tel == null ? 0 : Dist(tel.X, tel.Z, f.X, f.Z)),
            w => Regex.IsMatch(n, $@"^\W*(?!contact\b)(?:\w+\W+)?{w}\b|(?<!\bcontact\W+(?:\w+\W+){{0,3}})\b{w}\W+(?:ground|tower|approach|departure|radar)\b"));
        // #76: "Rota, Hawk 1-1" (whisper for "Roger, Hawk 1-1"): bare name, no station word, nothing but the callsign left = acknowledgement, no call
        if (hit != null && !Regex.IsMatch(n, @"\b(?:ground|tower|approach|departure|radar)\b")
            && Regex.Split(n, @"\W+").Count(w => w != "" && !hit.Name.ToLowerInvariant().Split('-', ' ').Contains(w) && w != hit.Callsign.ToLowerInvariant()
                && !Regex.IsMatch(w, @"^(?:zero|one|two|three|four|five|six|seven|eight|nine|niner|roger|wilco|copy|thanks)$")) <= 1) return null;
        return hit;
    }

}
