using System.Globalization;
using static DcsAtc.Tower;

namespace DcsAtc;

/// A5 (ROADMAP-PLAN part A): air defence zones. A5a: every ground group of the mission with surface-to-air missiles of 10 km reach or more is a zone
/// (M;side;group;x;z;reach in m); a checked-in pilot flying toward one of his own side is warned once, 10 miles before its edge. Speech only.
partial class Ops
{
    internal record Sam(string Group, double X, double Z, double R);
    /// Side -> missile zones of the mission.
    public static Dictionary<int, List<Sam>> Sams = new();
    internal static (int Side, Sam S) SamLine(string[] p)
    {
        double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
        return (int.Parse(p[1]), new(p[2], D(3), D(4), D(5)));
    }

    const double SamWarnNm = 10;
    readonly HashSet<string> samTold = new();

    /// Own zone ahead (the track goes through it) with at most 10 NM to its edge. Once per site; again only after he was 20 NM clear of it. Sites that overlap count as one,
    /// a site he is already in (takeoff from a defended field) is not announced. Cleared on the ground.
    Call? SamCaution(Me me, Telemetry t)
    {
        if (t.Agl <= 0) { samTold.Clear(); return null; }
        if (stBlind || Sams.GetValueOrDefault(me.Coalition) is not { } l) return null;
        double hx = Math.Cos(t.Hdg), hz = Math.Sin(t.Hdg);
        void Mark(Sam s) { foreach (var o in l.Where(o => Dist(o.X, o.Z, s.X, s.Z) < o.R + s.R)) samTold.Add(o.Group); }
        foreach (var s in l.OrderBy(s => Dist(t.X, t.Z, s.X, s.Z) - s.R))
        {
            double dx = s.X - t.X, dz = s.Z - t.Z, along = dx * hx + dz * hz, cross = dx * hz - dz * hx, d = Dist(t.X, t.Z, s.X, s.Z);
            if (d <= s.R) { Mark(s); continue; }
            if (d > s.R + 20 * NM) samTold.Remove(s.Group);
            if (along <= 0 || Math.Abs(cross) >= s.R || samTold.Contains(s.Group)) continue;
            var edge = along - Math.Sqrt(s.R * s.R - cross * cross);
            if (edge > SamWarnNm * NM) continue;
            Mark(s);
            return A($"{Cs(me)}, {awName}, caution, friendly SAM zone {MilesTxt(edge)} ahead, weapons tight.");
        }
        return null;
    }

    internal static void ZoneTest(Action<bool, string> check)
    {
        var (gci0, st0, det0, sam0) = (Gci, Stations, Detected, Sams);
        void Fresh() { Abm.Reset(); labels.Clear(); scope.Clear(); firstSeen.Clear(); net.Clear(); killed.Clear(); hostileAct.Clear(); cleanAt.Clear(); }
        try
        {
            (Gci, Stations, Detected) = (new() { 1, 2 }, new(), new());
            var f = new List<Airfield> { Airfield.Kutaisi() };
            // pilot at (x, 0) in NM, heading in degrees; a checked-in flight, one warning list per run of positions
            Telemetry At(double nm, double deg = 0, double agl = 6096) => new(6096, agl, 180, deg * Math.PI / 180, nm * NM, 0, 0, 0, 0);
            Me Pl(Telemetry t) => new("Enfield 1-1", t, "F-16C", 2);
            string Fly(double deg, bool checkIn, params double[] nm)
            {
                Fresh(); var os = new Ops(); var said = new List<string>();
                if (checkIn) os.OnTranscript("AWACS", "Magic, Enfield 1-1, checking in", Pl(At(nm[0], deg)), Array.Empty<Traffic>(), f, 0);
                for (var i = 0; i < nm.Length; i++) said.AddRange(os.Tick(Pl(At(nm[i], deg)), Array.Empty<Traffic>(), 20 * (i + 1)).Select(c => c.Text));
                return string.Join(" | ", said.Where(s => s.Contains("SAM")));
            }
            var (side, hawk) = SamLine("M;2;Hawk;74080;0;37040".Split(';'));   // 40 NM north, reach 20 NM
            Sams = new() { [side] = new() { hawk } };
            var near = Fly(0, true, 0, 9, 11, 12, 15);
            check(side == 2 && hawk.Group == "Hawk" && near == "Enfield one one, Magic, caution, friendly SAM zone 9 miles ahead, weapons tight.", $"A5a Warnung einmal, ab 10 Meilen vor dem Rand: {near}");
            var again = Fly(0, true, 12, 25, -2, 12);   // warned, inside, 20 NM clear, back
            check(again.Split("caution").Length == 3, $"A5a neu erst nach 20 Meilen Abstand: {again}");
            var quiet = new[] { Fly(180, true, 12), Fly(60, true, 12), Fly(0, false, 12), Fly(0, true, 25, 19) };   // away, passing by, not checked in, already inside / leaving
            check(quiet.All(q => q == ""), $"A5a keine Warnung: {string.Join(" / ", quiet)}");
            Sams = new() { [1] = new() { hawk } };
            var foe = Fly(0, true, 12);
            Sams = new() { [2] = new() { hawk, new("Kub", hawk.X + 5 * NM, 0, 25 * NM) } };
            var two = Fly(0, true, 8, 9, 12, 15);
            check(foe == "" && two.Split("caution").Length == 2, $"A5a Feindstellung stumm, überlappende Stellungen eine Warnung: '{foe}' / {two}");
        }
        finally { (Gci, Stations, Detected, Sams) = (gci0, st0, det0, sam0); Fresh(); }
    }
}
