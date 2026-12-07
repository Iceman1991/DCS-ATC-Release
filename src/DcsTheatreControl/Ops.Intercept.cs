using System.Text.RegularExpressions;
using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// A3 (ROADMAP-PLAN part A): tactical control. On request ("request vectors", "vector for intercept", "steer me", under a ground radar also after "commit") the controller
/// (ground radar station, GCI or AWACS) talks one pilot onto a group: lead-collision heading from the group's position and velocity, a call every TacSec until "judy",
/// "tally", merged or "abort". Speech only: nothing in DCS is steered or tasked.
partial class Ops
{
    internal const double TacSec = 12;
    int[]? tac;          // units of the group he is being talked onto; null = no tactical control
    double tacAt;        // last steering call
    string tacSpd = "";  // last speed command (said once)
    bool stern;          // A3b: stern conversion instead of the collision course
    int sternLeg, sternSide;   // leg 0 offset (to the side, up to its 3-9 line), 1 turn in behind it, 2 in its rear 60° cone; side of its track he is on (+1 right)
    static readonly Regex SternRx = new(@"\b(?:stern(?: conversion| attack| intercept)?|guns attack)\b");
    bool tacTanks;       // A3c: "drop tanks" said (Soviet style, once)

    /// A3c, config "GciStyle": "nato", "soviet" or "auto" (Soviet for a red player in a MiG / Su without datalink). A warbird pilot always gets the short 1944 form.
    public static string GciStyle = "auto";
    static readonly Regex NoLink = new(@"^(?:MiG-(?:15|17|19|21|23|25)|Su-(?:7|17|22|24|25))", RegexOptions.IgnoreCase);
    static bool Soviet(Me me) => !Warbirds.Is(me.Type) && GciStyle.ToLowerInvariant() switch { "soviet" => true, "nato" => false, _ => me.Coalition == 1 && NoLink.IsMatch(me.Type) };
    // Soviet style, in English: metres to 100, kilometres, target from the nose, assigned speed as indicated km/h (target's true speed + 180 km/h, 600-1200)
    static int Metres(double m) => (int)Math.Round(m / 100) * 100;
    static int SovSpeed(Traffic a) => (int)Math.Clamp(Math.Round(Math.Max(a.Speed + 50, 250) / (1 + 0.02 * a.AltMsl / Ft / 1000) * 3.6 / 50) * 50, 600, 1200);
    static double OffNose(Telemetry t, double x, double z) => ((Bearing(t.X, t.Z, x, z) - t.Hdg * 180 / Math.PI) % 360 + 540) % 360 - 180;
    static string SovTarget(Traffic a, Telemetry t)
    {
        double r = OffNose(t, a.X, a.Z), up = a.AltMsl - t.AltMsl;
        var dir = Math.Abs(r) <= 15 ? "ahead" : Math.Abs(r) >= 150 ? "behind" : $"{(r > 0 ? "right" : "left")} {Math.Round(Math.Abs(r) / 10) * 10:0} degrees";
        return $"target {dir} {Math.Max(1, Math.Round(Dist(t.X, t.Z, a.X, a.Z) / 1000)):0} kilometers" + (NoAlt.Contains(a.Id) ? "" : Math.Abs(up) < 300 ? ", same altitude" : $", {(up > 0 ? "higher" : "lower")} {Metres(Math.Abs(up))}");
    }
    /// Soviet style inside 8 km with the target ahead: weapons only on a hostile.
    static string SovShot(Grp g, Telemetry t, Me me) => Dist(t.X, t.Z, g.Lead.X, g.Lead.Z) > 8000 || Math.Abs(OffNose(t, g.Lead.X, g.Lead.Z)) > 30 ? "" : Held(me, t, g.Lead) ? ", weapons hold" : g.Hostile ? ", launch authorised" : ", identify target";
    // Warbirds: digits as one word ("two-seven-zero"), bandits by the clock, above / below
    static string Hy(string digits) => digits.Replace(' ', '-');
    static string WbAngels(double altM) => Hy(Digits(Math.Max(1, (int)Math.Round(altM / Ft / 1000)).ToString()));
    static string WbTarget(Traffic a, Telemetry t) => (a.AltMsl - t.AltMsl) / Ft is var up
        ? $"bandits {OClock(t, a.X, a.Z)} o'clock, {MilesTxt(Dist(t.X, t.Z, a.X, a.Z))}{(NoAlt.Contains(a.Id) ? "" : Math.Abs(up) < 1000 ? ", level" : up > 0 ? ", above" : ", below")}" : "";

    string TacDone(Grp g, Telemetry t, Me me) => $"{Cs(me)}, {awName}, " + (Soviet(me) ? SovTarget(g.Lead, t) + SovShot(g, t, me)
        : Warbirds.Is(me.Type) ? $"{WbTarget(g.Lead, t)}, call tally ho" : $"{TacTarget(g.Lead, t)}{TacRel(g.Lead, t)}, call tally") + ".";

    /// Leg of the stern conversion from his position in the group's frame (cone entered at 25°, left at 30°).
    void SternStep(Traffic a, Telemetry t)
    {
        double ux = Math.Cos(a.Hdg), uz = Math.Sin(a.Hdg), along = (t.X - a.X) * ux + (t.Z - a.Z) * uz;
        double tail = HdgDiff(Bearing(a.X, a.Z, t.X, t.Z), a.Hdg * 180 / Math.PI + 180);
        sternLeg = tail <= 25 || sternLeg == 2 && tail <= 30 ? 2 : sternLeg == 0 && along > NM ? 0 : 1;
    }

    static readonly Regex TacRx = new(@"\b(?:request(?:ing)? (?:a |an )?(?:intercept )?vectors?|request(?:ing)? intercept|vectors? (?:for|to) (?:the |an )?(?:intercept|bandits?|bogey|target|group)|steer me)\b");
    /// "request vectors" and friends – not the way home or to the tanker ("request vectors home", "request vectors Kobuleti": a field named after the request; a station name before it does not count).
    static bool TacAsk(string n, IReadOnlyList<Airfield> fields) => TacRx.Match(n) is { Success: true } m && !Has(n, "home", "airfield", "recovery", "divert", "bingo", "pigeons", "tanker", "texaco", "shell", "arco")
        && !fields.Any(f => f.Name.ToLowerInvariant().Split('-', ' ').Any(w => w.Length >= 4 && n[(m.Index + m.Length)..].Contains(w)));

    double tacFrom, tacSeen;   // A3d: start of the tactical control / last time the group was on the scope
    int tacCalls;              // steering calls (debriefing)
    public bool TacOn => tac != null;   // radio wheel: judy / tally / abort only then
    const double TacFuel = 0.2;         // A3d: internal fuel below this share: no intercept

    List<Call> TacStart(Grp g, Telemetry t, Me me, double now, bool conversion = false, bool identify = false)
    {
        if (me.Fuel is >= 0 and < TacFuel) return new() { A($"{Cs(me)}, {awName}, negative, bingo for intercept, RTB.") };
        if (Abm.Want(side, Flight(me), g.Ids!, Nm(g), g.Count, now, post: false) is { } by) return new() { A($"{Cs(me)}, {awName}, skip it, {Nm(g)} {by} targeted.") };
        Told(new[] { g }, t, now, true); committed.UnionWith(g.Ids!); mine.UnionWith(g.Ids!);   // like "targeting": no threat calls on it
        if (tac == null) (tacFrom, tacCalls) = (now, 0);
        tacCalls++; tacSeen = now;
        (tac, tacAt, tacSpd, ask, dirAt) = (g.Ids, now, "", null, now);
        tacVid = identify;
        (stern, sternLeg, sternSide, tacTanks) = (conversion, 0, (t.Z - g.Lead.Z) * Math.Cos(g.Lead.Hdg) - (t.X - g.Lead.X) * Math.Sin(g.Lead.Hdg) >= 0 ? 1 : -1, false);
        if (stern) SternStep(g.Lead, t);
        return new() { A(TacText(g, t, me, true)) };
    }

    /// Readback of a steering call ("right 047", "climbing angels 25", "buster"): nothing but those words besides the call signs -> no reply, no "say again".
    bool TacReadback(string n, Me me) => Regex.IsMatch(Blank(n, me.Callsign).Replace(awName.ToLowerInvariant(), " ").Trim(),
        @"^(?:(?:come|coming|turn|turning|left|right|steady|steer|hold|heading|vector|climb|climbing|descend|descending|angels|cherubs|altitude|buster|gate|afterburner|increase|reduce|reducing|speed|drop|dropping|tanks|converting|looking|copy|roger|wilco|\d+)\b[\s-]*)+$");

    /// A3d: the end of a tactical control, with a debriefing line (time, duration, calls, how it ended).
    void TacEnd(string de, string en, double now)
    {
        if (tac == null) return;
        tac = null;
        var clk = Carrier.Clock >= 0 ? " " + TimeSpan.FromSeconds((int)(Carrier.Clock - (now - tacFrom)) % 86400).ToString(@"hh\:mm\:ss") : "";
        var s = (int)Math.Round(now - tacFrom);
        Debrief.Add(L($"Abfangführung{clk}: {s} s, {tacCalls} Ansagen, {de}", $"Intercept{clk}: {s} s, {tacCalls} calls, {en}"));
    }

    /// Broken off before the end: the group is free again (threat calls on it resume).
    void TacAbort(Me me, string de, string en, double now) { mine.ExceptWith(tac!); committed.ExceptWith(tac!); TacEnd(de, en, now); Abm.Release(side, Flight(me)); }

    /// The pilot's own words that end it: he has the target, or he has to leave.
    static readonly Regex TacOver = new(@"\b(?:judy|tally|merged|fox|pitbull|splash|kill|defensive|defending|unable|rtb|winchester|bingo|mayday|pan pan)");

    /// Every tick of a checked-in pilot: breaks off (fuel, target destroyed or off the scope for FadeSec), ends at merged, otherwise the next steering call after TacSec.
    /// No radar contact with the pilot himself: silent.
    Call? TacTick(List<Grp> groups, Me me, Telemetry t, double now)
    {
        if (tac == null || stBlind) return null;
        Call Off(string de, string en, string say) { TacAbort(me, de, en, now); return A($"{Cs(me)}, {awName}, {say}."); }
        if (me.Fuel is >= 0 and < TacFuel) return Off("Abbruch wegen Sprit", "aborted, fuel", "abort, bingo for intercept, RTB");
        if (tac.All(killed.ContainsKey)) return Off("Ziel abgeschossen", "target destroyed", "target destroyed, intercept complete");
        if (groups.FirstOrDefault(g => g.Ids!.Any(tac.Contains)) is not { } g) return now - tacSeen < FadeSec ? null : Off("Ziel verloren", "target lost", "abort intercept, target lost");
        (tac, tacSeen) = (g.Ids, now);
        if (SamOnPath(me, t, g.Lead) is { } sz)   // A5b
        {
            var away = Bearing(sz.X, sz.Z, t.X, t.Z);
            samTold.Add(sz.Group);
            return Off("Abbruch vor eigener SAM-Zone", "aborted, friendly SAM zone", $"abort, abort, friendly SAM zone, out {(((away - t.Hdg * 180 / Math.PI) % 360 + 360) % 360 <= 180 ? "right" : "left")} {Brg(away)}");
        }
        double d = Dist(t.X, t.Z, g.Lead.X, g.Lead.Z);
        int leg = sternLeg;
        if (stern) SternStep(g.Lead, t);
        bool done = stern && sternLeg == 2 && d < 3 * NM, turnIn = stern && leg == 0 && sternLeg == 1;
        if ((done || d < (stern ? 1 : 3) * NM) && Math.Abs(g.Lead.AltMsl - t.AltMsl) < 5000 * Ft)   // F7 (review no. 12): like the AWACS "merged" (R118), not 10,000 ft apart
        {
            TacEnd(done ? "im Heck des Ziels" : "merged", done ? "on the target's tail" : "merged", now);
            if (g.Ids!.Any(id => now - mergeTold.GetValueOrDefault(id, -1e9) < 180)) return null;
            foreach (var id in g.Ids!) mergeTold[id] = now;
            return A(tacVid ? $"{Cs(me)}, {awName}, merged, report type." : done ? TacDone(g, t, me) : $"{Cs(me)}, {awName}, {(Stored(g) is { } s ? s + " " : "")}merged.");
        }
        if (!turnIn && now - tacAt < TacSec) return null;   // the turn behind it is called at once
        tacAt = dirAt = now; tacCalls++;   // dirAt: his "left zero six zero" gets no "say again" (LD14)
        Told(new[] { g }, t, now);
        return A(TacText(g, t, me, false, turnIn));
    }

    static string TacTarget(Traffic a, Telemetry t) => $"target {OClock(t, a.X, a.Z)} o'clock, {MilesTxt(Dist(t.X, t.Z, a.X, a.Z))}";
    static string TacRel(Traffic a, Telemetry t) => (a.AltMsl - t.AltMsl) / Ft is var up && NoAlt.Contains(a.Id) ? ""
        : Math.Abs(up) < 1000 ? ", level" : $", {(Math.Abs(up) < 3000 ? "slightly " : "")}{(up > 0 ? "high" : "low")}";

    /// First call: "vector X for intercept, group bearing, range, altitude, aspect"; then turn, clock position and altitude/speed; inside 10 NM "judy?", inside 5 NM "call tally".
    /// Stern conversion: the same, but the heading leads to a point that moves with the group (5 NM abeam, then 2 NM behind), the turn behind it is "turn left/right X, converting".
    /// ponytail: heading to heading, no wind correction and the pilot's current TAS as intercept speed; the next call corrects it
    string TacText(Grp g, Telemetry t, Me me, bool first, bool turnIn = false)
    {
        var a = g.Lead;
        double brg = Bearing(t.X, t.Z, a.X, a.Z), d = Dist(t.X, t.Z, a.X, a.Z), s = Tas(t), ux = Math.Cos(a.Hdg), uz = Math.Sin(a.Hdg);
        double back = stern && sternLeg == 1 ? 2 * NM : 0, off = stern && sternLeg == 0 ? sternSide * 5 * NM : 0;
        double px = a.X - back * ux - off * uz - t.X, pz = a.Z - back * uz + off * ux - t.Z, vx = a.Speed * ux, vz = a.Speed * uz, tt = CutTime(px, pz, vx, vz, s);
        double want = Bearing(0, 0, px + vx * tt, pz + vz * tt);   // lead collision; no solution (faster, going away): at it
        double turn = ((want - t.Hdg * 180 / Math.PI) % 360 + 540) % 360 - 180, up = (a.AltMsl - t.AltMsl) / Ft;
        var spd = d > 5 * NM && tt <= 0 ? "gate" : d > 15 * NM && s < a.Speed + 25 ? "buster" : d <= 5 * NM && s > a.Speed + 75 && HdgDiff(a.Hdg * 180 / Math.PI, brg) < 60 ? "reduce speed" : "";
        var sp = spd == "" || spd == tacSpd ? "" : ", " + spd;
        tacSpd = spd;
        var head = $"{Cs(me)}, {awName}{(first && tacVid ? ", intercept and identify, report type" : "")}";
        var way = turnIn ? (sternSide > 0 ? "right" : "left") : Math.Abs(turn) > 5 ? (turn > 0 ? "right" : "left") : "";
        if (Soviet(me))
        {
            var high = !NoAlt.Contains(a.Id);
            sp = sp switch { ", gate" => ", afterburner", ", buster" => ", increase speed", _ => sp };
            if (first) return $"{head}, {(stern ? "rear attack, " : "")}heading {Brg(want)}{(high ? $", altitude {Metres(a.AltMsl)}" : "")}, speed {SovSpeed(a)}, {SovTarget(a, t)}{sp}.";
            var tanks = d <= 25000 && !tacTanks ? ", drop tanks" : ""; tacTanks |= tanks != "";
            var level = high && Math.Abs(a.AltMsl - t.AltMsl) > 600 && d > 20000 ? $", {(a.AltMsl > t.AltMsl ? "climb" : "descend")} {Metres(a.AltMsl)}" : "";
            return $"{head}, {(way == "" ? "hold" : $"turn {way}")} heading {Brg(want)}, {SovTarget(a, t)}{level}{sp}{tanks}{(stern && sternLeg < 2 ? "" : SovShot(g, t, me))}.";
        }
        if (Warbirds.Is(me.Type))
        {
            sp = sp == ", reduce speed" ? ", throttle back" : sp;
            if (first) return $"{head}, vector {Hy(Brg(want))}{(NoAlt.Contains(a.Id) ? "" : $", angels {WbAngels(a.AltMsl)}")}, bandits {MilesTxt(d)}{sp}.";
            var ang = !NoAlt.Contains(a.Id) && Math.Abs(up) > 2000 && d > 5 * NM ? $", angels {WbAngels(a.AltMsl)}" : "";
            return $"{head}, {(way == "" ? "steer" : $"turn {way}")} {Hy(Brg(want))}, {WbTarget(a, t)}{ang}{sp}{(d <= 5 * NM && (!stern || sternLeg == 2) ? ", call tally ho" : "")}.";
        }
        if (first) return $"{head}, vector {Brg(want)} for {(stern ? "stern conversion" : "intercept")}, {Nm(g)} bearing {Brg(brg)}, {Miles(d)}, {AltSay(a)}, {Aspect(t, a)}{sp}.";
        if (turnIn) return $"{head}, turn {(sternSide > 0 ? "right" : "left")} {Brg(want)}, converting, {TacTarget(a, t)}{sp}.";
        var steer = Math.Abs(turn) > 5 ? $"come {(turn > 0 ? "right" : "left")} {Brg(want)}" : $"steady {Brg(want)}";
        var climb = !NoAlt.Contains(a.Id) && Math.Abs(up) > 2000 ? $", {(up > 0 ? "climb" : "descend")} {Angels(a.AltMsl)}" : "";
        if (stern) return $"{head}, {steer}, {TacTarget(a, t)}{(d <= 10 * NM ? TacRel(a, t) : climb)}{sp}{(sternLeg == 2 && d <= 5 * NM ? ", judy?" : ".")}";
        if (d <= 5 * NM) return $"{head}, {TacTarget(a, t)}{TacRel(a, t)}{sp}, call tally.";
        if (d <= 10 * NM) return $"{head}, {steer}, {TacTarget(a, t)}{TacRel(a, t)}{sp}, judy?";
        return $"{head}, {steer}, {TacTarget(a, t)}, {Aspect(t, a)}{climb}{sp}.";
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
        var (gci0, st0, det0, na0, id0, mv0, sty0, wm0, fade0) = (Gci, Stations, Detected, NoAlt, IdSec, MagVar, GciStyle, Warbirds.Mode, FadeSec);
        void Fresh() { Abm.Reset(); labels.Clear(); scope.Clear(); firstSeen.Clear(); net.Clear(); killed.Clear(); hostileAct.Clear(); cleanAt.Clear(); }
        try
        {
            (Gci, Stations, Detected, NoAlt, IdSec, MagVar, GciStyle, Warbirds.Mode, FadeSec) = (new() { 1, 2 }, new(), new(), new(), 0, 6, "auto", "auto", 30);
            var f = new List<Airfield> { Airfield.Kutaisi() };
            var tel = new Telemetry(6096, 6096, 250 / 1.4, 0, 0, 0, 0, 0, 0);   // 20000 ft, TAS 250 m/s, heading north
            Me Pl(Telemetry t) => new("Enfield 1-1", t, "F-16C", 2);
            Traffic Mig(double x, double z, double deg, double v = 200, double alt = 6096) => new(77, "MiG-21Bis", x, z, alt, deg * Math.PI / 180, v, "Red 77", "", true, 1);
            string Say(Ops o, string s, Telemetry t, params Traffic[] air) => string.Join(" | ", o.OnTranscript("AWACS", "Magic, Enfield 1-1, " + s, Pl(t), air, f, 0).Select(c => c.Text));
            List<string> Run(Ops o, Telemetry t, Traffic[] air, int from, int to) => Enumerable.Range(from, to - from + 1).SelectMany(s => o.Tick(Pl(t), air, s)).Select(c => c.Text).ToList();
            // spoken magnetic heading after "vector … for …" / "come left|right" / "turn left|right" / "steady" -> degrees, -1 = none
            double Heading(string s)
            {
                var m = Regex.Match(s, @"\b(?:vector|come left|come right|turn left|turn right|steady|heading) ((?:(?:zero|one|two|three|four|five|six|seven|eight|niner)(?: |\b)){3})");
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
            // F7 (review no. 12): tactical control called "merged" inside 1-3 NM without looking at the altitude (the AWACS "merged" call checks 5000 ft, R118)
            Fresh(); var o12 = new Ops(); Say(o12, "request vectors", tel, cross);
            var hi12 = Run(o12, tel, new[] { Mig(1 * NM, 0, 90, 200, 6096 + 10000 * Ft) }, 1, 30);
            var lo12 = Run(o12, tel, new[] { Mig(1 * NM, 0, 90, 200, 6096 + 3000 * Ft) }, 31, 32);
            check(!hi12.Any(c => c.Contains("merged")) && lo12.Count(c => c.Contains("merged")) == 1, $"F7 A3 merged nur unter 5000 ft Höhenunterschied: {string.Join(" | ", hi12)} / {string.Join(" | ", lo12)}");
            // A3b stern conversion, flown with a 6 deg/s turn (about 3 g): ends inside 3 NM in the rear 60 degree cone of the target; TAS 280 m/s against 180
            var fast = tel with { Ias = 200 };
            (bool Ok, string Say) Stern(string ask, double tx, double tz, double tdeg, double own = 0)
            {
                Fresh(); var os = new Ops(); double ox = 0, oz = 0, h = own, want, dir = 0, th = tdeg * Math.PI / 180;
                Traffic At(int s) => Mig(tx + 180 * Math.Cos(th) * s, tz + 180 * Math.Sin(th) * s, tdeg, 180);
                var said = new List<string> { Say(os, ask, fast, At(0)) };
                want = Heading(said[0]) + 6;
                for (int s = 1; s <= 900; s++)
                {
                    double turn = ((want - h) % 360 + 540) % 360 - 180;
                    if (dir != 0 && Math.Abs(turn) > 6) turn = dir * (((want - h) * dir % 360 + 360) % 360); else dir = 0;
                    h += Math.Clamp(turn, -6, 6); ox += 280 * Math.Cos(h * Math.PI / 180); oz += 280 * Math.Sin(h * Math.PI / 180);
                    foreach (var c in os.Tick(Pl(fast with { X = ox, Z = oz, Hdg = h * Math.PI / 180 }), new[] { At(s) }, s))
                    {
                        said.Add(c.Text);
                        if (Heading(c.Text) is >= 0 and var nh) { want = nh + 6; dir = c.Text.Contains("turn right") ? 1 : c.Text.Contains("turn left") ? -1 : 0; }
                        if (c.Text.Contains("call tally"))
                        {
                            var a = At(s); double nm = Dist(ox, oz, a.X, a.Z) / NM, tail = HdgDiff(Bearing(a.X, a.Z, ox, oz), tdeg + 180);
                            return (said[0].Contains("for stern conversion") && nm < 3 && tail <= 30 && !said.Any(x => x.Contains("merged")), $"{nm:0.0} NM, {tail:0} Grad vom Heck: {string.Join(" | ", said)}");
                        }
                    }
                }
                return (false, $"nicht angekommen: {string.Join(" | ", said)}");
            }
            var headOn = Stern("request stern conversion", 40 * NM, 0, 180);
            var oblique = Stern("request guns attack", 30 * NM, -12 * NM, 140);
            var chase = Stern("request stern conversion", 12 * NM, 4 * NM, 0);
            Fresh(); var noTgt = Say(new Ops(), "request stern conversion", tel);
            check(headOn.Ok && headOn.Say.Contains("converting"), $"A3b Stern von vorn: {headOn.Say}");
            check(oblique.Ok && chase.Ok && noTgt == "Enfield one one, Magic, clean.", $"A3b Stern schräg / von hinten / ohne Ziel: {oblique.Say} // {chase.Say} // {noTgt}");
            // A3c styles: Soviet for a red MiG-21 (metres, km/h, kilometres), NATO for blue, for a Su-27 and with GciStyle "nato"; "soviet" for everyone
            string Style(string type, int side, string style, Telemetry t, Traffic a, string ask = "request vectors")
            {
                Fresh(); GciStyle = style;
                var me = new Me("Enfield 1-1", t, type, side);
                var os = new Ops();
                var s = os.OnTranscript("AWACS", "Moscow, Enfield 1-1, " + ask, me, new[] { a }, f, 0).Select(c => c.Text).ToList();
                s.AddRange(os.Tick(me, new[] { a }, 13).Concat(os.Tick(me, new[] { a }, 26)).Select(c => c.Text));
                GciStyle = "auto";
                return string.Join(" | ", s);
            }
            Traffic Viper(double x, double z, double deg) => new(88, "F-16C_50", x, z, 6096, deg * Math.PI / 180, 200, "Blue 88", "", true, 2);
            var sov = Style("MiG-21Bis", 1, "auto", tel, Viper(40 * NM, 0, 90));
            check(Heading(sov) is >= 44 and <= 50 && sov.Contains("heading zero four seven, altitude 6100, speed 650, target ahead 74 kilometers, same altitude.") && sov.Contains("turn right heading zero four seven, target ahead 74 kilometers") && !sov.Contains("miles") && !sov.Contains("angels"),
                  $"A3c sowjetisch: {sov}");
            var shot = Style("MiG-21Bis", 1, "auto", tel with { Ias = 200 }, Viper(7000, 500, 0));
            var nato = new[] { Style("MiG-21Bis", 2, "auto", tel, cross), Style("Su-27", 1, "auto", tel, Viper(40 * NM, 0, 90)), Style("MiG-21Bis", 1, "nato", tel, Viper(40 * NM, 0, 90)) };
            var forced = Style("F-16C_50", 2, "soviet", tel with { Ias = 100, AltMsl = 3000 }, cross);
            check(shot.Split("drop tanks").Length == 2 && shot.Contains("launch authorised") && nato.All(s => s.Contains("for intercept") && s.Contains("miles")) && forced.Contains("altitude 6100") && forced.Contains("climb 6100") && forced.Contains("kilometers"),
                  $"A3c Freigabe/Tanks, Stilwahl: {shot} // {string.Join(" // ", nato)} // {forced}");
            double idKeep = IdSec; IdSec = 40;
            var bogey = Style("MiG-21Bis", 1, "auto", tel with { Ias = 200 }, Viper(7000, 500, 0));
            IdSec = idKeep;
            check(bogey.Contains("identify target") && !bogey.Contains("launch authorised"), $"A3c sowjetisch, bogey: keine Startfreigabe: {bogey}");
            var wb = Style("P-51D", 2, "auto", tel, cross);
            check(wb.StartsWith("Enfield one one, Magic, vector zero-four-seven, angels two-zero, bandits 40 miles") && wb.Contains("turn right zero-four-seven, bandits 12 o'clock, 40 miles, level") && new Config().GciStyle == "auto", $"A3c Warbirds kurz: {wb}");
            // A3d: broken off – target off the scope, fuel under 20 %, target destroyed; every end gets a debriefing line
            (Ops O, string Say) Brk(Func<int, Traffic[]> air, double fuel = -1, Action? after = null, int to = 60)
            {
                Fresh(); var os = new Ops(); Say(os, "request vectors", tel, cross); after?.Invoke();
                return (os, string.Join(" | ", Enumerable.Range(1, to).SelectMany(s => os.Tick(Pl(tel) with { Fuel = fuel }, air(s), s)).Select(c => c.Text)));
            }
            var lostT = Brk(s => Array.Empty<Traffic>());
            var fuelT = Brk(s => new[] { cross }, 0.19);
            var deadT = Brk(s => new[] { cross }, after: () => killed[77] = 0, to: 5);
            Fresh(); var low = string.Join(" ", new Ops().OnTranscript("AWACS", "Magic, Enfield 1-1, request vectors", Pl(tel) with { Fuel = 0.1 }, new[] { cross }, f, 0).Select(c => c.Text));
            Fresh(); var oj = new Ops(); Say(oj, "request vectors", tel, cross); Say(oj, "judy", tel, cross); Say(oj, "judy", tel, cross);
            string Db(Ops os) => string.Join(" / ", os.Debrief.Where(l => l.StartsWith("Abfangführung") || l.StartsWith("Intercept")));
            check(lostT.Say.Split("abort intercept, target lost").Length == 2 && fuelT.Say.StartsWith("Enfield one one, Magic, abort, bingo for intercept, RTB.") && !fuelT.Say.Contains("o'clock")
                  && deadT.Say.StartsWith("Enfield one one, Magic, target destroyed, intercept complete.") && low == "Enfield one one, Magic, negative, bingo for intercept, RTB.",
                  $"A3d Abbruch: {lostT.Say} // {fuelT.Say} // {deadT.Say} // {low}");
            check(new[] { lostT.O, fuelT.O, deadT.O, oj }.All(os => os.Debrief.Count(l => l.StartsWith("Abfangführung") || l.StartsWith("Intercept")) == 1) && Db(oj).Contains("judy") && !oj.TacOn,
                  $"A3d Debriefing: {Db(lostT.O)} // {Db(fuelT.O)} // {Db(deadT.O)} // {Db(oj)}");
            var menu = Wheel.All.First(i => i.Label == "AWACS").Sub!;
            var tacMenu = menu[^1].Sub!.Select(i => i.Text).ToList();
            check(menu.Length <= 9 && tacMenu.SequenceEqual(new[] { "AWACS: request vectors", "AWACS: request stern conversion", "AWACS: judy", "AWACS: tally", "AWACS: abort intercept", "AWACS: request identify", "AWACS: visual ID" })
                  && Kneeboard.GciLines(new[] { new Station("Darkstar", "FPS-117", 0, 0, true, 262.1, new()) { Name = "Darkstar" } })!.Any(l => l.Contains("request stern conversion")),
                  "A3d Funkrad und Kneeboard: " + string.Join(", ", tacMenu));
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
        finally { (Gci, Stations, Detected, NoAlt, IdSec, MagVar, GciStyle, Warbirds.Mode, FadeSec) = (gci0, st0, det0, na0, id0, mv0, sty0, wm0, fade0); Fresh(); }
    }
}
