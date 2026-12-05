using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// Warbirds (WWII) mode, part 1: detection and 1944 radio wording.
/// Ported from the community addon DCS-ATC-WWII by boatmpls (GPL-3.0), rebuilt natively (no hook, no reflection).
/// Per pilot, not global: a P-51 on the Caucasus gets 1944, an F-16 next to it stays modern.
static class Warbirds
{
    /// Config "Warbirds": auto (WWII map or warbird type), on, off.
    public static string Mode = "auto"; public static bool Center;   // Center: config WarbirdCenter, an en-route controller on the WWII maps (Tower.CenterName); its "Center:" wheel/F10 entries then stay
    internal static readonly string[] Maps = { "Normandy", "TheChannel", "MarianasWWII", "MarianaIslandsWWII" };
    internal static readonly string[] TypePrefixes = { "P-51", "TF-51", "P-47", "F4U", "Bf-109", "FW-190", "Spitfire", "I-16", "Mosquito", "C-47", "A-20", "B-17", "Ju-88" };   // DcsTheatreControlMission.lua WB.types is the same list (test)
    static readonly Regex Types = new("^(?:" + string.Join("|", TypePrefixes) + ")", RegexOptions.IgnoreCase);

    /// Radio wheel and F10 menu 1944 labels (stock label German and English -> 1944) and entries a warbird pilot does not get (by text, or prefix below).
    /// Same lists as WB in DcsTheatreControlMission.lua (F10): a self-test compares both files, so the two cannot drift apart.
    internal static readonly Dictionary<string, string> Labels = new()
    {
        ["Approach"] = "Control", ["AWACS"] = "Fighter Control", ["Emergency"] = "Mayday / Emergency", ["Notfall"] = "Mayday / Emergency",
        ["Request startup"] = "Request Engine Start", ["Request taxi"] = "Request Taxi", ["Vacated, taxi to parking"] = "Clear of Runway, Taxi to Parking",
        ["Ready for departure"] = "Ready for Takeoff", ["Going around"] = "Going Around",
        ["Traffic"] = "Nearby Aircraft", ["Verkehr"] = "Nearby Aircraft", ["Traffic in sight"] = "Aircraft in Sight", ["Negative contact"] = "No Visual on Aircraft",
        ["Picture"] = "Request Tactical Picture", ["Bogey dope"] = "Request Bandit Dope", ["Vector nearest airfield"] = "Heading to Nearest Field", ["Vektor nächster Platz"] = "Heading to Nearest Field",
        ["Engine failure"] = "Engine Failure", ["Triebwerksausfall"] = "Engine Failure", ["Fuel"] = "Fuel Emergency", ["Treibstoff"] = "Fuel Emergency",
        ["Hydraulic failure"] = "Hydraulic Failure", ["Hydraulik"] = "Hydraulic Failure", ["Battle damage"] = "Battle Damage", ["Gefechtsschaden"] = "Battle Damage",
        ["Medical"] = "Medical Emergency", ["Medizinisch"] = "Medical Emergency", ["Bird strike"] = "Bird Strike", ["Vogelschlag"] = "Bird Strike",
        ["Flameout, high key"] = "Engine Out - High Key", ["Cancel emergency"] = "Cancel Emergency", ["Notfall beenden"] = "Cancel Emergency",
        ["Allgemein"] = "General", ["Select airfield"] = "Set Arrival (Ch B)", ["Platz wählen"] = "Set Arrival (Ch B)", ["QNH / weather"] = "Altimeter & Weather",
        ["Einstellungen"] = "Settings",
    };
    internal static readonly string[] HiddenPrefixes = { "Tanker:", "Center:", "pan pan" };   // no tanker, no en-route radar control, no PAN PAN (MAYDAY only)
    internal static readonly HashSet<string> Hidden = new()
    {
        "Ground: request IFR clearance", "Ground: request progressive taxi", "Ground: say again taxi route", "Ground: hot brakes",
        "Approach: airborne, climbing", "Approach: inbound for landing", "Approach: inbound for pattern work, touch and go", "Approach: request straight in", "Approach: request flight following",
        "Approach: cancel approach", "Approach: C R P", "Approach: report airspeed", "Approach: say again", "Approach: request higher", "Approach: leaving the control zone",
        "Approach: request zone transit", "Approach: hung ordnance",
        "Tower: ready for departure, closed pattern", "Tower: ready for departure, practice approach", "Tower: ready for departure, request unrestricted climb",
        "Tower: ready for departure, request tactical departure", "Tower: initial", "Tower: overhead", "Tower: base, gear down", "Tower: base, gear down, full stop",
        "Tower: final, gear down, full stop", "Tower: base, gear down, touch and go", "Tower: request closed traffic", "Tower: request departure",
        "Tower: request S F O", "Tower: high key", "Tower: low key, gear down",
        "AWACS: request sort", "AWACS: vector to tanker", "AWACS: committing", "AWACS: fox three", "AWACS: splash one", "AWACS: missile, defending", "AWACS: request support",
        "AWACS: unable", "AWACS: winchester", "AWACS: bingo, RTB", "AWACS: say again",
        "minimum fuel", "CSAR: will pick up", "CSAR: pop smoke", "atis", "checkride",
    };
    internal static bool IsHidden(string text) => Hidden.Contains(text) || HiddenPrefixes.Any(p => text.StartsWith(p) && !(Center && p == "Center:"));

    /// type: aircraft type of the pilot ("" = unknown, e.g. ATIS: only the map counts); theatre: default the current map.
    public static bool Is(string? type, string? theatre = null) =>
        Mode != "off" && (Mode == "on" || Maps.Contains(theatre ?? Airfield.Theatre, StringComparer.OrdinalIgnoreCase) || !string.IsNullOrEmpty(type) && Types.IsMatch(type));

    /// The current map is a WWII map (mode not off): airfield defaults like the 1000 ft pattern.
    public static bool WwiiMap => Mode != "off" && Maps.Contains(Airfield.Theatre, StringComparer.OrdinalIgnoreCase);

    /// Part 6: SCR-522 sound (tube radio, carbon mic: 420-2350 Hz, soft clip, 6.5 Hz tremolo, light pink noise, squelch click at the end) after "[0:a]<pre>" (filter by boatmpls).
    internal const string Scr522 =
        "aresample=48000,volume=8dB,asoftclip=type=tanh,highpass=f=420,lowpass=f=2350,tremolo=f=6.5:d=0.28,acompressor=threshold=0.125:ratio=3.5:makeup=1.4,volume=-3dB[v];" +
        "anoisesrc=r=48000:c=pink:a=0.022,highpass=f=420,lowpass=f=2350[n];[v][n]amix=inputs=2:duration=first:normalize=0[m];" +
        "anoisesrc=r=48000:c=pink:a=0.055:d=0.12,highpass=f=500,lowpass=f=2500,afade=t=out:d=0.12[sq];[m][sq]concat=n=2:v=0:a=1,alimiter=limit=0.5:level=disabled[out]";

    /// Part 6: controller voice for a warbird pilot: Fighter Control (AWACS) alan, one Tower per field ryan or bryce; null = keep the configured voice
    /// (voice model not installed, or the user set a voice for that role).
    internal static string? Voice(string role, string station, Dictionary<string, string> voices, string[] installed)
    {
        var pick = role == "AWACS" ? "en_GB-alan-medium" : role is "Tower" or "Ground" or "Approach" or "Departure" ? (station.Sum(ch => ch) % 2 == 0 ? "en_US-ryan-medium" : "en_US-bryce-medium") : null;
        var dflt = new Config().Voices;
        return pick != null && installed.Contains(pick) && voices.GetValueOrDefault(role) == dflt.GetValueOrDefault(role == "Departure" ? "Approach" : role) ? pick : null;
    }

    /// Part 4: the SCR-522 crystals of one player aircraft (mission line X;unit;type;home;dest;A;B;C;D, MHz): Ch A home Tower, Ch B arrival Tower, Ch C Fighter Control, Ch D own flight.
    /// Only warbird slots get one (DcsTheatreControlMission.lua), so a jet on the same frequency keeps the normal routing. A = B on one frequency: Ch B once airborne and more than 3 NM from home, otherwise Ch A (Program.CryChan); no shift of clashing stock frequencies.
    internal record Crystals(string Home, string Dest, double[] Ch);
    internal static Dictionary<string, Crystals> Cry = new();   // unit name -> crystals, replaced with every state reading
    internal static Crystals? ParseX(string[] p) =>
        p.Length >= 9 && p[5..9].Select(x => double.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0).ToArray() is { } ch && ch.All(f => f > 0) ? new(p[3], p[4], ch) : null;
    /// Index 0-3 (Ch A-D) of the crystal a call was made on, -1 = none.
    internal static int Channel(Crystals c, double mhz) => Array.FindIndex(c.Ch, f => Math.Abs(f - mhz) < 0.01);
    /// "Show Radio Crystals": the spoken (and shown) card; arrival = Ch B field (changed by voice or wheel, otherwise the mission destination).
    internal static string Card(Crystals c, string arrival) => $"Radio crystals: Channel A {Name(c.Home, "Nearest")} Tower, Channel B {Name(arrival, "Selected")} Tower, Channel C Fighter Control, Channel D Flight.";
    static string Name(string f, string none) => f == "" ? none : f.Replace('-', ' ');

    static Regex R(string p, RegexOptions o = RegexOptions.IgnoreCase) => new(p, o);
    static readonly Regex Station = R(@"\b([A-Z][\w'-]*(?: [A-Z][\w'-]*)*) (?:Ground|Departure|Approach)\b", RegexOptions.None);   // "<field> Ground/Approach/Departure" -> "<field> Tower"
    static readonly Regex AwacsName = R(@"\b(?:Overlord|Magic|Darkstar|Wizard|Focus)\b");
    static readonly Regex Dropped = R(@"\b(?:low altitude alert|terrain alert|check (?:your )?altitude)\b");   // MSAW, terrain, altitude deviation: no radar service in 1944
    static readonly Regex SqCall = R(@"^[^,]+, [^,]+, squawk [^.]*\.$");   // the code was the whole call ("Enfield one one, Kutaisi Approach, squawk ...")
    static readonly Regex Squawk = R(@"\bsquawk (?:(?:zero|one|two|three|four|five|six|seven|eight|niner|\d{1,4}|VFR)\b ?)+(?:and ident\b)?,? ?");
    static readonly Regex DigitRun = R(@"\b((?:(?:zero|one|two|three|four|five|six|seven|eight|niner) )+)knots\b");
    static readonly Regex NumKnots = R(@"\b(\d+) ?(?:knots|kts)\b");

    // Phrase tables (addon RewritePhrase1944). Order matters; case-insensitive.
    static readonly (Regex, string)[] Pilot = {
        (R(@"\brequest start ?up\b"), "request permission to start engines"),
        (R(@"\brunway vacated, request taxi to parking\b"), "clear of the runway, request taxi to parking"),
        (R(@"\brequest taxi\b(?! to parking)"), "request taxi instructions"),
        (R(@"\bready for departure\b"), "ready for takeoff"),
        (R(@"\binbound for pattern work, touch and go\b"), "inbound, request pattern entry for touch and go"),
        (R(@"\binbound for landing\b"), "inbound, request pattern entry"),
        (R(@"\bleaving the (?:control )?zone\b"), "clear of pattern"),
        (R(@"\bbase, gear down, touch and go\b"), "base leg, gear down and locked, touch and go"),
        (R(@"\bbase, gear down\b"), "base leg, gear down and locked"),
        (R(@"\bfinal, gear down, full stop\b"), "final, gear down and locked, full stop"),
        (R(@"\brequest picture\b"), "request tactical picture"),
        (R(@"\bbogey dope\b"), "bandit dope"),
        (R(@"\bcommitting\b"), "engaging bandit"),
        (R(@"\bsplash one\b"), "bandit destroyed"),
        (R(@"\bwinchester\b"), "out of ammunition, returning to base"),
        (R(@"\bbingo, R T B\b"), "low fuel, returning to base"),
    };
    static readonly (Regex, string)[] Ctl = {
        (R(@"\b(roger|copy),? radar contact\b"), "$1"),
        (R(@"\b(?:radar contact(?:, identified)?|identified)\b"), "receiving you"),
        (R(@"\bradar service terminated,? ?"), ""),
        (R(@"\bexpect (?:radar )?vectors to initial runway\b"), "enter pattern via initial runway"),
        (R(@"\b(?:radar )?vectors for final approach\b"), "steer for final approach"),
        (R(@"\bexpect lower in \d+ miles,? ?"), ""),
        (R(@"\bvacate the runway when able\b"), "clear the runway when able"),
        (R(@"\breport vacated\b"), "report runway clear"),
        (R(@"\bstart ?up approved\b"), "cleared to start engines"),
        (R(@"\bcheck gear down\b(?! and locked)"), "check gear down and locked"),
        (R(@"\breport finals?\b"), "report final"),
        (R(@"\b(left|right) hand pattern, (\d+ feet)"), "$1 hand pattern altitude $2"),
        (R(@"\breport initial for overhead break\b"), "report initial for the overhead break"),
        (R(@"\bpossible pilot deviation\b"), "watch your pattern discipline"),
    };
    const string Fill = @"(?:, (?:very fast|fast|high|low))*(?:, [A-Za-z][\w ]*)?(?=[.,]|$)";   // speed, altitude band and type after the count: a 1944 scope shows none of them
    static readonly (Regex, string)[] Awacs = { (R(@"\bbogey\b"), "bandit"), (R(@"\bgroup(s?)\b"), "formation$1"),
        (R(@"\b(?:bandit|hostile), single" + Fill), "single bandit"), (R(@"\b(?:bandit|hostile), (?:heavy, )?(two|\d+) contacts" + Fill), "$1 bandits") };   // part 5: "bandit, 2 contacts, Bf 109" -> "2 bandits"

    /// Part 5: enemy ground and ship groups from the mission (H line: group side, main kind, units, moving, position, heading in degrees true).
    internal record Gnd(int Side, string Cat, int Count, bool Moving, double X, double Z, double Hdg);
    internal static List<Gnd> Ground = new();
    internal static readonly Regex GroundRx = R(@"\bground (?:targets?|report|forces|picture|intel|movement)\b|\btank movement\b|\benemy (?:tanks?|armou?r|convoys?|vehicles|flak|artillery|troops|ships|ground)\b|\bany ground\b");
    static readonly Dictionary<string, string> Kinds = new() { ["tanks"] = "enemy tanks", ["armor"] = "enemy armor", ["convoy"] = "an enemy truck convoy", ["flak"] = "an enemy flak battery",
        ["artillery"] = "enemy artillery", ["ships"] = "enemy ships", ["infantry"] = "enemy troops" };

    /// Fighter Control's answer to a ground target report request: the nearest enemy ground or ship group within 60 NM, clock-style from the pilot, heading only if it moves.
    internal static string GroundReport(Telemetry? t, int side)
    {
        var g = t == null ? null : Ground.Where(x => x.Side != side && Tower.Dist(t.X, t.Z, x.X, x.Z) <= 60 * 1852).MinBy(x => Tower.Dist(t.X, t.Z, x.X, x.Z));
        if (g == null || t == null) return "no ground target reports in your sector";
        double rel = (Tower.Bearing(t.X, t.Z, g.X, g.Z) - t.Hdg * 180 / Math.PI + 540) % 360 - 180;
        var dir = Math.Abs(rel) <= 35 ? "ahead" : Math.Abs(rel) >= 145 ? "behind you" : rel > 0 ? "to your right" : "to your left";
        return $"we have a report of {Kinds.GetValueOrDefault(g.Cat, "enemy ground forces")} {Tower.MilesTxt(Tower.Dist(t.X, t.Z, g.X, g.Z))} {dir}{(g.Moving ? ", heading " + Ops.Brg(g.Hdg) : "")}";
    }

    /// Knots in miles per hour (factor 1.15078): under 50 whole, above to 5.
    static string Mph(double kt) { var m = kt * 1.15078; return $"{(m < 50 ? Math.Round(m) : Math.Round(m / 5) * 5):0} miles per hour"; }
    internal static string ToMph(string s) =>
        NumKnots.Replace(DigitRun.Replace(s, m => Mph(int.Parse(string.Concat(m.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => Array.IndexOf(Tower.DigitWords, w.ToLowerInvariant())))))),
                         m => Mph(int.Parse(m.Groups[1].Value)));

    /// The 1944 wording of one transmission; null = not said at all (alerts without radar). station: sender (AWACS callsign), pilot: the player's own call.
    internal static string? Text(string s, string role, string station, bool pilot)
    {
        if (!pilot && (Dropped.IsMatch(s) || SqCall.IsMatch(s))) return null;
        s = Station.Replace(s, "$1 Tower");
        if (role == "AWACS") s = AwacsName.Replace(station != "" ? Regex.Replace(s, $@"\b{Regex.Escape(station)}\b", "Fighter Control") : s, "Fighter Control");
        foreach (var (rx, to) in pilot ? Pilot : Ctl.Concat(role == "AWACS" ? Awacs : Array.Empty<(Regex, string)>())) s = rx.Replace(s, to);
        if (!pilot) s = Squawk.Replace(s, "");
        s = ToMph(s);
        s = Regex.Replace(Regex.Replace(Regex.Replace(s, @"\s+", " "), @"\s*,(?:\s*,)+", ","), @"\s+([,.])", "$1");
        return Regex.Replace(s, @",\.|\.(?: ?\.)+", ".").Trim();
    }

    /// Central place (Program.SpeakLoop): the same transmission for a warbird pilot; the call itself stays untouched (controller logic, expectations).
    internal static Tx? Rewrite(Tx tx, string? type)
    {
        if (tx.Role is "Info" or "Crew" or "Flight" or "Mission" || !Is(type)) return tx;
        string st = Station.Replace(tx.Station, "$1 Tower");
        if (tx.Role == "AWACS" && st != "") st = "Fighter Control";
        if (Text(tx.Text, tx.Role, tx.Station, tx.Pilot) is not { } s) return null;
        return tx with { Text = s, Station = st, Live = tx.Live == null ? null : () => tx.Live() is { } t ? Text(t, tx.Role, tx.Station, tx.Pilot) ?? t : null };
    }
}
