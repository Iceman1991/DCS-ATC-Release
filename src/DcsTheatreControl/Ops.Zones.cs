using System.Globalization;
using System.Text.RegularExpressions;
using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// A5b: config "WeaponZones": a sector with its weapons status ("free", "tight", "hold"); centre, radius (default 20 NM) and side as in CenterSectors.
public class WeaponZone : CenterSector
{
    public string Status { get; set; } = "";
    public WeaponZone() => RadiusNm = 20;
}

/// A5 (ROADMAP-PLAN part A): air defence zones, speech only. A5a: every ground group of the mission with surface-to-air missiles of 10 km reach or more is a zone
/// (M;side;group;x;z;reach in m); a checked-in pilot flying toward one of his own side is warned once, 10 miles before its edge.
/// A5b: weapons status per sector from config "WeaponZones" or trigger zones "WEAPONS FREE/TIGHT/HOLD ..." (V;side;status;x;z;r;name, side 0 = both), announced on entry;
/// an intercept that leads into a missile zone of the own side is broken off.
/// A5d: an enemy site is known once one of its radars has tracked somebody of the pilot's side (M;...;x;z;radar type, where it was then): "SAM threat".
/// Module gci off: no zone warning, no sector announcement, no abort at a zone.
partial class Ops
{
    internal record Sam(string Group, double X, double Z, double R, string? Radar = null, double HeardX = 0, double HeardZ = 0);
    /// Side -> missile zones of the mission.
    public static Dictionary<int, List<Sam>> Sams = new();
    internal static (int Side, Sam S) SamLine(string[] p) => (int.Parse(p[1]), p.Length >= 9
        ? new(p[2], Inv(p[3]), Inv(p[4]), Inv(p[5]), p[8], Inv(p[6]), Inv(p[7])) : new(p[2], Inv(p[3]), Inv(p[4]), Inv(p[5])));
    static double Inv(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    internal record Wz(string Status, string Name, int Side, double X, double Z, double R);
    public static List<WeaponZone> WeaponZones = new();   // config
    public static List<Wz> MissionWz = new();             // trigger zones
    internal static Wz WzLine(string[] p) => new(p[2], p.Length > 6 ? p[6] : "", int.Parse(p[1]), Inv(p[3]), Inv(p[4]), Inv(p[5]));

    /// The status that counts at a point for one side: the most restrictive of all sectors around it; null = in none.
    internal static (string Name, string Status)? WeaponsAt(int side, double x, double z) =>
        WeaponZones.Where(w => w.Fits(side) && Dist(x, z, w.Pos.X, w.Pos.Z) <= w.RadiusNm * NM).Select(w => (w.Name, Status: (w.Status ?? "").ToLowerInvariant()))
        .Concat(MissionWz.Where(w => (w.Side == 0 || w.Side == side) && Dist(x, z, w.X, w.Z) <= w.R).Select(w => (w.Name, w.Status)))
        .Where(w => w.Status is "free" or "tight" or "hold").OrderByDescending(w => w.Status == "hold" ? 2 : w.Status == "tight" ? 1 : 0)
        .Select(w => ((string, string)?)w).FirstOrDefault();
    /// No launch clearance while he or his target is in a "weapons hold" sector.
    static bool Held(Me me, Telemetry t, Traffic a) => WeaponsAt(me.Coalition, t.X, t.Z)?.Status == "hold" || WeaponsAt(me.Coalition, a.X, a.Z)?.Status == "hold";

    string? wzSaid; double wzSeen;
    /// Entering a sector (or a change of the status that counts): once; the same one again only after 2 minutes outside all sectors. Cleared on the ground.
    Call? WeaponsEntry(Me me, Telemetry t, double now)
    {
        if (t.Agl <= 0) { wzSaid = null; return null; }
        if (stBlind || !Program.On("gci")) return null;
        if (WeaponsAt(me.Coalition, t.X, t.Z) is not { } w) { if (now - wzSeen > 120) wzSaid = null; return null; }
        wzSeen = now;
        if (wzSaid == w.Name + "|" + w.Status) return null;
        wzSaid = w.Name + "|" + w.Status;
        return A($"{Cs(me)}, {awName}, {(w.Name == "" ? $"weapons {w.Status} in this sector" : $"entering {w.Name} sector, weapons {w.Status}")}.");
    }

    const double SamWarnNm = 10;
    readonly HashSet<string> samTold = new();

    /// Distance along a track from (x, z) in the unit direction (hx, hz) until it enters the zone; null = it misses it or starts inside.
    static double? EntryDist(Sam s, double x, double z, double hx, double hz)
    {
        double dx = s.X - x, dz = s.Z - z, along = dx * hx + dz * hz, cross = dx * hz - dz * hx;
        return along > 0 && Math.Abs(cross) < s.R && Dist(x, z, s.X, s.Z) > s.R ? along - Math.Sqrt(s.R * s.R - cross * cross) : null;
    }

    /// The next zone to speak about: the track goes into it with at most 10 NM to its edge, or he is already in it (Edge null; returned only with atInside).
    /// Once per site; again only after he was 20 NM clear of it. Sites that overlap count as one.
    (Sam S, double? Edge)? SamNext(IEnumerable<Sam> sites, Telemetry t, bool atInside)
    {
        var l = sites.ToList();
        foreach (var s in l.OrderBy(s => Dist(t.X, t.Z, s.X, s.Z) - s.R))
        {
            var d = Dist(t.X, t.Z, s.X, s.Z);
            if (d > s.R + 20 * NM) { samTold.Remove(s.Group); continue; }
            var edge = d <= s.R ? null : EntryDist(s, t.X, t.Z, Math.Cos(t.Hdg), Math.Sin(t.Hdg));
            bool told = samTold.Contains(s.Group);
            if (d > s.R && (told || !(edge <= SamWarnNm * NM))) continue;
            foreach (var o in l.Where(o => Dist(o.X, o.Z, s.X, s.Z) < o.R + s.R)) samTold.Add(o.Group);
            if (!told && (d > s.R || atInside)) return (s, edge);
        }
        return null;
    }

    /// A5d: a known enemy zone ahead or around him: "SAM threat" with system and place. A5a: own zone ahead; one he is already in (takeoff from a
    /// defended field) is not announced. Cleared on the ground.
    Call? SamCaution(Me me, Telemetry t)
    {
        if (t.Agl <= 0) { samTold.Clear(); return null; }
        if (stBlind || !Program.On("gci")) return null;
        var foes = Sams.GetValueOrDefault(3 - me.Coalition)?.Where(s => s.Radar != null).Select(s => s with { X = s.HeardX, Z = s.HeardZ });
        if (foes != null && SamNext(foes, t, true) is { S: var f })
        {
            var (from, word) = Bull() is { } b ? (b, "bullseye") : ((t.X, t.Z), "bearing");
            var system = Flights.Sam(f.Radar!) is { } n && n != "triple A" ? n + ", " : "";
            return A($"{Cs(me)}, {awName}, SAM threat, {system}{word} {Brg(Bearing(from.Item1, from.Item2, f.X, f.Z))}, {Miles(Dist(from.Item1, from.Item2, f.X, f.Z))}.");
        }
        if (SamNext(Sams.GetValueOrDefault(me.Coalition) ?? [], t, false) is not { S: var s, Edge: { } ahead }) return null;
        return A($"{Cs(me)}, {awName}, caution, friendly SAM zone {MilesTxt(ahead)} ahead, weapons {WeaponsAt(me.Coalition, s.X, s.Z)?.Status ?? "tight"}.");
    }

    /// The way to the intercept point goes into a missile zone of the own side within 10 NM (he is still outside it).
    Sam? SamOnPath(Me me, Telemetry t, Traffic a)
    {
        double px = a.X - t.X, pz = a.Z - t.Z, vx = a.Speed * Math.Cos(a.Hdg), vz = a.Speed * Math.Sin(a.Hdg), tt = CutTime(px, pz, vx, vz, Tas(t));
        px += vx * tt; pz += vz * tt;
        var len = Math.Sqrt(px * px + pz * pz);
        return len < 1 || !Program.On("gci") ? null : Sams.GetValueOrDefault(me.Coalition)?.FirstOrDefault(s => EntryDist(s, t.X, t.Z, px / len, pz / len) is { } e && e <= Math.Min(len, SamWarnNm * NM));
    }

    // A5c: visual identification. "request identify" talks him onto the nearest bogey; his "visual ID" within 5 NM of it declares it hostile with its type to everyone.
    const double VidNm = 5;
    bool tacVid;                                                   // the running tactical control is to identify
    static readonly Dictionary<int, HashSet<int>> visId = new();   // side -> units a flight of the side has identified by eye
    static readonly Regex VidDone = new(@"\b(?:visual(?:ly)? (?:id|i d|identification|identified)|vid (?:complete|hostile|bandit)|identified)\b");
    static readonly Regex VidWant = new(@"\b(?:identify|identification|vid)\b");

    /// The pilot's request ("identify", "request visual ID") or report ("visual ID, hostile"); null = neither. ponytail: the type comes from the mission, not from what he says
    List<Call>? VidCall(string n, List<Grp> groups, Me me, Telemetry t, double now)
    {
        bool done = VidDone.IsMatch(n) && !Has(n, "request", "requesting", "intercept and");
        if (!done && !VidWant.IsMatch(n) && !VidDone.IsMatch(n)) return null;
        if (!done && tac != null && tacVid && !Has(n, "request", "requesting")) return new();   // readback of "intercept and identify"
        var c = Cs(me);
        var bogeys = groups.Where(g => !g.Hostile).ToList();   // nearest first
        if (bogeys.Count == 0) return new() { A($"{c}, {awName}, {(groups.Count == 0 ? "clean" : "negative, no bogey")}.") };
        if (!done)
            return TacStart(bogeys.FirstOrDefault(g => Said(g, groups, n)) ?? bogeys.FirstOrDefault(Own) ?? bogeys.FirstOrDefault(g => Tgt(g) == "") ?? bogeys[0], t, me, now, identify: true);
        var g = bogeys.FirstOrDefault(g => tac != null && g.Ids!.Any(tac.Contains)) ?? bogeys[0];
        if (Dist(t.X, t.Z, g.Lead.X, g.Lead.Z) is var d && d > VidNm * NM) return new() { A($"{c}, {awName}, negative, {Nm(g)} {MilesTxt(d)}, close for visual ID.") };
        if (!visId.TryGetValue(me.Coalition, out var v)) visId[me.Coalition] = v = new();
        v.UnionWith(g.Ids!);
        if (tac != null && g.Ids!.Any(tac.Contains)) TacEnd("identifiziert", "identified", now);
        var seen = g with { Hostile = true, Known = true };
        Told(new[] { seen }, t, now); Fill(seen, true);   // heard: no second "hostile" for it
        foreach (var id in g.Ids!) net[$"{me.Coalition}:{awFreq}:decl:{id}"] = (now, this);
        var say = $"{awName}, {Nm(seen)}, visual ID, hostile, {TypeSay(g.Lead.Type)}{(g.Count > 1 ? ", " + g.Parts[1] : "")}{(Bull() != null ? ", " + Loc(seen, t) : "")}.";
        return ToAll(say) is { } all ? new() { all } : new();
    }

    internal static void ZoneTest(Action<bool, string> check)
    {
        var (gci0, st0, det0, sam0, cwz0, mwz0, id0, mv0, sty0, bull0) = (Gci, Stations, Detected, Sams, WeaponZones, MissionWz, IdSec, MagVar, GciStyle, Bulls);
        void Fresh() { Abm.Reset(); labels.Clear(); scope.Clear(); firstSeen.Clear(); net.Clear(); killed.Clear(); hostileAct.Clear(); cleanAt.Clear(); visId.Clear(); }
        try
        {
            (Gci, Stations, Detected, Sams, WeaponZones, MissionWz, IdSec, MagVar, GciStyle, Bulls) = (new() { 1, 2 }, new(), new(), new(), new(), new(), 0, 6, "auto", new());
            var f = new List<Airfield> { Airfield.Kutaisi() };
            // pilot at (x, 0) in NM, heading in degrees; a checked-in flight, one list of the calls that contain the word per run of positions
            Telemetry At(double nm, double deg = 0, double agl = 6096) => new(6096, agl, 180, deg * Math.PI / 180, nm * NM, 0, 0, 0, 0);
            Me Pl(Telemetry t) => new("Enfield 1-1", t, "F-16C", 2);
            var air = Array.Empty<Traffic>();   // the module check puts an AWACS in the air
            string Fly(string word, double deg, bool checkIn, params double[] nm)
            {
                Fresh(); var os = new Ops(); var said = new List<string>();
                if (checkIn) os.OnTranscript("AWACS", "Magic, Enfield 1-1, checking in", Pl(At(nm[0], deg)), air, f, 0);
                for (var i = 0; i < nm.Length; i++) said.AddRange(os.Tick(Pl(At(nm[i], deg)), air, 20 * (i + 1)).Select(c => c.Text));
                return string.Join(" | ", said.Where(s => s.Contains(word)));
            }

            // A5a
            var (side, hawk) = SamLine("M;2;Hawk;74080;0;37040".Split(';'));   // 40 NM north, reach 20 NM
            Sams = new() { [side] = new() { hawk } };
            var near = Fly("SAM", 0, true, 0, 9, 11, 12, 15);
            check(side == 2 && hawk.Group == "Hawk" && near == "Enfield one one, Magic, caution, friendly SAM zone 9 miles ahead, weapons tight.", $"A5a Warnung einmal, ab 10 Meilen vor dem Rand: {near}");
            var again = Fly("SAM", 0, true, 12, 25, -2, 12);   // warned, inside, 20 NM clear, back
            check(again.Split("caution").Length == 3, $"A5a neu erst nach 20 Meilen Abstand: {again}");
            var quiet = new[] { Fly("SAM", 180, true, 12), Fly("SAM", 60, true, 12), Fly("SAM", 0, false, 12), Fly("SAM", 0, true, 25, 19) };   // away, passing by, not checked in, already inside / leaving
            check(quiet.All(q => q == ""), $"A5a keine Warnung: {string.Join(" / ", quiet)}");
            Sams = new() { [1] = new() { hawk } };
            var foe = Fly("SAM", 0, true, 12);
            Sams = new() { [2] = new() { hawk, new("Kub", hawk.X + 5 * NM, 0, 25 * NM) } };
            var two = Fly("SAM", 0, true, 8, 9, 12, 15);
            check(foe == "" && two.Split("caution").Length == 2, $"A5a Feindstellung stumm, überlappende Stellungen eine Warnung: '{foe}' / {two}");

            // A5d: red Kub 40 NM north, reach 20 NM; known only after one of its radars has tracked somebody blue
            var (red, silent) = SamLine("M;1;Kub;74080;0;37040".Split(';'));
            Sams = new() { [red] = new() { silent } };
            var unheard = Fly("SAM", 0, true, 12, 25);
            Sams = new() { [red] = new() { SamLine("M;1;Kub;74080;0;37040;74080;0;Kub 1S91 str".Split(';')).S } };
            var threat = Fly("SAM", 0, true, 0, 9, 11, 12, 25, 25);
            var popUp = Fly("SAM", 180, true, 25, 24);   // learned while he is inside, any heading
            var notIn = Fly("SAM", 0, false, 12);
            var awBull = AwacsBullseye;   // older selftests leave it off
            (Bulls, AwacsBullseye) = (new() { [2] = (40 * NM, -10 * NM) }, true);
            var bull = Fly("SAM", 0, true, 12);
            (Bulls, AwacsBullseye) = (new(), awBull);
            check(unheard == "" && threat == "Enfield one one, Magic, SAM threat, SA-6, bearing three five four, 29." && popUp == "Enfield one one, Magic, SAM threat, SA-6, bearing three five four, 15."
                  && notIn == "" && bull == "Enfield one one, Magic, SAM threat, SA-6, bullseye zero eight four, 10.", $"A5d Feind-SAM erst nach Aufschaltung, einmal: '{unheard}' / {threat} // {popUp} // '{notIn}' // {bull}");

            // A5b: sector from config (free, 20 NM north, radius 10) and a trigger zone inside it (hold, radius 3)
            Sams = new();
            WeaponZones = System.Text.Json.JsonSerializer.Deserialize<List<WeaponZone>>("""[{"Name":"Batumi","Status":"Free","X":37040,"Z":0,"RadiusNm":10},{"Name":"Senaki","Status":"free","X":37040,"Z":0,"Side":"red"}]""")!;
            MissionWz = new() { WzLine("V;0;hold;48000;0;5556;Kobuleti".Split(';')) };   // 25.9 NM north
            var entry = Fly("weapons", 0, true, 5, 12, 15, 25, 15, 5, 12);
            check(entry == "Enfield one one, Magic, entering Batumi sector, weapons free. | Enfield one one, Magic, entering Kobuleti sector, weapons hold. | Enfield one one, Magic, entering Batumi sector, weapons free."
                  && new WeaponZone().RadiusNm == 20 && new Config().WeaponZones.Count == 0, $"A5b Ansage beim Einflug, strengster Status zählt, nur eigene Seite: {entry}");
            var later = Fly("weapons", 0, true, 12, 5, 5, 5, 5, 5, 5, 5, 12);   // 140 s outside all sectors
            MissionWz = new() { new("tight", "", 0, 0, 0, 5000) };
            WeaponZones = new();
            var bare = Fly("weapons", 0, true, 0);
            check(later.Split("entering Batumi").Length == 3 && bare == "Enfield one one, Magic, weapons tight in this sector.", $"A5b wieder nach 2 Minuten draussen, Zone ohne Name: {later} / {bare}");
            Sams = new() { [2] = new() { hawk } };
            MissionWz = new() { new("free", "North", 2, hawk.X, 0, 5000) };
            var samFree = Fly("SAM", 0, true, 12);
            check(samFree.EndsWith("weapons free."), $"A5b SAM-Warnung nennt den Status des Sektors: {samFree}");

            // A3 into a zone: target 40 NM north inside the zone (reach 20 NM)
            MissionWz = new();
            var mig = new Traffic(77, "MiG-21Bis", hawk.X, 0, 6096, Math.PI / 2, 100, "Red 77", "", true, 1);
            (string Said, Ops O) Tac(double nm, Traffic a, string type = "F-16C", int coal = 2, double ias = 180)
            {
                Fresh(); var os = new Ops(); var me = new Me("Enfield 1-1", At(nm) with { Ias = ias }, type, coal);
                var s = os.OnTranscript("AWACS", "Magic, Enfield 1-1, request vectors", me, air.Prepend(a).ToArray(), f, 0).Select(c => c.Text).ToList();
                for (var i = 1; i <= 3; i++) s.AddRange(os.Tick(me, air.Prepend(a).ToArray(), i).Select(c => c.Text));
                return (string.Join(" | ", s), os);
            }
            var into = Tac(12, mig); var far = Tac(0, mig); var inside = Tac(25, mig);
            check(into.Said.Contains("Enfield one one, Magic, abort, abort, friendly SAM zone, out right one seven four.") && !into.O.TacOn && into.O.Debrief.Any(l => l.Contains("SAM")) && !into.Said.Contains("caution")
                  && !far.Said.Contains("abort") && far.O.TacOn && !inside.Said.Contains("abort") && inside.O.TacOn, $"A5b Abbruch in die SAM-Zone: {into.Said} // {far.Said} // {inside.Said}");
            // Soviet wording: no launch clearance in a "weapons hold" sector
            Sams = new();
            var close = mig with { X = 7000, Z = 500, Coalition = 2, Type = "F-16C_50" };
            var free = Tac(0, close, "MiG-21Bis", 1, 200);
            MissionWz = new() { new("hold", "", 0, 0, 0, 20000) };
            var hold = Tac(0, close, "MiG-21Bis", 1, 200);
            for (var i = 12; i <= 40; i += 14) hold.Said += " | " + string.Join(" | ", hold.O.Tick(new Me("Enfield 1-1", At(0) with { Ias = 200 }, "MiG-21Bis", 1), new[] { close }, i).Select(c => c.Text));
            check(free.Said.Contains("heading") && hold.Said.Contains("weapons hold") && !hold.Said.Contains("launch authorised"), $"A5b sowjetisch: keine Startfreigabe bei weapons hold: {hold.Said}");

            // A5c: unit 77 is detected, its type unknown -> bogey until somebody has seen it
            MissionWz = new();
            Detected = new() { [2] = new() { [77] = false } };
            var bg = mig with { X = 40 * NM, Type = "MiG-21Bis" };
            Fresh(); var v = new Ops();
            List<Call> Say(Ops o, string s, double nm, double sec) => o.OnTranscript("AWACS", "Magic, Enfield 1-1, " + s, Pl(At(nm)), new[] { bg }, f, sec).ToList();
            string Txt(List<Call> l) => string.Join(" | ", l.Select(c => c.Text));
            var go = Txt(Say(v, "request visual ID", 0, 0)); var rb = Txt(Say(v, "intercept and identify, report type", 0, 3));
            var early = Txt(Say(v, "visual ID, hostile", 0, 20));
            var merge = string.Join(" | ", v.Tick(Pl(At(37.5)), new[] { bg }, 40).Select(c => c.Text));
            check(go.StartsWith("Enfield one one, Magic, intercept and identify, report type, vector ") && go.Contains("bogey") == false && rb == ""
                  && early == "Enfield one one, Magic, negative, single group 40 miles, close for visual ID." && merge == "Enfield one one, Magic, merged, report type.", $"A5c identify führt hin: {go} / '{rb}' / {early} / {merge}");
            var seenIt = Say(v, "visual ID, hostile, MiG 21", 37.5, 60);
            var other = Txt(new Ops().OnTranscript("AWACS", "Magic, Colt 1-1, bogey dope", new Me("Colt 1-1", At(20), "F-16C", 2), new[] { bg }, f, 90).ToList());
            check(seenIt is [{ All: true, Text: "Magic, single group, visual ID, hostile, MiG 21Bis." }] && other.Contains("hostile") && !other.Contains("bogey") && !v.TacOn, $"A5c Meldung an alle: {Txt(seenIt)} // {other}");
            Fresh(); var running = new Ops(); Say(running, "identify", 0, 0); var done = Txt(Say(running, "identified, it's a bandit", 36, 30));
            var none = Txt(Say(new Ops(), "identify", 0, 100));
            check(done.Contains("visual ID, hostile") && !running.TacOn && running.Debrief.Any(l => l.Contains("identifi")) && none == "Enfield one one, Magic, negative, no bogey.", $"A5c Ende der Führung, nichts mehr zu identifizieren: {done} // {none}");

            // module gci: the zone calls follow the switch, also with an AWACS in the air
            (Detected, WeaponZones, air) = (new(), new(), new[] { new Traffic(80, "E-3A", -60 * NM, 0, 9000, 0, 150, "Magic", "", true, 2) });
            (string Own, string Foe, string Sector, string Tac, bool TacRuns) Zones()
            {
                MissionWz = new(); Sams = new() { [2] = new() { hawk } };
                var own = Fly("SAM", 0, true, 12);
                var cut = Tac(12, mig);
                Sams = new() { [1] = new() { SamLine("M;1;Kub;74080;0;37040;74080;0;Kub 1S91 str".Split(';')).S } };
                var enemy = Fly("SAM", 0, true, 12);
                Sams = new(); MissionWz = new() { new("hold", "", 0, 0, 0, 5000) };
                return (own, enemy, Fly("weapons", 0, true, 0), cut.Said, cut.O.TacOn);
            }
            Program.LoadModules("core,atc,awacs,m4");
            var off = Zones();
            Program.LoadModules(null);
            var on = Zones();
            check(off is { Own: "", Foe: "", Sector: "", TacRuns: true } && off.Tac.Contains("vector") && !off.Tac.Contains("SAM"), $"gci aus: keine Zonenansagen, kein Abbruch: {off}");
            check(on.Own.Contains("friendly SAM zone") && on.Foe.Contains("SAM threat") && on.Sector.Contains("weapons hold") && on.Tac.Contains("abort, abort, friendly SAM zone") && !on.TacRuns, $"gci an: Zonenansagen kommen: {on}");
        }
        finally { (Gci, Stations, Detected, Sams, WeaponZones, MissionWz, IdSec, MagVar, GciStyle, Bulls) = (gci0, st0, det0, sam0, cwz0, mwz0, id0, mv0, sty0, bull0); Fresh(); Program.LoadModules(null); }
    }
}
