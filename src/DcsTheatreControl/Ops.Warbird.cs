using System.Text.RegularExpressions;
using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// Warbirds (WWII) part 5: the 1944 Fighter Control (GCI) for a warbird pilot: coastal radar, shorter and throttled calls (addon DCS-ATC-WWII by boatmpls, GPL-3.0).
/// Same AWACS/GCI code as the modern flow; only the radar floor, the picture size and the unsolicited call rate differ. The wording (bandits, formations) is in Warbirds.Text.
partial class Ops
{
    double wbAt = -1e9;   // time of the last unsolicited alert to this pilot
    static readonly Regex WbAlert = new(@"\b(?:threat|merged|furball|new group)\b");

    /// WWII map, warbird pilot: the radar picture is the coastal radar (both sides, whole map, no config entry).
    static bool Coastal(Me me) => Warbirds.WwiiMap && Warbirds.Is(me.Type);
    /// 1944 radar floor: an aircraft below about 90 m above the ground is not on the scope (the map grid gives the terrain, without it MSL counts).
    static bool CoastalLow(Traffic a) => a.AltMsl - Math.Max(0, Airfield.Map.TerrainFt(a.X, a.Z, 0.5)) * Ft < 90;
    /// The coastal radar as a GCI sector of 250 NM around the pilot, like a config CenterSectors entry with "Gci": true (own name, no frequency of its own: Ch C decides).
    static CenterSector? CoastalGci(Me me, Telemetry t) => Coastal(me) ? new() { Name = "Fighter Control", Gci = true, RadiusNm = 250, X = t.X, Z = t.Z } : null;

    /// Picture for a warbird: the nearest 2 formations, a third one only within 45 NM; the rest is counted.
    static (List<Grp>, int) WbCap(List<Grp> gs, Telemetry t)
    {
        var s = gs.OrderBy(g => Dist(t.X, t.Z, g.Lead.X, g.Lead.Z)).ToList();
        var keep = s.Where((g, i) => i < 2 || i == 2 && Dist(t.X, t.Z, g.Lead.X, g.Lead.Z) <= 45 * NM).ToList();
        return (keep, s.Count - keep.Count);
    }
    static string WbMore(int n) => n == 0 ? "" : $". {n} additional formation{(n == 1 ? "" : "s")} further out";

    /// Unsolicited alert to a warbird pilot: none on the ground or in the landing phase, otherwise at most every 10 s when close (8 NM or merged), else every 25 s.
    /// Answers to his own requests do not come through here. ponytail: a held-back alert is dropped, not queued (the group counts as told).
    bool WbHold(Call c, Me me, Telemetry t, IReadOnlyList<Traffic> air, double now)
    {
        if (!Warbirds.Is(me.Type) || !WbAlert.IsMatch(c.Text)) return false;
        if (OnGround(t) || me.Landing) return true;
        bool close = c.Text.Contains("merged") || air.Any(a => a.InAir && a.Coalition != 0 && a.Coalition != me.Coalition && Dist(a.X, a.Z, t.X, t.Z) <= 8 * NM);
        if (now - wbAt < (close ? 10 : 25)) return true;
        wbAt = now;
        return false;
    }

    internal static void WbGciTest(Action<bool, string> check)
    {
        var (mode0, th0, gr0) = (Warbirds.Mode, Airfield.Theatre, Warbirds.Ground);
        try
        {
            Warbirds.Mode = "auto"; Airfield.Theatre = "Normandy";
            var tel = new Telemetry(1500, 1500, 150, 0, 0, 0, 0, 0, 0);   // P-51 at the origin, flying north (x = north)
            var p51 = new Me("Mustang 1-1", tel, "P-51D", 2);
            Traffic Bf(int id, double nm, double alt = 3000, int side = 1) => new(id, "Bf-109K-4", nm * NM, 0, alt, Math.PI, 150, "Red " + id, "", true, side);
            var f = new List<Airfield> { Airfield.Kutaisi() };
            string Say(Me m, List<Traffic> air, string text) => string.Join(" | ", new Ops().OnTranscript("AWACS", text, m, air, f, 0).Select(x => $"{x.Station}: {x.Text}"));
            // coastal radar: a GCI sector on a WWII map for both sides without config, none on the Caucasus
            var (gN, gR) = (GciOf(p51), GciOf(p51 with { Coalition = 1 }));
            Airfield.Theatre = "Caucasus"; var gC = GciOf(p51); Airfield.Theatre = "Normandy";
            check(gN is { Gci: true, RadiusNm: 250 } && gR != null && gC == null && AwacsName(null, p51) == "Fighter Control" && WheelUp(new List<Traffic>(), p51) == (true, false),
                  $"Warbirds 5: Küstenradar auf Normandy für beide Seiten, nicht auf dem Kaukasus -> {gN?.Name} {gR?.Name} {gC?.Name}");
            // 90 m floor: a Bf 109 on the deck is not in the picture, one above is
            var lo = Say(p51, new() { Bf(1, 20, 50) }, "Fighter Control, Mustang 1-1, request picture");
            var hi = Say(p51, new() { Bf(1, 20, 600) }, "Fighter Control, Mustang 1-1, request picture");
            check(lo.Contains("picture clean") && hi.Contains("single group"), $"Warbirds 5: unter 90 m AGL nicht im Bild -> {lo} / {hi}");
            // picture: 2 formations + a third within 45 NM; farther ones counted. F-16 (Caucasus): unchanged
            var far = new List<Traffic> { Bf(1, 10), Bf(2, 20), Bf(3, 50), Bf(4, 60) };
            var near = new List<Traffic> { Bf(1, 10), Bf(2, 20), Bf(3, 30), Bf(4, 60) };
            var pFar = Say(p51, far, "Fighter Control, Mustang 1-1, request picture");
            var pNear = Say(p51, near, "Fighter Control, Mustang 1-1, request picture");
            Airfield.Theatre = "Caucasus";
            var pF16 = Say(new Me("Enfield 1-1", tel, "F-16C", 2), far, "Magic, Enfield 1-1, request picture");   // no GCI on the Caucasus: nobody answers without AWACS
            Gci.Add(2); var pF16g = Say(new Me("Enfield 1-1", tel, "F-16C", 2), far, "Magic, Enfield 1-1, request picture"); Gci.Remove(2);
            Airfield.Theatre = "Normandy";
            check(pFar.Contains("icture, 2 groups") && pFar.EndsWith("2 additional formations further out.") && pNear.Contains("icture, 3 groups") && pNear.EndsWith("1 additional formation further out.")
                  && pF16 == "" && pF16g.Contains("icture, 4 groups") && !pF16g.Contains("additional"), $"Warbirds 5: Bild 2+1 Formationen -> {pFar} / {pNear} / {pF16g}");
            // wording: N bandits, single bandit, formations (Warbirds.Text); the modern wording stays for others
            string W(string s) => Warbirds.Text(s, "AWACS", "Fighter Control", false) ?? "-";
            var (w2, w1, w4) = (W("Mustang one one, Fighter Control, threat, lead group BRAA zero nine zero, 12, 15 thousand, hot, hostile, two contacts, Bf 109K 4."),
                                W("Mustang one one, Fighter Control, bogey, single, fast, high, Fw 190."), W("Mustang one one, Fighter Control, picture, 3 groups. Lead group, hostile, heavy, 4 contacts, Fw 190."));
            check(w2.Contains("hot, two bandits.") && w1.EndsWith("Fighter Control, single bandit.") && w4.Contains("3 formations") && w4.EndsWith("Lead formation, 4 bandits."), $"Warbirds 5: Meldungen kurz -> {w2} | {w1} | {w4}");
            // throttle: 10 s close, 25 s far, nothing for the first alert, requests are answered at any time; no alerts on the ground or in landing
            var thr = new Call("AWACS", "Fighter Control", "Mustang one one, Fighter Control, threat, lead group BRAA zero nine zero, 12, 15 thousand, hot.");
            var farAir = new List<Traffic> { Bf(1, 20) }; var closeAir = new List<Traffic> { Bf(1, 6) };
            var o = new Ops();
            var tc = new[] { o.WbHold(thr, p51, tel, closeAir, 100), o.WbHold(thr, p51, tel, closeAir, 105), o.WbHold(thr, p51, tel, closeAir, 111) };
            var tf = new[] { o.WbHold(thr, p51, tel, farAir, 200), o.WbHold(thr, p51, tel, farAir, 215), o.WbHold(thr, p51, tel, farAir, 226) };
            var tg = new[] { o.WbHold(thr, p51, tel with { Agl = 0 }, closeAir, 300), o.WbHold(thr, p51 with { Landing = true }, tel, closeAir, 400), o.WbHold(thr with { Text = "Mustang one one, Fighter Control, picture clean." }, p51, tel, closeAir, 401) };
            Airfield.Theatre = "Caucasus"; var held16 = new Ops().WbHold(thr, new("Enfield 1-1", tel, "F-16C", 2), tel with { Agl = 0 }, closeAir, 500); Airfield.Theatre = "Normandy";
            var reply = new Ops().OnTranscript("AWACS", "Fighter Control, Mustang 1-1, request picture", p51, closeAir, f, 501);
            check(tc is [false, true, false] && tf is [false, true, false] && tg is [true, true, false] && !held16 && reply.Count == 1,
                  $"Warbirds 5: Drosselung 10/25 s, nichts am Boden, Antworten nie -> {string.Join(",", tc)} {string.Join(",", tf)} {string.Join(",", tg)} {held16} {reply.Count}");
            // ground report: nearest enemy group within 60 NM, direction from the pilot's heading, heading only when it moves
            Warbirds.Ground = new()
            {
                new(1, "tanks", 4, true, 0, -4 * NM, 270), new(1, "flak", 2, false, 70 * NM, 0, 0), new(2, "armor", 3, false, 1 * NM, 0, 0),   // the last one is the pilot's own side
            };
            var rep = Say(p51, new(), "Fighter Control, Mustang 1-1, any ground targets");
            var rd = new Warbirds.Gnd[] { new(1, "convoy", 6, false, 10 * NM, 0, 0), new(1, "ships", 2, false, 0, 20 * NM, 0), new(1, "artillery", 2, false, -15 * NM, 0, 0) }
                .Select(g => { Warbirds.Ground = new() { g }; return Say(p51, new(), "Fighter Control, Mustang 1-1, ground target report"); }).ToList();
            Warbirds.Ground = new() { new(1, "tanks", 4, true, 0, 61 * NM, 90) };
            var none = Say(p51, new(), "Fighter Control, Mustang 1-1, enemy armor");
            var wheel = Wheel.WbAll.First(i => i.Label == "Fighter Control").Sub!.Any(i => i.Label == "Ground Target Report");
            check(rep == $"Fighter Control: Mustang one one, Fighter Control, we have a report of enemy tanks 4 miles to your left, heading {Brg(270)}."
                  && rd[0].EndsWith("an enemy truck convoy 10 miles ahead.") && rd[1].EndsWith("enemy ships 20 miles to your right.") && rd[2].EndsWith("enemy artillery 15 miles behind you.")
                  && none.EndsWith("no ground target reports in your sector.") && wheel, $"Warbirds 5: Bodenlage -> {rep} | {string.Join(" | ", rd)} | {none} | {wheel}");
        }
        finally { (Warbirds.Mode, Airfield.Theatre, Warbirds.Ground) = (mode0, th0, gr0); }
    }
}
