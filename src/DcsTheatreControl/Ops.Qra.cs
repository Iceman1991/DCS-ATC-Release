using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// Config "Qra": an alert airfield. Players of Side ("blue", "red", "" = both) parked there are on alert; RangeNm: an enemy this close to the field scrambles them.
public class QraEntry
{
    public string Field { get; set; } = "";
    public string Side { get; set; } = "";
    public double RangeNm { get; set; } = 80;
}

/// A4 (ROADMAP-PLAN part A): quick-reaction alert. A player parked at a Qra airfield (or on alert by "alert five") is scrambled when an enemy contact of the side's radar picture
/// comes within range: call to him, tower clearance with priority (Tower.StartScramble), after takeoff the radar station checks him in (ScrambleUp). No AI is started or tasked.
partial class Ops
{
    internal static List<QraEntry> Qra = new();
    double scrAt = -1e9, scrUp = -1;        // time of the last scramble call / of the takeoff after it (-1 = none yet)
    string scrSt = "";                      // station of that call (check-in after takeoff)
    readonly HashSet<int> scrIds = new();   // contacts that have scrambled him already: once per contact, then 10 minutes pause (one raid, one scramble)

    /// Scramble call (text, station for the tower clearance), null = nothing to do. Not for helicopters, not without module gci or a ground radar / AWACS / GCI of his side.
    internal (string Text, string Contact)? Scramble(Me me, Tower tw, IReadOnlyList<Traffic> air, double now)
    {
        if (!Program.On("gci") || me.Tel is not { } t || !OnGround(t) || tw.IsHeli || now - scrAt < 600 || Dist(t.X, t.Z, tw.F.X, tw.F.Z) > 5000
            || tw.Phase is not (Phase.Parked or Phase.StartupApproved or Phase.TaxiOut or Phase.HoldShort)) return null;
        var q = Qra.FirstOrDefault(x => x.Field.Equals(tw.F.Name, StringComparison.OrdinalIgnoreCase) && x.Side.ToLowerInvariant() switch { "blue" => me.Coalition == 2, "red" => me.Coalition == 1, _ => true });
        if ((q == null && !tw.Alert) || !AwacsUp(air, me)) return null;
        double range = (q is { RangeNm: > 0 } ? q.RangeNm : 80) * NM;
        if (Hostiles(air, me, now).Where(g => !g.Ids!.Any(scrIds.Contains) && Dist(tw.F.X, tw.F.Z, g.Lead.X, g.Lead.Z) <= range).MinBy(g => Dist(tw.F.X, tw.F.Z, g.Lead.X, g.Lead.Z)) is not { } c) return null;
        scrIds.UnionWith(c.Ids!);
        (scrAt, scrUp, scrSt) = (now, -1, AwacsName(AwacsOf(air, me), me));
        double d = Dist(tw.F.X, tw.F.Z, c.Lead.X, c.Lead.Z), brg = Bearing(tw.F.X, tw.F.Z, c.Lead.X, c.Lead.Z);
        string K(string s) => s.Replace(' ', '-');   // warbirds say the digits as a word: "one-five"
        return (Warbirds.Is(me.Type)
            ? $"{Cs(me)}, scramble! Angels {K(Digits(Math.Max(1, (int)Math.Round(c.Lead.AltMsl / Ft / 1000)).ToString()))}, vector {K(Brg(brg))}, bandits {MilesTxt(d)}."
            : $"{Cs(me)}, scramble, scramble, vector {Brg(brg)}, {Angels(c.Lead.AltMsl)}, buster, contact {AwacsContact(air, me, Freqs.GetValueOrDefault("AWACS", 251.5))}.", scrSt);
    }

    /// A4b: requested scramble departure: vector to the nearest hostile of the side's picture and its station (null without module gci, radar picture or hostile). Arms the check-in after takeoff like Scramble.
    internal (string Vec, string Station)? ScrambleHint(Me me, Tower tw, IReadOnlyList<Traffic> air, double now)
    {
        if (!Program.On("gci") || !AwacsUp(air, me) || Hostiles(air, me, now).MinBy(g => Dist(tw.F.X, tw.F.Z, g.Lead.X, g.Lead.Z)) is not { } c) return null;
        (scrAt, scrUp, scrSt) = (now, -1, AwacsName(AwacsOf(air, me), me));
        return ($"vector {Brg(Bearing(tw.F.X, tw.F.Z, c.Lead.X, c.Lead.Z))}, {Angels(c.Lead.AltMsl)}", scrSt);
    }

    /// Airborne after the scramble: debriefing line with the time to airborne, the station checks him in as if he had called (Tower has released him).
    List<Call> ScrambleUp(Me me, IReadOnlyList<Traffic> air, double now)
    {
        scrUp = now;
        var clk = Carrier.Clock >= 0 ? " " + TimeSpan.FromSeconds((int)(Carrier.Clock - (now - scrAt)) % 86400).ToString(@"hh\:mm\:ss") : "";
        var s = (int)Math.Round(now - scrAt);
        Debrief.Add(Ui.L($"Alarmstart{clk}: nach {s} s in der Luft", $"Scramble{clk}: airborne after {s} s"));
        return AwacsUp(air, me) ? OnTranscript("AWACS", $"{scrSt}, {me.Callsign}, checking in", me, air, [], now) : new();
    }
}
