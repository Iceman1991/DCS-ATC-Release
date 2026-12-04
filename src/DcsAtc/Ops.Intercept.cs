using System.Text.RegularExpressions;
using static DcsAtc.Tower;

namespace DcsAtc;

/// A3 (ROADMAP-PLAN part A): tactical control. On request ("request vectors", "vector for intercept", "steer me", under a ground radar also after "commit") the controller
/// (ground radar station, GCI or AWACS) talks one pilot onto a group: lead-collision heading from the group's position and velocity, a call every TacSec until "judy",
/// "tally", merged or "abort". Speech only: nothing in DCS is steered or tasked.
partial class Ops
{
    internal const double TacSec = 12;
    int[]? tac;          // units of the group he is being talked onto; null = no tactical control
    double tacAt;        // last steering call
    string tacSpd = "";  // last speed command (said once)

    static readonly Regex TacRx = new(@"\b(?:request(?:ing)? (?:a |an )?(?:intercept )?vectors?|request(?:ing)? intercept|vectors? (?:for|to) (?:the |an )?(?:intercept|bandits?|bogey|target|group)|steer me)\b");
    /// "request vectors" and friends – not the way home or to the tanker ("request vectors home", "request vectors Kobuleti": a field named after the request; a station name before it does not count).
    static bool TacAsk(string n, IReadOnlyList<Airfield> fields) => TacRx.Match(n) is { Success: true } m && !Has(n, "home", "airfield", "recovery", "divert", "bingo", "pigeons", "tanker", "texaco", "shell", "arco")
        && !fields.Any(f => f.Name.ToLowerInvariant().Split('-', ' ').Any(w => w.Length >= 4 && n[(m.Index + m.Length)..].Contains(w)));

    List<Call> TacStart(Grp g, Telemetry t, Me me, double now)
    {
        if (Abm.Want(side, Flight(me), g.Ids!, Nm(g), g.Count, now, post: false) is { } by) return new() { A($"{Cs(me)}, {awName}, skip it, {Nm(g)} {by} targeted.") };
        Told(new[] { g }, t, now, true); committed.UnionWith(g.Ids!); mine.UnionWith(g.Ids!);   // like "targeting": no threat calls on it
        (tac, tacAt, tacSpd, ask, dirAt) = (g.Ids, now, "", null, now);
        return new() { A(TacText(g, t, me, true)) };
    }

    /// Readback of a steering call ("right 047", "climbing angels 25", "buster"): nothing but those words besides the call signs -> no reply, no "say again".
    bool TacReadback(string n, Me me) => Regex.IsMatch(Blank(n, me.Callsign).Replace(awName.ToLowerInvariant(), " ").Trim(),
        @"^(?:(?:come|coming|left|right|steady|heading|vector|climb|climbing|descend|descending|angels|cherubs|buster|gate|reduce|reducing|speed|looking|copy|roger|wilco|\d+)\b\s*)+$");

    /// Pilot's "abort": steering ends, the group is free again (threat calls on it resume).
    void TacAbort(Me me) { mine.ExceptWith(tac!); committed.ExceptWith(tac!); tac = null; Abm.Release(side, Flight(me)); }

    /// Every tick of a checked-in pilot: merged ends it, otherwise the next steering call after TacSec. Group not on the scope or no radar contact with the pilot: silent.
    Call? TacTick(List<Grp> groups, Me me, Telemetry t, double now)
    {
        if (tac == null || stBlind || groups.FirstOrDefault(g => g.Ids!.Any(tac.Contains)) is not { } g) return null;
        tac = g.Ids;
        if (Dist(t.X, t.Z, g.Lead.X, g.Lead.Z) < 3 * NM)
        {
            tac = null;
            if (g.Ids!.Any(id => now - mergeTold.GetValueOrDefault(id, -1e9) < 180)) return null;
            foreach (var id in g.Ids!) mergeTold[id] = now;
            return A($"{Cs(me)}, {awName}, {(Stored(g) is { } s ? s + " " : "")}merged.");
        }
        if (now - tacAt < TacSec) return null;
        tacAt = dirAt = now;   // dirAt: his "left zero six zero" gets no "say again" (LD14)
        Told(new[] { g }, t, now);
        return A(TacText(g, t, me, false));
    }

    /// First call: "vector X for intercept, group bearing, range, altitude, aspect"; then turn, clock position and altitude/speed; inside 10 NM "judy?", inside 5 NM "call tally".
    /// ponytail: heading to heading, no wind correction and the pilot's current TAS as intercept speed; the next call corrects it
    string TacText(Grp g, Telemetry t, Me me, bool first)
    {
        var a = g.Lead;
        double brg = Bearing(t.X, t.Z, a.X, a.Z), d = Dist(t.X, t.Z, a.X, a.Z), s = Tas(t);
        double px = a.X - t.X, pz = a.Z - t.Z, vx = a.Speed * Math.Cos(a.Hdg), vz = a.Speed * Math.Sin(a.Hdg), tt = CutTime(px, pz, vx, vz, s);
        double want = Bearing(0, 0, px + vx * tt, pz + vz * tt);   // lead collision; no solution (faster, going away): at it
        double turn = ((want - t.Hdg * 180 / Math.PI) % 360 + 540) % 360 - 180, up = (a.AltMsl - t.AltMsl) / Ft;
        bool alt = !NoAlt.Contains(a.Id);
        var spd = d > 5 * NM && tt <= 0 ? "gate" : d > 15 * NM && s < a.Speed + 25 ? "buster" : d <= 5 * NM && s > a.Speed + 75 && HdgDiff(a.Hdg * 180 / Math.PI, brg) < 60 ? "reduce speed" : "";
        var sp = spd == "" || spd == tacSpd ? "" : ", " + spd;
        tacSpd = spd;
        var head = $"{Cs(me)}, {awName}";
        if (first) return $"{head}, vector {Brg(want)} for intercept, {Nm(g)} bearing {Brg(brg)}, {Miles(d)}, {AltSay(a)}, {Aspect(t, a)}{sp}.";
        var steer = Math.Abs(turn) > 5 ? $"come {(turn > 0 ? "right" : "left")} {Brg(want)}" : $"steady {Brg(want)}";
        var tgt = $"target {OClock(t, a.X, a.Z)} o'clock, {MilesTxt(d)}";
        var rel = !alt ? "" : Math.Abs(up) < 1000 ? ", level" : $", {(Math.Abs(up) < 3000 ? "slightly " : "")}{(up > 0 ? "high" : "low")}";
        if (d <= 5 * NM) return $"{head}, {tgt}{rel}{sp}, call tally.";
        if (d <= 10 * NM) return $"{head}, {steer}, {tgt}{rel}{sp}, judy?";
        return $"{head}, {steer}, {tgt}, {Aspect(t, a)}{(alt && Math.Abs(up) > 2000 ? $", {(up > 0 ? "climb" : "descend")} {Angels(a.AltMsl)}" : "")}{sp}.";
    }

    /// Time until a pursuer with speed s, flying straight, meets a target at offset (px, pz) with velocity (vx, vz); 0 = no cut-off possible. At most 1 h.
    static double CutTime(double px, double pz, double vx, double vz, double s)
    {
        double qa = vx * vx + vz * vz - s * s, qb = 2 * (px * vx + pz * vz), qc = px * px + pz * pz;
        if (Math.Abs(qa) < 1e-6) return qb < 0 ? Math.Min(-qc / qb, 3600) : 0;
        if (qb * qb - 4 * qa * qc is not (var disc and >= 0)) return 0;
        var r = new[] { (-qb - Math.Sqrt(disc)) / (2 * qa), (-qb + Math.Sqrt(disc)) / (2 * qa) }.Where(x => x > 0).ToList();
        return r.Count > 0 ? Math.Min(r.Min(), 3600) : 0;
    }

    internal static void InterceptTest(Action<bool, string> check)
    {
        var (gci0, st0, det0, na0, id0, mv0) = (Gci, Stations, Detected, NoAlt, IdSec, MagVar);
        void Fresh() { Abm.Reset(); labels.Clear(); scope.Clear(); firstSeen.Clear(); net.Clear(); killed.Clear(); hostileAct.Clear(); }
        try
        {
            (Gci, Stations, Detected, NoAlt, IdSec, MagVar) = (new() { 2 }, new(), new(), new(), 0, 6);
            var f = new List<Airfield> { Airfield.Kutaisi() };
            var tel = new Telemetry(6096, 6096, 250 / 1.4, 0, 0, 0, 0, 0, 0);   // 20000 ft, TAS 250 m/s, heading north
            Me Pl(Telemetry t) => new("Enfield 1-1", t, "F-16C", 2);
            Traffic Mig(double x, double z, double deg, double v = 200, double alt = 6096) => new(77, "MiG-21Bis", x, z, alt, deg * Math.PI / 180, v, "Red 77", "", true, 1);
            string Say(Ops o, string s, Telemetry t, params Traffic[] air) => string.Join(" | ", o.OnTranscript("AWACS", "Magic, Enfield 1-1, " + s, Pl(t), air, f, 0).Select(c => c.Text));
            List<string> Run(Ops o, Telemetry t, Traffic[] air, int from, int to) => Enumerable.Range(from, to - from + 1).SelectMany(s => o.Tick(Pl(t), air, s)).Select(c => c.Text).ToList();
            // spoken magnetic heading after "vector … for intercept" / "come left|right" / "steady" -> degrees, -1 = none
            double Heading(string s)
            {
                var m = Regex.Match(s, @"\b(?:vector|come left|come right|steady) ((?:(?:zero|one|two|three|four|five|six|seven|eight|niner)(?: |\b)){3})");
                return m.Success ? int.Parse(string.Concat(m.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => Array.IndexOf(DigitWords, w)))) : -1;
            }

            // lead collision: target 40 NM north going east, 200 m/s against 250 -> asin(0.8) = 53.1 true; target 45 degrees right going south -> 45 + asin(200 sin 135 / 250) = 79.4 true
            var cross = Mig(40 * NM, 0, 90);
            Fresh(); var r1 = Say(new Ops(), "request vectors", tel, cross);
            Fresh(); var r2 = Say(new Ops(), "vector for intercept", tel, Mig(21.2 * NM, 21.2 * NM, 180));
            check(r1.Contains("for intercept") && Math.Abs(Heading(r1) - (53.1 - 6)) <= 3 && r2.Contains("for intercept") && Math.Abs(Heading(r2) - (79.4 - 6)) <= 3,
                  $"A3a Vorhaltekurs ±3 Grad: {r1} / {r2}");
            // a call every 12 s: turn, clock position, nothing in between
            Fresh(); var o = new Ops(); Say(o, "steer me", tel, cross);
            var quiet = Run(o, tel, new[] { cross }, 1, 11);
            var calls = Run(o, tel, new[] { cross }, 12, 36);
            check(quiet.Count == 0 && calls.Count == 3 && calls.All(c => c.Contains("come right ") && c.Contains("target 12 o'clock, 40 miles")), $"A3a alle 12 s: {quiet.Count} / {string.Join(" | ", calls)}");
            // ends: judy (silent), tally, abort; a readback gets no "say again"
            var back = Say(o, "right zero four seven", tel, cross);
            var judy = Say(o, "judy", tel, cross); var aj = Run(o, tel, new[] { cross }, 37, 90);
            Fresh(); var o2 = new Ops(); Say(o2, "request vectors", tel, cross); var tally = Say(o2, "tally", tel, cross); var at = Run(o2, tel, new[] { cross }, 1, 60);
            Fresh(); var o3 = new Ops(); Say(o3, "request vectors", tel, cross); var ab = Say(o3, "abort", tel, cross); var aa = Run(o3, tel, new[] { cross }, 1, 11);
            check(back == "" && judy == "" && !aj.Any(c => c.Contains("o'clock") || c.Contains("steady")) && tally.Contains("copies") && at.Count == 0 && ab == "Enfield one one, Magic, copy, intercept cancelled." && !aa.Any(c => c.Contains("o'clock")),
                  $"A3a Ende judy/tally/abort: '{back}' '{judy}' {string.Join("|", aj)} / {tally} {string.Join("|", at)} / {ab} {string.Join("|", aa)}");
            // flown as told (own aircraft takes the spoken heading at once): the geometry ends in "merged", with "judy?" and "call tally" before
            Fresh(); var o4 = new Ops(); double x = 0, z = 0, hd = (Heading(Say(o4, "request vectors", tel, Mig(40 * NM, -10 * NM, 90))) + 6) * Math.PI / 180;
            var flown = new List<string>();
            for (int s = 1; s <= 400 && !flown.Any(c => c.Contains("merged")); s++)
            {
                x += 250 * Math.Cos(hd); z += 250 * Math.Sin(hd);
                foreach (var c in o4.Tick(Pl(tel with { X = x, Z = z, Hdg = hd }), new[] { Mig(40 * NM, -10 * NM + 200 * s, 90) }, s))
                { flown.Add(c.Text); if (Heading(c.Text) is >= 0 and var h) hd = (h + 6) * Math.PI / 180; }
            }
            var after = Run(o4, tel with { X = x, Z = z }, new[] { Mig(x, z, 90) }, 401, 440);
            check(flown.Count(c => c.Contains("merged")) == 1 && flown.Any(c => c.EndsWith("judy?")) && flown.Any(c => c.EndsWith("call tally.")) && after.Count == 0, $"A3a nach Ansage geflogen -> merged: {string.Join(" | ", flown)} / {string.Join(" | ", after)}");
            // no enemy, or the way home asked: the home heading as before; a station named like a field does not count
            Fresh(); var home0 = Say(new Ops(), "request vectors", tel);
            Fresh(); var home1 = Say(new Ops(), "request vectors home", tel, cross);
            Fresh(); var home2 = Say(new Ops(), "request vectors Kutaisi", tel, cross);
            Fresh(); var radar = string.Join(" ", new Ops().OnTranscript("AWACS", "Kutaisi Radar, Enfield 1-1, request vectors", Pl(tel), new[] { cross }, f, 0).Select(c => c.Text));
            check(new[] { home0, home1, home2 }.All(h => h.Contains("Kutaisi bears ")) && radar.Contains("for intercept"), $"A3a Heimatkurs bleibt: {home0} / {home1} / {home2} / {radar}");
            // "committing": under the ground radar he is talked onto it, an AWACS answers with BRAA as before
            Fresh(); var cg = Say(new Ops(), "committing", tel, cross);
            Fresh(); var ca = Say(new Ops(), "committing", tel, cross, new Traffic(5, "E-3A", -50 * NM, 0, 9000, 0, 200, "Magic", "", true, 2));
            check(cg.Contains("for intercept") && ca.Contains("BRAA") && !ca.Contains("for intercept"), $"A3a commit: GCI führt, AWACS wie bisher: {cg} / {ca}");
        }
        finally { (Gci, Stations, Detected, NoAlt, IdSec, MagVar) = (gci0, st0, det0, na0, id0, mv0); Fresh(); }
    }
}
