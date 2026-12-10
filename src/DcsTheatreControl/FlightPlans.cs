using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// #79 (LtJaeger, 2026-12-09): flight plans, stage 1. A plan has a name, rules (IFR/VFR, optional), from/to airfield, a route string, a cruise level and a handover agency.
/// Route string in dot notation: "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX"
///   single dot inside the first group = departure procedure of the from airfield (the last one the chart knows is flown, the other names are transitions),
///   single dot inside the last group = recovery of the to airfield (the last one the chart knows), the names before it are transition fixes,
///   ".." = direct leg to the next fix, "*NAME*" = handover marker: control goes to the agency there and comes back when the pilot checks in again.
/// Sources: flightplans.jsonc next to config.jsonc and, with priority, DCSTC_CONFIG.FlightPlans of the mission. Same format in both: { "callsigns": { "SPEAR-6": "NORTH RANGES" }, "flightplans": { … } }.
static class FlightPlans
{
    public record Plan(string Name, string Rules, string From, string To, string Route, int Level, string Agency, double AgencyFreq, string[] Tankers);
    /// Parsed route: departure (chart name or null), fixes flown after it up to the handover marker, marker name, fixes after the handover, recovery, its transition fixes; Bad = names no chart knows.
    public record Leg(string? Departure, string[] Out, string? Hand, string[] Back, string? Recovery, string[] RecFixes, string[] Bad);

    static Dictionary<string, Plan> filePlans = new(StringComparer.OrdinalIgnoreCase), missionPlans = new(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, string> fileCs = new(StringComparer.OrdinalIgnoreCase), missionCs = new(StringComparer.OrdinalIgnoreCase);
    static DateTime fileAt;
    /// Plan a pilot was cleared with (key: callsign as the tower knows it), for the handover and the return leg at any airfield.
    public static readonly Dictionary<string, (Plan Plan, Leg Leg)> Active = new(StringComparer.OrdinalIgnoreCase);

    /// Callsigns handed over at the marker: the next check-in at the plan's airfield gets the recovery.
    public static readonly HashSet<string> Returning = new(StringComparer.OrdinalIgnoreCase);

    /// Airfield by name as in frequencies.jsonc (case, hyphens, spaces do not matter), ICAO code, or a unique part of the name; null = none.
    public static Airfield? FieldOf(IEnumerable<Airfield> all, string name)
    {
        static string N(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", "");
        if (N(name) == "") return null;
        var l = all.ToList();
        return l.FirstOrDefault(f => N(f.Name) == N(name) || f.Icao != "" && N(f.Icao) == N(name)) ?? (l.Where(f => N(f.Name).Contains(N(name))).ToList() is [var one] ? one : null);
    }

    internal static string FilePath => Path.Combine(Program.Root, "flightplans.jsonc");

    /// Re-read flightplans.jsonc when it changed (cheap: only the time stamp otherwise). Errors go to the log, once per change.
    public static void Refresh(Action<string> log)
    {
        try
        {
            var at = File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath) : DateTime.MinValue;
            if (at == fileAt) return;
            fileAt = at;
            var (p, c, bad) = at == DateTime.MinValue ? (new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase), new List<string>()) : Load(File.ReadAllText(FilePath));
            (filePlans, fileCs) = (p, c);
            foreach (var b in bad) log("[ATC] flightplans.jsonc: " + b);
            if (p.Count > 0) log($"[ATC] flightplans.jsonc: {p.Count} flight plan(s): {string.Join(", ", p.Keys)}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// Mission plans (DCSTC_CONFIG.FlightPlans), null = none; they win over the file.
    public static List<string> SetMission(JsonElement? root)
    {
        if (root is not { } r) { missionPlans = new(StringComparer.OrdinalIgnoreCase); missionCs = new(StringComparer.OrdinalIgnoreCase); return new(); }
        var (p, c, bad) = Load(r);
        (missionPlans, missionCs) = (p, c);
        return bad;
    }

    public static (Dictionary<string, Plan>, Dictionary<string, string>, List<string>) Load(string json)
    {
        try { using var d = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); return Load(d.RootElement.Clone()); }
        catch (JsonException e) { return (new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase), new() { $"not valid JSON ({e.Message.Split('.')[0]}), no flight plans" }); }
    }

    public static (Dictionary<string, Plan>, Dictionary<string, string>, List<string>) Load(JsonElement root)
    {
        var (plans, cs, bad) = (new Dictionary<string, Plan>(StringComparer.OrdinalIgnoreCase), new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), new List<string>());
        if (root.ValueKind != JsonValueKind.Object) { bad.Add("not { \"flightplans\": { … } }, ignored"); return (plans, cs, bad); }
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
                    if (lvl is < 0 or > 600) { bad.Add($"flight plan \"{e.Name}\": level {lvl} (flight level, e.g. 190), ignored"); lvl = 0; }
                    var fq = D(o, "handover_freq");
                    if (fq != 0 && fq is < 30 or > 400) { bad.Add($"flight plan \"{e.Name}\": handover_freq {fq} not 30–400 MHz, ignored"); fq = 0; }
                    var tk = o.EnumerateObject().FirstOrDefault(x => x.Name.Equals("tankers", StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Array } ta
                        ? ta.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToArray() : Array.Empty<string>();
                    plans[e.Name.Trim()] = new Plan(e.Name.Trim(), rules, S(o, "from"), S(o, "to"), Regex.Replace(S(o, "route"), @"\s+", ""), (int)lvl, S(o, "handover_agency"), fq, tk);
                }
            else if (top.Name.Equals("callsigns", StringComparison.OrdinalIgnoreCase) && top.Value.ValueKind == JsonValueKind.Object)
                foreach (var e in top.Value.EnumerateObject())
                    if (e.Value.ValueKind == JsonValueKind.String) cs[e.Name.Trim()] = e.Value.GetString()!.Trim(); else bad.Add($"callsign \"{e.Name}\": not a flight plan name, ignored");
            else bad.Add($"unknown key \"{top.Name}\" (callsigns, flightplans), ignored");
        }
        foreach (var (k, v) in cs.ToList()) if (!plans.ContainsKey(v)) bad.Add($"callsign \"{k}\": flight plan \"{v}\" not in this file");
        return (plans, cs, bad);
    }

    public static IEnumerable<string> MissionNames => missionPlans.Keys;
    static IEnumerable<KeyValuePair<string, Plan>> AllPlans => missionPlans.Concat(filePlans.Where(x => !missionPlans.ContainsKey(x.Key)));

    /// Plan named in the call ("flight plan NORTH RANGES", "flightplan range 2 3 4"), longest name first; null = none named.
    public static Plan? Named(string n)
    {
        if (!Regex.IsMatch(n, @"\bflight ?plan\b")) return null;
        static string W(string s) => Regex.Replace(s.ToLowerInvariant(), @"[^a-z0-9]+", " ").Trim();
        static string Digits(string s) => Regex.Replace(s, @"(?<=\d)(?=\d)", " ");   // "234" = "2 3 4" (Normalize writes digits single)
        var tail = Digits(W(Regex.Match(n, @"\bflight ?plan\b(.*)$").Groups[1].Value));
        return AllPlans.Select(x => x.Value).Where(p => Regex.IsMatch(" " + tail + " ", $@" {Regex.Escape(Digits(W(p.Name)))} ")).MaxBy(p => p.Name.Length);
    }

    /// Plan of a callsign (mission first): "SPEAR-6" = every aircraft of flight Spear 6 (Spear 6-1, 6-2), "Spear 6-1" only that one.
    public static Plan? ForCallsign(string callsign)
    {
        foreach (var map in new[] { missionCs, fileCs })
            foreach (var (k, v) in map)
                if (Tower.SameCallsign(k, callsign) && AllPlans.FirstOrDefault(x => x.Key.Equals(v, StringComparison.OrdinalIgnoreCase)).Value is { } p) return p;
        return null;
    }

    /// Route string -> legs, with the departures of from and the recoveries of to; fix names are checked against every chart of the map (all).
    public static Leg Parse(string route, Airfield from, Airfield? to, IEnumerable<Airfield> all)
    {
        var groups = route.Split("..", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var bad = new List<string>();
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
            if (Regex.Match(g, @"^\*(.*)\*$") is { Success: true } m) { if (hand == null) hand = m.Groups[1].Value; else bad.Add(g); continue; }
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
