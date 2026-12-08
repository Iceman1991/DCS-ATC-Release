using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// Carrier realism (plan "Träger: Abgleich mit den echten Verfahren", 2026-12-08): recovery windows (cyclic ops), Charlie = time at the ramp,
/// the Case I stack moves down, signal tank, priority by fuel or emergency, wind over deck per type and ship, night = ½ h after sunset (CV NATOPS).
partial class Carrier
{
    // ------------------------------------------------------------ recovery windows (cyclic ops)
    /// "flex": recovery on demand, the ship turns into the wind for each recovery (as before); "cyclic": fixed recovery windows,
    /// the ship turns 10 min before each window and the Case is fixed for the window (config CarrierOps, mission DCSTC_CONFIG).
    public static string OpsMode = "flex";
    /// Window: opens at mission minutes ≡ WinStart (mod WinEvery) after midnight and stays open WinLen minutes (default every hour xx:30 to xx:55).
    public static int WinStart = 30, WinLen = 25, WinEvery = 60;
    public const double TurnLead = 600;   // the ship turns into the wind 10 min before the window
    const double MaxExtend = 600;         // window extended by up to 10 min while someone has commenced or is still in the pattern
    /// Windows only with the mission clock (Y line); without it everything stays on demand.
    public static bool Cyclic => OpsMode.Equals("cyclic", StringComparison.OrdinalIgnoreCase) && Clock >= 0;
    static double Every => Math.Clamp(WinEvery, 10, 1440) * 60.0;
    static double Len => Math.Clamp(WinLen, 5, Math.Clamp(WinEvery, 10, 1440)) * 60.0;

    /// Window (open, close; mission s) that is open at t, otherwise the next one.
    public static (double Open, double Close) WindowAt(double t)
    {
        double ev = Every / 60, start = ((WinStart % ev) + ev) % ev * 60;
        double open = start + Math.Floor((t - start) / Every) * Every;
        if (t >= open + Len) open += Every;
        return (open, open + Len);
    }
    /// Cyclic: first time ≥ t whose ramp time (t + toRamp) lies in a window; flex: t. On full minutes (R365).
    static double Slot(double t, double toRamp)
    {
        if (!Cyclic) return Minute(t);
        for (int i = 0; i < 3; i++)   // the minute rounding can push the ramp time past the close: then the next window
        {
            var (o, c) = WindowAt(t + toRamp);
            t = Minute(Math.Max(t, o - toRamp));
            if (t + toRamp < WindowAt(t + toRamp).Close && t + toRamp >= WindowAt(t + toRamp).Open) break;
        }
        return t;
    }
    static string Hm(double t) => $"{(int)(t / 3600) % 24:00}:{(int)(t / 60) % 60:00}";

    static readonly Dictionary<string, (double Open, double Close, int Case)> winCase = new();   // per ship: the running window and the Case fixed for it at the turn
    /// Case for this ship now. Cyclic: the Case fixed for the running window, only stricter when the weather gets worse (the Air Boss does not relax a recovery); otherwise weather and daylight now.
    static int CaseFor(Boat b, double mt)
    {
        int now = CaseNow();
        return Cyclic && winCase.TryGetValue(b.Group, out var w) && mt >= w.Open - TurnLead && mt < w.Close + MaxExtend ? Math.Max(w.Case, now) : now;
    }

    /// Cyclic: at the turn (10 min before the window) Marshal fixes the Case for the window and tells everyone once per ship.
    List<Ops.Call>? WindowCall(Ops.Me me, Boat b, double mt)
    {
        if (!Cyclic) return null;
        var (o, c) = WindowAt(mt);
        if (mt < o - TurnLead || winCase.TryGetValue(b.Group, out var w) && w.Open == o) return null;
        int cn = CaseNow();
        winCase[b.Group] = (o, c, cn);
        said[b.Group] = cn;   // R229: this "99" already names the Case
        var mm = Digits(((int)(o / 60) % 60).ToString("00"));
        return new() { Say("Marshal", $"99, Marshal, case {Word(cn)} recovery, {(cn >= 2 ? $"CV-1 approach, expected final bearing {Mag(b.ExpFb)}" : $"expected BRC {Mag(b.ExpBrc)}")}{Alt(me, b)}, Charlie time {mm}.", b) with { All = true } };
    }

    /// Ship into the wind now (Program.SteerBoats). Flex: someone in the recovery or launching (as before). Cyclic: from 10 min before the window until its close,
    /// up to 10 min longer while someone has commenced or is in the pattern; outside the window only for priority (fuel, emergency), a player taxiing on the deck
    /// (DCS cannot stop the launch, a launch without wind over deck would be dangerous) and AI landing (DCS AI does not wait for a window).
    public static bool WindNow(Boat b, IEnumerable<Carrier> players, bool aiRecovery, double mt)
    {
        if (aiRecovery) return true;
        var mine = players.Where(p => p.BoatGroup == b.Group).ToList();
        if (mine.Count == 0) return false;
        if (!Cyclic || mine.Any(p => p.prio || p.Taxiing)) return true;
        if (mt >= WindowAt(mt).Open - TurnLead) return true;   // turning in or window open
        var (_, pc) = WindowAt(mt - MaxExtend);   // window just closed: extended for those past the stack / marshal fix
        return pc <= mt && mt < pc + MaxExtend && mine.Any(p => p.Stage >= 2);
    }
    /// Mission time for the window (Program.SteerBoats).
    public static double MissionTime(double now) => Mt(now);

    // ------------------------------------------------------------ Charlie = time at the ramp
    /// Case I: from the stack to the ramp (spin down, initial, break, pattern): 3 min from angels 2, 20 s per 1000 ft above.
    static double Lead1(int angels) => 180 + 20 * Math.Max(0, angels - 2);
    /// Case II/III: from commencing at the marshal fix (angels + 15 DME) to the ramp: 250 kt to 10 DME, then 150 kt.
    static double Dur3(int angels) => (Math.Max(angels + 15, 10) - 10) * 3600.0 / 250 + 10 * 3600.0 / 150;
    /// When this aircraft leaves the stack (Case I: Charlie time minus the way to the ramp) or commences (Case II/III: EAT).
    double GoAt => caseNo == 1 ? charlieAt - Lead1(angels) : charlieAt;
    /// Time at the ramp: Case I the Charlie time, Case II/III EAT plus the way from the marshal fix.
    double RampAt => caseNo == 1 ? charlieAt : charlieAt + Dur3(angels);
    /// Case II/III Marshal: the ship's weather ("mother's weather, ceiling 700 feet, visibility 10 miles"; ceiling only for BKN/OVC, R367).
    static string ShipWx()
    {
        double vis = Sky.VisM / NM;
        var v = vis >= 10 ? "10 miles" : vis < 1 ? "less than 1 mile" : $"{Math.Round(vis):0} mile{(Math.Round(vis) == 1 ? "" : "s")}";
        return $", mother's weather, {(Sky.Clouds && Ceiling ? $"ceiling {Math.Round(Sky.BaseM / Ft / 100) * 100:0} feet" : "no ceiling")}, visibility {v}";
    }

    // ------------------------------------------------------------ priority by fuel or emergency
    bool prio;        // fuel would fall below bingo before the slot, or emergency declared: earliest slot, cyclic outside the window too
    bool bumped;      // moved back by a priority aircraft: Marshal names the new time once
    string type = ""; // aircraft type (wind over deck per type)
    bool taxied;      // moved on the deck since spawn or the trap (cyclic: the ship turns for a launch outside the window only then)
    double slideAt = -99;   // last step down in the Case I stack
    /// Taxiing on the deck toward a launch (cyclic: ship into the wind outside the window).
    public bool Taxiing => launch == 1 && deckWind && taxied;
    static readonly Dictionary<string, double> fb99 = new();   // per ship: final bearing Marshal last told everyone in holding ("99, Marshal, final bearing …")
    static bool Emergency(string n) => Has(n, "emergency", "mayday", "pan pan", "minimum fuel", "min fuel");
    /// Fuel at the slot below bingo: holding at max endurance (55 lb/min for the Hornet, scaled by tank size) until the ramp time; unknown fuel = no.
    bool Short(Ops.Me me, double now, double ramp)
    {
        double lb = Lb(me), k = CvType(me.Type).Lb is > 0 and var tank ? tank / 10800 : 1;
        if (double.IsNaN(lb) || me.Tel is not { } t) return false;
        double d = Alternate(t, me.Coalition) is { } f ? Dist(t.X, t.Z, f.X, f.Z) / NM : 0;
        return lb - k * 55 * Math.Max(0, ramp - now) / 60 < k * (1500 + 20 * d);
    }
    /// Priority aircraft takes the earliest slot; everyone in the stack it lands before moves back by one interval and hears it once (bumped).
    void Bump(List<Carrier> st, int gap)
    {
        double next = charlieAt + gap;
        foreach (var o in st.Where(o => o != this && o.caseNo == caseNo && o.charlieAt >= charlieAt - gap + 1).OrderBy(o => o.charlieAt).ToList())
        {
            if (o.charlieAt >= next) break;
            (o.charlieAt, o.bumped) = (Minute(next), true);
            next = o.charlieAt + gap;
        }
        var sorted = st.OrderBy(o => o.charlieAt).ToList();   // stable: the stack stays ordered by time (Charlie goes to the first one in holding)
        st.Clear(); st.AddRange(sorted);
    }

    // ------------------------------------------------------------ signal tank
    /// Signal tank (CV NATOPS, plan N18): after a bolter or waveoff with fuel below the tank state (bingo plus about two more passes) and an own matching tanker
    /// within 30 NM of the ship. The recovery ends here; after refueling the pilot checks in with Marshal again. null = no tank signal.
    List<Ops.Call>? Tank(Ops.Me me, Boat b, string station)
    {
        double lb = Lb(me), k = CvType(me.Type).Lb is > 0 and var tank ? tank / 10800 : 1;
        if (me.Tel is not { } t || double.IsNaN(lb)) return null;
        double d = Alternate(t, me.Coalition) is { } f ? Dist(t.X, t.Z, f.X, f.Z) / NM : 0;
        if (lb >= k * (3000 + 20 * d) || Ops.TankerNear(Air, me, b.X, b.Z, 30 * NM) is not { } tk) return null;
        var a = tk.A;
        double fromShip = Dist(a.X, a.Z, b.X, b.Z) / NM;
        int nm = Math.Max(1, (int)Math.Round(Dist(t.X, t.Z, a.X, a.Z) / NM)), ang = Math.Max(1, (int)Math.Round(a.AltMsl / Ft / 1000));
        var pos = fromShip < 5 ? "overhead" : $"bears {Mag(Bearing(t.X, t.Z, a.X, a.Z))}, {nm} mile{(nm == 1 ? "" : "s")}";
        var sw = StationFreqs.TryGetValue(station, out var sf) ? sf : b.Freq;
        var c = cs;
        Leave();
        return new() { Say(station, $"{c}, your signal is tank, {tk.Name} {pos}, angels {ang}{(Math.Abs(tk.Freq - sw) > 0.01 ? $", switch {tk.Name} {FreqSay(tk.Freq)}" : "")}.", b),
                       Hint(L($"Tanken bei {tk.Name} (Angels {ang}), danach bei Marshal neu melden.", $"Refuel at {tk.Name} (angels {ang}), then check in with Marshal again.")) };
    }

    // ------------------------------------------------------------ wind over deck
    public const double BaseWod = 27;
    /// Wind over deck per type prefix (config CarrierWod, e.g. { "F-14": 30 }), longest prefix wins; otherwise 27 kt.
    public static Dictionary<string, double> WodByType = new();
    static double WodFor(string type) => WodByType.Where(kv => kv.Key != "" && type.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase)).OrderByDescending(kv => kv.Key.Length)
        .Select(kv => Math.Clamp(kv.Value, 10, 40)).DefaultIfEmpty(BaseWod).First();
    /// Wind over deck the ship steers for (per ship group, set by Program.SteerBoats from the aircraft in the recovery; Marshal's expected BRC uses it).
    public static readonly Dictionary<string, double> WodOf = new();
    /// Target for the ship: the highest of the aircraft in its recovery or launching.
    public static double WodTarget(Boat b, IEnumerable<Carrier> players) => players.Where(p => p.BoatGroup == b.Group).Select(p => WodFor(p.type)).DefaultIfEmpty(BaseWod).Max();
    /// Only launches on this ship (nobody in the recovery): wind down the bow (bow catapults) instead of down the angled deck.
    public static bool LaunchOnly(Boat b, IEnumerable<Carrier> players) => players.Where(p => p.BoatGroup == b.Group).ToList() is { Count: > 0 } m && m.All(p => p.Stage == 0);

    /// Course and speed for the ship now (Program.SteerBoats): null = no reason to be in the wind (window closed, nobody launching or recovering).
    public static (double Brc, double Kt)? Steer(Boat b, IEnumerable<Carrier> players, bool aiRecovery, double mt)
    {
        var mine = players.Where(p => p.BoatGroup == b.Group).ToList();
        if (!WindNow(b, mine, aiRecovery, mt)) return null;
        WodOf[b.Group] = WodTarget(b, mine);
        return b.IntoWindFor(WodOf[b.Group], bow: !aiRecovery && LaunchOnly(b, mine));
    }

    // ------------------------------------------------------------ night (CV NATOPS: Case III from ½ h after sunset to ½ h before sunrise)
    /// From the mission (Y line): sun below the horizon both 30 min ago and in 30 min; null = not sent (then sun below -6°, without sun the time of day).
    public static bool? Night;

    /// Self-test of this part (called from SelfTest).
    static void CycleSelfTest(Action<bool, string> check, Boat b, Func<double, double, double, Telemetry> At)
    {
        var (boats0, clock0, sky0, sun0, ops0, alt0, air0, skew0) = (Boats, Clock, Sky, Sun, OpsMode, Alternate, Air, Skew);
        try
        {
            Boats = new() { b }; Sky = (false, 0, 80000); Sun = double.NaN; Night = null; Skew = 0; Alternate = (_, _) => null; Air = Array.Empty<Traffic>();
            stack.Clear(); said.Clear(); winCase.Clear(); fb99.Clear();
            Ops.Me M(string cs, Telemetry t, double fuel = -1) => new(cs, t, "FA-18C_hornet", 2, 1, fuel);
            string S(Carrier c, string cs, string text, Telemetry t, double now) => string.Join(" | ", c.OnTranscript(text, M(cs, t), now).Select(x => $"{x.Station}: {x.Text}"));
            string Tk(Carrier c, string cs, Telemetry t, double now, double fuel = -1) => string.Join(" | ", c.Tick(M(cs, t, fuel), now).Select(x => $"{(x.All ? "ALL " : "")}{x.Station}: {x.Text}"));
            var far = At(-35 * NM, 0, 18000);
            var hold = At(0, -2 * NM, 2000);

            // Windows: default xx:30-xx:55 every hour; every 90 min from 00:30; flex without windows
            Clock = 10 * 3600; OpsMode = "cyclic";
            var w1 = WindowAt(10 * 3600);        // 10:00 -> 10:30-10:55
            var w2 = WindowAt(10.5 * 3600 + 60); // 10:31 -> open
            var w3 = WindowAt(10 * 3600 + 3300); // 10:55 -> 11:30
            (WinStart, WinLen, WinEvery) = (30, 20, 90);
            var w4 = WindowAt(9 * 3600);         // every 90 min from 00:30: 08:00, 09:30
            (WinStart, WinLen, WinEvery) = (30, 25, 60);
            check(w1 == (37800, 39300) && w2 == (37800, 39300) && w3 == (41400, 42900) && w4 == (34200, 35400),
                  $"Träger Fenster: {Hm(w1.Open)}-{Hm(w1.Close)} | {Hm(w2.Open)} | {Hm(w3.Open)} | 90 min {Hm(w4.Open)}-{Hm(w4.Close)}");

            // Check-in 10:00 in cyclic mode: Case I Charlie (ramp time) in the window 10:30, the second 90 s later; flex as before (2 min + way + 3 min to the ramp)
            var (c1, c2) = (new Carrier(), new Carrier());
            var m1 = S(c1, "Enfield 1-1", "Marshal, Enfield 1-1, checking in", hold, 36000);
            var m2 = S(c2, "Enfield 1-2", "Marshal, Enfield 1-2, checking in", hold, 36010);
            var (ca1, ca2) = (c1.charlieAt, c2.charlieAt);
            OpsMode = "flex";
            var cf = new Carrier();   // flex: behind the stack (90 s), no window
            S(cf, "Enfield 1-3", "Marshal, Enfield 1-3, checking in", hold, 36020);
            var (caf, cfa) = (cf.charlieAt, cf.angels);
            cf.Leave(); OpsMode = "cyclic";
            check(ca1 == 37800 && ca2 == 37920 && m1.Contains("expected Charlie three zero") && m1.Contains("Recovery-Fenster 10:30 bis 10:55") && m2.Contains("hold angels 3") && cfa == 4 && caf == 38040,
                  $"Träger Fenster Case I: {Hm(ca1)} {Hm(ca2)} flex {Hm(caf)} | {m1} | {m2}");

            // Ship: before 10:20 not into the wind (holding), from 10:20 turning, in the window, after 10:55 only while someone is in the pattern, then back
            bool Wind(double mt, params Carrier[] cs) => WindNow(b, cs, false, mt);
            var cp = new Carrier { Stage = 3, boat = "CVN" };
            var wn = $"{Wind(36000, c1)}{Wind(37199, c1)}{Wind(37200, c1)}{Wind(39000, c1)}{Wind(39400, c1)}{Wind(39400, c1, cp)}{Wind(40100, c1, cp)}{Wind(36000)}";
            var cpr = new Carrier { Stage = 1, boat = "CVN", prio = true };
            var wp = $"{Wind(36000, cpr)}{WindNow(b, Array.Empty<Carrier>(), true, 36000)}";
            check(wn == "FalseFalseTrueTrueFalseTrueFalseFalse" && wp == "TrueTrue", $"Träger Fenster: Schiff im Wind {wn} | Vorrang/KI {wp}");

            // Steering (Program.SteerBoats): holding before the window -> stay on course; taxiing to the cat -> down the bow; AI recovery -> angled deck; F-14 in the window -> 30 kt
            var tx = new Carrier { launch = 1, boat = "CVN", deckWind = true, taxied = true };
            var f14 = new Carrier { Stage = 3, boat = "CVN", type = "F-14B" };
            WodByType = new() { ["F-14"] = 30 };
            var bs = b with { Wz = 10 };   // west wind: bow and angled deck differ by the deck angle
            var (s0, s1, s2, s3) = (Steer(bs, new[] { c1 }, false, 36000), Steer(bs, new[] { tx }, false, 36000), Steer(bs, new[] { tx }, true, 36000), Steer(bs, new[] { c1, f14 }, false, 37800));
            double wod14 = WodOf.GetValueOrDefault(b.Group);
            WodByType = new(); WodOf.Clear();
            bool Same((double Brc, double Kt)? x, (double Brc, double Kt) y) => x is { } v && Math.Abs(v.Brc - y.Brc) < 0.01 && Math.Abs(v.Kt - y.Kt) < 0.01;
            check(s0 == null && Same(s1, bs.IntoWindFor(27, bow: true)) && Same(s2, bs.IntoWindFor(27)) && !Same(s1, bs.IntoWindFor(27)) && Same(s3, bs.IntoWindFor(30)) && wod14 == 30,
                  $"Träger Steuerung: Stack {s0} | Rollen {s1} | KI {s2} | F-14 {s3} ({wod14} kt)");

            // 10:20: "99" with the Case for the window, once per ship; the Case stays for the window (gets stricter, not milder)
            var n99 = Tk(c1, "Enfield 1-1", hold, 37200) + "/" + Tk(c2, "Enfield 1-2", hold, 37201);
            Sky = (true, 200, 20000);
            int locked3 = CaseFor(b, 37300);
            Sky = (false, 0, 80000);
            winCase[b.Group] = (37800, 39300, 3);
            int keep3 = CaseFor(b, 38000), after = CaseFor(b, 40000);
            winCase.Clear(); said.Clear();
            check(n99.StartsWith("ALL Marshal: 99, Marshal, case one recovery, expected BRC three five four, altimeter two niner niner two, Charlie time three zero.") && n99.Split("99,").Length == 2 && locked3 == 3 && keep3 == 3 && after == 1,
                  $"Träger Fenster 99: {n99} | Case {locked3}/{keep3}/{after}");

            // Charlie as ramp time: "signal Charlie" 3 min before at angels 2 (10:27), not at 10:30
            var chs = Tk(c1, "Enfield 1-1", hold, 37619) + "/" + Tk(c1, "Enfield 1-1", hold, 37620);
            check(chs.StartsWith("/Tower: Enfield one one, signal Charlie.") || chs.Contains("/Tower: Enfield one one, signal Charlie."), "Träger Charlie = Rampenzeit: " + chs);

            // Stack moves down: c2 (angels 3) to angels 2 once c1 has left, as a text hint, no radio
            var sl = Tk(c2, "Enfield 1-2", hold, 37625) + "/" + c2.angels + "/" + Tk(c2, "Enfield 1-2", hold, 37626);
            check(sl == ": Träger: Angels 2 ist frei: im Holding auf Angels 2 sinken./2/", "Träger Stack rutscht nach: " + sl);
            c1.Leave(); c2.Leave(); stack.Clear();

            // Case III in the window: EAT so that the ramp time (EAT + way from the marshal fix) is in the window; weather in the Marshal call
            Sky = (true, 200, 20000);
            var k3 = new Carrier();
            var mk = S(k3, "Enfield 2-1", "Marshal, Enfield 2-1, checking in", far, 36000);
            double ramp3 = k3.charlieAt + Dur3(k3.angels);
            check(ramp3 >= 37800 && ramp3 < 37860 + Dur3(6) && k3.charlieAt % 60 == 0 && mk.Contains("altimeter two niner niner two, mother's weather, ceiling 700 feet, visibility 10 miles. Marshal mother's"),
                  $"Träger Fenster Case III: EAT {Hm(k3.charlieAt)}, Rampe {Hm(ramp3)} | {mk}");
            k3.Leave(); stack.Clear(); Sky = (false, 0, 80000);

            // Priority: fuel would drop below bingo before the window -> earliest slot (flex timing), the other one moves back and hears it
            var (pa, pb) = (new Carrier(), new Carrier());
            S(pa, "Enfield 3-1", "Marshal, Enfield 3-1, checking in", hold, 36000);
            var mp = S(pb, "Enfield 3-2", "Marshal, Enfield 3-2, checking in, state 2.2", hold, 36010);
            var (pr, pt) = (pb.prio, pb.charlieAt);
            var bumpTxt = Tk(pa, "Enfield 3-1", hold, 36020);
            check(pr && pt < 37800 && pa.charlieAt == 37800 && bumpTxt == "" && mp.Contains("Vorrang"), $"Träger Vorrang Sprit: {pr} {Hm(pt)} | {mp} | {Hm(pa.charlieAt)} {bumpTxt}");
            pa.Leave(); pb.Leave(); stack.Clear();
            var (pc, pd) = (new Carrier(), new Carrier());
            OpsMode = "flex";
            S(pc, "Enfield 3-3", "Marshal, Enfield 3-3, checking in", hold, 36000);
            double pc0 = pc.charlieAt;
            var me = S(pd, "Enfield 3-4", "Marshal, Enfield 3-4, emergency, checking in", hold, 36005);
            var bump = Tk(pc, "Enfield 3-3", hold, 36006);
            check(pd.prio && pd.charlieAt < pc.charlieAt && pc.charlieAt > pc0 && bump.StartsWith("Marshal: Enfield three three, Marshal, new expected Charlie ") && Stack("CVN")[0] == pd,
                  $"Träger Vorrang Notfall: {me} | {bump} | {Hm(pd.charlieAt)} vor {Hm(pc.charlieAt)}");
            pc.Leave(); pd.Leave(); stack.Clear(); OpsMode = "cyclic";

            // Deck outside the window: hint for the next window, ship only turns when the player taxis
            var dkT = new Telemetry(Nimitz.H + 1, 0, 10, 0, 50, 0, 0, 0, 0);
            var dl = new Carrier();
            var dh = Tk(dl, "Enfield 4-1", dkT, 36000) + "/" + Wind(36000, dl) + "/" + Tk(dl, "Enfield 4-1", dkT with { X = 120 }, 36030) + "/" + Wind(36030, dl);
            check(dh == ": Träger: Nächstes Recovery-Fenster 10:30 bis 10:55: Das Schiff dreht ab 10:20 in den Wind, Start, sobald es im Wind ist./False//True",
                  "Träger Fenster: Deck -> " + dh);

            // Flex: as before, ship into the wind for anyone in the recovery, no windows
            OpsMode = "flex";
            check(!Cyclic && Wind(36000, new Carrier { Stage = 1, boat = "CVN" }) && Slot(36001, 0) == 36060, "Träger flex: auf Abruf wie bisher");

            // Signal tank: bolter with 2.6 (tank state 3.0) and an own basket tanker over the ship -> tank, recovery ends (not gone); no tanker -> nothing
            Air = new[] { new Traffic(70, "S-3B Tanker", 1 * NM, 0, 6000 * Ft, 0, 130, "ATC Texaco", "", true, 2), new Traffic(71, "KC-135", 2 * NM, 0, 20000 * Ft, 0, 200, "ATC Shell", "", true, 2) };
            var ct = new Carrier { Stage = 3, boat = "CVN", cs = "Enfield one one", caseNo = 1 };
            var tk = ct.Tank(new Ops.Me("Enfield 1-1", At(0.6 * NM, 0, 500), "FA-18C_hornet", 2, 1, 0.24), b, "Tower");
            var tkHi = new Carrier { Stage = 3, boat = "CVN" }.Tank(new Ops.Me("Enfield 1-1", At(0.6 * NM, 0, 500), "FA-18C_hornet", 2, 1, 0.5), b, "Tower");
            Air = Array.Empty<Traffic>();
            var tkNo = new Carrier { Stage = 3, boat = "CVN" }.Tank(new Ops.Me("Enfield 1-1", At(0.6 * NM, 0, 500), "FA-18C_hornet", 2, 1, 0.24), b, "Tower");
            check(tk is [{ Station: "Tower" } t0, _] && t0.Text.StartsWith("Enfield one one, your signal is tank, Texaco overhead, angels 6, switch Texaco ") && ct.Stage == 0 && !ct.Gone && tkHi == null && tkNo == null,
                  $"Träger Signal Tank: {string.Join(" | ", (tk ?? new()).Select(x => x.Text))} | voll {tkHi?.Count} | ohne Tanker {tkNo?.Count}");

            // Wind over deck: exact (ship's own headwind counted) -> relative wind along the angled deck at 27 kt; per type (F-14 30 kt); Tarawa at most 24 kt; launch only: down the bow
            var bw = b with { Wz = 10 };   // west wind 19.4 kt
            (double Dir, double Kt) Rel(Boat x, (double Brc, double Kt) iw)
            {
                double h = iw.Brc * Math.PI / 180, rx = x.Wx - Math.Cos(h) * iw.Kt * Kt, rz = x.Wz - Math.Sin(h) * iw.Kt * Kt;
                return ((Math.Atan2(-rz, -rx) * 180 / Math.PI + 360) % 360, Math.Sqrt(rx * rx + rz * rz) / Kt);
            }
            var iw = bw.IntoWind;
            var (rd, rk) = Rel(bw, iw);
            WodByType = new() { ["F-14"] = 30 };
            var w14 = WodTarget(b, new[] { new Carrier { Stage = 1, boat = "CVN", type = "FA-18C_hornet" }, new Carrier { Stage = 1, boat = "CVN", type = "F-14B" } });
            WodByType = new();
            var (bd, bk) = Rel(bw, bw.IntoWindFor(27, bow: true));
            var ta = (b with { Type = "LHA_Tarawa" }).IntoWindFor(30).Kt;
            check(Math.Abs(((rd - (iw.Brc - 9.1)) % 360 + 540) % 360 - 180) < 0.5 && Math.Abs(rk - 27) < 0.3 && iw.Brc > 281 && w14 == 30 && Math.Abs(((bd - 270) + 540) % 360 - 180) < 0.5 && Math.Abs(bk - 27) < 0.3 && ta == 24
                  && LaunchOnly(b, new[] { new Carrier { launch = 1, boat = "CVN", deckWind = true } }) && !LaunchOnly(b, new[] { new Carrier { launch = 1, boat = "CVN", deckWind = true }, new Carrier { Stage = 1, boat = "CVN" } }),
                  $"Träger Wind über Deck: {iw} -> {rd:0.0}° {rk:0.0} kt | F-14 {w14} | Bug {bd:0.0}° {bk:0.0} | Tarawa {ta}");

            // Night: flag from the mission wins (sun -4° but ½ h after sunset -> Case III; sun -7° before ½ h before sunrise ... -> as sent)
            Sun = -4; Night = true; int nI = CaseNow(); Sun = -7; Night = false; int nD = CaseNow(); Night = null; int nOld = CaseNow(); Sun = double.NaN;
            check(nI == 3 && nD == 1 && nOld == 3, $"Träger Nacht ½ h nach Sonnenuntergang: {nI}/{nD}/{nOld}");

            // 99 final bearing in holding: once for all per ship (Case III, ship turned to 010)
            var bFb = b with { Hdg = 10 * Math.PI / 180, NoTurn = true };
            Boats = new() { bFb }; Sky = (true, 200, 20000);
            OpsMode = "flex";
            var (f1, f2) = (new Carrier { Stage = 1, caseNo = 3, boat = "CVN", cs = "Enfield one one", fbSaid = b.ExpFb, charlieAt = 99999 }, new Carrier { Stage = 1, caseNo = 3, boat = "CVN", cs = "Enfield one two", fbSaid = b.ExpFb, charlieAt = 99999 });
            Tk(f1, "Enfield 1-1", far, 50000); Tk(f2, "Enfield 1-2", far, 50000);
            var fbt = Tk(f1, "Enfield 1-1", far, 50010) + "/" + Tk(f2, "Enfield 1-2", far, 50010);
            Boats = new() { b };
            check(fbt == $"ALL Marshal: 99, Marshal, final bearing {Mag(bFb.ExpFb)}./", "Träger 99 final bearing: " + fbt);
        }
        finally
        {
            (Boats, Clock, Sky, Sun, OpsMode, Alternate, Air, Skew) = (boats0, clock0, sky0, sun0, ops0, alt0, air0, skew0);
            Night = null; stack.Clear(); said.Clear(); winCase.Clear(); fb99.Clear(); WodByType = new(); (WinStart, WinLen, WinEvery) = (30, 25, 60);
        }
    }
}
