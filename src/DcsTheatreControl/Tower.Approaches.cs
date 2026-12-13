using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// #91 (rmac7664), stage 1: published instrument approaches from charts.jsonc ("approaches"). "request TACAN approach" (or the approach's name: "high TACAN runway three right")
/// with a published approach for the runway in use: Approach sends you direct to the IAF ("proceed direct LUCIL, maintain 10000, expect high TACAN runway three right approach"),
/// clears the approach within 10 NM of the IAF ("cleared high TACAN runway three right approach") and then watches instead of vectoring; with traffic ahead you hold at the IAF as published.
/// At the final approach fix (or established on final inside it) Approach hands you to the Tower like an ILS. A missed approach after it is the published one ("fly the published missed approach"),
/// and Approach does not vector you afterwards. "request vectors" / ILS / PAR keep the radar approach. Stage 2: DME arcs, ATIS "expect TACAN approach".
public partial class Tower
{
    Airfield.Appr? pubApp, pubFlown;   // approach being flown (to the handover at the FAF) / flown last (for the published missed approach)
    bool pubCleared, pubHoldTold;

    static readonly Dictionary<string, string> Nato = new() { ["X"] = "X-ray", ["Y"] = "Yankee", ["Z"] = "Zulu", ["W"] = "Whiskey" };
    /// Spoken name: "say" of the chart, otherwise from the name: "HI-TACAN Y RWY 21L" -> "high TACAN Yankee runway two one left".
    string ApSay(Airfield.Appr a)
    {
        if (a.Say.Length > 0) return a.Say[0];
        var w = Regex.Replace(a.Name.ToUpperInvariant(), @"\bHI-|\bHI\b", "HIGH ").Replace("-", " ");
        var parts = Regex.Split(w.Trim(), @"\s+").ToList();
        var o = new List<string>();
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            if (p is "RWY" or "RUNWAY") { o.Add("runway"); if (i + 1 < parts.Count) o.Add(RwSay(parts[++i])); }
            else if (p == "HIGH") o.Add("high");
            else if (Nato.TryGetValue(p, out var nw)) o.Add(nw);
            else o.Add(p);
        }
        return string.Join(" ", o);
    }

    /// Published approach the call asks for on runway rw, null = none (or the call wants a radar approach: ILS, PAR, vectors, visual).
    Airfield.Appr? PubFor(string n, string rw)
    {
        var cand = F.Approaches.Values.Where(a => a.Rwy.Contains(rw)).ToList();
        if (cand.Count == 0 || Has(n, "ils", "i l s", "par", "p a r", "gca", "g c a", "radar approach", "vectors", "visual", "straight in", "surveillance", "precision")) return null;
        static string W(string s) => " " + Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]+", " ").Trim() + " ";
        var named = cand.Where(a => a.Say.Append(ApSay(a)).Any(s => W(n).Contains(W(s)))).MaxBy(a => ApSay(a).Length);
        if (named != null) return named;
        var typed = cand.Where(a => a.Type != "" && Regex.IsMatch(n, $@"\b{Regex.Escape(a.Type.ToLowerInvariant())}\b")).ToList();
        if (typed.Count == 0) return null;
        bool hi = Has(n, "high", "hi");
        var letter = Regex.Match(n, @"\b(?:tacan|vor|rnav|gps) (x ray|xray|x|yankee|y|zulu|z)\b") is { Success: true } lm ? lm.Groups[1].Value[..1].ToUpperInvariant() : null;
        return typed.OrderByDescending(a => (a.Name.ToUpperInvariant().Contains("HI") == hi ? 2 : 0) + (letter != null && Regex.IsMatch(a.Name.ToUpperInvariant(), $@"\b{letter}\b") ? 4 : 0)).First();
    }

    string IafAlt(Airfield.ApPt p) => p.Cross is "" || p.Ft <= 0 ? "" : $", maintain {AltNum(p.Ft)}";

    List<Msg> PubStart(Airfield.Appr a, Telemetry t, string hdr, double now)
    {
        bool busy = QueueAhead >= 0 && !Spaced || OtherEmergency;
        var head = Phase is Phase.Inbound or Phase.Entering ? $"{Cs()}, roger, " : $"{hdr}, radar contact, {Where(t)}, {Qnh(t)}. ";
        (Phase, entry, vec, holding, arrRoute, Expected) = (Phase.Inbound, null, null, false, null, false);
        (pubApp, pubFlown, pubCleared, pubHoldTold) = (a, null, false, false);
        var iaf = a.Iaf;
        var name = Airfield.SayName(iaf.Fix);
        (nav, navName, lastVector) = ((iaf.X, iaf.Z), name, now);
        if (!busy && Dist(t.X, t.Z, iaf.X, iaf.Z) < 10 * NM)
        {
            pubCleared = true; nav = null;
            return Say($"{head}Proceed direct {name}{IafAlt(iaf)}, cleared {ApSay(a)} approach.", "Approach");
        }
        if (busy && iaf.HoldIn != null)
        {
            pubHoldTold = true;
            return Say($"{head}Proceed direct {name}, hold as published{IafAlt(iaf)}, expect further clearance in {Math.Max(3, Expect(0))} minutes.", "Approach");
        }
        return Say($"{head}Proceed direct {name}{IafAlt(iaf)}, expect {ApSay(a)} approach.", "Approach");
    }

    List<Msg>? PubTick(Telemetry t, double now, Airfield.Appr a, string c)
    {
        if (Phase != Phase.Inbound || vec != null || holding || entry != null) { pubApp = null; return null; }   // something else took over (vectors, holding, C R P)
        var iaf = a.Iaf;
        double d = Dist(t.X, t.Z, iaf.X, iaf.Z);
        if (!pubCleared)
        {
            bool busy = QueueAhead >= 0 && !Spaced || OtherEmergency;
            if (!busy && d < 10 * NM) { pubCleared = true; nav = null; return Say($"{c}, cleared {ApSay(a)} approach.", "Approach"); }
            if (busy && !pubHoldTold && d < 5 * NM && iaf.HoldIn != null)
            { pubHoldTold = true; nav = null; return Say($"{c}, hold at {Airfield.SayName(iaf.Fix)} as published{IafAlt(iaf)}, expect further clearance in {Math.Max(3, Expect(0))} minutes.", "Approach"); }
            if (pubHoldTold && d < 8 * NM) nav = null;   // in the published hold: no headings
            return null;
        }
        var f = a.Faf;
        var rw = a.Rwy.Contains(Runway) ? Runway : a.Rwy[0];
        var th = Thr(rw);
        if (Dist(t.X, t.Z, f.X, f.Z) < 1.5 * NM || OnFinalLoose(t, rw) && Dist(t.X, t.Z, th.X, th.Z) < Dist(f.X, f.Z, th.X, th.Z) + NM)
        {
            (pubFlown, pubApp, Phase, Runway) = (a, null, Phase.Entering, rw);
            handoffAt = now; towerDue = true; towerNag = false;
            (nav, navName) = (null, "six mile final");
            return Say($"{c}, contact {Contact("Tower")}.", "Approach");
        }
        return null;
    }

    /// Published missed approach of the approach just flown on this runway, null = none.
    Airfield.Appr? PubMissed => pubFlown is { } pf && pf.Missed.Length > 0 && pf.Rwy.Contains(Runway) ? pf : null;
}
