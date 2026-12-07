using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// Warbirds (WWII) part 3: inbound, landing request, clear of traffic, runway clear, Very flares and mayday for a warbird pilot (addon DCS-ATC-WWII by boatmpls, GPL-3.0).
/// Same Tower state as the modern flow (Phase, Landing, TaxiIn), only the calls and answers differ.
public partial class Tower
{
    /// FLARE commands for the mission script (Program drains them after Tick and OnTranscript): FLARE;colour;x;z;delay;count;dx;dz[;orange]
    public readonly List<string> Cmds = new();
    static readonly Dictionary<(string, string), double> flareAt = new();
    internal static void SeedFlare() => flareAt[("x", "red")] = 1;   // MissionResetTest
    internal static int FlareCount => flareAt.Count;
    /// F7: new mission (run time jumped back): flare requests of the old mission do not block.
    internal static void NewMission() => flareAt.Clear();   // (call sign|field, colour or "mayday") -> time of the last request
    public Airfield? WbDivert;   // part 4: field named by the last mayday; Program sets it as the pilot's Ch B (arrival) and clears it
    bool wbMenu, wbLand, wbVac, wbFinal;   // call came from the wheel / landing clearance wanted at any distance / runway clear call / short final flare done
    static readonly Regex WbIn = new(@"\b(?:inbound|returning to base|returning home|coming home)\b");
    static readonly Regex WbLandRx = new(@"\b(?:permission to land|(?:request|requesting) (?:landing|to land)|field in sight|coming in for final|straight in)\b");
    static readonly Regex WbAway = new(@"\bclear of (?:the )?(?:traffic|pattern)\b|\bleaving (?:the |your )?(?:frequency|pattern|(?:control )?zone)\b");
    static readonly Regex WbRwyClear = new(@"\b(?:runway clear|clear(?:ed)? (?:of )?the (?:runway|active)|off the runway|vacated)\b");

    /// Airborne calls of a warbird pilot, answered by the Tower at any distance (no radar vectors, no "contact Approach"); null = the normal flow answers.
    List<Msg>? WbAir(string n, Telemetry t, IReadOnlyList<Traffic> traffic)
    {
        bool entry = Phase is Phase.Away or Phase.Departing || Phase == Phase.Inbound && vec == null && !holding;
        bool inb = entry && WbIn.IsMatch(n), pat = entry || Phase is Phase.Entering or Phase.Initial or Phase.Pattern or Phase.ClearedLand;
        double d = Dist(t.X, t.Z, CX, CZ);
        var hdr = $"{Cs()}, {F.StationOf("Tower")}";
        if (pat && (WbLandRx.IsMatch(n) && !WbIn.IsMatch(n) || inb && d <= 4 * NM))
        {
            role = "Tower"; wbLand = true;
            try { return Landing(t, traffic, hdr); } finally { wbLand = false; }
        }
        if (inb)
        {
            role = "Tower";
            var rw = Runway;
            var near = traffic.Where(a => a.InAir && Dist(a.X, a.Z, CX, CZ) < 6 * NM && Dist(a.X, a.Z, t.X, t.Z) > 80).ToList();
            var tr = near.Count == 0 ? "Pattern is clear." : near.Count == 1
                ? $"One aircraft in the pattern, {MilesTxt(Dist(near[0].X, near[0].Z, CX, CZ))} {Dir8(Bearing(CX, CZ, near[0].X, near[0].Z))} of the field."
                : $"{Cap(Digits(near.Count.ToString()))} aircraft in the pattern.";
            return Say($"{hdr}, roger inbound.{(d > 1.5 * NM && d < 120 * NM ? $" Field is {MilesTxt(d)}, {HdgSay(Bearing(t.X, t.Z, CX, CZ))}." : "")} Runway {RwSay(rw)} in use, {Hand(rw)} pattern at {Alt(PatternFt)}, {Wind(t)}, {Qnh(t)}. {tr} Call for landing when in sight.");
        }
        if (Phase is Phase.Away or Phase.Departing or Phase.ClearedTakeoff && WbAway.IsMatch(n))   // out of the Tower's area: signed off like the zone sign-off, next is Fighter Control
        {
            role = "Tower"; Phase = Phase.Away; zoneReport = handedOff = false; Released = true; nav = null;
            return Say($"{hdr}, roger, clear of traffic, switch to Fighter Control. {OneOf("Good hunting.", "Safe flight.", "Good luck.")}");
        }
        return null;
    }

    /// "Runway clear" of a warbird after landing = vacated, taxi to parking (the normal taxi-in answer, case "taxiin").
    bool WbVacated(string n) => (Phase == Phase.ClearedLand || Phase == Phase.TaxiIn && !taxiInTold) && WbRwyClear.IsMatch(n);

    /// Very flares for the clearances in a warbird's reply: green takeoff / landing, red go-around / stop, yellow hold short / continue approach.
    /// Delayed until the spoken clearance is over (text length, plus the pilot's own call from the wheel). Returns the text ("green flare" added to a landing clearance).
    string WbFlare(string s)
    {
        string? col = Regex.IsMatch(s, @"\b(?:go around|stop immediately|abort takeoff|runway occupied)\b", RegexOptions.IgnoreCase) ? "red"
                    : Regex.IsMatch(s, @"\bcleared (?:for take ?off|to land|touch and go|for the option|low approach)\b", RegexOptions.IgnoreCase) ? "green"
                    : Regex.IsMatch(s, @"\b(?:hold short|continue approach)\b", RegexOptions.IgnoreCase) ? "yellow" : null;
        if (col == null || F.Ends.Count == 0 || !WbSend(col, F, Math.Round((wbMenu ? 4.0 : 0) + Math.Clamp(s.Length / 18.0, 4, 11), 1), col == "yellow" ? 1 : 2, false)) return s;
        return col == "green" && s.EndsWith("cleared to land.") ? s[..^1] + ", green flare." : s;
    }

    /// Queue a FLARE command at the runway of field f (52 m beside the centre, flares 7 m apart); false = same colour at this field within 8 s (mayday: 600 s).
    bool WbSend(string col, Airfield f, double delay, int count, bool orange)
    {
        var e = f.Ends.FirstOrDefault(x => x.Name == Runway && f == F) ?? f.Ends[0];
        var k = ($"{callsign}|{f.Name}", orange ? "mayday" : col);   // per pilot (call sign) and field: another pilot at the same field gets his flare too
        if (flareAt.TryGetValue(k, out var at) && callAt - at is >= 0 && callAt - at < (orange ? 600 : 8)) return false;
        flareAt[k] = callAt;
        Cmds.Add(FormattableString.Invariant($"FLARE;{col};{e.CX + 52 * e.Dz:0};{e.CZ - 52 * e.Dx:0};{delay:0.0};{count};{e.Dx:0.000};{e.Dz:0.000}{(orange ? ";orange" : "")}"));
        return true;
    }

    /// One green flare on short final after a landing clearance (once per approach).
    void WbShortFinal(Telemetry t)
    {
        if (Phase != Phase.ClearedLand) { wbFinal = false; return; }
        if (!wbFinal && !OnGround(t) && t.Agl / Ft < 950 && Dist(t.X, t.Z, CX, CZ) < 1.8 * NM && F.Ends.Count > 0) wbFinal = WbSend("green", F, 1.5, 1, false) || wbFinal;
    }

    /// Mayday of a warbird in the air: the answer names the nearest friendly field, 3 red flares and orange smoke there (once per field and 10 minutes).
    List<Msg> WbMayday(List<Msg> r, Telemetry t)
    {
        var f = All.Prepend(F).Where(x => x.Ends.Count > 0 && !x.Off && !Hostile(x)).MinBy(x => Dist(t.X, t.Z, x.X, x.Z));
        if (f == null || r.Count == 0 || r[0].Role == "Info") return r;
        var s = r[0].Text + $" Nearest field {f.Name.Replace('-', ' ')}, {MilesTxt(Dist(t.X, t.Z, f.X, f.Z))}, {HdgSay(Bearing(t.X, t.Z, f.X, f.Z))}. Switch to Channel B.";
        WbDivert = f;
        WbSend("red", f, Math.Round(Math.Clamp(s.Length / 18.0, 4, 11), 1), 3, true);
        r[0] = last = r[0] with { Text = s };
        return r;
    }
}
