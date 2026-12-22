using System.Text.Json;

namespace DcsTheatreControl;

public partial class Tower
{
    /// #91 (rmac7664) stage 1: published approach from charts.jsonc: direct to the IAF with "expect … approach", clearance within 10 NM of the IAF, no vectors,
    /// handover to the Tower at the FAF, published missed approach without vectors; ILS / vectors keep the radar approach; chart parsing (pos from the chart's own points, arc legs skipped, wrong runway named).
    public static void ApproachTest()
    {
        var err = new List<string>();
        void Chk(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) err.Add(what); }
        var none = Array.Empty<Traffic>();
        string J(IEnumerable<Msg> ms) => ms.Count() == 0 ? "(still)" : string.Join(" / ", ms.Select(m => $"{m.Role}: {m.Text}"));
        string D(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var all0 = All;
        var k = Airfield.Kutaisi();
        var e = k.End("25");
        var thr = e.At(0, 0);
        var (iaf, fix2, faf, vet) = (e.At(-e.Len - 22 * NM, 3 * NM), e.At(-e.Len - 14 * NM, 0), e.At(-e.Len - 6 * NM, 0), e.At(-e.Len + 12 * NM, 0));
        var crp0 = k.Crp.Keys.First();
        k.ParseApproaches(JsonDocument.Parse($$"""
            { "HI-TACAN RWY 25": { "rwy": ["25"], "type": "TACAN",
                "iaf": { "fix": "LUCIL", "pos": [{{D(iaf.X)}}, {{D(iaf.Z)}}], "at": 10000, "hold": { "inbound": 250 } },
                "pts": [ { "arc": { "nav": "KTS", "dme": 13 } }, { "fix": "HUSTS", "pos": [{{D(fix2.X)}}, {{D(fix2.Z)}}], "at": 6300 },
                         { "fix": "WEBSO", "pos": [{{D(faf.X)}}, {{D(faf.Z)}}], "at": 3200, "faf": true }, { "fix": "CEDRU", "pos": [{{D(thr.X)}}, {{D(thr.Z)}}], "map": true } ],
                "missed": [ { "fix": "VETTT", "pos": [{{D(vet.X)}}, {{D(vet.Z)}}], "at": 9000, "hold": true } ] },
              "VOR RWY 25": { "rwy": ["25"], "pts": [ { "fix": "{{crp0}}", "at": 4000 } ] } }
            """).RootElement);
        var ap = k.Approaches["HI-TACAN RWY 25"];
        Chk(ap.Pts.Length == 3 && ap.Faf.Fix == "WEBSO" && ap.Iaf.HoldIn == 250 && ap.Missed[0].HoldIn == -1 && k.Approaches["VOR RWY 25"] is { Type: "VOR" } vr && vr.Iaf.X == k.Crp[crp0].X,
            "#91 Chart: Bogen übersprungen, FAF, Holds, Punkt aus der eigenen Karte");
        bool threw = false;
        try { k.ParseApproaches(JsonDocument.Parse("""{ "X": { "rwy": ["99"], "pts": [ { "fix": "NOWHERE" } ] } }""").RootElement); } catch (FormatException) { threw = true; }
        Chk(threw, "#91 Chart: falsche Bahn / unbekannter Punkt wird abgelehnt");

        Telemetry Air((double X, double Z) p, double alt, double hdg) => new(k.Elev + alt, alt, 250 * Kt, hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
        try
        {
            All = new List<Airfield> { k };
            var w = new Tower(k, "Wichita 5-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            var far = e.At(-e.Len - 45 * NM, 10 * NM);
            w.Tick(Air(far, 12000, e.Hdg), none, 0);
            w.Phase = Phase.Away;
            Chk(w.ApSay(ap) == "high TACAN runway two five", "#91 Name gesprochen: " + w.ApSay(ap));
            var r1 = w.OnTranscript("Kutaisi Approach, Wichita 5-1, request high TACAN runway two five", Air(far, 12000, e.Hdg), none, 10);
            Chk(J(r1).Contains("Proceed direct Lucil, maintain 10000, expect high TACAN runway two five approach") && w.pubApp == ap && w.vec == null, "#91 direkt zum IAF: " + J(r1));
            var near = e.At(-e.Len - 28 * NM, 5 * NM);
            var r2 = w.Tick(Air(near, 10000, e.Hdg), none, 200).ToList();
            Chk(J(r2).Contains("cleared high TACAN runway two five approach") && w.pubCleared && w.nav == null, "#91 Anflugfreigabe 10 NM vor dem IAF: " + J(r2));
            var mid = w.Tick(Air(fix2, 6300, e.Hdg), none, 300).ToList();
            Chk(mid.Count == 0 && w.vec == null, "#91 keine Vektoren auf dem Verfahren: " + J(mid));
            var r3 = w.Tick(Air(faf, 3200, e.Hdg), none, 400).ToList();
            Chk(J(r3).Contains("contact Kutaisi Tower") && w.Phase == Phase.Entering && w.pubFlown == ap, "#91 Übergabe am FAF: " + J(r3));
            var ga = w.Missed(Air(e.At(-e.Len - NM, 0), 800, e.Hdg), 500, "Go around.");
            Chk(J(ga).Contains("Fly the published missed approach") && w.missFt == 9000, "#91 veröffentlichter Fehlanflug: " + J(ga));
            var mv = w.MissedVec(Air(e.At(0, 0), 4000, e.Hdg), 560);
            Chk(J(mv).Contains("Continue published missed approach, hold at Vettt as published, maintain 9000") && w.vec == null, "#91 keine Vektoren nach dem Fehlanflug: " + J(mv));

            var w2 = new Tower(k, "Wichita 5-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            w2.Tick(Air(far, 12000, e.Hdg), none, 0); w2.Phase = Phase.Away;
            var v = w2.OnTranscript("Kutaisi Approach, Wichita 5-1, request vectors to final", Air(far, 12000, e.Hdg), none, 10);
            Chk(w2.pubApp == null && !J(v).Contains("Lucil"), "#91 request vectors bleibt Radaranflug: " + J(v));
            var w3 = new Tower(k, "Wichita 5-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            w3.Tick(Air(far, 12000, e.Hdg), none, 0); w3.Phase = Phase.Away;
            var tc = w3.OnTranscript("Kutaisi Approach, Wichita 5-1, request TACAN approach", Air(far, 12000, e.Hdg), none, 10);
            Chk(w3.pubApp == ap, "#91 \"request TACAN approach\" nimmt das veröffentlichte TACAN-Verfahren: " + J(tc));

            // #100 (rmac7664): VFR RTB with own navigation: "proceed VFR to initial", Tower 10 NM before the field (Approach reminds only then), no vectors; synonyms; vectors only on request
            var ku = Airfield.Kutaisi(false);
            (ku.PatternFt, ku.MaxFt) = (1600, 2600);   // as Airfield.FromDcs
            All = new List<Airfield> { ku };
            var ue = ku.End("25");
            Tower Rtb(string call, out List<Msg> r, Airfield? fld = null, double nm = 30)
            {
                var f = fld ?? ku; var fe = f.End("25");
                var tw = new Tower(f, "Wichita 5-1") { FieldWind = (-fe.Dx * 5, -fe.Dz * 5) };
                var p0 = fe.At(-fe.Len - nm * NM, nm > 10 ? 8 * NM : NM);
                tw.Tick(Air(p0, 9000, fe.Hdg), none, 0); tw.Phase = Phase.Away;
                r = tw.OnTranscript($"{f.Name} Approach, Wichita 5-1, {call}", Air(p0, 9000, fe.Hdg), none, 10);
                return tw;
            }
            var wr = Rtb("request RTB Kutaisi VFR", out var rr);
            Chk(J(rr).Contains("proceed VFR to initial runway two five") && J(rr).Contains("10 miles prior, contact Kutaisi Tower") && !J(rr).Contains("heading") && !J(rr).Contains("vectors")
                && wr.Phase == Phase.Entering && wr.vec == null && wr.towerDue, "#100 RTB VFR: selbst zum Initial, Tower 10 NM vorher: " + J(rr));
            var at20 = ue.At(-ue.Len - 20 * NM, 4 * NM);
            var n20 = wr.Tick(Air(at20, 4000, ue.Hdg), none, 150).Concat(wr.Tick(Air(at20, 4000, ue.Hdg), none, 160)).ToList();
            var at9 = ue.At(-ue.Len - 8 * NM, 2 * NM);
            var n9 = wr.Tick(Air(at9, 3000, ue.Hdg), none, 260).ToList();
            Chk(!J(n20).Contains("contact") && !J(n20).Contains("heading") && J(n9).Contains("contact Kutaisi Tower now"), "#100 RTB VFR: Erinnerung erst unter 10 NM: " + J(n20) + " // " + J(n9));
            var tc100 = wr.OnTranscript("Kutaisi Tower, Wichita 5-1, 8 miles, inbound for landing", Air(at9, 3000, ue.Hdg), none, 265);
            Chk(J(tc100).Contains("report initial runway two five") && J(tc100).Contains("1600"), "#100 RTB VFR: Tower: report initial: " + J(tc100));
            foreach (var syn in new[] { "VFR recovery", "request recovery", "inbound VFR for landing", "RTB" })
            {
                var ws = Rtb(syn, out var rs);
                Chk(J(rs).Contains("proceed VFR to initial") && ws.vec == null, $"#100 \"{syn}\" = RTB VFR: " + J(rs));
            }
            Rtb("request RTB, request vectors to initial", out var rv100);
            Chk(J(rv100).Contains("heading") && !J(rv100).Contains("proceed VFR"), "#100 mit vectors: Radarführung wie bisher: " + J(rv100));
            // #100: already inside 10 miles: "contact Tower" right away, not "10 miles prior"
            Rtb("request RTB VFR", out var r7, nm: 6);
            Chk(J(r7).Contains("proceed VFR to initial") && J(r7).Contains("Contact Kutaisi Tower") && !J(r7).Contains("10 miles prior"), "#100 RTB VFR innerhalb 10 NM: gleich zum Tower: " + J(r7));
            Rtb("inbound for landing", out var ri100);
            Chk(J(ri100).Contains("heading") && !J(ri100).Contains("proceed VFR"), "#100 inbound ohne VFR/RTB: Radarführung wie bisher: " + J(ri100));
            All = new List<Airfield> { k };
            var wc = Rtb("request RTB VFR", out var rc100, k);
            // #100: with a chart the flight flies to the C R P itself: no heading in the call, none from the tick when it points elsewhere
            var ke = k.End("25");
            var off = wc.Tick(Air(ke.At(-ke.Len - 25 * NM, 8 * NM), 9000, ke.Hdg + 90), none, 120).Concat(wc.Tick(Air(ke.At(-ke.Len - 24 * NM, 9 * NM), 9000, ke.Hdg + 90), none, 180)).ToList();
            Chk(J(rc100).Contains("Enter via") && wc.vec == null && !J(rc100).Contains("vectors") && !J(rc100).Contains("heading") && !J(off).Contains("heading"),
                "#100 RTB VFR mit Platzkarte: selbst zum C R P, ohne Steuerkurs: " + J(rc100) + " // " + J(off));
        }
        finally { All = all0; }
        if (err.Count > 0) throw new Exception("Anflugverfahren: " + string.Join(" / ", err));
    }
}
