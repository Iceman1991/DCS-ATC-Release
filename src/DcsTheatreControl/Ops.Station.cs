using System.Globalization;
using System.Text.RegularExpressions;
using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// A1/A2 (ROADMAP-PLAN part A): ground radar stations (EWR groups of the mission) instead of "some EWR". Every station has its own name and frequency,
/// the pilot belongs to the nearest station that sees him, with a handover when that changes. The mission script (E lines) applies radar floor, sweep time
/// and the two-sweep track rule; 2D radars give no height (D line, 5th field 0).
partial class Ops
{
    internal record Station(string Group, string Type, double X, double Z, bool D3, double Freq, HashSet<int> Seen) { public string Name { get; set; } = ""; }
    /// Side -> stations of the mission (E;side;group;type;x;z;dim;freq;units seen). A station that disappears from the list is off the air.
    public static Dictionary<int, List<Station>> Stations = new();
    /// Units that only 2D radars see: no altitude figure, only low/medium/high.
    public static HashSet<int> NoAlt = new();
    /// Frequency of a station without its own one (config "AWACS", like the GCI before).
    public static double GciFreq = 251.5;
    /// A6: year of the mission date (Y line, 0 = unknown). Before 1970: tube radio sound for the stations and "pigeons" wording.
    public static int Year;
    internal static bool Early => Year is > 0 and < 1970;
    /// A6: the speaker is a ground radar station of the mission (not an AWACS in the air).
    internal static bool IsStation(string name) => Stations.Values.Any(l => l.Any(s => s.Name == name));

    internal static (int Side, Station S) StationLine(string[] p) => (int.Parse(p[1]), new(p[2], p[3], double.Parse(p[4], CultureInfo.InvariantCulture), double.Parse(p[5], CultureInfo.InvariantCulture),
        p[6] == "3", double.Parse(p[7], CultureInfo.InvariantCulture), (p.Length > 8 ? p[8].Split('|', StringSplitOptions.RemoveEmptyEntries) : []).Select(n => n.GetHashCode()).ToHashSet()));

    static readonly Regex CallLike = new(@"^([A-Za-z]{3,})(?:[ _-]?(\d{1,2}))?$");
    static readonly string[] EditorWords = ["ground", "group", "vehicle", "unit", "new", "ewr", "radar", "sam", "red", "blue", "awacs", "static"];
    /// Name of a station: group name if it looks like a call sign ("Kingpin", "Moscow 2", not "Group-1" / "EWR-2"), else "<nearest airfield> Radar", else Magic/Moscow;
    /// the same name twice (or Magic/Moscow with several stations) gets numbers in the order of the group names.
    internal static void NameStations(List<Station> l, int side, IEnumerable<Airfield> fields)
    {
        foreach (var s in l)
        {
            var m = CallLike.Match(s.Group);
            s.Name = m.Success && !EditorWords.Contains(m.Groups[1].Value.ToLowerInvariant()) ? Cap(m.Groups[1].Value.ToLowerInvariant()) + (m.Groups[2].Success ? " " + Digits(m.Groups[2].Value) : "")
                : fields.Where(f => f.Side == 0 || f.Side == side).MinBy(f => Dist(s.X, s.Z, f.X, f.Z)) is { } af && Dist(s.X, s.Z, af.X, af.Z) < 40 * NM ? af.Name.Replace('-', ' ') + " Radar"
                : side == 1 ? "Moscow" : "Magic";
        }
        foreach (var g in l.GroupBy(s => s.Name).Where(g => g.Count() > 1))
            foreach (var (s, i) in g.OrderBy(s => s.Group, StringComparer.Ordinal).Select((s, i) => (s, i))) s.Name += " " + Digits((i + 1).ToString());
    }

    /// Station mode: stations of the side, no AWACS in the air, no own GCI sector, not Warbirds (coastal radar), the pilot known by his unit.
    static bool StationMode(IReadOnlyList<Traffic> air, Me me) => me.Id != 0 && !Coastal(me) && AwacsOf(air, me) == null && GciOf(me) == null && Stations.GetValueOrDefault(me.Coalition) is { Count: > 0 };
    /// The station that sees the pilot and is nearest to him; the current one (cur) stays while it still sees him and is at most 5 NM farther (no flip-flop).
    internal static Station? StationOf(Me me, string? cur = null)
    {
        if (me.Tel is not { } t || me.Id == 0 || Coastal(me) || !Program.On("gci") || !Stations.TryGetValue(me.Coalition, out var l)) return null;
        var seen = l.Where(s => s.Seen.Contains(me.Id)).ToList();
        if (seen.MinBy(s => Dist(t.X, t.Z, s.X, s.Z)) is not { } best) return null;
        return seen.FirstOrDefault(s => s.Name == cur) is { } c && Dist(t.X, t.Z, c.X, c.Z) <= Dist(t.X, t.Z, best.X, best.Z) + 5 * NM ? c : best;
    }
    /// Station that speaks for the pilot: the one that sees him, else the current one, else the nearest.
    static Station? Resp(Me me, string? cur) => me.Tel is not { } t || Coastal(me) || !Program.On("gci") || Stations.GetValueOrDefault(me.Coalition) is not { Count: > 0 } l ? null
        : StationOf(me, cur) ?? l.FirstOrDefault(s => s.Name == cur) ?? l.MinBy(s => Dist(t.X, t.Z, s.X, s.Z));
    static bool StationCalled(string n) => Program.On("gci") && Stations.Values.Any(l => l.Any(s => Has(n, Regex.Escape((s.Name.EndsWith(" Radar") ? s.Name : s.Name.Split(' ')[0]).ToLowerInvariant()) + @"\b")));

    /// Height of a contact that only 2D radars see: "low / medium / high altitude" instead of a figure.
    static string AltSay(Traffic a) => NoAlt.Contains(a.Id) ? (a.AltMsl / Ft < 10000 ? "low" : a.AltMsl / Ft < 25000 ? "medium" : "high") + " altitude" : Thousand(a.AltMsl);

    string stName = "";   // station of this (checked-in) pilot
    bool stBlind;         // no station sees him (radar contact lost)
    /// A1/A2, checked-in pilot in the air: handover to the next station (once, spoken by the old one), "off the air" when the old one is gone (spoken by the new one),
    /// "radar contact lost" / "radar contact" when no station sees him any more / sees him again.
    Call? StationCall(Me me, Telemetry t)
    {
        if (OnGround(t)) return null;
        var (c, st) = (Cs(me), StationOf(me, stName));
        var cur = Stations[me.Coalition].FirstOrDefault(s => s.Name == stName);   // null: none yet, or off the air
        if (st == null)
        {
            if (stName == "" || cur == null || stBlind) return null;
            stBlind = true;
            return new("AWACS", stName, $"{c}, {stName}, radar contact lost.", cur.Freq);
        }
        if (stName == "") { stName = st.Name; return null; }   // first contact: the check-in or the "radar contact, picture" speaks
        if (st.Name != stName)
        {
            var old = stName; (stName, stBlind) = (st.Name, false);
            return cur != null ? new("AWACS", old, $"{c}, {old}, contact {st.Name} {FreqSay(st.Freq > 0 ? st.Freq : GciFreq)}.", cur.Freq)
                               : new("AWACS", st.Name, $"{c}, {st.Name}, {old} off the air, {st.Name} has control.", st.Freq);
        }
        if (!stBlind) return null;
        stBlind = false;
        return new("AWACS", st.Name, $"{c}, {st.Name}, radar contact.", st.Freq);
    }

    internal static void StationTest(Action<bool, string> check)
    {
        var (st0, na0, gci0, sec0) = (Stations, NoAlt, Gci, ScanSec);
        try
        {
            Gci = new() { 2 };
            var none = new List<Traffic>();
            Station S(string g, string type, double x, bool d3, params int[] seen) => new(g, type, x, 0, d3, 0, seen.ToHashSet());
            var f = new List<Airfield> { Airfield.Kutaisi() };
            // names: call sign from the group, else nearest airfield, else Magic; the same name twice gets numbers
            var l1 = new List<Station> { S("Kingpin", "1L13 EWR", 0, false), S("Moscow 2", "FPS-117", 0, true), S("EWR-3", "FPS-117", f[0].X, true) with { Z = f[0].Z }, S("Group-1", "FPS-117", f[0].X + 500, true) with { Z = f[0].Z }, S("Ground Group-4", "FPS-117", 1e6, true) };
            NameStations(l1, 2, f);
            check(string.Join("|", l1.Select(s => s.Name)) == "Kingpin|Moscow two|Kutaisi Radar one|Kutaisi Radar two|Magic", "A1 Stationsnamen: " + string.Join("|", l1.Select(s => s.Name)));
            // two stations 100 NM apart, the pilot flies from one coverage into the other: exactly one handover (old station speaks, new frequency), no flip-flop at the border
            var A = S("Kingpin", "FPS-117", 0, true); A.Name = "Kingpin";
            var rec = new Station("Darkstar", "FPS-117", 100 * NM, 0, true, 262.1, new()) { Name = "Darkstar" };
            var uid = "Enfield11".GetHashCode();
            Stations = new() { [2] = new() { A, rec } };
            var o = new Ops { awacsIn = true, radarContact = true, stName = "Kingpin" };
            var calls = new List<string>();
            for (int x = 0; x <= 100; x += 2)
            {
                var me = new Me("Enfield 1-1", new Telemetry(6000, 6000, 200, 0, x * NM, 0, 0, 0, 0), "FA-18C_hornet", 2, Id: uid);
                A.Seen.Clear(); rec.Seen.Clear();
                if (x <= 60) A.Seen.Add(uid);       // Kingpin sees him up to 60 NM, Darkstar from 40 NM
                if (x >= 40) rec.Seen.Add(uid);
                calls.AddRange(o.Tick(me, none, x).Select(c => c.Station + ": " + c.Text));
            }
            check(calls.Count == 1 && calls[0] == "Kingpin: Enfield one one, Kingpin, contact Darkstar two six two decimal one.", "A1 Übergabe genau einmal, am Rand kein Hin und Her: " + string.Join(" | ", calls));
            // station destroyed: the next one tells the pilot once; the pilot is never "lost" because of that
            var o2 = new Ops { awacsIn = true, radarContact = true, stName = "Kingpin" };
            var me2 = new Me("Enfield 1-1", new Telemetry(6000, 6000, 200, 0, 90 * NM, 0, 0, 0, 0), "FA-18C_hornet", 2, Id: uid);
            Stations = new() { [2] = new() { rec } }; rec.Seen.Add(uid);
            var gone = o2.Tick(me2, none, 1).Select(c => c.Station + ": " + c.Text).ToList();
            gone.AddRange(o2.Tick(me2, none, 2).Select(c => c.Text));
            check(gone is ["Darkstar: Enfield one one, Darkstar, Kingpin off the air, Darkstar has control."], "A1 Station ausgefallen: " + string.Join(" | ", gone));
            // A2: lost / regained, check-in without a station seeing him, config sector and Warbirds not affected
            var o3 = new Ops { awacsIn = true, radarContact = true, stName = "Darkstar" };
            rec.Seen.Clear();
            var lost = o3.Tick(me2, none, 1).Select(c => c.Text).ToList(); lost.AddRange(o3.Tick(me2, none, 2).Select(c => c.Text));
            rec.Seen.Add(uid);
            var back = o3.Tick(me2, none, 3).Select(c => c.Text).ToList(); back.AddRange(o3.Tick(me2, none, 4).Select(c => c.Text));
            check(lost is ["Enfield one one, Darkstar, radar contact lost."] && back is ["Enfield one one, Darkstar, radar contact."], "A2 Kontakt verloren/wieder: " + string.Join(" | ", lost.Concat(back)));
            rec.Seen.Clear();
            var ci = new Ops().OnTranscript("AWACS", "Darkstar, Enfield 1-1, checking in", me2, none, f, 0).Select(c => c.Text).ToList();
            rec.Seen.Add(uid);
            var ci2 = new Ops().OnTranscript("AWACS", "Darkstar, Enfield 1-1, checking in", me2, none, f, 0).Select(c => c.Text).ToList();
            check(ci is ["Enfield one one, Darkstar, no radar contact, climb angels 5 for contact."] && ci2.Count == 1 && ci2[0].Contains("radar contact") && !ci2[0].Contains("no radar contact"), "A2 Check-in ohne/mit Kontakt: " + string.Join(" | ", ci.Concat(ci2)));
            Program.LoadModules("core,atc,awacs,m4");   // module gci off: the station does not answer (with the module on it answered above)
            var ciOff = new Ops().OnTranscript("AWACS", "Darkstar, Enfield 1-1, checking in", me2, none, f, 0).Select(c => c.Text).ToList();
            Program.LoadModules(null);
            check(ciOff.Count == 0,"gci aus: Station antwortet nicht auf Check-in: " + string.Join(" | ", ciOff));
            // 2D radar only: no altitude figure
            var mig = new Traffic(77, "MiG-21Bis", 50 * NM, 0, 6096, 0, 250, "Red 77", "", true, 1);
            var me4 = me2 with { Tel = new Telemetry(6000, 6000, 200, 0, 0, 0, 0, 0, 0) };
            string Pic() { var o4 = new Ops(); o4.OnTranscript("AWACS", "Darkstar, Enfield 1-1, checking in", me4, none, f, 0); return string.Join(" ", o4.OnTranscript("AWACS", "Darkstar, Enfield 1-1, request picture", me4, new List<Traffic> { mig }, f, 0).Select(c => c.Text)); }
            Detected = new() { [2] = new() { [77] = true } }; Bulls[0] = (0, 0); rec.Seen.Add(uid);
            var withAlt = Pic();
            NoAlt = new() { 77 };
            var noAlt = Pic();
            Detected.Clear(); Bulls.Clear();
            check(withAlt.Contains("20 thousand") && !noAlt.Contains("thousand") && noAlt.Contains("medium altitude"), $"A2 2D-Radar: keine Höhenzahl -> {withAlt} | {noAlt}");
            // A6: way home before 1970 as "pigeons", later unchanged
            Stations = new() { [2] = new() { rec } };
            string Home(int year) { Year = year; var o5 = new Ops(); o5.OnTranscript("AWACS", "Darkstar, Enfield 1-1, checking in", me4, none, f, 0); return string.Join(" ", o5.OnTranscript("AWACS", "Darkstar, Enfield 1-1, request vectors home", me4, none, f, 0).Select(c => c.Text)); }
            string h62 = Home(1962), h91 = Home(1991), h0 = Home(0);
            Year = 0;
            check(h62.Contains("Darkstar, pigeons Kutaisi ") && !h62.Contains("bears") && h91.Contains("Darkstar, Kutaisi bears ") && !h91.Contains("pigeons") && h0 == h91, $"A6 pigeons vor 1970: {h62} | {h91}");
            check(Kneeboard.GciLines(new List<Station>()) == null && string.Join("\n", Kneeboard.GciLines(Stations[2].Append(A))!) is var kb && kb.Contains("Darkstar") && kb.Contains("262.100") && kb.Contains("Kingpin") && kb.Contains("FPS-117") && kb.Contains("request vectors home") && kb.Contains("checking in"), "A6 Kneeboard GCI");
            check(StationCalled("kingpin enfield 1 1 checking in") == false && (Stations = new() { [2] = new() { A } }) != null && StationCalled("kingpin enfield 1 1 checking in") && !StationCalled("kutaisi tower"), "A1 Stationsname als Anruf erkannt");
        }
        finally { (Stations, NoAlt, Gci, ScanSec, Year) = (st0, na0, gci0, sec0, 0); Bulls.Clear(); Program.LoadModules(null); }
    }
}
