using System.Globalization;
using System.Text.RegularExpressions;

namespace DcsTheatreControl;

public partial class Tower
{
    // ======================================================================= Navigation
    (double X, double Z) Thr(string rw) { var e = F.End(rw); return (e.ThrX, e.ThrZ); }
    double LandHdg(string rw) => F.End(rw).Hdg;

    /// Point on the extended centreline, "along" metres before the threshold.
    (double X, double Z) OnCenterline(string rw, double along)
    {
        var e = F.End(rw);
        return (e.ThrX - along * e.Dx, e.ThrZ - along * e.Dz);
    }

    /// Aircraft behind or beside the runway (less than 2 NM out on the approach side): straight to the 6-NM point would mean flying away from the runway.
    /// Not on an intercept inside the 6-NM point (bearing to it points back there too, but the aircraft is out in front).
    bool BehindSixMile(Telemetry t, string rw) { var p = OnCenterline(rw, 6 * NM); return Approach(t.X, t.Z, rw).along < 2 * NM && HdgDiff(Bearing(t.X, t.Z, p.X, p.Z), LandHdg(rw)) > 90; }

    /// > 0 = on the pattern side of the runway (left for left-hand pattern)
    double PatternOffset(double x, double z, string rw)
    {
        var e = F.End(rw);
        double s = Hand(rw) == "left hand" ? 1 : -1;
        return s * ((x - e.CX) * e.Dz - (z - e.CZ) * e.Dx);
    }

    /// DCS runway spawn point (getParking Term_Type 16, slot "From Runway") within 60 m: on the runway even if the getRunways geometry is off
    bool OnRwySpot(Telemetry t) => F.Spots.Any(s => s.Type == 16 && Dist(t.X, t.Z, s.X, s.Z) < 60);

    public bool OnRunwayPos(double x, double z, double halfWidth = 30, double beyond = 50) => F.OnRunway(x, z, halfWidth, beyond);

    /// #90 (rmac7664): airspace words. ICAO "control zone" / "the Kutaisi control zone" / "clear of the zone"; FAA (AIM 3-2, JO 7110.65 7-8/7-9) "Delta airspace" / "Nellis Delta airspace" / "clear of the Delta".
    bool Faa => F.Faa;
    string Zone => Faa ? $"{F.ClassWord} airspace" : "the control zone";
    string ZoneOf => Faa ? $"{F.Name.Replace('-', ' ')} {F.ClassWord} airspace" : $"the {F.Name.Replace('-', ' ')} control zone";
    string ClearOfZone => Faa ? $"clear of the {F.ClassWord}" : "clear of the zone";
    /// #90: pilot's exit report in FAA words, also on ICAO fields: "clear of the Delta", "leaving the Delta", "leaving (Nellis) Delta airspace".
    const string FaaZoneOut = @"(?:leaving|left|clear of|exiting) (?:the )?(?:(?:delta|charlie|bravo|echo)\b|\w+ (?:delta|charlie|bravo|echo) airspace)";

    /// The occupied runway (name of the landing direction) or null: the active one if occupied, otherwise the direction by heading (A38).
    string? RunwayAt(double x, double z, double hdgDeg, string active)
    {
        var hit = F.Ends.Where(e => Math.Abs((x - e.CX) * e.Dx + (z - e.CZ) * e.Dz) < e.Len / 2 + 50 && Math.Abs((x - e.CX) * e.Dz - (z - e.CZ) * e.Dx) < 30).ToList();
        return hit.Count == 0 ? null : (hit.FirstOrDefault(e => e.Name == active) ?? hit.MinBy(e => HdgDiff(e.Hdg, hdgDeg))!).Name;
    }

    /// More generous than OnFinal: for checking a "final" report (turn onto final counts).
    bool OnFinalLoose(Telemetry t, string rw)
    {
        var (along, lateral) = Approach(t.X, t.Z, rw);
        return along > 200 && along < 8 * NM && lateral < 300 + along * 0.25 && HdgDiff(t.Hdg * 180 / Math.PI, LandHdg(rw)) < 60;
    }

    /// A44: base position = on the pattern side, below 3 NM from the airfield, before the threshold, heading across the runway toward the centreline.
    bool OnBase(Telemetry t, string rw)
    {
        double rel = (t.Hdg * 180 / Math.PI - LandHdg(rw)) * Math.PI / 180, s = Hand(rw) == "left hand" ? 1 : -1;
        return Dist(t.X, t.Z, CX, CZ) < 3 * NM && PatternOffset(t.X, t.Z, rw) > 200 && Approach(t.X, t.Z, rw).along > 0 && s * Math.Sin(rel) > 0.5;
    }

    internal static double Bearing(double fx, double fz, double tx, double tz) => (Math.Atan2(tz - fz, tx - fx) * 180 / Math.PI + 360) % 360;
    internal static double HdgDiff(double a, double b) => Math.Abs(((a - b) % 360 + 540) % 360 - 180);
    internal static int Miles(double m) => Math.Max(1, (int)Math.Round(m / NM));
    internal static string MilesTxt(double m) { int n = Miles(m); return n == 1 ? "1 mile" : $"{n} miles"; }   // R373: singular for 1
    static string Rc => OneOf("radar contact", "identified");   // radar identification, both phrasings are standard
    internal static string Dir8(double brg) =>
        new[] { "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest" }[(int)Math.Round(brg / 45) % 8];
    string Where(Telemetry t, string of = "the field") => $"{MilesTxt(Dist(t.X, t.Z, CX, CZ))} {Dir8(Bearing(CX, CZ, t.X, t.Z))} of {of}";

    /// Remember "fly heading one two zero" (magnetic, 5° steps) and target for further headings.
    string Steer(Telemetry t, (double X, double Z) goal, string name)
    {
        nav = goal; navName = name; lastVector = lastSeen;
        return "fly " + HdgSay(Bearing(t.X, t.Z, goal.X, goal.Z));
    }
    /// "heading one two zero" (magnetic, 5° steps, N51b redirect 10°) for the true bearing brg.
    string HdgSay(double brg, int step = 5) { int mag = (int)Math.Round(((brg - MagVar) % 360 + 360) % 360 / step) * step; return $"heading {Digits((mag == 0 ? 360 : mag).ToString("000"))}"; }

    /// ", fly heading ..." only if the target is farther than 3 NM away.
    string SteerTo(Telemetry? t, (double X, double Z) goal, string name)
    {
        nav = goal; navName = name;
        return t != null && Dist(t.X, t.Z, goal.X, goal.Z) > 3 * NM ? ", " + Steer(t, goal, name) : "";
    }

    static string GlideText(double devFt) => devFt switch
    {
        > 150 => "well above glidepath",
        > 60 => "slightly above glidepath",
        < -150 => "well below glidepath",
        < -60 => "slightly below glidepath",
        _ => "on glidepath",
    };

    string CourseText(Telemetry t, string rw, double along)
    {
        var (tx, tz) = Thr(rw);
        double h = LandHdg(rw) * Math.PI / 180, dx = Math.Cos(h), dz = Math.Sin(h);
        double right = (t.X - tx) * -dz + (t.Z - tz) * dx;                 // > 0 = right of the approach baseline
        double tol = along * Math.Tan(Math.PI / 180) + 20;
        if (Math.Abs(right) < tol) return "on course";
        // Heading to a point on the centreline ahead, to the degree as with PAR
        var aim = Pt(rw, Math.Max(along - Math.Max(NM, along * 0.4), 0), 0);
        double brg = Bearing(t.X, t.Z, aim.X, aim.Z), turn = Turn(t, brg);   // turn direction from his own heading (not from the side he is on)
        int mag = (int)Math.Round(((brg - MagVar) % 360 + 360) % 360);
        return $"{(Math.Abs(right) < 2.5 * tol ? "slightly " : "")}{(right > 0 ? "right" : "left")} of course, " +
               $"{(Math.Abs(turn) < 1.5 ? "" : $"turn {(turn > 0 ? "right" : "left")} ")}heading {Digits((mag == 0 ? 360 : mag).ToString("000"))}";
    }

    static string GlideFix(double devFt) => devFt switch
    {
        > 150 => ", increase rate of descent",
        < -150 => ", level off",
        < -60 => ", reduce rate of descent",
        _ => "",
    };

    // ======================================================================= PAR talk-down (FAA JO 7110.65 5-10, 5-12): one call every 5 s from the setup to the threshold
    bool ParApp(string rw) => navName == "six mile final" && Phase is not (Phase.Pattern or Phase.Inbound) && (Proc(rw) == "P A R" || Emergency && Proc(rw) == "") && !wantVisual && !visAsk && option != "low approach";   // practice approach keeps the old calls; R115: no approach callouts before the visual report
    bool OnParFinal(Telemetry t, string rw) => OnLongFinal(t, rw) || OnFinalLoose(t, rw);   // PAR final is long (handoff 8-12 NM out): setup already there
    internal bool parOn;   // set up
    bool parAppr, parBegun, parSafe, parDh, parEnd, parHave;   // "approaching glidepath" / "begin descent" / safety call / decision height / over threshold said / previous values valid
    /// A talk-down is running (set up, threshold not yet passed): the frequency carries nothing else (Program: no general broadcasts).
    public bool ParTalking => parOn && !parEnd;
    int parMile = 7, parHdg = -1;   // last mile announced, last heading issued (magnetic)
    double parDev, parRight, parAlong, parAt;   // glidepath deviation (ft), offset (m), distance and time at the previous call
    void ParReset() { parOn = parAppr = parBegun = parSafe = parDh = parEnd = parHave = false; parMile = 7; parHdg = -1; }
    List<Msg> ParSay(string s) { var m = Say(s, "Tower"); m[0] = last = m[0] with { MaxAge = 3 }; return m; }   // a delayed call is dropped, the next one comes 5 s later anyway

    /// Setup (first call to Tower on a PAR final): decision height (200 ft above the field, 10 ft steps), no acknowledgement, lost communications = missed approach.
    List<Msg> ParSetup(string hdr, string rw)
    {
        parOn = landCall = true; parHdg = -1;   // landing clearance comes from the tick at 3 NM (no "report final")
        double dh = Math.Round((FieldElev / Ft + 200) / 10) * 10;
        return Say($"{hdr}, P A R final. This will be a P A R approach to runway {RwSay(rw)}, decision height {Alt(dh)}. Do not acknowledge further transmissions. " +
                   "If no transmissions are received for five seconds on final approach, execute missed approach.", "Tower");
    }

    /// One talk-down call (null = none yet). devFt: height above the 3° path (TCH 15 m), along: distance before the threshold (m).
    List<Msg>? ParTalk(Telemetry t, string rw, double along, double devFt, double now)
    {
        double tan3 = Math.Tan(3 * Math.PI / 180), dhAlong = (200 * Ft - 15) / tan3;   // DH: path 200 ft above the field
        bool atDh = along <= dhAlong;
        bool busy = awaitAir && now - lastAt < 20 || now < towerEnd + 2.5;   // the previous Tower call is not on air yet / still being spoken (+ 2.5 s pause between calls, stays below the 5 s silence limit): a call now would be queued and dropped as late
        if (along <= 0) { if (busy || now - lastAt < 2) return null; parEnd = true; return ParSay("Over landing threshold."); }
        if (busy || now - lastAt < (parBegun && atDh && !parDh ? 2 : 4.5)) return null;   // 5 s rhythm (any Tower call counts), decision height at its point
        var (tx, tz) = Thr(rw);
        double h = LandHdg(rw) * Math.PI / 180, right = (t.X - tx) * -Math.Sin(h) + (t.Z - tz) * Math.Cos(h), dev = devFt;   // right > 0 = right of the centreline (as CourseText)
        double th = Math.Atan(dev * Ft / (along + 286)) * 180 / Math.PI, az = Math.Atan(right / (along + 300)) * 180 / Math.PI;   // angles seen from the glidepath/azimuth antenna (GPI 286 m, azimuth 300 m past the threshold)
        int gp = Math.Abs(th) <= 0.10 || Math.Abs(dev) <= 10 ? 0 : Math.Abs(th) <= 0.35 ? 1 : 2, cr = Math.Abs(az) <= 0.25 || Math.Abs(right) <= 10 ? 0 : Math.Abs(az) <= 1.0 ? 1 : 2;
        string above = dev > 0 ? "above" : "below", lr = right > 0 ? "right" : "left", c = Cs();
        string gpTrend = !parHave || gp == 0 ? "" : Math.Abs(dev) < Math.Abs(parDev) - 10 ? (dev > 0 ? ", coming down" : ", coming up") : Math.Abs(dev) > Math.Abs(parDev) + 10 ? $", going further {above}" : "";
        string crTrend = !parHave || cr == 0 ? "" : Math.Abs(right) < Math.Abs(parRight) - 5 ? ", correcting" : Math.Abs(right) > Math.Abs(parRight) + 5 ? $", going further {lr}" : "";
        string Gp() => gp == 0 ? "on glidepath" : $"{(gp == 2 ? "well" : "slightly")} {above} glidepath{gpTrend}" +
            (gp == 2 && !gpTrend.StartsWith(", coming") ? (dev > 0 ? ", increase rate of descent" : ", reduce rate of descent") : "");
        string Course()
        {
            string s = cr == 0 ? "on course" : $"{(cr == 2 ? "well" : "slightly")} {lr} of course{crTrend}";
            if (crTrend == ", correcting") return s;
            // heading to a point on the centreline ahead (as CourseText), wind drift corrected, limited to the runway heading +-10° (+-5° inside 3 NM, +-3° inside 1 NM)
            var aim = Pt(rw, Math.Max(along - Math.Max(NM, along * 0.4), 0), 0);
            double brg = Bearing(t.X, t.Z, aim.X, aim.Z), br = brg * Math.PI / 180, wn = -t.WindX * Math.Sin(br) + t.WindZ * Math.Cos(br);   // wn: wind across the track (m/s)
            if (t.Ias > 20) brg -= Math.Asin(Math.Clamp(wn / t.Ias, -0.5, 0.5)) * 180 / Math.PI;   // no ground track in the telemetry: IAS as airspeed
            double lim = along < NM ? 3 : along < 3 * NM ? 5 : 10, d = ((brg - LandHdg(rw)) % 360 + 540) % 360 - 180;
            int mag = (int)Math.Round(((LandHdg(rw) + Math.Clamp(d, -lim, lim) - MagVar) % 360 + 360) % 360); if (mag == 0) mag = 360;
            if (parHdg < 0) { parHdg = (int)Math.Round(((LandHdg(rw) - MagVar) % 360 + 360) % 360); if (parHdg == 0) parHdg = 360; }   // on course the runway heading needs no call
            int rwyMag = (int)Math.Round(((LandHdg(rw) - MagVar) % 360 + 360) % 360);
            double Corr(int m) => (((m - rwyMag) % 360 + 540) % 360 - 180) * (right > 0 ? -1 : 1);   // correction toward the centreline (°), > 0 = toward it
            if (HdgDiff(mag, parHdg) < 2 || cr != 0 && Corr(mag) < Corr(parHdg) + 2)   // off course and not correcting: never a weaker correction than the last one
            {
                if (cr == 0) return s;
                string HdgCall(int m)   // with the turn from his own heading (as below)
                {
                    double tn = ((m - (t.Hdg * 180 / Math.PI - MagVar)) % 360 + 540) % 360 - 180;
                    return Math.Abs(tn) < 1.5 ? $"{s}, heading {Digits(m.ToString("000"))}" : $"{s}, turn {(tn < 0 ? "left" : "right")} heading {Digits(m.ToString("000"))}";
                }
                if (cr == 1) return HdgCall(parHdg);   // slightly off, not correcting: restate the heading
                int more =((parHdg + (right > 0 ? -3 : 3)) % 360 + 360) % 360;   // well off, not correcting: 3° more toward the centreline
                if (more == 0) more = 360;
                if (Math.Abs(((more - rwyMag) % 360 + 540) % 360 - 180) > lim) return HdgCall(parHdg);   // limit reached: restate
                mag = more;
            }
            parHdg = mag;
            double turn = ((mag - (t.Hdg * 180 / Math.PI - MagVar)) % 360 + 540) % 360 - 180;
            return Math.Abs(turn) < 1.5 ? $"{s}, heading {Digits(mag.ToString("000"))}" : $"{s}, turn {(turn < 0 ? "left" : "right")} heading {Digits(mag.ToString("000"))}";   // already on it: "heading ...", no turn
        }
        string call;
        double gs = parHave && now - parAt >= 4 ? (parAlong - along) / (now - parAt) : Gs(t);   // ground speed from the distance flown, first call: IAS - wind
        if (!atDh && !parSafe && along < 3 * NM && (th < -0.6 || parBegun && (th > 1.2 || along < 2 * NM && (Math.Abs(az) > 2.5 || Math.Abs(right) > 300))))   // too low also before "begin descent" (descended on his own)
        {
            parSafe = true;   // once per approach, only between 3 NM and decision height (PatternReset clears it with the missed approach)
            return Missed(t, now, $"{(th < -0.6 ? "too low" : th > 1.2 ? "too high" : $"too far {lr} of course")} for safe approach, if runway not in sight, execute missed approach.");
        }
        else if (!parBegun)
        {
            if (dev >= -10) { parBegun = true; call = $"{c}, {(gp == 0 ? "on glidepath" : $"{(gp == 2 ? "well" : "slightly")} {above} glidepath")}, begin descent, {Course()}."; }
            else if (vecFt > 0 && IndFt(t) < vecFt - 200) call = $"{c}, check altitude, maintain {AltNum(vecFt)}, {Course()}.";   // descended before "begin descent": back to the cleared altitude ("maintain" in the approach clearance)
            else
            {
                double aGp = (t.AltMsl - FieldElev - 15) / tan3;   // distance where the path meets the current altitude
                bool soon = !parAppr && along > aGp && (along - aGp) / Math.Max(gs, 10) <= 20;
                parAppr |= soon;
                call = Cap($"{(soon ? "approaching glidepath, " : "")}{Course()}.");
            }
        }
        else if (atDh && !parDh) { parDh = true; call = $"{c}, at decision height, {Course()}."; }
        else if (parDh) call = Cap($"{Course()}.");
        else
        {
            int mile = (int)Math.Ceiling(along / NM);   // whole mile crossed
            bool mi = mile is >= 1 and <= 6 && mile < parMile;
            if (mi) parMile = mile;
            call = mi ? $"{c}, {DigitWords[mile]} mile{(mile > 1 ? "s" : "")} from touchdown, {Gp()}, {Course()}." : Cap($"{Gp()}, {Course()}.");
        }
        (parHave, parDev, parRight, parAlong, parAt) = (true, dev, right, along, now);
        return ParSay(call);
    }

    // ======================================================================= Geometry & weather
    internal static double Sq(double v) => v * v;
    internal static double Dist(double x1, double z1, double x2, double z2) => Math.Sqrt(Sq(x1 - x2) + Sq(z1 - z2));
    internal static bool OnGround(Telemetry t) => t.Agl < 3;
    /// Landing features (R11, basis for N2): gear down or below 200 kt and descending (over 200 ft/min, not altitude fluctuation in a flyby).
    internal static bool LandingCues(Telemetry t) => t.Gear >= 0.5 || t.Ias < 200 * Kt && t.Vs < -1;

    /// A43: without break straight ahead on short final (gear down or slow in descent) is no longer initial, otherwise there would never be a landing clearance.
    bool StraightIn(Telemetry t, string rw) => LandingCues(t) && OnFinal(t.X, t.Z, t.Hdg, t.Agl, rw, 3 * NM);

    /// Distance before the threshold (along > 0 = on approach) and lateral offset to the extended centreline.
    (double along, double lateral) Approach(double x, double z, string rw)
    {
        var e = F.End(rw);
        double vx = x - e.ThrX, vz = z - e.ThrZ;
        return (-(vx * e.Dx + vz * e.Dz), Math.Abs(vx * e.Dz - vz * e.Dx));
    }

    /// R314: long final – aligned on the extended centreline up to 12 NM (lateral up to 0.1 × distance + 300 m, heading ±30°): "9 mile final" is a final (AIM 4-3-2).
    bool OnLongFinal(Telemetry t, string rw)
    {
        var (along, lateral) = Approach(t.X, t.Z, rw);
        return along > 200 && along <= 12 * NM && lateral < 300 + along * 0.1 && HdgDiff(t.Hdg * 180 / Math.PI, LandHdg(rw)) < 30;
    }

    /// R332: traffic on final up to 8 NM or on long final up to 12 NM (geometry as OnLongFinal, up to 1500 m) – counts in sequence and description.
    bool OnFinalTr(Traffic a, string rw) => a.Speed > 30 && (OnFinal(a.X, a.Z, a.Hdg, a.AltMsl - FieldElev, rw, 8 * NM) ||
        Approach(a.X, a.Z, rw) is var (al, la) && al > 8 * NM && al <= 12 * NM && la < 300 + al * 0.1 && HdgDiff(a.Hdg * 180 / Math.PI, LandHdg(rw)) < 30 && a.AltMsl - FieldElev < 1500);

    bool OnFinal(double x, double z, double hdg, double agl, string rw, double maxDist)
    {
        var (along, lateral) = Approach(x, z, rw);
        return along > 200 && along < maxDist && lateral < 150 + along * 0.18 && HdgDiff(hdg * 180 / Math.PI, LandHdg(rw)) < 30 && agl < 900;
    }

    string Position(Telemetry? t)
    {
        if (t == null) return "go ahead";
        double brg = (Math.Atan2(t.Z - CZ, t.X - CX) * 180 / Math.PI + 360) % 360;
        string[] dirs = { "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest" };
        int d = (int)Math.Round(Dist(t.X, t.Z, CX, CZ) / NM);
        return $"{OneOf("identified", "radar contact")}, {MilesTxt(d * NM)} {dirs[(int)Math.Round(brg / 45) % 8]} of {F.Name.Replace('-', ' ')}";   // R322: reference point (FAA JO 7110.65 5-3-7)
    }

    static double WindFromTrue(Telemetry t) => (Math.Atan2(-t.WindZ, -t.WindX) * 180 / Math.PI + 360) % 360;
    static double WindSpeed(Telemetry t) => Math.Sqrt(Sq(t.WindX) + Sq(t.WindZ));
    /// R263: ground speed on the ground (m/s): Export.lua delivers IAS, at standstill it shows the headwind
    internal static double Gs(Telemetry t) => Math.Max(0, t.Ias - WindSpeed(t));   // Ground speed (on the ground; R263/R331)

    /// Runway as DCS Theatre Control (Airfield.BestRunway) with the wind at the airfield, not the one at flight level.
    public (double X, double Z)? FieldWind;   // Program: mission weather at the airfield (10 m)
    string WindRunway(Telemetry t, bool dep = false) => FieldWind is { } w ? F.BestRunway(w.X, w.Z, dep: dep) : F.BestRunway(t.WindX, t.WindZ, dep: dep);

    /// "25" -> "two five", "13L" -> "one three left"
    public static string RwSay(string rw) => Digits(rw) + (rw.EndsWith('L') ? " left" : rw.EndsWith('R') ? " right" : rw.EndsWith('C') ? " center" : "");

    string Wind(Telemetry? t)
    {
        if (t == null) return "wind not available";
        if (FieldWind is { } fw) t = t with { WindX = fw.X, WindZ = fw.Z };   // Surface wind at the airfield as ATIS, not the one at flight level
        double kt = WindSpeed(t) / Kt;
        if (kt < 3) return "wind calm";
        int dir = (int)Math.Round(((WindFromTrue(t) - MagVar) % 360 + 360) % 360 / 10) * 10;
        if (dir == 0) dir = 360;
        return $"wind {Digits(dir.ToString("000"))} degrees, {Digits(((int)Math.Round(kt)).ToString())} knots";
    }

    /// QNH from pressure at the aircraft + altitude. Unit of LoGetBasicAtmospherePressure unclear
    /// (mmHg/hPa/Pa) -> take the variant that gives a plausible QNH.
    /// Air pressure at the aircraft in hPa (mission: Pa, export: mmHg) and the QNH reduced from it to sea level (standard atmosphere).
    internal static (double Hpa, double Qnh)? Baro(Telemetry t)
    {
        if (t.Pressure <= 0) return null;
        foreach (var hpa in new[] { t.Pressure * 1.33322, t.Pressure, t.Pressure / 100 })
        {
            double v = hpa / Math.Pow(1 - 2.25577e-5 * t.AltMsl, 5.25588);
            if (v is > 940 and < 1070) return (hpa, v);
        }
        return null;
    }

    /// QNH of the airfield (hPa, Program from mission weather at the airfield); 0 = unknown -> reduced from the aircraft.
    public double FieldQnh;
    double QnhHpa(Telemetry? t) => FieldQnh > 0 ? FieldQnh : t != null && Baro(t) is { } b ? b.Qnh : 1013;
    string Qnh(Telemetry? t) => QnhSay(QnhHpa(t), InHg(AcType));
    /// ATIS goes to all: in auto mode both units, otherwise the selected one.
    string AtisQnh(Telemetry w) => QnhSay(QnhHpa(w), AltimeterUnit switch { "hpa" => false, "inhg" => true, _ => Warbird ? true : null });   // unknown value like auto (InHg likewise); warbird ATIS (WWII map): inHg only

    /// Altimeter unit (config.jsonc "AltimeterUnit"): auto (by own type), hpa, inhg
    public static string AltimeterUnit = "auto";
    /// Western types with inHg altimeter; rest (MiG/Su/Mirage/Viggen/JF-17/Ka/Mi, British and German warbirds) in hPa/mb.
    static readonly Regex InHgTypes = new(@"^(F-14|FA-18|F-16|F-15|F-4E|F-5|F-86|F-117|A-10|AV8B|A-4|A-6|T-45|S-3|E-2|E-3|C-130|C-17|KC-1|B-1|B-52|AH-64|UH-1|UH-60|OH-?58|CH-47|P-51|TF-51|P-47|F4U|Christen)");
    internal static bool InHg(string type) => AltimeterUnit == "inhg" || AltimeterUnit != "hpa" && (InHgTypes.IsMatch(type) || Warbirds.Is(type));
    /// "QNH one zero one three" or "altimeter two niner niner two" (1 hPa = 0.02953 inHg); inHg null = both.
    /// R345: truncated, not rounded (QNH to whole hPa down, inHg to 0.01 down; ICAO Annex 3 App. 3 4.7).
    internal static string QnhSay(double hpa, bool? inHg)
    {
        string q = $"QNH {Digits(((int)Math.Floor(hpa + 1e-6)).ToString())}", a = $"altimeter {Digits((Math.Floor(hpa * 0.02953 * 100 + 1e-6) / 100).ToString("0.00", CultureInfo.InvariantCulture))}";
        return inHg is { } i ? (i ? a : q) : $"{q}, {a}";
    }

    /// Altitude as on the altimeter with airfield QNH (Mode C), not the true altitude: in cold air the altimeter reads higher.
    /// All assigned altitudes are indicated altitudes.
    double IndFt(Telemetry t) => FieldQnh > 0 && Baro(t) is { } b
        ? (1 - Math.Pow(b.Hpa / FieldQnh, 0.190263)) * 44330.77 / Ft
        : t.AltMsl / Ft;

    static string Alt(double ft) => ft >= 18000 ? $"flight level {Digits(Math.Round(ft / 100).ToString("0"))}" : $"{ft:0} feet";
    /// Altitude after an assignment verb or restriction: no "feet" (FAA JO 7110.65 4-5-7, "descend and maintain four thousand"); flight level as usual.
    static string AltNum(double ft) => ft >= 18000 ? Alt(ft) : $"{ft:0}";
    /// R130: "climb/descend and maintain" only for a new altitude; same altitude as last time or Mode-C tolerance ±300 ft: "maintain". dev: deviation (check altitude, immediately) names the direction.
    double lastAltFt = -1;
    string AltTo(Telemetry? t, double ft, bool dev = false)
    {
        bool same = !dev && ft == lastAltFt;
        lastAltFt = ft;
        if ((Emergency || t != null && Pd(t)) && !dev && t != null && IndFt(t) - ft > 300) return Descend(ft, t);   // R292: emergency on top: also in repeats at own discretion
        return t == null || same || Math.Abs(IndFt(t) - ft) <= (dev ? 200 : 300) ? $"maintain {AltNum(ft)}"
            : $"{(IndFt(t) < ft ? "climb" : "descend")} and maintain {AltNum(ft)}";
    }
    internal static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // ======================================================================= Speech
    internal static readonly string[] DigitWords = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "niner" };
    static readonly Dictionary<string, string> Words = new()   // Number words, ICAO, known mishearings (corpus, V3)
    {
        ["zero"] = "0", ["one"] = "1", ["two"] = "2", ["three"] = "3", ["four"] = "4", ["five"] = "5",
        ["six"] = "6", ["seven"] = "7", ["eight"] = "8", ["nine"] = "9", ["niner"] = "9",
        ["tree"] = "3", ["fower"] = "4", ["fife"] = "5", ["decimal"] = "point",   // ICAO pronunciation
        ["enbound"] = "inbound", ["embound"] = "inbound", ["enboard"] = "inbound",   // as transcribed (log)
        ["overload"] = "overlord", ["bogeydope"] = "bogey dope", ["bogie"] = "bogey", ["bogy"] = "bogey", ["boogie"] = "bogey", ["overlard"] = "overlord",   // #27
        ["panpan"] = "pan pan", ["pam"] = "pan",   // "PAN PAN" as transcribed
        ["finals"] = "final", ["tallyho"] = "tally", ["dispersal"] = "parking", ["injun"] = "engine",   // 1944 radio words (DCS-ATC-WWII by boatmpls); "bandit dope" below, "takeoff"/"strip"/"bandit" stay (modern calls use them)
    };
    static readonly HashSet<string> NotCallsign = new()
    {
        "runway", "qnh", "information", "point", "tower", "kutaisi", "request", "requesting", "with", "for",
        "ready", "holding", "final", "miles", "mile", "heading", "altitude", "angels", "level", "check",
        "the", "and", "this", "is", "at", "to", "inbound", "feet", "knots", "degrees", "wind", "initial",
        "number", "crp", "north", "south", "east", "west", "via", "left", "right", "short",
        "state", "ball", "fuel", "flight", "cherubs", "thousand", "climb", "climbing", "descend", "descending", "passing", "leaving", "maintain",
        "spot", "stand", "gate", "parking", "squawk", "frequency", "departure", "contact", "approach", "ground", "altimeter", "track", "speed", "radial", "report", "range",   // #56: "Range 62" is a zone name, no call sign
    };

    internal static string Digits(string s) => string.Join(" ", s.Where(char.IsDigit).Select(ch => DigitWords[ch - '0']));
    /// Forum 0.13: stand as DCS shows it (ME/kneeboard "F125" -> "Foxtrot one two five"), the Term_Index ("38") is another spot there; without a name the index
    /// K32: without hook name the unambiguous kneeboard name of the chart (ground.stands "dcs" -> "chart")
    string StandName(int n) => (F.Stands.TryGetValue(n, out var s) && s.Any(char.IsAsciiLetterOrDigit) ? s : F.StandChart.GetValueOrDefault(n.ToString())) is { } nm
        ? string.Join(" ", nm.Where(char.IsAsciiLetterOrDigit).Select(ch => char.IsAsciiDigit(ch) ? DigitWords[ch - '0'] : Phonetic(ch.ToString())))
        : Digits(n.ToString());

    /// "Enfield 1-1" -> "Enfield one one"
    internal static string SpokenCallsign(string cs) =>
        Regex.Replace(Regex.Replace(cs, @"\d", m => " " + DigitWords[m.Value[0] - '0'] + " ").Replace("-", " "), " +", " ").Trim();

    internal static string Normalize(string text)
    {
        var s = Regex.Replace(text.ToLowerInvariant(), @"\[[^\]]*\]|\([^)]*\)", " ");   // [BLANK_AUDIO] etc.
        s = Regex.Replace(s, @"(?<=\d),(?=\d{3}\b)", "");      // 6,000 -> 6000
        s = Regex.Replace(s, @"(?<=\d)\.(?=\d)", " point ");    // 6.2 -> 6 point 2
        s = Regex.Replace(s, @"[^a-z0-9 ]", " ");
        s = Regex.Replace(s, @"\bmay +day\b", "mayday");     // R360: transcription splits the word
        s = Regex.Replace(s, @"\bdark +star\b", "darkstar");   // AWACS callsign as transcribed
        s = Regex.Replace(s, @"\b(?:leading|living|giving|losing|leaning)(?= (?:(?:your|the) )?control (?:zone|tone)\b| your control$)", "leaving");   // Issue #49 (Guardian log): "leading control zone" as transcribed
        s = Regex.Replace(s, @"\bcontrol tone\b", "control zone");
        s = Regex.Replace(s, @"\b(?:report|reporting|repotting) (?:in )?israel\b", "report initial");   // Issue #49 (logs): "report initial" as transcribed
        s = Regex.Replace(s, @"\bsee you again\b", "say again");   // "say again" as transcribed (log); "see you at 10" (carrier) stays
        s = Regex.Replace(s, @"\bstay again\b", "say again");   // Issue #49 (oz555 log 2026-11-21): "say again" as transcribed
        s = Regex.Replace(s, @"(?<=\brequest +)(?:bog(?:ey|ie|i|y) ?(?:dobe|tope|dop)|book it up)\b", "bogey dope");   // Issue #49 (log 2026-11-30): "bogidobe", "bogi tope", "book it up" after "request" as transcribed
        s = Regex.Replace(s, @"\bbandit dope\b", "bogey dope");
        s = Regex.Replace(s, @"\bflat ?panels?\b", "flight plan");   // #79 (LtJaeger 2026-12-13): "flight plan" as transcribed   // 1944: "request bandit dope" = bogey dope
        s = Regex.Replace(s, @"\b(three|3) +legs?(?= +range\b)", "$1 lakes");   // #97 (LtJaeger diag 2026-12-21): "three lakes range" heard as "three legs range"
        s = Regex.Replace(s, @"\bwire ?fighter\b", "via fighter");   // #97: "via fighter" (FYTTR) heard as "wirefighter"
        s = Regex.Replace(s, @"\binhot\b", "in hot");   // #97 (LtJaeger diag 2026-12-22): "INHOT" as transcribed
        s = Regex.Replace(s, @"\bclear(?= +(?:to|the|for) +(?:land|take ?off)\b)", "cleared");   // #23: readback "clear to land"/"clear the land" as transcribed
        s = Regex.Replace(s, @"^ *(tower +)?here(?= +to +land\b)", "$1cleared");   // #97 (LtJaeger diag 2026-12-22): readback "cleared to land" as transcribed; "we are here to land" stays
        s = Regex.Replace(s, @"^ *(tower +)?clear(?:ed)? +(?:to|the) +line\b(?! +up)", "$1cleared to land");   // #97 (LtJaeger diag 2026-12-23): "Clear the line" = readback "cleared to land"
        s = Regex.Replace(s, @"\b(?:taxi|fyter) wire\b", "taxi via");   // #97: "Taxi wire", "Fyter wire" = "taxi via" as transcribed
        return string.Join(" ", s.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(w => Words.TryGetValue(w, out var d) ? d : w));
    }

    /// Mishearing of a name: a word of 6+ letters that is one letter off (replaced, added, dropped) from exactly one name word expected on the frequency
    /// (airfields, call names of the mission) becomes that word ("Overlard" -> "Overlord", "Kutaissi" -> "Kutaisi"); same first letter, digits and short words stay.
    internal static string FixNames(string text, IEnumerable<string> names)
    {
        var vocab = names.SelectMany(n => Regex.Split(n, "[^A-Za-z]+")).Where(w => w.Length >= 6).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        static bool OneOff(string a, string b)
        {
            int i = 0, j = 0, n = Math.Min(a.Length, b.Length);
            while (i < n && a[i] == b[i]) i++;
            while (j < n - i && a[^(j + 1)] == b[^(j + 1)]) j++;
            return Math.Max(a.Length, b.Length) - i - j <= 1;
        }
        return Regex.Replace(text, "[A-Za-z]{6,}", m =>
        {
            var w = m.Value.ToLowerInvariant();
            if (vocab.Contains(w, StringComparer.OrdinalIgnoreCase)) return m.Value;
            var hit = vocab.Where(v => char.ToLowerInvariant(v[0]) == w[0] && OneOff(v.ToLowerInvariant(), w)).ToList();
            return hit.Count == 1 ? hit[0] : m.Value;
        });
    }

    /// Callsign at the start of the call (at most 4 words of station before it) or at the end ("…, Enfield 1-1"); digits in the middle of the call are values ("squawk 4 3 2 1").
    internal static string? ExtractCallsign(string n)
    {
        foreach (Match m in Regex.Matches(n, @"\b([a-z]{3,}) (\d)(?: ?(\d))?\b"))
        {
            var word = m.Groups[1].Value;
            if (NotCallsign.Contains(word) || n[..m.Index].Count(ch => ch == ' ') > 4 && m.Index + m.Length < n.Length) continue;
            var cs = char.ToUpper(word[0]) + word[1..] + " " + m.Groups[2].Value;
            return m.Groups[3].Success ? cs + "-" + m.Groups[3].Value : cs;
        }
        return null;
    }

    /// K20: CRP name in the transmission (n normalised, hyphen = space): from the chart incl. several words ("black sea", "north east", longest first), without map the four compass points.
    /// After "C R P" every name counts; elsewhere not a name word of the airfield itself (CRP "sukhumi" at Sukhumi-Babushara would otherwise be found in the station name of every call).
    string? Direction(string n)
    {
        var keys = (F.Crp.Count > 0 ? F.Crp.Keys.ToArray() : new[] { "north", "south", "east", "west" }).OrderByDescending(k => k.Length).ToArray();
        var own = Normalize(F.Name).Split(' ').ToHashSet();
        return keys.FirstOrDefault(k => Regex.IsMatch(n, $@"\bc ?r ?p {Rx(k)}\b"))
            ?? keys.Where(k => !own.Contains(k.ToLowerInvariant())).FirstOrDefault(k => Regex.IsMatch(n, $@"\b{Rx(k)}\b"));
    }
    static string Rx(string k) => Regex.Escape(k.ToLowerInvariant().Replace('-', ' ').Replace('_', ' ')).Replace("\\ ", " ?");   // "GASS_PEAK" -> "gass ?peak"

    /// Route of the chart (charts.jsonc "routes") named in the transmission, compared by sound: doubled letters count once (Whisper hears "Mint" for MINTT),
    /// y = i and an e at the end of a word is dropped (#28 log: "request strike recovery" for the route STRYK; #23 log: "request Arco" for ARCOE).
    static string Sq(string s) => Regex.Replace(Regex.Replace(s.Replace('y', 'i'), @"([a-z])\1+", "$1"), @"(?<=[a-z])e(?=r?(?![a-z]))", "");   // #40: "fitter" for FYTTR (-er at the end of a word = -r)
    Airfield.Route? RouteOf(string n) => Named(F.Routes, n) ?? PlanRecovery(n);
    /// #79: back from the handover (checked in again: "inbound", "checking in", "for recovery", "flight plan"): the recovery of the flight plan at this airfield, without naming it.
    Airfield.Route? PlanRecovery(string n) =>
        FlightPlans.Returning.Contains(callsign) && FlightPlans.Active.TryGetValue(callsign, out var a) && a.Leg.Recovery is { } r && F.Routes.TryGetValue(r, out var ro)
        && (a.Plan.To == "" || FlightPlans.FieldOf(All, a.Plan.To) == F) && Has(n, "inbound", "checking in", "check in", "with you", "recovery", @"flight ?plan", "rtb", "returning", "for landing") ? ro : null;
    /// #95 (Lt_Jaeger diagnostics 20.12.): does the transmission name one of this airfield's routes ("request strike recovery" = STRYK, say "STRIKE")?
    internal static bool NamesRoute(Airfield f, string text)
    {
        if (f.Routes.Count == 0) return false;
        var n = Sq(Normalize(text));
        return f.Routes.Values.Any(r => (r.Say ?? Array.Empty<string>()).Prepend(r.Name).Any(k => Regex.IsMatch(n, $@"\b{Sq(Rx(Normalize(k)))}\b")));
    }
    /// Route named in the transmission; several variants under one name (charts.jsonc array): the one for the runway in use first.
    /// Forum Lt_Jaeger 2026-12-01: `ifr` (departures only) prefers the variant whose "ifr" key fits; runway first, so an excluded only-variant still falls back to today's pick.
    Airfield.Route? Named(Dictionary<string, Airfield.Route> d, string n, bool? ifr = null) =>
        d.Values.Where(r => (r.Say ?? Array.Empty<string>()).Prepend(r.Name).Any(k => Regex.IsMatch(Sq(n), $@"\b{Sq(Rx(Normalize(k)))}\b"))).OrderByDescending(r => r.Name.Length).ThenByDescending(r => r.Rwy.Contains(Runway)).ThenByDescending(r => ifr == null ? 0 : r.Ifr == ifr ? 2 : r.Ifr == null ? 1 : 0).FirstOrDefault();
    /// Index of the fix of the route being flown that the pilot reports, -1 = none.
    /// #57: chart departure, aircraft more than 4 NM from the route (current leg: previous point or the field, and the next leg).
    /// #79 (LtJaeger 2026-12-15): beyond the fix along the leg to it (abeam or past, within 4 NM of it) = fix flown, even if not within the lead distance
    bool PastFix(Telemetry t, Airfield.Route r)
    {
        var cur = (X: r.Pts[depAt].X, Z: r.Pts[depAt].Z);
        var prev = depAt > 0 ? r.Pts[depAt - 1].Cross == "hdg" ? legEnd : (r.Pts[depAt - 1].X, r.Pts[depAt - 1].Z) : (CX, CZ);
        double lx = cur.X - prev.Item1, lz = cur.Z - prev.Item2, len = Math.Sqrt(lx * lx + lz * lz);
        return len > NM && ((t.X - cur.X) * lx + (t.Z - cur.Z) * lz) / len > 0 && Dist(t.X, t.Z, cur.X, cur.Z) < 4 * NM;
    }
    bool OffRoute(Telemetry t, Airfield.Route r)
    {
        if (r.Pts[depAt].Cross == "hdg")   // #73: heading leg = hold the heading from wherever it begins (its static point is no anchor)
            return HdgDiff(t.Hdg * 180 / Math.PI, int.Parse(Regex.Match(r.Pts[depAt].Fix, @"HDG (\d+)").Groups[1].Value) + MagVar) > 20;
        var cur = (r.Pts[depAt].X, r.Pts[depAt].Z);
        var d = SegDist(t.X, t.Z, depAt > 0 ? r.Pts[depAt - 1].Cross == "hdg" ? legEnd : (r.Pts[depAt - 1].X, r.Pts[depAt - 1].Z) : (CX, CZ), cur);   // ponytail: field centre instead of the runway end, the 4 NM cover the difference; #73: after a heading leg from where it ended
        if (depAt + 1 < r.Pts.Length) d = Math.Min(d, SegDist(t.X, t.Z, cur, (r.Pts[depAt + 1].X, r.Pts[depAt + 1].Z)));
        return d > 4 * NM;
    }
    int RouteFix(string n) => Rt is { } r ? Array.FindIndex(r.Pts, p => !Airfield.Silent(p.Fix) && Regex.IsMatch(Sq(n), $@"\b{Sq(Rx(p.Fix))}\b")) : -1;
    /// Departure of the chart (charts.jsonc "departures") named in the transmission ("FLEX departure").
    Airfield.Route? DepOf(string n, bool? ifr = null) => Named(F.Departures, n, ifr);

    /// Chart text (English) as speech: digit strings spelled out, "CRP" as letters.
    static string SayChart(string s) => Regex.Replace(Regex.Replace(s.Replace("CRP", "C R P"), @"(?<=[A-Za-z])(?=\d)", " "), @"\d+", m => Digits(m.Value));   // "W1" -> "W one"

    internal static bool Has(string n, params string[] keys) => keys.Any(k => Regex.IsMatch(n, $@"\b{k}"));

    /// Airfield with the most name words (from 4 letters, hit gets them regex-safe), on a tie the first; null = none.
    /// The whole callsign (Radio.lua) beats any name word: "Krasnodar Tower" = Center, not Pashkovsky (K6). Likewise the whole multi-part name:
    /// "Ras Al Khaimah Intl Approach" otherwise matched only "intl" (Khaimah is neither at the front nor before the station), on a tie the nearer Fujairah Intl answered.
    internal static Airfield? ByName(IEnumerable<Airfield> fields, Func<string, bool> hit) =>
        fields.Select(f => (f, s: f.Name.ToLowerInvariant().Split('-', ' ').Count(w => w.Length >= 4 && w != "range" && hit(Regex.Escape(w)))
                                  + (f.Callsign != "" && hit(Regex.Escape(f.Callsign.ToLowerInvariant())) ? 10 : 0)
                                  + (Regex.Split(f.Name.ToLowerInvariant(), "[^a-z]+").Where(w => w != "").ToArray() is { Length: > 1 } nw && hit(string.Join(@"\W+", nw.Select(Regex.Escape))) ? 10 : 0)))
              .Where(h => h.s > 0).OrderByDescending(h => h.s).FirstOrDefault().f;

    // ======================================================================= Numbers (V2), n = Normalize(...)
    /// Digits after a keyword, single (ICAO) or together, at most max: "heading 2 7 0" -> "270", "runway 25 4 miles" -> "25"
    static string? Run(string n, string key, int max) =>
        Regex.Match(n, $@"\b(?:{key}) ?(\d+(?: \d+)*)") is { Success: true } m ? m.Groups[1].Value.Replace(" ", "") is var d && d.Length > max ? d[..max] : d : null;
    static double Dbl(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    /// Altitude in ft: "flight level 1 5 0", "FL150", "angels 15", "cherubs 5", "6 thousand 5 hundred", "4000 feet", "climbing 6500"
    internal static double? AltSlot(string n) =>
        Run(n, "flight level|fl|level", 3) is { } fl ? Dbl(fl) * 100
      : Run(n, "angels", 2) is { } an ? Dbl(an) * 1000
      : Run(n, "cherubs", 2) is { } ch ? Dbl(ch) * 100
      : Regex.Match(n, @"\b(\d+) thousand(?: (\d) hundred)?") is { Success: true } th ? Dbl(th.Groups[1].Value) * 1000 + (th.Groups[2].Success ? Dbl(th.Groups[2].Value) * 100 : 0)
      : Regex.Match(n, @"\b(\d{3,5}) (?:feet|ft)\b|\b(?:altitude|climb|climbing|descend|descending|maintain|passing|leaving)(?: to| for)? (\d{3,5})\b") is { Success: true } f
          ? Dbl(f.Groups[1].Success ? f.Groups[1].Value : f.Groups[2].Value) : null;

    /// Heading: "heading 2 7 0" -> 270
    internal static int? HdgSlot(string n) => Run(n, "heading", 3) is { } h && int.Parse(h) is var v and >= 1 and <= 360 ? v : null;

    /// Fuel in 1000 lb: "state 6 point 2", "fuel state 4 point 2", "hornet ball 5 point 3", "state 6200" -> 6.2
    internal static double? FuelSlot(string n) =>
        Regex.Match(n, @"\b(?:state|ball) (\d+)(?: (?:point )?(\d)\b)?") is { Success: true } m
            ? Dbl(m.Groups[1].Value + (m.Groups[2].Success ? "." + m.Groups[2].Value : "")) is var v && v >= 100 ? v / 1000 : v : null;

    /// Runway: "runway 3 1" -> "31", "runway 7" -> "07", "runway 7, 4 miles" -> "07" (runways only go up to 36)
    internal static string? RwySlot(string n) => Run(n, "runway", 2) is { } r ? (int.Parse(r) > 36 ? r[..1] : r).PadLeft(2, '0') : null;
    /// Side of a parallel runway: "runway 3 0 left", "runway 30l" -> "L" (not "left hand downwind"), otherwise ""
    internal static string RwySide(string n) => Regex.Match(n, @"\brunway ?\d+(?: \d+)* ?([lrc])(?:eft|ight|enter|entre)?\b(?! hand)") is { Success: true } m ? m.Groups[1].Value.ToUpperInvariant() : "";

    /// The same callsign, just misheard: digits equal (or truncated), word up to 1/3 of the letters different ("Enfeld 1-1" = "Enfield 1-1").
    internal static bool SameCallsign(string heard, string known)
    {
        var (hw, hd) = Split(heard); var (kw, kd) = Split(known);
        return hd.Length > 0 && kd.StartsWith(hd) && Lev(hw.ToCharArray(), kw.ToCharArray()) <= Math.Max(1, kw.Length / 3);
        static (string W, string D) Split(string cs) => (new string(cs.ToLowerInvariant().Where(char.IsLetter).ToArray()), new string(cs.Where(char.IsDigit).ToArray()));
    }

    /// Levenshtein distance (letters of a callsign, words of a radio call)
    internal static int Lev<T>(T[] a, T[] b)
    {
        var d = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int diag = d[0]; d[0] = i;
            for (int j = 1; j <= b.Length; j++)
                (diag, d[j]) = (d[j], Math.Min(Math.Min(d[j], d[j - 1]) + 1, diag + (EqualityComparer<T>.Default.Equals(a[i - 1], b[j - 1]) ? 0 : 1)));
        }
        return d[b.Length];
    }
}
