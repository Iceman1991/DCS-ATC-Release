using System.Text.RegularExpressions;

namespace DcsAtc;

/// Warbirds (WWII) mode, part 1: detection and 1944 radio wording.
/// Ported from the community addon DCS-ATC-WWII by boatmpls (GPL-3.0), rebuilt natively (no hook, no reflection).
/// Per pilot, not global: a P-51 on the Caucasus gets 1944, an F-16 next to it stays modern.
static class Warbirds
{
    /// Config "Warbirds": auto (WWII map or warbird type), on, off.
    public static string Mode = "auto";
    static readonly string[] Maps = { "Normandy", "TheChannel", "MarianasWWII", "MarianaIslandsWWII" };
    static readonly Regex Types = new(@"^(P-51|TF-51|P-47|F4U|Bf-109|FW-190|Spitfire|I-16|Mosquito|C-47|A-20|B-17|Ju-88)", RegexOptions.IgnoreCase);

    /// type: aircraft type of the pilot ("" = unknown, e.g. ATIS: only the map counts); theatre: default the current map.
    public static bool Is(string? type, string? theatre = null) =>
        Mode != "off" && (Mode == "on" || Maps.Contains(theatre ?? Airfield.Theatre, StringComparer.OrdinalIgnoreCase) || !string.IsNullOrEmpty(type) && Types.IsMatch(type));

    /// The current map is a WWII map (mode not off): airfield defaults like the 1000 ft pattern.
    public static bool WwiiMap => Mode != "off" && Maps.Contains(Airfield.Theatre, StringComparer.OrdinalIgnoreCase);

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
    static readonly (Regex, string)[] Awacs = { (R(@"\bbogey\b"), "bandit"), (R(@"\bgroup(s?)\b"), "formation$1") };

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
        if (tx.Role is "Info" or "Crew" or "Flight" || !Is(type)) return tx;
        string st = Station.Replace(tx.Station, "$1 Tower");
        if (tx.Role == "AWACS" && st != "") st = "Fighter Control";
        if (Text(tx.Text, tx.Role, tx.Station, tx.Pilot) is not { } s) return null;
        return tx with { Text = s, Station = st, Live = tx.Live == null ? null : () => tx.Live() is { } t ? Text(t, tx.Role, tx.Station, tx.Pilot) ?? t : null };
    }
}
