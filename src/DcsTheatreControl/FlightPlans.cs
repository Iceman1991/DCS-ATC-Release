using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// #79 (LtJaeger, 2026-12-09): flight plans, stage 1. A plan has a name, rules (IFR/VFR, optional), from/to airfield, a route string, a cruise level and a handover agency.
/// Route string in dot notation: "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX"
///   single dot inside the first group = departure procedure of the from airfield (the last one the chart knows is flown, the other names are transitions),
///   single dot inside the last group = recovery of the to airfield (the last one the chart knows), the names before it are transition fixes,
///   ".." = direct leg to the next fix, "*NAME*" = handover marker: control goes to the agency there and comes back when the pilot checks in again;
///   "*A..B..C*" (or "*A*..*B*..*C*") = handover block: everything between the stars is flown under the agency.
/// Sources: flightplans.jsonc next to config.jsonc and, with priority, DCSTC_CONFIG.FlightPlans of the mission. Same format in both: { "callsigns": { "SPEAR-6": "NORTH RANGES" }, "flightplans": { … } }.
static class FlightPlans
{
    public record Plan(string Name, string Rules, string From, string To, string Route, int Level, string Agency, double AgencyFreq, string[] Tankers, bool Below = false, string[]? Say = null, string? Squawk = null, string? Mode1 = null);   // #99 (LucaMoretti89): IFF codes of the plan instead of a random one
    /// Parsed route: departure (chart name or null), fixes flown after it up to the handover marker, marker name, fixes after the handover, recovery, its transition fixes; Bad = names no chart knows.
    public record Leg(string? Departure, string[] Out, string? Hand, string[] Back, string? Recovery, string[] RecFixes, string[] Bad);

    static Dictionary<string, Plan> filePlans = new(StringComparer.OrdinalIgnoreCase), missionPlans = new(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, string> fileCs = new(StringComparer.OrdinalIgnoreCase), missionCs = new(StringComparer.OrdinalIgnoreCase);
    /// #79 (LtJaeger, 2026-12-10): own waypoints of the plans ("points": { "BTY": "36°48.0'N 116°44.9'W" } or [x, z]), so a route point needs no chart entry; mission first, they win over chart points of the same name.
    static Dictionary<string, JsonElement> filePts = new(StringComparer.OrdinalIgnoreCase), missionPts = new(StringComparer.OrdinalIgnoreCase);
    /// Plan a pilot was cleared with (key: callsign as the tower knows it), for the handover and the return leg at any airfield.
    public static readonly Dictionary<string, (Plan Plan, Leg Leg)> Active = new(StringComparer.OrdinalIgnoreCase);

    /// Callsigns handed over at the marker: the next check-in at the plan's airfield gets the recovery.
    public static readonly HashSet<string> Returning = new(StringComparer.OrdinalIgnoreCase);
    /// #79: airfield a handed-over flight returns to (plan "to", otherwise "from"), null = not on the return leg of a plan.
    public static Airfield? ReturnField(IEnumerable<Airfield> all, string callsign) =>
        Returning.Contains(callsign) && Active.TryGetValue(callsign, out var a) ? FieldOf(all, a.Plan.To != "" ? a.Plan.To : a.Plan.From) : null;

    /// Airfield by name as in frequencies.jsonc (case, hyphens, spaces do not matter), ICAO code, or a unique part of the name; null = none.
    public static Airfield? FieldOf(IEnumerable<Airfield> all, string name)
    {
        static string N(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", "");
        if (N(name) == "") return null;
        var l = all.ToList();
        return l.FirstOrDefault(f => N(f.Name) == N(name) || f.Icao != "" && N(f.Icao) == N(name)) ?? (l.Where(f => N(f.Name).Contains(N(name))).ToList() is [var one] ? one : null);
    }

    internal static string FilePath => Path.Combine(Program.Root, "flightplans.jsonc");
    internal static string PrePath => Path.Combine(Program.Root, "preplanned.jsonc");

    /// Re-read flightplans.jsonc when it changed (cheap: only the time stamp otherwise). Errors go to the log, once per change.
    /// #95: also maps\<map>\flightplans.jsonc and maps\<map>\points.jsonc ({ "BTY": "36°48.0'N 116°44.9'W" }); their plans, callsigns and points win over the shared file.
    public static void Refresh(Action<string> log)
    {
        try
        {
            var mf = MapFolder.File("flightplans.jsonc");
            var mp = MapFolder.File("points.jsonc");
            var mc = MapFolder.File("preplanned.jsonc");
            var stamp = $"{Stamp(FilePath)}|{Stamp(PrePath)}|{mf}|{Stamp(mf)}|{Stamp(mp)}|{Stamp(mc)}";
            if (stamp == fileStamp) return;
            fileStamp = stamp;
            var (p, c, pt) = (new Dictionary<string, Plan>(StringComparer.OrdinalIgnoreCase), new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase));
            // LtJaeger #95 18.12.: preplanned.jsonc = only the "callsigns" part, swapped per mission on a server without touching flightplans.jsonc
            foreach (var (f, name, only) in new[] { (FilePath, "flightplans.jsonc", ""), (PrePath, "preplanned.jsonc", "callsigns"), (mf, mf == null ? "" : MapFolder.Rel(mf), ""),
                                                    (mc, mc == null ? "" : MapFolder.Rel(mc), "callsigns"), (mp, mp == null ? "" : MapFolder.Rel(mp), "points") })
            {
                if (f == null || !File.Exists(f)) continue;
                var text = File.ReadAllText(f);
                var (fp, fc, bad, fpt) = Load(only != "" ? "{ \"" + only + "\": " + (text.Trim() == "" ? "{}" : text) + "\n}" : text);
                foreach (var b in bad.Where(b => !b.EndsWith(NotIn))) log($"[ATC] {name}: " + b);   // callsigns may name plans of another file (preplanned.jsonc): checked below over all files
                foreach (var (k, v) in fp) p[k] = v;
                foreach (var (k, v) in fc)   // a later file wins also over another spelling ("Raider 1" / "RAIDER-1")
                {
                    foreach (var o in c.Keys.Where(o => CsKey(o) == CsKey(k)).ToList()) c.Remove(o);
                    c[k] = v;
                }
                foreach (var (k, v) in fpt) pt[k] = v;
                if (fp.Count > 0) log($"[ATC] {name}: {fp.Count} flight plan(s): {string.Join(", ", fp.Keys)}");
                if (only == "callsigns" && fc.Count > 0) log($"[ATC] {name}: {fc.Count} callsign(s)");
                if (only == "points" && fpt.Count > 0) log($"[ATC] {name}: {fpt.Count} point(s)");
            }
            foreach (var (k, v) in c) if (v.Split('|')[0] != "" && Find(p.Concat(missionPlans), v.Split('|')[0]) == null) log($"[ATC] callsign \"{k}\": flight plan \"{v.Split('|')[0]}\" not found (neither a plan name nor one of its \"say\" names)");
            (filePlans, fileCs, filePts) = (p, c, pt);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    static string fileStamp = "";
    const string NotIn = "not in this file (neither a plan name nor one of its \"say\" names)";
    static string CsKey(string k) => Regex.Replace(k.ToUpperInvariant(), "[^A-Z0-9]", "");
    static DateTime Stamp(string? f) => f != null && File.Exists(f) ? File.GetLastWriteTimeUtc(f) : DateTime.MinValue;

    /// Mission plans (DCSTC_CONFIG.FlightPlans), null = none; they win over the file.
    public static List<string> SetMission(JsonElement? root)
    {
        if (root is not { } r) { missionPlans = new(StringComparer.OrdinalIgnoreCase); missionCs = new(StringComparer.OrdinalIgnoreCase); missionPts = new(StringComparer.OrdinalIgnoreCase); return new(); }
        var (p, c, bad, pt) = Load(r);
        (missionPlans, missionCs, missionPts) = (p, c, pt);
        return bad;
    }

    public static (Dictionary<string, Plan>, Dictionary<string, string>, List<string>, Dictionary<string, JsonElement>) Load(string json)
    {
        try { using var d = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); return Load(d.RootElement.Clone()); }
        catch (JsonException e) { return (new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase), new() { $"not valid JSON ({e.Message.Split('.')[0]}), no flight plans" }, new(StringComparer.OrdinalIgnoreCase)); }
    }

    public static (Dictionary<string, Plan>, Dictionary<string, string>, List<string>, Dictionary<string, JsonElement>) Load(JsonElement root)
    {
        var (plans, cs, bad) = (new Dictionary<string, Plan>(StringComparer.OrdinalIgnoreCase), new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), new List<string>());
        var pts = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (root.ValueKind != JsonValueKind.Object) { bad.Add("not { \"flightplans\": { … } }, ignored"); return (plans, cs, bad, pts); }
        static string S(JsonElement o, string k) => o.EnumerateObject().FirstOrDefault(x => x.Name.Equals(k, StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.String } v ? v.GetString()!.Trim() : "";
        static double D(JsonElement o, string k) => o.EnumerateObject().FirstOrDefault(x => x.Name.Equals(k, StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Number } v ? v.GetDouble() : 0;
        foreach (var top in root.EnumerateObject())
        {
            if (top.Name.Equals("flightplans", StringComparison.OrdinalIgnoreCase) && top.Value.ValueKind == JsonValueKind.Object)
                foreach (var e in top.Value.EnumerateObject())
                {
                    var o = e.Value;
                    if (o.ValueKind != JsonValueKind.Object || S(o, "route") == "") { bad.Add($"flight plan \"{e.Name}\" without \"route\", ignored"); continue; }
                    var rules = S(o, "rules").ToUpperInvariant();
                    if (rules is not ("" or "IFR" or "VFR")) { bad.Add($"flight plan \"{e.Name}\": rules \"{rules}\" is not IFR or VFR, ignored"); rules = ""; }
                    var lvl = D(o, "level");
                    // #79 (LtJaeger, 2026-12-12): VFR "at or below": "level": { "below": 100 } or "level": "below 100"
                    var below = false;
                    if (o.EnumerateObject().FirstOrDefault(x => x.Name.Equals("level", StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Object or JsonValueKind.String } lv)
                    {
                        var bm = lv.ValueKind == JsonValueKind.String ? Regex.Match(lv.GetString()!, @"^\s*(?:at\s+or\s+)?below\s+(\d+)\s*$", RegexOptions.IgnoreCase) : null;
                        if (lv.ValueKind == JsonValueKind.Object && D(lv, "below") is > 0 and var bv) (lvl, below) = (bv, true);
                        else if (bm is { Success: true }) (lvl, below) = (double.Parse(bm.Groups[1].Value, CultureInfo.InvariantCulture), true);
                        else bad.Add($"flight plan \"{e.Name}\": level {lv.GetRawText()} (flight level like 190, or {{ \"below\": 100 }}), ignored");
                    }
                    if (lvl is < 0 or > 600) { bad.Add($"flight plan \"{e.Name}\": level {lvl} (flight level, e.g. 190), ignored"); lvl = 0; }
                    var fq = D(o, "handover_freq");
                    if (fq != 0 && fq is < 30 or > 400) { bad.Add($"flight plan \"{e.Name}\": handover_freq {fq} not 30–400 MHz, ignored"); fq = 0; }
                    var tk = o.EnumerateObject().FirstOrDefault(x => x.Name.Equals("tankers", StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Array } ta
                        ? ta.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToArray() : Array.Empty<string>();
                    // #99 (LucaMoretti89): "squawk": "4216" (Mode 3, digits 0-7, not 7500/7600/7700), "mode1": "23" (Mode 1, 0-7 then 0-3)
                    var sq = S(o, "squawk");
                    if (sq != "" && !Regex.IsMatch(sq, "^[0-7]{4}$") || sq is "7500" or "7600" or "7700") { bad.Add($"flight plan \"{e.Name}\": squawk \"{sq}\" (four digits 0-7, not 7500/7600/7700), ignored"); sq = ""; }
                    var m1 = S(o, "mode1");
                    if (m1 != "" && !Regex.IsMatch(m1, "^[0-7][0-3]$")) { bad.Add($"flight plan \"{e.Name}\": mode1 \"{m1}\" (two digits: 0-7, then 0-3), ignored"); m1 = ""; }
                    plans[e.Name.Trim()] = new Plan(e.Name.Trim(), rules, S(o, "from"), S(o, "to"), Regex.Replace(S(o, "route"), @"\s+", ""), (int)lvl, S(o, "handover_agency"), fq, tk, below,
                        o.EnumerateObject().FirstOrDefault(x => x.Name.Equals("say", StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Array or JsonValueKind.String } sv
                            ? (sv.ValueKind == JsonValueKind.String ? new[] { sv.GetString()! } : sv.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToArray()) : null, sq == "" ? null : sq, m1 == "" ? null : m1);
                }
            else if (top.Name.Equals("callsigns", StringComparison.OrdinalIgnoreCase) && top.Value.ValueKind == JsonValueKind.Object)
                foreach (var e in top.Value.EnumerateObject())
                    if (e.Value.ValueKind == JsonValueKind.String) cs[e.Name.Trim()] = e.Value.GetString()!.Trim();
                    else if (e.Value.ValueKind == JsonValueKind.Object && S(e.Value, "plan") is var pn && (pn != "" || S(e.Value, "squawk") != "" || S(e.Value, "mode1") != ""))   // #99 (LtJaeger): { "plan": "...", "squawk": "4216", "mode1": "23" }, codes per callsign; 21.12.: "plan": "" = only the codes, no plan
                    {
                        var (csq, cm1) = (S(e.Value, "squawk"), S(e.Value, "mode1"));
                        if (csq != "" && !Regex.IsMatch(csq, "^[0-7]{4}$") || csq is "7500" or "7600" or "7700") { bad.Add($"callsign \"{e.Name}\": squawk \"{csq}\" (four digits 0-7, not 7500/7600/7700), ignored"); csq = ""; }
                        if (cm1 != "" && !Regex.IsMatch(cm1, "^[0-7][0-3]$")) { bad.Add($"callsign \"{e.Name}\": mode1 \"{cm1}\" (two digits: 0-7, then 0-3), ignored"); cm1 = ""; }
                        cs[e.Name.Trim()] = pn.Trim() + (csq != "" ? "|squawk=" + csq : "") + (cm1 != "" ? "|mode1=" + cm1 : "");
                    }
                    else bad.Add($"callsign \"{e.Name}\": not a flight plan name (or {{ \"plan\": ... }}), ignored");
            else if (top.Name.Equals("points", StringComparison.OrdinalIgnoreCase) && top.Value.ValueKind == JsonValueKind.Object)
                foreach (var e in top.Value.EnumerateObject())
                    if (e.Value is { ValueKind: JsonValueKind.Array } a && a.GetArrayLength() == 2 && a[0].ValueKind == JsonValueKind.Number && a[1].ValueKind == JsonValueKind.Number
                        || e.Value.ValueKind == JsonValueKind.String && Regex.IsMatch(e.Value.GetString()!, @"\d+°[\d.]+'[NS]\s+\d+°[\d.]+'[EW]"))
                        pts[e.Name.Trim()] = e.Value.Clone();
                    else bad.Add($"point \"{e.Name}\": not \"36°48.0'N 116°44.9'W\" or [x, z], ignored");
            else bad.Add($"unknown key \"{top.Name}\" (callsigns, flightplans, points), ignored");
        }
        foreach (var (k, v) in cs.ToList()) if (v.Split('|')[0] != "" && Find(plans, v.Split('|')[0]) == null) bad.Add($"callsign \"{k}\": flight plan \"{v.Split('|')[0]}\" {NotIn}");
        return (plans, cs, bad, pts);
    }

    public static IEnumerable<string> MissionNames => missionPlans.Keys;
    static IEnumerable<KeyValuePair<string, Plan>> AllPlans => missionPlans.Concat(filePlans.Where(x => !missionPlans.ContainsKey(x.Key)));

    /// Plan named in the call ("flight plan NORTH RANGES", "flightplan range 2 3 4"), longest name first; null = none named.
    /// #79 (LtJaeger, 2026-12-12): "say": ["R61", "dogbone"] = short names for the radio; with "flight plan" anywhere in the call ("request clearance to R61, flight plan") they pick the plan.
    public static Plan? Named(string n)
    {
        if (!Regex.IsMatch(n, @"\bflight ?plan\b")) return null;
        static string W(string s) => Regex.Replace(s.ToLowerInvariant(), @"[^a-z0-9]+", " ").Trim();
        static string Digits(string s) => Regex.Replace(s, @"(?<=\d)(?=\d)|(?<=[a-z])(?=\d)|(?<=\d)(?=[a-z])", " ");   // "234" = "2 3 4" (Normalize writes digits single), "r61" = "r 6 1"
        var tail = " " + Digits(W(Regex.Match(n, @"\bflight ?plan\b(.*)$").Groups[1].Value)) + " ";
        var whole = " " + Digits(W(n)) + " ";
        bool In(string t, string name) => W(name) is { Length: > 0 } w && t.Contains($" {Digits(w)} ");
        return AllPlans.Select(x => x.Value).Select(p => (p, l: In(tail, p.Name) ? p.Name.Length : (p.Say ?? Array.Empty<string>()).Where(a => In(whole, a)).Select(a => a.Length).DefaultIfEmpty(0).Max()))
                       .Where(x => x.l > 0).OrderByDescending(x => x.l).Select(x => x.p).FirstOrDefault();
    }

    /// Plan of a callsign (mission first): "SPEAR-6" = every aircraft of flight Spear 6 (Spear 6-1, 6-2), "Spear 6-1" only that one.
    public static Plan? ForCallsign(string callsign)
    {
        foreach (var map in new[] { missionCs, fileCs })
            foreach (var (k, v) in map)
            {
                var part = v.Split('|');   // "PLAN|squawk=4216|mode1=23": codes of this callsign win over the plan's (#99)
                string? Code(string k) => part.Skip(1).FirstOrDefault(x => x.StartsWith(k + "="))?[(k.Length + 1)..];
                if (Tower.SameCallsign(k, callsign) && Find(AllPlans, part[0]) is { } p) return p with { Squawk = Code("squawk") ?? p.Squawk, Mode1 = Code("mode1") ?? p.Mode1 };
            }
        return null;
    }

    /// #99 (LtJaeger 2026-12-21): IFF codes of a callsign (mission first), also without a plan ("plan": ""); the plan's codes when the entry has none.
    public static (string? Squawk, string? Mode1) Codes(string callsign)
    {
        foreach (var map in new[] { missionCs, fileCs })
            foreach (var (k, v) in map)
                if (Tower.SameCallsign(k, callsign))
                {
                    var part = v.Split('|');
                    string? Code(string c) => part.Skip(1).FirstOrDefault(x => x.StartsWith(c + "="))?[(c.Length + 1)..];
                    var p = part[0] != "" ? Find(AllPlans, part[0]) : null;
                    if (p == null && part.Length == 1) continue;
                    return (Code("squawk") ?? p?.Squawk, Code("mode1") ?? p?.Mode1);
                }
        return (null, null);
    }

    /// Plan by its name or, #79 (LtJaeger 2026-12-13: "RAIDER-1": "Gate 1 DREAM"), by one of its "say" names; plan names first.
    static Plan? Find(IEnumerable<KeyValuePair<string, Plan>> plans, string v) =>
        plans.FirstOrDefault(x => x.Key.Equals(v, StringComparison.OrdinalIgnoreCase)).Value
        ?? plans.FirstOrDefault(x => x.Value.Say?.Any(s => s.Trim().Equals(v, StringComparison.OrdinalIgnoreCase)) == true).Value;

    /// Route string -> legs, with the departures of from and the recoveries of to; fix names are checked against every chart of the map (all).
    public static Leg Parse(string route, Airfield from, Airfield? to, IEnumerable<Airfield> all)
    {
        // #79 (LtJaeger, 2026-12-12): handover block over several points ("*DOG-S..DOG-C..R-61*", also written "*DOG-S*..*DOG-C*"): the whole block is the agency's,
        // its names are not checked; a second block elsewhere in the route is an error.
        var bad = new List<string>();
        string? block = null;
        route = Regex.Replace(route, @"\*\.\.\*", "..");
        route = Regex.Replace(route, @"\*([^*]+)\*", m => { if (block == null) { block = m.Groups[1].Value; return "*\u0001*"; } bad.Add(m.Value); return ""; });
        var groups = route.Split("..", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? dep = null, rec = null, hand = null;
        var (outF, back, recFix) = (new List<string>(), new List<string>(), new List<string>());
        if (groups.Length == 0) return new(null, Array.Empty<string>(), null, Array.Empty<string>(), null, Array.Empty<string>(), new[] { route });
        var first = groups[0].Split('.', StringSplitOptions.RemoveEmptyEntries);
        dep = first.LastOrDefault(x => Find(from.Departures, x) != null) is { } d ? Find(from.Departures, d)!.Name : null;
        if (dep == null) outF.AddRange(first);   // no departure procedure: the first group are plain fixes
        var lastIdx = groups.Length - 1;
        string[] lastG = lastIdx > 0 ? groups[lastIdx].Split('.', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
        if (lastIdx > 0 && to != null && lastG.LastOrDefault(x => Find(to.Routes, x) != null) is { } r)
        {
            rec = Find(to.Routes, r)!.Name;
            recFix.AddRange(lastG.TakeWhile(x => !x.Equals(r, StringComparison.OrdinalIgnoreCase)));
        }
        else if (lastIdx > 0) groups[lastIdx] = string.Join("..", lastG);   // no recovery: plain fixes
        foreach (var g in groups.Skip(1).Take(rec != null ? lastIdx - 1 : lastIdx).SelectMany(g => g.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries)))
        {
            if (Regex.Match(g, @"^\*(.*)\*$") is { Success: true } m) { if (hand == null) hand = m.Groups[1].Value == "\u0001" ? block : m.Groups[1].Value; else bad.Add(g); continue; }
            (hand == null ? outF : back).Add(g);
        }
        foreach (var f in outF.Concat(back).Concat(recFix)) if (Pos(all, f) == null) bad.Add(f);
        return new(dep, outF.ToArray(), hand, back.ToArray(), rec, recFix.ToArray(), bad.ToArray());
    }

    static Airfield.Route? Find(Dictionary<string, Airfield.Route> d, string name) =>
        d.Values.Where(r => Key(r.Name) == Key(name) || (r.Say ?? Array.Empty<string>()).Any(s => Key(s) == Key(name))).MaxBy(r => r.Name.Length);
    static string Key(string s) => Regex.Replace(s.ToUpperInvariant(), "[^A-Z0-9]", "");

    /// Position of a named fix on any chart of the map (CRP, route or departure point, holding point); null = unknown.
    public static (double X, double Z)? Pos(IEnumerable<Airfield> all, string fix)
    {
        var k = Key(fix);
        foreach (var d in new[] { missionPts, filePts })
            if (d.FirstOrDefault(x => Key(x.Key) == k) is { Key: not null } op)
                try { return Airfield.PointPos(op.Value, op.Key); } catch (FormatException) { }   // lat/lon without the map's projection: try the charts
        foreach (var f in all)
        {
            if (f.Crp.FirstOrDefault(x => Key(x.Key) == k) is { Key: not null } c) return c.Value;
            foreach (var r in f.Routes.Values.Concat(f.Departures.Values))
                if (r.Pts.FirstOrDefault(p => Key(p.Fix) == k && p.Cross != "hdg") is { Fix: not null } p) return (p.X, p.Z);
            if (f.Holds.FirstOrDefault(x => Key(x.Key) == k) is { Key: not null } h) return (h.Value.X, h.Value.Z);
        }
        return null;
    }

    /// Departure route of the plan: the chart departure (if any) and then the fixes up to the handover marker, as one route the tower flies fix by fix.
    public static Airfield.Route? DepRoute(Leg leg, Airfield from, IEnumerable<Airfield> all, string rw)
    {
        var dp = leg.Departure != null ? Find(from.Departures, leg.Departure) : null;
        var pts = (dp?.Pts ?? Array.Empty<(string Fix, double X, double Z, double Ft, string Cross, double Ft2)>()).ToList();
        foreach (var f in leg.Out) if (Pos(all, f) is { } p) pts.Add((f.ToUpperInvariant(), p.X, p.Z, 0, "", 0));
        if (pts.Count == 0) return null;
        return new Airfield.Route(dp?.Name ?? "", dp?.Rwy ?? new[] { rw }, "", pts.ToArray(), dp?.Say, dp?.Ifr);
    }

    /// "flight level one niner zero" / "one two thousand"
    public static double LevelFt(Plan p) => p.Level * 100.0;
    public static string FreqTxt(double mhz) => mhz.ToString("0.0##", CultureInfo.InvariantCulture);
}
