using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DcsTheatreControl;

/// BMS-style radio wheel as an overlay over DCS (windowed mode).
/// Key (default Ä) opens/closes, 1–9 selects, 0/Enter = suggested radio call, Backspace back, Esc closes.
/// HOTAS: button opens/closes, coolie hat up/down highlights, right selects, left back.
/// Controllers like the F10 menu of the mission (DcsTheatreControlMission.lua), plus Range, AWACS, Tanker, Debriefing.
sealed class Wheel : Form
{
    /// Role: the stock label when the shown Label is renamed (1944 wheel), for the controller frequency and the suggestion.
    internal record Item(string Label, string? Text = null, Item[]? Sub = null, string? Role = null) { public string Id => Role ?? Label; }

    /// Each level at most 9 entries (keyboard 1–9, R17): "Platz wählen" and "Say again" in Allgemein, end FF via Enter (Tower.Suggest).
    /// R307: only what fits the situation is shown (Fits, Vis); entries behind the ninth only if enough before it are hidden.
    internal static readonly Item[] All =
    {
        new("Ground", Sub: new Item[]
        {
            new("Request startup", "Ground: request startup"), new("IFR clearance", "Ground: request IFR clearance", Array.Empty<Item>()), new("Request taxi", "Ground: request taxi"),
            new("Vacated, taxi to parking", "Ground: runway vacated, request taxi to parking"), new("Progressive taxi", "Ground: request progressive taxi"), new("Say again taxi", "Ground: say again taxi route"), new("Request runway crossing", "Ground: request runway crossing"),
            new("Hot brakes", "Ground: hot brakes"),   // R251
            new(L("Alarmstart-Bereitschaft", "Alert status"), "Ground: alert five"),   // A4 (module gci): "alert five"
        }),
        new("Tower", Sub: new Item[]
        {
            new("Ready for departure", "Tower: ready for departure"), new("Ready, closed pattern", "Tower: ready for departure, closed pattern"),
            new("Initial", "Tower: initial"), new("Overhead", "Tower: overhead"), new("Base, gear down", "Tower: base, gear down"),   // Reporting duty: overhead join and landing report only when called
            new("Final, gear down, full stop", "Tower: final, gear down, full stop"), new("Base, touch and go", "Tower: base, gear down, touch and go"),
            new("Going around", "Tower: going around"),
            new("Closed / SFO", Sub: new Item[]   // R202/R204
            {
                new("Request closed", "Tower: request closed traffic"), new("Request departure", "Tower: request departure"),   // forum 0.13: out of the pattern (on final: option, then departure)
                new("Request SFO", "Tower: request S F O"), new("High key", "Tower: high key"), new("Low key, gear down", "Tower: low key, gear down"),
                new("Ready, practice approach", "Tower: ready for departure, practice approach"),   // R253: IMC instead of closed pattern (radar pattern)
                new("Ready, unrestricted climb", "Tower: ready for departure, request unrestricted climb"), new("Ready, tactical departure", "Tower: ready for departure, request tactical departure"),
                new(L("Alarmstart anfordern", "Request scramble"), "Tower: request scramble departure"),   // A4b
            }),
        }),
        new("Approach", Sub: new Item[]
        {
            new(L("Airborne (nach Start)", "Airborne (after takeoff)"), "Approach: airborne, climbing"), new("Inbound for landing", "Approach: inbound for landing"), new("Inbound, pattern work", "Approach: inbound for pattern work, touch and go"),
            new("Request ILS / straight in", "Approach: request straight in"), new("Flight following", "Approach: request flight following"),
            new(L("Abmelden (cancel approach)", "Cancel approach"), "Approach: cancel approach"),
            new(L("Verkehr", "Traffic"), Sub: new Item[] { new("Traffic in sight", "Approach: traffic in sight"), new("Negative contact", "Approach: negative contact") }),   // max. 9: answers to traffic advisories bundled (no procedure suggestion)
            new("C R P", "Approach: C R P"),   // Reporting duty: handoff at C R P only when called
            new(L("Fahrt melden", "Report airspeed"), "Approach: report airspeed"),   // R129: answer to "say airspeed", Program inserts the speed ("340 knots")
            new("Say again", "Approach: say again"), new("Request higher", "Approach: request higher"),
            new("Leaving the zone", "Approach: leaving the control zone"),   // R7 / N3: only when due (after "report leaving the control zone" / "report clear of the zone"), last: fellow players see the first 9
            // R307: only if enough before it is hidden (fellow players: the first 9 as before)
        }),
        new("Center", Sub: new Item[]   // en-route controller (module center, only on a map with a Center): entries per state (WheelFits)
        {
            new("Check in", "Center: checking in"), new("Request altitude", "Center: request higher"), new("Request direct", "Center: request direct", Array.Empty<Item>()),
            new("Leaving frequency", "Center: leaving frequency"),
        }),
        new("Range", Sub: new Item[]
        {
            new("Check in", "Range: checking in"), new("IP inbound", "Range: IP inbound"), new("In hot", "Range: in hot"), new("Off safe", "Range: off safe"),
            new("Check out", "Range: checking out"), new("Check out, hung ordnance", "Range: checking out, hung ordnance"),   // R251
        }),
        new("JTAC", Sub: new Item[]   // J11: only if the own side has a JTAC / FAC(A) (Jtac); readback/in/off get lines 4+6 / direction from the app (Ops.CasWheel)
        {
            new("Check in", "JTAC: checking in"), new("Ready to copy", "JTAC: ready to copy"), new("Readback", "JTAC: readback"),
            new("Say again 9-line", "JTAC: say again 9-line"),
            new("Mark / laser", Sub: new Item[]   // mark type without mission edits; colours / illum only from a ground JTAC (FAC(A) uses WP)
            {
                new("Request mark", "JTAC: request mark"), new("Red smoke", "JTAC: request red smoke"), new("Green smoke", "JTAC: request green smoke"),
                new("White smoke", "JTAC: request white smoke"), new("Orange smoke", "JTAC: request orange smoke"), new("Blue smoke", "JTAC: request blue smoke"),
                new("Illumination", "JTAC: request illum"), new("Sparkle (IR)", "JTAC: request sparkle"), new("Laser on", "JTAC: laser on"),
            }),
            new("Tally", "JTAC: tally target"), new("In", "JTAC: in"), new("Off", "JTAC: off"), new("Check out", "JTAC: checking out"),
        }),
        new("AWACS", Sub: new Item[]
        {
            new("Check in", "AWACS: checking in"), new("Picture", "AWACS: request picture"), new("Bogey dope", "AWACS: bogey dope"), new("Sort", "AWACS: request sort"),
            new(L("Nächster Tanker", "Nearest tanker"), "AWACS: vector to tanker"), new(L("Vektor nächster Platz", "Vector nearest airfield"), "AWACS: vector to nearest airfield"),
            new("Check out", "AWACS: checking out"),
            new(L("Gefecht", "Combat"), Sub: new Item[]   // LD17: same calls as spoken (flight: the assigned or next one)
            {
                new("Committing", "AWACS: committing"), new("Fox three", "AWACS: fox three"), new("Splash", "AWACS: splash one"),
                new("Defending", "AWACS: missile, defending"), new("Request support", "AWACS: request support"), new("Unable", "AWACS: unable"),
                new("Winchester", "AWACS: winchester"), new("Bingo, RTB", "AWACS: bingo, RTB"), new("Say again", "AWACS: say again"),
            }),
            new(L("Abfangführung", "Intercept"), Sub: new Item[]   // A3: last, so the other keys stay (VoiceAttack)
            {
                new("Request vectors", "AWACS: request vectors"), new("Stern conversion", "AWACS: request stern conversion"),
                new("Judy", "AWACS: judy"), new("Tally", "AWACS: tally"), new("Abort", "AWACS: abort intercept"),
                new("Identify bogey", "AWACS: request identify"), new("Visual ID", "AWACS: visual ID"),
            }),
        }),
        new("Tanker", Sub: new Item[]
        {
            new("Request rejoin", "Tanker: request rejoin"), new("Visual", "Tanker: visual"), new("Observation", "Tanker: observation"), new("Pre-contact", "Tanker: pre contact"),
            new("Refuel complete", "Tanker: refuel complete"), new("Abort", "Tanker: abort"), new("Say position", "Tanker: say position"),
        }),
        new("Carrier", Sub: new Item[]
        {
            new("Marshal check in", "Carrier: Marshal, checking in"), new("See you at", "Carrier: see you at angels"),
            new("Initial", "Carrier: initial"), new("Commencing", "Carrier: commencing"), new("Platform", "Carrier: platform"),
            new("Ball", "Carrier: ball"), new("Clara", "Carrier: Clara"), new("Pigeons", "Carrier: pigeons"),
            new("Strike check in", "Carrier: Strike, checking in"), new("Strike check out", "Carrier: Strike, checking out"),
            new("Red Crown check in", "Carrier: Red Crown, checking in"), new("Red Crown check out", "Carrier: Red Crown, checking out"),
        }),
        new("Tasking", Sub: new Item[]   // #66 Operation Command Service: only with a task zone of the own side (Ocs); after Carrier, so the fixed numbers (#52) stay
        {
            new(L("Auftrag anfordern", "Request tasking"), "OCS: checking in, request tasking"), new(L("Aufträge nennen", "Say tasks"), "OCS: say available tasks"),
            new(L("Kurs zum Auftrag", "Vector to task"), "OCS: request vector to task area"), new("On station", "OCS: on station"), new(L("Auftrag erledigt", "Task complete"), "OCS: task complete"),
            new(L("Auftrag abbrechen", "Abort task"), "OCS: unable, abort task"), new(L("Neuer Auftrag", "New task"), "OCS: request new tasking"),
            new("Winchester, RTB", "OCS: winchester, RTB"), new("Check out", "OCS: checking out"),
        }, Role: "OCS"),
        new(L("Notfall", "Emergency"), Sub: new Item[]
        {
            new("MAYDAY", Sub: Kinds("mayday mayday mayday", "immediate")), new("PAN PAN", Sub: Kinds("pan pan, pan pan, pan pan", "priority")),
            new(L("Spritmangel", "Minimum fuel"), "minimum fuel"),   // R245: AIM 5-5-15, no emergency, no priority
            new("Hung ordnance", "Approach: hung ordnance"),   // R251 (to Approach; no airfield in the Approach menu anymore, max. 9)
            new("Flameout, high key", "Tower: flameout, high key"),   // R296: real flameout over the airfield (emergency), then Enter "low key, gear down"
            new(L("Notfall beenden", "Cancel emergency"), "cancel emergency"),
            new(L("CSAR übernehmen", "CSAR pickup"), "CSAR: will pick up"), new(L("CSAR Rauch/Leuchtkugel", "CSAR smoke / flare"), "CSAR: pop smoke"),   // FI6: helicopters
        }),
        new(L("Allgemein", "General"), Sub: new Item[]
        {
            new(L("Platz wählen", "Select airfield"), Sub: Array.Empty<Item>()),   // content on opening: nearest airfields (Near)
            new("Radio check", "radio check"), new("Say again", "say again"), new("QNH / weather", "request weather"), new(L("ATIS hören", "Listen to ATIS"), "atis"),
            new(L("Prüfflug an/aus", "Checkride on/off"), "checkride"), new("Debriefing / Log", Sub: new Item[] { new("Debriefing", "debrief"), new(L("Log markieren", "Mark log"), "mark log") }), new(L("Einstellungen", "Settings"), "settings"),
            new("Request zone transit", "Approach: request zone transit"),   // N3: transit through the control zone; last and the only phase-filtered entry here, so the other keys stay fixed (VoiceAttack)
        }),
    };
    /// A30: type of emergency; Program adds position, altitude and heading (PilotCall), Approach picks the nearest suitable airfield.
    /// R245: fuel only as MAYDAY ("MAYDAY MAYDAY MAYDAY FUEL", ICAO Doc 4444 15.5.4; USAF "emergency fuel"), never as PAN. R251: bird strike.
    static Item[] Kinds(string sig, string land) => new (string De, string En, string Say)[]
    {
        ("Triebwerksausfall", "Engine failure", "engine failure"), ("Treibstoff", "Fuel", "emergency fuel"), ("Hydraulik", "Hydraulic failure", "hydraulic failure"),
        ("Gefechtsschaden", "Battle damage", "battle damage"), ("Medizinisch", "Medical", "medical emergency"), ("Vogelschlag", "Bird strike", "bird strike"),
    }.Where(k => k.Say != "emergency fuel" || sig.StartsWith("mayday"))
     .Select(k => new Item(L(k.De, k.En), $"{(k.Say == "emergency fuel" ? sig + " fuel" : sig)}, {k.Say}, request {land} landing")).ToArray();
    /// Warbirds (WWII) mode part 2: the wheel of a warbird pilot (Program sets it from the host's type): 1944 labels, no modern-only entries,
    /// Ground + Tower + Approach as one "Tower" (Inbound, Request Permission to Land, Clear of Traffic first), "Flight / Wingman", AWACS as "Fighter Control".
    public static Func<bool> Wb = () => false;
    public static Func<bool> Crystals = () => false;   // part 4: this warbird slot has radio crystals (Program sets it): the airfield picker then sets Ch B instead of switching
    static Item[] Cur => Wb() ? WbAll : All;
    static string Rl(string role) => Wb() && role is "Ground" or "Approach" ? "Tower" : role;   // suggested role -> top level entry
    static Item[]? wbAll; static bool wbCenter;   // rebuilt when WarbirdCenter changes (Center entries hidden or not)
    internal static Item[] WbAll { get { if (wbAll == null || wbCenter != Warbirds.Center) (wbAll, wbCenter) = (Warbird(All), Warbirds.Center); return wbAll; } }
    static Item[] Warbird(Item[] xs)
    {
        static Item[] Tr(Item[] a) => a.Where(i => i.Text == null || !Warbirds.IsHidden(i.Text))
            .Select(i => (i, Sub: i.Sub is { Length: > 0 } s ? Tr(s) : i.Sub)).Where(x => x.Sub is not { Length: 0 } || x.i.Sub!.Length == 0)   // a submenu that lost all its entries goes too (the airfield picker, empty from the start, stays)
            .Select(x => x.i with { Label = Warbirds.Labels.GetValueOrDefault(x.i.Label, x.i.Label), Sub = x.Sub, Role = x.i.Role ?? x.i.Label }).ToArray();
        var t = Tr(xs);
        var tower = new Item("Tower", null, new Item[] { new("Inbound", "Approach: inbound for landing"), new("Request Permission to Land", "Tower: request landing"), new("Clear of Traffic", "Tower: leaving the pattern") }   // existing calls: inbound, landing request (reads as "inbound, landing"), leaving the pattern
            .Concat(t.Where(i => i.Role is "Ground" or "Tower" or "Approach").SelectMany(i => i.Sub ?? Array.Empty<Item>())).ToArray(), "Tower");
        var flight = new Item("Flight / Wingman", null, new (string L, string T)[] { ("Rejoin Formation", "rejoin"), ("Cover Me", "cover me"), ("Engage Bandits", "engage bandits"), ("Attack My Target", "attack my target"),
            ("Attack Ground Targets", "engage ground targets"), ("Finger Four", "finger four"), ("Return to Base", "return to base") }.Select(f => new Item(f.L, "Flight: " + f.T)).ToArray());   // Program.WingCmd -> DCS wingman radio menu
        return t.Where(i => i.Role is not ("Ground" or "Tower" or "Approach")).Select(i => i.Label == "General" ? i with { Sub = i.Sub!.Append(new Item("Show Radio Crystals", "check crystals")).ToArray() }
            : i.Label == "Fighter Control" ? i with { Sub = i.Sub!.SelectMany(x => x.Text == "AWACS: bogey dope" ? new[] { x, new Item("Ground Target Report", "AWACS: ground target report") } : new[] { x }).ToArray() } : i).Prepend(flight).Prepend(tower).ToArray();
    }
    static Item[]? top;
    /// Range or Carrier only if the mission has one, AWACS or Tanker only if one of the own side is present, controller only with a fitting entry (R307)
    /// (same array as long as this does not change; with the wheel open the last built applies: items == top)
    internal static Item[] Top
    {
        get
        {
            var (aw, tk) = Up();
            var fix = Program.Cfg.WheelFixed;   // #52: fixed numbers, only the module selection removes entries (no presence or phase filter)
            var t = Vis(Mod(Cur.Where(i => fix || i.Id switch { "Range" => Ops.Range != null, "Carrier" => Cv(), "AWACS" => aw, "Tanker" => tk, "JTAC" => Jtac(), "Center" => Cen(), "OCS" => Ocs(), _ => true })), fix ? _ => true : Fits(), 2);
            if (top == null || !t.SequenceEqual(top)) top = t;
            return top;
        }
    }
    public static Func<(bool Awacs, bool Tanker)> Up = () => (true, true);   // own AWACS/GCI or tanker in the air, Program sets it (fellow players, preview: both)
    public static Func<bool> Jtac = () => true;   // J11: own side has a living JTAC / FAC(A), Program sets it (fellow players, preview: yes)
    public static Func<bool> Ocs = () => false;   // #66: the mission has a task zone for the own side, Program sets it (fellow players without mission data, preview: no)
    public static Func<bool> Cv = () => true;   // the mission has a carrier, Program sets it (fellow players: the host has the mission, preview: yes)
    public static Func<bool> Cen = () => true;   // the map has a Center for the own side (module on), Program sets it (fellow players, preview: yes)
    public static Func<(string Cs, double Freq)[]> Jtacs = Array.Empty<(string, double)>;   // callsigns of the own JTAC / FAC(A), Program sets it; with two or more "Check in" asks which one
    /// R307: does this radio call fit right now (Program.WheelFits: phase, open question, traffic advisory, Range/Tanker/Carrier)? Fellow players/preview: no state, everything.
    public static Func<Func<string, bool>> Fits = () => _ => true;
    /// R307: visible with text if it fits; submenu if one in it fits; with neither (Platz wählen) always. At most 9 (keys 1–9); if nothing fits, everything.
    /// Module selection (setup/settings): entries of deselected modules removed before Vis, so its fallback never shows them. Platz wählen with ATC.
    internal static Item[] Mod(IEnumerable<Item> xs) => xs.Where(ModOk).ToArray();
    static bool ModOk(Item i) => i.Text != null ? Program.TextOn(i.Text) : i.Sub is { Length: > 0 } ? i.Sub.Any(ModOk) : Program.On("atc");
    internal static Item[] Vis(Item[] xs, Func<string, bool> f, int keep = 0)
    {
        bool Ok(Item i) => i.Text != null ? f(i.Text) : i.Sub is not { Length: > 0 } || i.Sub.Any(Ok);
        var o = xs.Where(Ok).ToArray();
        var v = keep > 0 && o.Length > 9 ? o.Take(9 - keep).Concat(o.TakeLast(keep)).ToArray() : o.Take(9).ToArray();   // keep: the last entries (top level: Notfall, Allgemein) survive the cut
        return v.Length > 0 ? v : xs.Take(9).ToArray();
    }

    /// Self-test R17: every level reachable by keyboard, also with Range and Carrier.
    public static void SelfTest(Action<bool, string> check)
    {
        foreach (var (name, n) in All.Where(i => i.Sub != null).SelectMany(i => i.Sub!.Where(s => s.Sub != null).Select(s => ($"{i.Label}/{s.Label}", s.Sub!.Length)).Prepend((i.Label, i.Sub!.Length))).Prepend(("Top", All.Length)))
            check(n <= 9 || name is "Approach" or "Carrier" or "Top", $"Funkrad {name}: {n} Einträge (max. 9)");   // R307: Approach has 12, visible at most 9 (Vis); Top 10 with JTAC (only shown with a leader)
        int b32 = 1 << 31;
        check(!Pressed(null, b32, b32) && !Pressed(b32, b32, b32) && Pressed(0, b32, b32) && !Pressed(b32, 0, b32), "#25 Funkrad: Joystick-Taste beim Start schon gedrückt öffnet nicht, erst ein neuer Druck");
        check(Program.NewPress(null, b32) == 0 && Program.NewPress(b32, b32) == 0 && Program.NewPress(0, b32) == b32 && Program.NewPress(b32, 0) == 0 && Program.NewPress(0 | b32, b32) == 0, "#37 Tasten festlegen: beim Start schon gedrückter Joystick-Knopf (auch erst im Einschwingfenster gesehen) wird nicht übernommen, erst ein neuer Druck");
        int? lb = null;   // switch on, device silent at first, a dropout in between: no press; released and pressed again: one press
        var ed = new int?[] { null, b32, null, b32, 0, b32, b32 }.Select(r => Edge(ref lb, r, b32)).ToArray();
        check(ed.SequenceEqual(new[] { false, false, false, false, false, true, false }), "#25 Funkrad: ausgefallene Joystick-Abfrage zählt nicht als losgelassen: " + string.Join(",", ed));
        // Discord CT7: DCS window over several monitors, the wheel sat on the gap between two of them
        (string, Rectangle, bool) d1 = ("DISPLAY1", new(0, 0, 2560, 1440), true), d2 = ("DISPLAY2", new(2560, 0, 1920, 1080), false), d0 = ("DISPLAY3", new(-2560, 0, 2560, 1440), false), r1 = ("DISPLAY4", new(2560, 0, 2560, 1440), false);
        void Spot(string what, Rectangle? dcs, (string, Rectangle, bool)[] on, string want, Rectangle exp) { var a = Area(dcs, on, want); check(a == exp, $"Funkrad Monitor, {what}: {a}"); }
        Spot("DCS über zwei", new(0, 0, 4480, 1440), new[] { d1, d2 }, "", d1.Item2);
        Spot("DCS über zwei, Hauptmonitor rechts", new(-2560, 0, 5120, 1440), new[] { d0, d1 }, "", d1.Item2);
        Spot("drei nebeneinander: der mittlere", new(-2560, 0, 7680, 1440), new[] { ("DISPLAY3", d0.Item2, true), ("DISPLAY1", d1.Item2, false), r1 }, "", d1.Item2);
        Spot("DCS auf einem, Rand ragt über", new(-8, -8, 2576, 1456), new[] { d1, d2 }, "", new(-8, -8, 2576, 1456));
        Spot("DCS im Fenster auf dem zweiten", new(2700, 100, 1280, 720), new[] { d1, d2 }, "", new(2700, 100, 1280, 720));
        Spot("gewählt", new(0, 0, 4480, 1440), new[] { d1, d2 }, "display2", d2.Item2);
        Spot("gewählt, nicht angeschlossen", new(0, 0, 4480, 1440), new[] { d1, d2 }, "DISPLAY7", d1.Item2);
        Spot("ohne DCS", null, new[] { d2, d1 }, "", d1.Item2);
        var oj = Jtacs; Jtacs = () => new[] { ("Axeman 1-1", 133.5), ("Pontiac 1-1", 135.4) };
        var jp = JtacPick(new("Check in", "JTAC: checking in"));
        check(jp?.Length == 2 && jp[1].Text == "JTAC: Pontiac 1-1, checking in" && jp[1].Label == "Pontiac 1-1 135.4" && jp[0].Label == "Axeman 1-1 133.5" && JtacPick(new("In", "JTAC: in")) == null, "Funkrad: zwei JTAC -> Check in fragt welcher, Name + Frequenz -> " + jp?[1].Label);
        Jtacs = () => new[] { ("Axeman 1-1", 133.5) }; check(JtacPick(new("Check in", "JTAC: checking in")) == null, "Funkrad: ein JTAC -> Check in direkt"); Jtacs = oj;
        // R307: without state (fellow players, preview) everything as before: Approach the first 9, without Say again/Request higher
        var apC = string.Join(",", Vis(All.First(i => i.Label == "Approach").Sub!, _ => true).Select(i => i.Label));
        check(apC == $"{L("Airborne (nach Start)", "Airborne (after takeoff)")},Inbound for landing,Inbound, pattern work,Request ILS / straight in,Flight following,{L("Abmelden (cancel approach)", "Cancel approach")},{L("Verkehr", "Traffic")},C R P,{L("Fahrt melden", "Report airspeed")}",
              "R307 Funkrad ohne Zustand (Mitspieler) Approach: " + apC);
        // AWACS/Tanker only if present; back from "Platz wählen" to Allgemein, from there to the top level
        var up = Up;
        Up = () => (false, true);
        var tl = string.Join(",", Top.Select(i => i.Label));
        Up = up;
        var jt = Jtac; Jtac = () => false;   // client mode (ClientMode): no JTAC, so Carrier fits into the 9
        var cl = string.Join(",", Top.Select(i => i.Label));
        Jtac = jt;
        check(!tl.Contains("AWACS") && tl.Contains("Tanker") && cl.Contains("AWACS") && cl.Contains("Carrier"), "Funkrad ohne AWACS / Mitspieler mit AWACS und Carrier: " + tl + " / " + cl);
        {   // #52: WheelFixed: nothing present, any phase -> same entries in the same order, only the module selection removes; the cut keeps Emergency/General last
            var (wf, up0, jt0, cv0, cen0, fits0) = (Program.Cfg.WheelFixed, Up, Jtac, Cv, Cen, Fits);
            (Up, Jtac, Cv, Cen, Fits) = (() => (false, false), () => false, () => false, () => false, () => _ => false);
            Program.Cfg.WheelFixed = false; var free = string.Join(",", Top.Select(i => i.Label));
            Program.Cfg.WheelFixed = true; var fx = string.Join(",", Top.Select(i => i.Label));
            var want = Vis(Mod(All), _ => true, 2);
            (Program.Cfg.WheelFixed, Up, Jtac, Cv, Cen, Fits) = (wf, up0, jt0, cv0, cen0, fits0);
            check(fx == string.Join(",", want.Select(i => i.Label)) && fx.Contains("AWACS") && fx.Contains("Range") && fx.Contains("JTAC") && fx.StartsWith("Ground,Tower") && fx.EndsWith($"{L("Notfall", "Emergency")},{L("Allgemein", "General")}") && fx.Split(',').Length == Math.Min(9, All.Length) && !free.Contains("AWACS"),
                  $"#52 Funkrad fest: {fx} (ohne: {free})");
            // Allgemein: "Debriefing / Log" keeps its key on the ground and airborne (zone transit is last)
            var gn = All.First(i => i.Label == L("Allgemein", "General"));
            int KeyOf(bool air) => Array.FindIndex(Vis(Mod(gn.Sub!), x => air || x != "Approach: request zone transit"), i => i.Label == "Debriefing / Log") + 1;
            check(KeyOf(false) == KeyOf(true) && KeyOf(true) == 7, $"#52 Allgemein: Debriefing / Log Taste am Boden {KeyOf(false)}, in der Luft {KeyOf(true)}");
        }
        // R13: AWACS "Nächster Tanker" names the tanker (with frequency), not the nearest airfield
        var tkText = All.First(i => i.Label == "AWACS").Sub!.First(i => i.Label == L("Nächster Tanker", "Nearest tanker")).Text!;
        var me = new Ops.Me("Enfield 1-1", new Telemetry(6000, 6000, 200, 0, 0, 0, 0, 0, 0), "FA-18C_hornet", 2);
        var air = new List<Traffic> { new(4, "E-3A", -60 * 1852, 0, 9000, 0, 150, "Overlord", "", true, 2), new(2, "KC135MPRS", 0, 30 * 1852, 6700, 0, 140, "ATC Texaco #1", "", true, 2) };
        var tkr = new Ops().OnTranscript("AWACS", tkText, me, air, new List<Airfield> { Airfield.Kutaisi() }, 0).FirstOrDefault()?.Text ?? "";
        check(tkr.StartsWith("Enfield one one, Overlord, nearest tanker Texaco, bearing zero eight four, 30 miles") && tkr.Contains(", contact Texaco, two five five") && !tkr.Contains("Kutaisi"), $"R13 Funkrad {tkText} -> {tkr}");
        // R56: Tanker "Visual" from the wheel, 1 NM before the tanker -> cleared to join
        var vsText = All.First(i => i.Label == "Tanker").Sub!.FirstOrDefault(i => i.Label == "Visual")?.Text ?? "";
        var vs = vsText == "" ? "" : new Ops().OnTranscript("Tanker", vsText, me with { Tel = me.Tel! with { Z = 29 * 1852 } }, air, new List<Airfield>(), 0).FirstOrDefault()?.Text ?? "";
        check(vs.StartsWith("Enfield one one, Texaco, cleared to join, left observation"), $"R56 Funkrad Visual {vsText} -> {vs}");
        var w = new Wheel(new Config(), _ => { }, () => null);
        var gen = L("Allgemein", "General");
        w.Choose(Array.FindIndex(Top, i => i.Label == gen)); w.Choose(0); w.Back();
        var back1 = (w.title, w.mark);
        w.Back();
        check(back1 == (gen, 0) && w.items == Top, $"Funkrad: zurück aus Platz wählen -> {back1}, dann {w.title}");
        // Discord kurdes (2026-12-15): own buttons on another device (coolie hat as buttons) and own keys move the open wheel
        {
            var cn = new Config { WheelUpJoystick = 3, WheelUpButton = 5, WheelDownJoystick = 3, WheelDownButton = 6, WheelSelectJoystick = 3, WheelSelectButton = 7, WheelBackKey = 0x42 };
            var wn = new Wheel(cn, _ => { }, () => null);
            var keep = JoyRead; int btn = 1 << 6;   // button 7 held at the first reading
            JoyRead = id => id == 3 ? (btn, 65535) : null;
            try
            {
                wn.PollNav(true); btn = 0; wn.PollNav(true);   // held at start: no press; released
                var m0 = wn.mark;
                btn = 1 << 5; wn.PollNav(true); var m1 = wn.mark;   // down
                wn.PollNav(true); var m1b = wn.mark;                // still held: once
                btn = 0; wn.PollNav(true); btn = 1 << 4; wn.PollNav(true); var m2 = wn.mark;   // up
                btn = 0; wn.PollNav(true); btn = 1 << 6; wn.PollNav(true); var t3 = wn.title;   // select
                bool k = wn.MenuKey(0x42); var t4 = wn.title;      // own key: back
                check(m0 == 0 && m1 == 1 && m1b == 1 && m2 == 0 && t3 != wn0Title(wn) && k && t4 == wn0Title(wn), $"Funkrad eigene Knöpfe/Tasten (kurdes): {m0} {m1} {m1b} {m2} | {t3} | {t4}");
            }
            finally { JoyRead = keep; }
            static string wn0Title(Wheel x) => x.items == Top ? x.title : "?";
        }
        // F7 (review no. 13): hat up/down on an empty list divided by zero (the app restarted)
        {
            var it13 = w.items; string err13 = "";
            w.items = Array.Empty<Item>();
            try { w.Hat(0); w.Hat(18000); } catch (Exception e) { err13 = e.GetType().Name; }
            var mark13 = w.mark;
            w.items = it13; w.mark = 0;
            check(err13 == "" && mark13 == 0, $"F7 Funkrad: Hut hoch/runter bei leerer Liste -> {err13} {mark13}");
        }
        // R8: Ground -> IFR clearance: destinations without carrier and own airfield (first without destination), back to Ground
        var (near0, fld0, all0) = (Near, Field, Tower.All);
        (Near, Field, Tower.All) = (() => new[] { "Kutaisi", "CVN-73", "Batumi" }, "Kutaisi", new List<Airfield> { new() { Name = "Kutaisi" }, new() { Name = "Batumi" } });
        w.Choose(Array.FindIndex(Top, i => i.Label == "Ground")); w.Choose(1);
        var ifr = string.Join(",", w.items.Select(i => i.Text));
        w.Back();
        var back2 = (w.title, w.mark);
        w.Back();
        (Near, Field, Tower.All) = (near0, fld0, all0);
        check(ifr == "Ground: request IFR clearance,Ground: request IFR clearance to Batumi" && back2 == ("Ground", 1) && w.items == Top, $"Funkrad IFR clearance: {ifr}, zurück -> {back2}");
        // A30: Emergency -> MAYDAY -> type, back to Emergency
        var emg = L("Notfall", "Emergency");
        w.Choose(Array.FindIndex(Top, i => i.Label == emg)); w.Choose(0);
        var kinds = w.items;
        w.Back();
        check(kinds.Length == 6 && kinds[0].Text == "mayday mayday mayday, engine failure, request immediate landing" && (w.title, w.mark) == (emg, 0),
              $"Funkrad Notfall: {kinds.Length} Arten, {kinds[0].Text}, zurück -> {w.title}");
        // R245: fuel only as MAYDAY FUEL, PAN without fuel, own entry "minimum fuel"
        var emgSub = All.First(i => i.Label == emg).Sub!;
        var panKinds = emgSub[1].Sub!.Select(i => i.Text).ToList();
        check(kinds[1].Text == "mayday mayday mayday fuel, emergency fuel, request immediate landing" && !panKinds.Any(s => s!.Contains("fuel")) && emgSub.Any(i => i.Text == "minimum fuel"),
              $"R245 Funkrad Sprit: {kinds[1].Text} | PAN {string.Join(", ", panKinds)}");
        w.Back();
        // Tanker lands with the wheel open: top level stays the same until closing (frequencies, Backspace closes)
        var (fo, fq) = (FreqOf, false);
        (Up, FreqOf) = (() => (true, false), _ => { fq = true; return null; });
        using (var bmp = new Bitmap(56, 56)) using (var g = Graphics.FromImage(bmp)) w.Draw(g, 560);
        (Up, FreqOf) = (up, fo);
        check(fq, "Funkrad: Tanker weg bei offenem Rad -> Oberebene zeigt weiter Frequenzen");
        // VR: wheel text in the game with highlight and suggestion, closing clears it
        var (ig, sent) = (InGame, new List<string>());
        InGame = sent.Add;
        w.sug = ("Tower", "ready for departure"); w.Choose(Array.FindIndex(Top, i => i.Label == "Tower")); w.mark = 1;
        var vt = w.VrText();
        var png = Web = w.Png();
        w.Close2();
        InGame = ig;
        check(png.Length > 5000 && png.AsSpan(0, 4).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) && Web == null, $"#30 Funkrad als PNG für /wheel ({png.Length} Bytes), Schließen leert es");
        ToGame(png, 0.55); ToGame(png, 0.55);
        var show = File.ReadAllText(Path.Combine(GameDir, "show.txt"));
        bool same = w.Png().AsSpan().SequenceEqual(w.Png()), file = Directory.GetFiles(GameDir, "*.png") is [var pf] && show == Path.GetFileName(pf) + "|0.55" && new FileInfo(pf).Length == png.Length;
        ToGame(null, 0);
        check(file && same && !File.Exists(Path.Combine(GameDir, "show.txt")), $"#30 Funkrad-Fenster im Spiel: eine PNG je Radbild, show.txt \"{show}\", gleiches Rad = gleiche Bytes {same}, Schließen löscht show.txt");
        Directory.Delete(GameDir, true);
        check(vt.StartsWith("ENTER ▸ Tower: ready for departure\nDCS Theatre Control – Tower\n") && vt.Contains("\n> 2 Ready, closed pattern") && vt.Contains("\n   1 Ready for departure")
              && !vt.Contains("Suggested") && !vt.Contains("Vorschlag") && sent.SequenceEqual(new[] { "" }),
              "Funkrad VR-Text: " + vt.Replace("\n", " | ") + " / Schließen: " + string.Join(",", sent.Select(x => $"\"{x}\"")));
        // Orbit: check the whole range of menu lengths, including the wrap across twelve o'clock.
        bool geometry = true;
        for (int n = 1; n <= 9; n++)
        for (int count = 1; count <= 9; count++)
        {
            var inner = Tile(n, -1, count, n - 1);
            var first = Tile(n, n - 1, count, 0);
            var last = Tile(n, n - 1, count, count - 1);
            geometry &= Math.Abs(first.Midpoint * first.Sweep - inner.Midpoint * inner.Sweep) < .02 &&
                Math.Abs((first.Angle + last.Angle) / 2 - inner.Angle) < .001 &&
                last.Angle - first.Angle + first.Sweep < 360 && first.Contains(first.Midpoint, first.Angle + 360);
        }
        check(geometry && Tile(8, 0, 1, 0).Sweep < 27, "Orbit: equal tile areas and centred partial arcs");
        using (var test = new Wheel(new Config(), _ => { }, () => null))
        {
            var leaf = new Item("Leaf", "test");
            var branch = new Item("Branch", Sub: new[] { leaf });
            test.items = new[] { branch, new Item("Second", Sub: new[] { leaf, branch }) };
            test.Hat(18000); test.Hat(9000);
            var tile = test.Cell(true, 1);
            var point = Polar(0, tile.Midpoint, tile.Angle);
            check(test.Hit(point.X, point.Y) == (true, 1) && test.Hit(0, 0).Index == -2 &&
                  test.Hit(0, -tile.Midpoint).Index == -1, "Orbit: select only visible sectors");
            test.Hat(18000); test.Hat(9000); test.Hat(27000);
            check(test.title == "Second" && test.mark == 1 && test.Station == 1, "Orbit: back to the same entry");
            test.Hat(27000);
            check(test.parents.Count == 0 && test.mark == 1, "Orbit: back to the same controller");
            test.Size = new Size(840, 840);
            MouseEventArgs ClickAt(int y) => new(MouseButtons.Left, 1, 420, y, 0);
            test.OnMouseClick(ClickAt(620));
            test.OnMouseClick(ClickAt(220));
            check(test.title == "Branch" && test.parents.Count == 1 && test.Station == 0, "Orbit: mouse switches stations directly");
            test.OnMouseClick(new MouseEventArgs(MouseButtons.Right, 1, 420, 220, 0));
            check(test.parents.Count == 0 && test.mark == 0, "Orbit: right click returns to stations");
            test.MenuKey(0x28); test.MenuKey(0x27);
            check(test.title == "Second" && test.Station == 1, "Orbit: keyboard selects the highlighted station");
            test.MenuKey(0x25);
            check(test.parents.Count == 0 && test.mark == 1, "Orbit: keyboard restores the selection");
            test.MenuKey(0x32);
            test.swallowed.Add(0x32);
            test.MenuKey(0x32);
            check(test.title == "Second" && test.parents.Count == 1, "Orbit: a held number does not choose twice");
        }

        var shot = ShotPath(new DateTime(2026, 10, 8, 14, 5, 9));
        check(shot.EndsWith(@"\DCS Theatre Control\DCS-Theatre-Control-20261008-140509.png") && shot.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)), "Funkrad-Screenshot: " + shot);
    }

    readonly Config cfg;
    readonly Action<string> send;
    readonly Func<(string Role, string Text)?> suggest;
    Item[] items = Top;
    string title = Field;
    public static string Field = "ATC";   // current airfield (Program sets it), center of the wheel
    public static Func<string[]> Near = Array.Empty<string>;   // nearest airfields, Program sets it
    public static Func<string[]> AllPlaces = Array.Empty<string>;   // all own/neutral airfields of the map, Program sets it
    /// "Select airfield": the nearest airfields; with radio crystals (Ch B, #71) additionally every airfield of the map: "Nearest" and alphabetical pages (the wheel shows 9 entries).
    internal static Item[] Places()
    {
        Item Mk(string f) => new(f, (Crystals() ? "channel B " : "switch ") + f);
        var near = Near().Select(Mk).ToArray();
        var all = AllPlaces();
        return !Crystals() || all.Length <= near.Length ? near : near.Length == 0 ? Pages(all, Mk, 9) : Pages(all, Mk, 8).Prepend(new Item(L("Nächste", "Nearest"), Sub: near)).ToArray();
    }
    /// At most "slots" entries: the names alphabetically in groups ("Abb–Cha"), a group with more than 9 names is split again.
    internal static Item[] Pages(string[] names, Func<string, Item> mk, int slots)
    {
        var s = names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
        if (s.Length <= slots) return s.Select(mk).ToArray();
        int g = Math.Min(slots, (s.Length + 8) / 9), size = (s.Length + g - 1) / g;
        return Enumerable.Range(0, g).Select(i => s.Skip(i * size).Take(size).ToArray()).Where(c => c.Length > 0)
            .Select(c => c.Length == 1 ? mk(c[0]) : new Item($"{Abbr(c[0])}–{Abbr(c[^1])}", Sub: Pages(c, mk, 9))).ToArray();
    }
    static string Abbr(string n) => n[..Math.Min(3, n.Length)];
    /// R8: destination of the en-route clearance: nearest airfields without carrier and the own one, first without destination (Tower: nearest airfield in departure direction).
    static Item[] Dests(string text) => Near().Where(f => f != Field && Tower.All.Any(a => a.Name == f)).Select(f => new Item(f, $"{text} to {f}"))
        .Prepend(new Item(L("Nächster in Abflugrichtung", "Next in departure direction"), text)).ToArray();
    public static Func<string, double?> FreqOf = _ => null;   // frequency per controller at the current airfield, Program sets it
    public static Func<string, double, bool> Untuned = (_, _) => false;   // SRS: player has not tuned this controller frequency (red), Program sets it
    readonly List<(Item[] Menu, string Title, int Index)> parents = new();
    int mark;
    (string Role, string Text)? sug;

    Wheel(Config cfg, Action<string> send, Func<(string Role, string Text)?> suggest)
    {
        this.cfg = cfg; this.send = send; this.suggest = suggest;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
    }

    public static void Start(Config cfg, Action<string> send, Func<(string Role, string Text)?> suggest)
    {
        if (cfg.WheelKey == 0 && cfg.WheelJoystick < 0) return;
        var t = new Thread(() =>
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);   // DCS runs with 125 % scaling
            var w = new Wheel(cfg, send, suggest);
            try { if (Directory.Exists(GameDir)) Directory.Delete(GameDir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // no wheel left over from a crash, old pictures gone
            w.hookProc = w.Hook;
            w.hook = SetWindowsHookEx(13 /*WH_KEYBOARD_LL*/, w.hookProc, GetModuleHandle(null), 0);
            var timer = new System.Windows.Forms.Timer { Interval = 30 };
            timer.Tick += (_, _) => { if (w.Visible && !DcsInFront()) w.Close2($"Timer, Vordergrund nicht DCS: {FgName()}"); w.PollJoystick(); };   // tabbed out: wheel closed
            timer.Start();
            Application.Run(new ApplicationContext());   // message loop for hook and overlay
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    /// Preview as PNG (DcsTheatreControl --wheel-png datei.png ["Rolle: Vorschlag"]): level 1 and tower level side by side.
    public static void Snapshot(Config cfg, string file, string? sugText = null)
    {
        var sp = sugText?.Split(": ", 2);
        var w = new Wheel(cfg, _ => { }, () => sp is [var r, var x] ? (r, x) : ("Tower", "ready for departure"));
        Field = "Senaki-Kolkhi";
        FreqOf = r => r is "Ground" or "Tower" or "Approach" ? 261.0 : null;
        Untuned = (r, _) => r == "Tower";   // Preview: tower not tuned (red)
        w.title = Field;
        w.sug = w.suggest();
        using var bmp = new Bitmap(1120, 560);
        using var g = Graphics.FromImage(bmp);
        using (var sky = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 1120, 560), Color.FromArgb(96, 140, 190), Color.FromArgb(190, 200, 205), 90f))
            g.FillRectangle(sky, 0, 0, 1120, 560);
        using (var ground = new SolidBrush(Color.FromArgb(88, 98, 72))) g.FillRectangle(ground, 0, 400, 1120, 160);
        w.mark = 1;
        w.Draw(g, 560);
        w.Choose(1);
        w.mark = 0;
        g.TranslateTransform(560, 0);
        w.Draw(g, 560);
        bmp.Save(file);
    }

    /// Test of real transparency (DcsTheatreControl --wheel-live datei.png): show the wheel for 2 s and take a screenshot of it.
    public static void LiveShot(Config cfg, string file)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        var w = new Wheel(cfg, _ => { }, () => ("Tower", "ready for departure"));
        Field = "Senaki-Kolkhi";
        w.Open();
        var end = DateTime.Now.AddSeconds(2);
        while (DateTime.Now < end) { Application.DoEvents(); Thread.Sleep(30); }
        Console.WriteLine($"Bounds {w.Bounds} Visible {w.Visible} Dpi {w.DeviceDpi}");
        using var bmp = new Bitmap(w.Width, w.Height);
        using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(w.Bounds.Location, Point.Empty, w.Size);
        bmp.Save(file);
        w.Close();
    }

    // ------------------------------------------------------------ Overlay: never focus, transparent pixels pass clicks to DCS
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80 /*TOOLWINDOW*/ | 0x08000000 /*NOACTIVATE*/ | (cfg?.WheelMouse == true && cfg.WheelInGame != "window" ? 0 : 0x20 /*TRANSPARENT*/) | 0x80000 /*LAYERED*/ | 0x8 /*TOPMOST*/;
            return cp;
        }
    }

    void Open()
    {
        parents.Clear();
        items = Top; sug = suggest(); title = Field;
        mark = sug == null ? 0 : Math.Max(0, Array.FindIndex(items, i => i.Id == Rl(sug.Value.Role)));
        Place();
        Show();
        Render();
    }

    /// Size: fraction of the height of the DCS window or monitor (config "WheelSize", adjustable in the wheel with + / -)
    void Place()
    {
        var r = Area(DcsRect(), Screens(), cfg.WheelScreen);
        int s = (int)(r.Height * Math.Clamp(cfg.WheelSize, 0.25, 0.95));
        var at = new Rectangle(r.X + (r.Width - s) / 2, r.Y + (r.Height - s) / 2, s, s);
        Bounds = at;
        if (Bounds != at) Bounds = at;   // moved to a monitor with another scaling: Windows resizes the window once
    }
    /// Connected monitors, named like in config "WheelScreen" ("DISPLAY1").
    internal static (string Name, Rectangle Bounds, bool Primary)[] Screens() =>
        Screen.AllScreens.Select(s => (s.DeviceName.Replace(@"\\.\", ""), s.Bounds, s.Primary)).ToArray();
    /// Where the wheel is centred: the monitor named in "WheelScreen", otherwise the DCS window. A DCS window over several monitors (Helios, exported displays):
    /// one of them instead of the gap between two, the one in its middle (three side by side), else the primary one.
    internal static Rectangle Area(Rectangle? dcs, (string Name, Rectangle Bounds, bool Primary)[] screens, string want)
    {
        foreach (var s in screens) if (s.Name.Equals(want, StringComparison.OrdinalIgnoreCase)) return s.Bounds;   // unplugged: automatic
        if (dcs is not { } r) return screens.First(s => s.Primary).Bounds;
        var on = screens.Where(s => { var i = Rectangle.Intersect(r, s.Bounds); return i.Width * 2 >= s.Bounds.Width && i.Height * 2 >= s.Bounds.Height; }).ToArray();   // half of it: window borders reach a few pixels over
        if (on.Length < 2) return r;
        bool Mid(int a, int size, int b, int whole) => Math.Abs(2 * a + size - 2 * b - whole) * 5 <= size;   // centres at most a tenth of the monitor apart
        return on.OrderByDescending(s => Mid(s.Bounds.X, s.Bounds.Width, r.X, r.Width) && Mid(s.Bounds.Y, s.Bounds.Height, r.Y, r.Height)).ThenByDescending(s => s.Primary)
                 .ThenByDescending(s => s.Bounds.Width * s.Bounds.Height).First().Bounds;
    }
    public static Action<double> SaveSize = _ => { };   // Program writes config.jsonc

    void Close2(string? cause = null) { if (cause != null && Visible) Program.Trace("RAD", $"Funkrad zu: {cause}"); Hide(); items = Top; InGame(""); Web = null; ToGame(null, 0); }
    /// #30: the wheel as a window in the game (WheelInGame "window"): DCS's own GUI from the hook (DcsTheatreControlHook.lua), so the headset shows it too.
    /// PNG named by its content in %TEMP%\DcsTheatreControl-Wheel (same wheel = same file, DCS loads each picture once), show.txt names the file and
    /// the size as a fraction of the screen height; no show.txt = closed.
    internal static string GameDir => Path.Combine(Program.Tmp, "DcsTheatreControl-Wheel");
    internal static void ToGame(byte[]? png, double size)
    {
        var show = Path.Combine(GameDir, "show.txt");
        try
        {
            if (png == null) { if (File.Exists(show)) File.Delete(show); return; }
            Directory.CreateDirectory(GameDir);
            var name = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(png))[..16] + ".png";
            var file = Path.Combine(GameDir, name);
            if (!File.Exists(file)) { File.WriteAllBytes(file + ".tmp", png); File.Move(file + ".tmp", file, true); }
            File.WriteAllText(show + ".tmp", FormattableString.Invariant($"{name}|{size:0.00}"));
            File.Move(show + ".tmp", show, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log($"[ATC] Funkrad-Fenster im Spiel: {e.Message}"); }   // hook reads show.txt right now: the next change writes it again
    }
    /// #30: the open wheel as PNG for the page /wheel of the map server (OpenKneeboard web dashboard tab in VR, tablet); null = closed
    public static volatile byte[]? Web;
    Bitmap Paint(int s)
    {
        var bmp = new Bitmap(s, s, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        bmp.SetResolution(96, 96);   // otherwise the bitmap takes the screen DPI (125 %) and the font becomes larger than planned
        using var g = Graphics.FromImage(bmp);
        g.ScaleTransform(s / 560f, s / 560f); Draw(g, 560);
        return bmp;
    }
    byte[] Png()
    {
        using var bmp = Paint(840);   // fixed size: the DCS mirror window in VR is often small
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }
    public static Action<string> InGame = _ => { };   // VR: wheel as text in the game (Program sets it), "" = clear

    /// Print key with the wheel open: screen of the wheel including the wheel (layered window is in the screenshot) as PNG to Pictures\DCS Theatre Control, wheel stays open.
    void Shot()
    {
        var file = ShotPath(DateTime.Now);
        var r = Screen.FromRectangle(Bounds).Bounds;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var bmp = new Bitmap(r.Width, r.Height);
            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            bmp.Save(file);
            Log($"[ATC] Screenshot: {file}");
            note = L("Screenshot gespeichert", "Screenshot saved");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ExternalException or System.ComponentModel.Win32Exception)
        {
            Log($"[ATC] Screenshot fehlgeschlagen: {e.Message}");
            note = L("Screenshot fehlgeschlagen", "Screenshot failed");
        }
        Render();
        var t = new System.Windows.Forms.Timer { Interval = 3000 };   // hint in the wheel gone again after 3 s
        t.Tick += (_, _) => { t.Dispose(); note = null; Render(); };
        t.Start();
    }
    string? note;
    internal static string ShotPath(DateTime t) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "DCS Theatre Control", $"DCS-Theatre-Control-{t:yyyyMMdd-HHmmss}.png");
    public static Action<string> Log = Console.WriteLine;   // Program sets its log (atc-log.txt)

    /// VR: wheel as text for the mission (outTextForUnit): suggestion (Enter/0) first, title, entries (">" = highlighted)
    string VrText() =>
        (sug is { } g ? $"ENTER ▸ {g.Role}: {g.Text}\n" : "") +
        $"DCS Theatre Control – {title}\n" + string.Join("\n", Slots().Select(s => $"{(s.Mark ? "> " : "   ")}{s.Num} {s.Label}{(s.Freq != null ? "  " + s.Freq : "")}"));

    /// Two or more own JTAC / FAC(A): "Check in" lists them, the callsign in the call picks one (later calls stay with it).
    internal static Item[]? JtacPick(Item it) => it.Text == "JTAC: checking in" && Jtacs() is { Length: > 1 } js ? js.Select(c => new Item($"{c.Cs} {c.Freq.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture)}", $"JTAC: {c.Cs}, checking in")).ToArray() : null;

    void Choose(int i)
    {
        if (i < 0 || i >= items.Length) return;
        var it = items[i];
        var pick = JtacPick(it);
        if (pick != null || it.Sub != null) parents.Add((items, title, i));
        if (pick is { } jp) { (items, title, mark) = (jp, it.Label, 0); Render(); return; }
        if (it.Sub != null)
        {
            items = it.Sub.Length > 0 ? Vis(Mod(it.Sub), Fits()) : it.Text == null ? Places() : Dests(it.Text); title = it.Label;
            mark = Math.Max(0, Array.FindIndex(items, x => sug != null && x.Text?.EndsWith(sug.Value.Text) == true));
            Render();
            return;
        }
        Close2($"Auswahl {i + 1} {it.Label}");
        if (it.Text == "settings") { AllowSetForegroundWindow(-1); Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--settings" + (Program.Instance != "" ? " --instance " + Program.Instance : "")) { UseShellExecute = false, CreateNoWindow = true }); return; }   // Settings window (own process, the app takes over on saving)
        if (it.Text != null) Task.Run(() => Program.Guard("Funkrad", () => send(it.Text)));
    }

    void Suggested()
    {
        if (sug is not { } s) return;
        Close2($"Vorschlag {s.Role}");
        Task.Run(() => Program.Guard("Funkrad", () => send($"{s.Role}: {s.Text}")));
    }

    void Back()
    {
        if (parents.Count == 0) { Close2("Zurück (Backspace) auf oberster Ebene"); return; }
        (items, title, mark) = parents[^1];
        parents.RemoveAt(parents.Count - 1);
        Render();
    }

    // Real per-pixel transparency: draw in a 32-bit bitmap (layout like the preview, 560 px, scaled) and hand over as a layered window
    void Render()
    {
        if (!Visible) return;
        InGame(VrText());
        bool game = cfg.WheelInGame == "window";
        if (cfg.MapPort > 0 || game) Web = Png();
        if (game) ToGame(Web, Math.Clamp(cfg.WheelSize, 0.25, 0.95));
        int s = Width;
        using var bmp = Paint(s);
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(mem, hb);
        var size = new SIZE { cx = s, cy = s };
        var src = new POINT();
        var pos = new POINT { x = Bounds.X, y = Bounds.Y };
        var blend = new BLENDFUNCTION { BlendOp = 0, SourceConstantAlpha = 255, AlphaFormat = 1 /*AC_SRC_ALPHA*/ };
        UpdateLayeredWindow(Handle, screen, ref pos, ref size, mem, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
        SelectObject(mem, old); DeleteObject(hb); DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
    }
    struct POINT { public int x, y; }
    struct SIZE { public int cx, cy; }
    struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, ref POINT pos, ref SIZE size, IntPtr src, ref POINT srcPos, int key, ref BLENDFUNCTION blend, int flags);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);   // Settings process may come to the front
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

    // Colors and font of the wheel (the settings window uses them too)
    internal const string Font1 = "Bahnschrift";
    /// The app's icon (installer\icons\app.ico, 16 to 256 px): settings window, browser tab of the map and the chart editor
    internal static byte[] AppIcon()
    {
        using var s = typeof(Wheel).Assembly.GetManifestResourceStream("app.ico")!;
        var b = new byte[s.Length];
        s.ReadExactly(b);
        return b;
    }
    internal static readonly Color Accent = Color.FromArgb(255, 176, 46), Seg = Color.FromArgb(16, 20, 26), Hub = Color.FromArgb(10, 12, 16),
        Ink = Color.FromArgb(235, 240, 245), Grey = Color.FromArgb(160, 170, 180), Dark = Color.FromArgb(20, 20, 20);

    sealed record Slot(string Num, string Label, string? Freq, bool Mark, bool Sug, bool Off = false);
    static readonly Color Bad = Color.FromArgb(255, 72, 60);   // Radio set incorrectly

    Slot[] Slots() => Slots(items, parents.Count == 0, mark);
    Slot[] Slots(Item[] menu, bool atTop, int focus)
    {
        return menu.Select((it, i) =>
        {
            double? f = atTop ? FreqOf(it.Id) ?? (cfg.Mode != "client" && cfg.Frequencies.TryGetValue(it.Id, out var cf) ? cf : null) : null;   // Fellow players: frequencies (map, frequencies.jsonc) known only to the host, show no own config values
            bool off = f is { } x && Untuned(it.Id, x);   // Radio not on this frequency: red with ✗
            return new Slot((i + 1).ToString(), it.Label, f?.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture) is { } fs ? fs + (off ? " ✗" : "") : null,
                            i == focus, sug != null && (atTop ? it.Id == Rl(sug.Value.Role) : it.Text?.EndsWith(sug.Value.Text) == true), off);
        }).ToArray();
    }


    static PointF Polar(float c, float r, double deg) => new(c + r * (float)Math.Cos(deg * Math.PI / 180), c + r * (float)Math.Sin(deg * Math.PI / 180));
    static readonly StringFormat Mid = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
    /// Largest font up to "size" at which the text fits in "box" (wrapping only between words).
    static Font Fit(Graphics g, string text, string family, float size, FontStyle st, SizeF box)
    {
        while (true)
        {
            var f = F(family, size, st);
            var z = g.MeasureString(text, f, (int)box.Width);
            bool words = text.Split(' ').All(w => g.MeasureString(w, f).Width <= box.Width);
            if (size <= 6 || z.Height <= box.Height && words) return f;
            f.Dispose();
            size *= 0.92f;
        }
    }

    internal static Font F(string family, float size, FontStyle st = FontStyle.Regular)
    {
        var f = new Font(family, size, st);
        if (f.Name == family) return f;
        f.Dispose();
        return new Font("Segoe UI", size, st);
    }

    // Orbit uses a fixed 560-unit canvas. Painting and pointer input share these sectors.
    const float OrbitScale = 560f / 1000, Centre = 280, HubRadius = 150 * OrbitScale;
    readonly record struct Sector(float Inner, float Outer, double Angle, double Sweep)
    {
        public float Midpoint => (Inner + Outer) / 2;
        public bool Contains(double radius, double angle) => radius >= Inner && radius <= Outer &&
            Math.Abs(Math.IEEERemainder(angle - Angle, 360)) <= Sweep / 2;
    }

    static Sector Tile(int stations, int station, int count, int i)
    {
        // Equal depth and equal arc length at the midpoint give equal areas, including the gaps.
        // If a sparse menu has too few stations for a long submenu, cap both widths together.
        bool outer = station >= 0;
        double step = 360d / Math.Max(1, stations);
        double pitch = Math.Min(step * 238.5, 360d * 405.5 / Math.Max(1, count));
        double span = pitch / (outer ? 405.5 : 238.5);
        double angle = -90 + (outer ? station * step + (i - (count - 1) / 2d) * span : i * step);
        float start = outer ? 328 : 161;
        return new(start * OrbitScale, (start + 155) * OrbitScale, angle, span - 4.3 * 180 / Math.PI / (start + 77.5));
    }

    int Station => parents.Count == 0 ? mark : parents[0].Index;
    Item[] Stations => parents.Count == 0 ? items : parents[0].Menu;
    Sector Cell(bool outer, int i) => Tile(Stations.Length, outer ? Station : -1, parents.Count == 0 ? 0 : items.Length, i);

    (bool Outer, int Index) Hit(float x, float y)
    {
        double radius = Math.Sqrt(x * x + y * y), angle = Math.Atan2(y, x) * 180 / Math.PI;
        bool outer = radius >= 328 * OrbitScale;
        int n = outer ? (parents.Count == 0 ? 0 : items.Length) : Stations.Length;
        for (int i = 0; i < n; i++)
            if (Cell(outer, i).Contains(radius, angle)) return (outer, i);
        return (false, radius < HubRadius ? -2 : -1);
    }

    (bool Outer, int Index) Pointer(MouseEventArgs e) =>
        Hit(e.X * 560f / Width - Centre, e.Y * 560f / Height - Centre);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var (outer, i) = Pointer(e);
        if (outer == (parents.Count > 0) && i >= 0 && i != mark) { mark = i; Render(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Back(); return; }
        if (e.Button != MouseButtons.Left) return;
        var (outer, i) = Pointer(e);
        if (i == -2) { Suggested(); return; }
        if (i < 0) return;
        if (!outer && parents.Count > 0)
        {
            items = Stations;
            parents.Clear();
            title = Field;
        }
        Choose(i);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = 3; return; } // WM_MOUSEACTIVATE: keep DCS in the foreground
        base.WndProc(ref m);
    }

    static readonly Color Ice = Color.FromArgb(110, 239, 230);
    static RectangleF Disc(float radius) => new(Centre - radius, Centre - radius, 2 * radius, 2 * radius);

    static void Label(Graphics g, string text, Color color, float size, float x, float y, float w, float h,
                      FontStyle style = FontStyle.Bold)
    {
        var box = new RectangleF(x - w / 2, y - h / 2, w, h);
        using var font = Fit(g, text, Font1, size, style, box.Size);
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, box, Mid);
    }

    void Ring(Graphics g, Slot[] slots, bool outer)
    {
        bool muted = !outer && parents.Count > 0;
        using var line = new Pen(Color.FromArgb(150, 155, 184, 203), 0.9f);
        using var edge = new Pen(Ice, 1.4f);
        using var cap = new Pen(Ice, 3f);
        using var ticks = new Pen(Color.FromArgb(138, 225, 247, 255), 2.4f) { DashPattern = new[] { 0.28f, 2.1f } };
        using var key = new SolidBrush(Ice);
        for (int i = 0; i < slots.Length; i++)
        {
            var tile = Cell(outer, i);
            var sl = slots[i];
            float a = (float)(tile.Angle - tile.Sweep / 2), sweep = (float)tile.Sweep;
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(Disc(tile.Outer), a, sweep);
            path.AddArc(Disc(tile.Inner), a + sweep, -sweep);
            path.CloseFigure();
            using var fill = new SolidBrush(sl.Mark ? Color.FromArgb(249, 21, 73, 87) :
                outer ? Color.FromArgb(238, 14, 34, 52) : Color.FromArgb(241, 10, 26, 40));
            g.FillPath(fill, path);
            g.DrawPath(sl.Mark ? edge : line, path);
            if (sl.Mark || sl.Sug) g.DrawArc(sl.Mark ? cap : edge, Disc(tile.Outer - 3), a + 2, sweep - 4);
            g.DrawArc(ticks, Disc(tile.Outer + (outer ? 5 : 3.4f)), a, sweep);
            var p = Polar(Centre, tile.Midpoint, tile.Angle);
            float width = Math.Abs(Math.Cos(tile.Angle * Math.PI / 180)) > .90 ? 79 : 85;
            Color ink = sl.Mark || sl.Sug ? Ice : muted ? Color.FromArgb(201, 218, 228) : Ink;
            if (!outer && Stations[i].Id == L("Notfall", "Emergency") && !sl.Mark)
                ink = Color.FromArgb(255, 170, 152);
            bool freq = sl.Freq != null;
            if (!muted)
            {
                var rect = new RectangleF(p.X - 9, p.Y - (freq ? 30 : 27), 18, 15);
                if (sl.Mark) g.FillRectangle(key, rect);
                else g.DrawRectangle(line, rect.X, rect.Y, rect.Width, rect.Height);
                Label(g, sl.Num, sl.Mark ? Hub : Ink, 9.2f, p.X, rect.Y + 7.7f, 18, 16);
            }
            float y = p.Y + (muted ? (freq ? -8 : 0) : (freq ? 1 : 9));
            Label(g, sl.Label, ink, outer ? 10.1f : 11.1f, p.X, y, width, freq ? 31 : 40);
            if (freq) Label(g, sl.Freq!, sl.Off ? Bad : Ink, 9.3f, p.X, p.Y + (muted ? 13 : 23), width, 16);
        }
    }

    void Draw(Graphics g, float s)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var stations = Slots(Stations, true, Station);
        Ring(g, stations, false);
        if (parents.Count > 0) Ring(g, Slots(), true);

        using var hub = new SolidBrush(Color.FromArgb(247, 6, 18, 30));
        using var border = new Pen(Color.FromArgb(188, Ice), 1.25f);
        g.FillEllipse(hub, Disc(HubRadius));
        g.DrawEllipse(border, Disc(HubRadius));
        float c = s / 2;
        var active = stations.ElementAtOrDefault(Station);
        string name = parents.Count > 1 ? title : active?.Label ?? Field;
        using var wave = new Pen(Ice, 2);
        int k = 0;
        foreach (var h in new[] { 3, 7, 11, 5, 13, 16, 8, 12, 6, 3 })
        {
            float x = c - 18 + 4 * k++;
            g.DrawLine(wave, x, c - 61 - h / 2f, x, c - 61 + h / 2f);
        }
        Label(g, Field.ToUpperInvariant(), Grey, 8.6f, c, c - 43, 123, 16);
        Label(g, name, Ink, 16, c, c - 21, 146, 26);
        var detail = items.Length == 0 ? L("Keine Einträge", "No entries") :
            active?.Freq is { } freq ? freq.TrimEnd(' ', '✗') + (active.Off ? " MHz ✗" : " MHz") : L("Funkmenü", "Radio");
        Label(g, detail, active?.Off == true ? Bad : Ice, 10, c, c + 1, 142, 18);
        if (sug is { } sg)
        {
            Label(g, "ENTER  ·  " + sg.Role.ToUpperInvariant(), Ice, 8.8f, c, c + 22, 139, 16);
            Label(g, sg.Text, Ink, 11, c, c + 44, 118, 32);
        }
        else Label(g, L("Manuell wählen", "Select a call"), Grey, 9.5f, c, c + 34, 133, 22);
        if (note != null) Label(g, note, Ice, 8, c, c + 65, 89, 15);
    }


    // Keyboard (global hook, only when DCS is in front)
    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int lParam, System.Text.StringBuilder s, int size);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

    HookProc? hookProc;
    IntPtr hook;
    readonly HashSet<int> swallowed = new();

    IntPtr Hook(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            int vk = Marshal.ReadInt32(l);
            bool keyDown = w == 0x100 || w == 0x104, keyUp = w == 0x101 || w == 0x105;
            if (keyDown && OnKey(vk, l)) { swallowed.Add(vk); return 1; }
            if (keyUp && vk == 0x2C && Visible) { swallowed.Remove(vk); BeginInvoke(Shot); return 1; }   // Print: on release (arrives reliably, once per press), after the hook (which must return quickly)
            if (keyUp && swallowed.Remove(vk)) return 1;
        }
        return CallNextHookEx(hook, code, w, l);
    }

    static string FgName()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        try { return Process.GetProcessById(pid).ProcessName; } catch (ArgumentException) { return "?"; }
    }

    bool OnKey(int vk, IntPtr l)
    {
        if (vk == cfg.WheelKey)
        {
            if (swallowed.Contains(vk)) return true;          // key repeat
            if (!Visible && !DcsInFront()) return false;      // type normally in other programs
            // Flash diagnosis: scan code, flags (0x10 = injected, 0x02 = injected from lower integrity level), foreground process; text built after the hook returned
            int scan = Marshal.ReadInt32(l, 4), flags = Marshal.ReadInt32(l, 8);
            string what = Visible ? "zu" : "auf";
            Task.Run(() => Program.Trace("RAD", $"Funkrad-Taste vk 0x{vk:X2} scan 0x{scan:X2} flags 0x{flags:X2} {((flags & 0x12) != 0 ? "INJIZIERT" : "echt")}: {what}, Vordergrund {FgName()}"));
            if (Visible) Close2(); else Open();
            return true;
        }
        return Visible && MenuKey(vk);
    }

    bool MenuKey(int vk)
    {
        if (vk != 0 && Array.IndexOf(new[] { cfg.WheelUpKey, cfg.WheelDownKey, cfg.WheelSelectKey, cfg.WheelBackKey }, vk) is var ki and >= 0) { Hat(ki switch { 0 => 0, 1 => 18000, 2 => 9000, _ => 27000 }); return true; }   // own keys (kurdes)
        if (swallowed.Contains(vk) && vk is not (0xBB or 0x6B or 0xBD or 0x6D)) return true;
        if (vk is >= 0x25 and <= 0x28) { Hat(((vk - 0x26 + 4) % 4) * 9000); return true; }
        if (vk is >= 0x31 and <= 0x39) { Choose(vk - 0x31); return true; }   // 1–9
        if (vk is >= 0x61 and <= 0x69) { Choose(vk - 0x61); return true; }   // Numpad 1–9
        if (vk is 0x30 or 0x60 or 0x0D) { Suggested(); return true; }        // 0 / Enter
        if (vk == 0x08) { Back(); return true; }
        if (vk == 0x1B) { Close2("Escape"); return true; }
        if (vk == 0x2C) return true;   // Print: screenshot on release (hook), do not open Windows Snipping Tool
        if (vk is 0xBB or 0x6B or 0xBD or 0x6D)   // + / - : size
        {
            cfg.WheelSize = Math.Round(Math.Clamp(cfg.WheelSize + (vk is 0xBB or 0x6B ? 0.05 : -0.05), 0.25, 0.95), 2);
            Place(); Render();
            SaveSize(cfg.WheelSize);
            return true;
        }
        return false;
    }

    [DllImport("user32.dll")] static extern uint SendInput(uint n, KeyInput[] inputs, int size);
    [StructLayout(LayoutKind.Explicit, Size = 40)]   // INPUT (x64) with KEYBDINPUT
    struct KeyInput { [FieldOffset(0)] public int Type; [FieldOffset(10)] public ushort Scan; [FieldOffset(12)] public uint Flags; }

    /// Operate the DCS radio menu: tap scancodes one after another, only while DCS is in front (otherwise the keys land elsewhere).
    public static void PressDcs(params ushort[] scans) => new Thread(() => PressDcsSync(scans)) { IsBackground = true }.Start();

    /// Same on the calling thread (blocks for the key timings).
    public static void PressDcsSync(params ushort[] scans)
    {
        foreach (var s in scans)
        {
            if (!DcsInFront()) return;
            foreach (uint up in new uint[] { 0, 2 })   // KEYEVENTF_SCANCODE (8), KEYUP (2)
            {
                SendInput(1, new[] { new KeyInput { Type = 1, Scan = s, Flags = 8 | up } }, Marshal.SizeOf<KeyInput>());
                Thread.Sleep(up == 0 ? 60 : 90);   // DCS polls keys per frame (≥ 1 frame pressed, 2–3 frames until the next): menu only briefly visible
            }
        }
    }

    static bool DcsInFront()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        try { return Process.GetProcessById(pid).ProcessName.StartsWith("DCS", StringComparison.OrdinalIgnoreCase); }
        catch (ArgumentException) { return false; }
    }

    static Rectangle? DcsRect()
    {
        var h = Process.GetProcessesByName("DCS").Select(p => p.MainWindowHandle).FirstOrDefault(h => h != IntPtr.Zero);
        return h != IntPtr.Zero && GetWindowRect(h, out var r) ? Rectangle.FromLTRB(r.L, r.T, r.R, r.B) : null;
    }

    public static string KeyName(int vk)
    {
        if (vk == 0xDE) return L("' (Apostroph, rechts neben Ö/;)", "' (apostrophe, right of ;)");   // US-International calls it "ACUTE/CEDILLA"
        var sb = new System.Text.StringBuilder(32);
        return GetKeyNameText((int)(MapVirtualKey((uint)vk, 0) << 16), sb, 32) > 0 ? sb.ToString() : $"0x{vk:X2}";
    }

    // ------------------------------------------------------------ HOTAS
    int? lastButtons;
    int lastPov = 65535;
    /// #25: only a press seen while the app runs; a button already down at the first reading (app starts with the mission, switch or stale state) does not open the wheel
    static bool Pressed(int? last, int now, int bit) => last is { } l && (now & bit) != 0 && (l & bit) == 0;
    /// #25 (log 0.21.0, wheel still open at the spawn): a reading that failed (device not ready right after the mission start) used to count as "nothing pressed",
    /// so a switch that is on looked like a new press at the next good reading. Failed readings are skipped now, the last good one stays.
    static bool Edge(ref int? last, int? now, int bit)
    {
        if (now is not { } n) return false;
        bool p = Pressed(last, n, bit);
        last = n;
        return p;
    }

    internal static Func<int, (int Buttons, int Pov)?> JoyRead = Program.JoyState;   // selftest replaces it
    void PollJoystick()
    {
        if (cfg.WheelJoystick >= 0 && JoyRead(cfg.WheelJoystick) is var (b, pov))
        {
            if (Edge(ref lastButtons, b, 1 << (cfg.WheelButton - 1)))
            {
                Program.Trace("RAD", $"Joystick {cfg.WheelJoystick} Knopf {cfg.WheelButton}: {(Visible ? "zu" : "auf")}");
                if (Visible) Close2(); else if (DcsInFront()) Open();
            }
            if (Visible && pov != lastPov && pov != 65535) Hat(pov);
            lastPov = pov;
        }
        PollNav(Visible);
    }

    /// Discord kurdes (2026-12-15): own buttons for up/down/select/back, on any device (Virpil/Moza coolie hats often report buttons, not a hat switch).
    readonly Dictionary<int, int?> navLast = new();
    void PollNav(bool open)
    {
        var nav = new[] { (cfg.WheelUpJoystick, cfg.WheelUpButton, 0), (cfg.WheelDownJoystick, cfg.WheelDownButton, 18000), (cfg.WheelSelectJoystick, cfg.WheelSelectButton, 9000), (cfg.WheelBackJoystick, cfg.WheelBackButton, 27000) }
            .Where(n => n.Item1 >= 0 && n.Item2 is >= 1 and <= 32).ToList();
        foreach (var joy in nav.Select(n => n.Item1).Distinct())
        {
            if (JoyRead(joy) is not var (b, _)) continue;   // silent device: keep the last good reading
            var last = navLast.GetValueOrDefault(joy);
            navLast[joy] = b;
            if (last is not { } l) continue;   // first reading: a button already held is no press (#25)
            foreach (var (_, btn, dir) in nav.Where(n => n.Item1 == joy))
                if (open && Pressed(l, b, 1 << (btn - 1))) Hat(dir);
        }
    }

    /// Hat switch on the open wheel: up/down move the mark, right selects, left goes back.
    void Hat(int pov)
    {
        if (items.Length == 0 && pov is 0 or 18000) { mark = 0; return; }   // F7 (review no. 13): empty list, nothing to move to (was a division by zero)
        switch (pov)
        {
            case 0: mark = (mark + items.Length - 1) % items.Length; Render(); break;   // up
            case 18000: mark = (mark + 1) % items.Length; Render(); break;            // down
            case 9000: Choose(mark); break;                                                // right = select
            case 27000: Back(); break;                                                     // left = back
        }
    }
}
