namespace DcsTheatreControl;

public partial class Tower
{
    /// PlatzTest (PLATZVERFAHREN-PLAN.md Etappe 3/4, part of --selftest, alone: --platztest): the chart data decides side, altitude, CRPs, initial point, exit text and taxi text
    /// of every charted airfield; the same code for all of them, expected values come from the data (and, for Batumi/Kobuleti, from fixed words).
    public static void PlatzTest(IReadOnlyList<Airfield> all)
    {
        var err = new List<string>();
        void Chk(bool ok, string what) { if (!ok) err.Add(what); }
        var none = Array.Empty<Traffic>();
        string J(IEnumerable<Msg> ms) => string.Join(" / ", ms.Select(m => m.Text));
        int n = 0;
        foreach (var f in all.Where(a => a.Charted))
            foreach (var e in f.Ends.Where(e => f.Entry.ContainsKey(e.Name)))
            {
                var rw = e.Name;
                var wind = (X: -e.Dx * 5, Z: -e.Dz * 5);   // 10 kt headwind on rw
                Telemetry At(double x, double z, double agl, double hdg) => new(f.Elev + agl, agl, 150 * Kt, hdg * Math.PI / 180, x, z, 0, 0, 760);
                double patAgl = f.PatternFt * Ft - f.Elev;
                Tower New(Telemetry at, Phase ph) { var w = new Tower(f, "Enfield 1-1") { FieldWind = wind }; w.Tick(at, none, 0); (w.Phase, w.Runway) = (ph, rw); return w; }
                var ip = e.At(f.InitialNm[rw] * NM, 0);   // initial point of the chart: initial_nm before the threshold

                // K18/K20/K23: every entry CRP of the runway (multi-word names spoken with a space) leads to initial/overhead at the pattern altitude of the chart
                foreach (var (crp, via, wp) in f.Entry[rw])
                {
                    var c = f.Crp[crp];
                    var at = At(c.X, c.Z, patAgl, Bearing(c.X, c.Z, f.X, f.Z));
                    var w = New(at, Phase.Inbound);
                    (w.entry, w.nav, w.navName) = (crp, c, $"C R P {crp}");
                    var r = w.OnTranscript($"{f.StationOf("Approach")}, Enfield 11, C R P {crp.Replace('-', ' ')}", at, none, 2);
                    bool ovh = via == "overhead";
                    var goal = ovh ? (e.CX, e.CZ) : wp ?? ip;   // with knee point (wp) the first point is the knee, then the initial
                    Chk(r.Count == 1 && r[0].Text.Contains(ovh ? "proceed overhead" : $"proceed to initial runway {RwSay(rw)}") && r[0].Text.Contains(Alt(f.PatternFt)) &&
                        w.nav is { } nv && Dist(nv.X, nv.Z, goal.Item1, goal.Item2) < 2, $"{f.Name} {rw} CRP {crp}: {J(r)}");
                    n++;
                }
                // K20: a CRP outside the entry list of the runway (entry-only for the opposite direction, exit-only) is not accepted
                foreach (var crp in f.Crp.Keys.Where(k => !f.Entry[rw].Any(x => x.Crp == k)))
                {
                    var c = f.Crp[crp];
                    var at = At(c.X, c.Z, patAgl, Bearing(c.X, c.Z, f.X, f.Z));
                    var w = New(at, Phase.Inbound);
                    var r = w.OnTranscript($"{f.StationOf("Approach")}, Enfield 11, C R P {crp.Replace('-', ' ')}", at, none, 2);
                    Chk(r.Count == 1 && r[0].Text.Contains($"is not available for runway {RwSay(rw)}") && f.Entry[rw].All(x => !r[0].Text.Contains($"Enter via C R P {crp},")), $"{f.Name} {rw} CRP {crp} nicht im Einflug: {J(r)}");
                    n++;
                }
                // K17/K18: pattern side from the chart on the wrong side, pattern altitude from the chart on the right side
                var wrong = new[] { 1.2 * NM, -1.2 * NM }.Select(l => e.At(-0.5 * NM, l)).First(p => new Tower(f, "x").PatternOffset(p.X, p.Z, rw) < -900);
                var right = new[] { 1.2 * NM, -1.2 * NM }.Select(l => e.At(-0.5 * NM, l)).First(p => new Tower(f, "x").PatternOffset(p.X, p.Z, rw) > 700);
                var ws = New(At(wrong.X, wrong.Z, patAgl, e.Hdg + 180), Phase.Pattern);
                var rs = ws.Tick(At(wrong.X, wrong.Z, patAgl, e.Hdg + 180), none, 100);
                var side = f.SideOf.TryGetValue(rw, out var sd) ? $"pattern is {sd} of the runway, {f.Hand(rw)} pattern runway {RwSay(rw)}." : $"wrong side, {f.Hand(rw)} pattern runway {RwSay(rw)}.";
                Chk(rs.Count == 1 && rs[0].Text.EndsWith(side), $"{f.Name} {rw} Seite: {J(rs)}");
                var wa = New(At(right.X, right.Z, patAgl, e.Hdg + 180), Phase.Pattern);
                var ra = wa.Tick(At(right.X, right.Z, (f.PatternFt + 800) * Ft - f.Elev, e.Hdg + 180), none, 100);
                Chk(ra.Any(m => m.Text.EndsWith($"check altitude, pattern altitude {Alt(f.PatternFt)}.")), $"{f.Name} {rw} Platzrundenhöhe: {J(ra)}");
                // K19/K24: departure text with the standard exit and ARR/DEP maximum; note of the exit in the text
                foreach (var x in f.Exit[rw])
                {
                    var wd = New(At(f.X, f.Z, 0, e.Hdg), Phase.ClearedTakeoff);
                    wd.exitDir = x;
                    var td = wd.TakeoffClearance(At(e.ThrX, e.ThrZ, 0, e.Hdg), none);
                    Chk(td.Contains($"exit via C R P {x}") && td.Contains($"not above {AltNum(f.MaxFt)} until leaving the control zone") &&
                        (!f.ExitNote.TryGetValue((rw, x), out var note) || td.Contains(SayChart(note))), $"{f.Name} {rw} Ausflug {x}: {td}");
                    n++;
                }
                n += 4;
            }

        // Batumi / Kobuleti with fixed words (chart: side, hand, pattern altitude, CRPs with several words, exit note)
        if (all.FirstOrDefault(a => a.Name == "Batumi") is { } bat && all.FirstOrDefault(a => a.Name == "Kobuleti") is { } kob)
        {
            Tower W(Airfield f, string rw, Phase ph) { var e = f.End(rw); var w = new Tower(f, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(new(f.Elev + 500, 500, 150 * Kt, 0, f.X, f.Z, 0, 0, 760), none, 0); (w.Phase, w.Runway) = (ph, rw); return w; }
            Telemetry At(Airfield f, double x, double z, double agl, double hdg) => new(f.Elev + agl, agl, 150 * Kt, hdg * Math.PI / 180, x, z, 0, 0, 760);
            foreach (var (f, rw, say, side, hand, ft) in new[] { (bat, "13", "one three", "southwest", "right", 1600), (bat, "31", "three one", "southwest", "left", 1600), (kob, "07", "zero seven", "south", "right", 1500), (kob, "25", "two five", "south", "left", 1500) })
            {
                var e = f.End(rw);
                var p = new[] { 1.2 * NM, -1.2 * NM }.Select(l => e.At(-0.5 * NM, l)).First(q => new Tower(f, "x").PatternOffset(q.X, q.Z, rw) < -900);
                var at = At(f, p.X, p.Z, ft * Ft - f.Elev, e.Hdg + 180);
                var r = W(f, rw, Phase.Pattern).Tick(at, none, 100);
                Chk(r.Count == 1 && r[0].Text.EndsWith($"pattern is {side} of the runway, {hand} hand pattern runway {say}."), $"{f.Name} {rw} Seite: {J(r)}");
                var q2 = new[] { 1.2 * NM, -1.2 * NM }.Select(l => e.At(-0.5 * NM, l)).First(q => new Tower(f, "x").PatternOffset(q.X, q.Z, rw) > 700);
                var wa = W(f, rw, Phase.Pattern);
                var ra = wa.Tick(At(f, q2.X, q2.Z, (ft + 800) * Ft - f.Elev, e.Hdg + 180), none, 100);
                Chk(ra.Any(m => m.Text.EndsWith($"check altitude, pattern altitude {ft} feet.")), $"{f.Name} {rw} Höhe: {J(ra)}");
                n += 2;
            }
            var wk = W(kob, "07", Phase.Inbound);
            var ck = kob.Crp["black sea"];
            var ak = At(kob, ck.X, ck.Z, 1500 * Ft - kob.Elev, 100);
            (wk.entry, wk.nav, wk.navName) = ("black sea", ck, "C R P black sea");
            var rk = wk.OnTranscript("Kobuleti Approach, Enfield 11, C R P black sea", ak, none, 2);
            var wn = W(kob, "07", Phase.Inbound);
            var rn = wn.OnTranscript("Kobuleti Approach, Enfield 11, C R P north east", ak, none, 2);
            var wb = W(bat, "13", Phase.Away);
            wb.exitDir = "north";
            var tb = wb.TakeoffClearance(At(bat, bat.X, bat.Z, 0, 130), none);
            Chk(rk.Count == 1 && rk[0].Text.Contains("proceed to initial runway zero seven, 1500 feet") && wk.entry == "black sea", "Kobuleti black sea: " + J(rk));
            Chk(rn.Count == 1 && rn[0].Text.Contains("C R P north-east is not available for runway zero seven. Enter via C R P ") && !rn[0].Text.Contains("Enter via C R P north-east"), "Kobuleti north east (nur Ausflug): " + J(rn));
            Chk(tb.Contains("after departure exit via C R P north, then three five four to the C R P, not above 3000 until leaving the control zone"), "Batumi 13 Ausflug north: " + tb);
            n += 3;
        }

        // K20: exit_only CRP is never offered or accepted as entry (Kutaisi with east as exit-only)
        {
            var k = Airfield.Kutaisi();
            k.ExitOnly.Add("east");
            k.Entry["25"] = k.Entry["25"].Where(x => x.Crp != "east").ToList();
            var c = k.Crp["east"];
            var at = new Telemetry(k.Elev + 1000, 1000, 150 * Kt, 270 * Math.PI / 180, c.X, c.Z, 0, 0, 760);
            var w = new Tower(k, "Enfield 1-1");
            w.Tick(at, none, 0);
            (w.Phase, w.Runway) = (Phase.Inbound, "25");
            var r = w.OnTranscript("Kutaisi Approach, Enfield 11, C R P east", at, none, 2);
            Chk(r.Count == 1 && r[0].Text.Contains("C R P east is not available for runway two five") && !r[0].Text.Contains("Enter via C R P east"), "exit_only: " + J(r));
            Chk(w.AssignEntry(at, "25", "east") != "east" && w.AssignEntry(at, "25", null) != "east", "exit_only AssignEntry");
            n += 2;
        }

        // K21: knee point (wp) first, then initial
        {
            var k = Airfield.Kutaisi();
            var e = k.End("25");
            var ip = e.At(k.InitialNm["25"] * NM, 0);
            var crp = k.Crp["south"];
            var wp = (X: (ip.X + crp.X) / 2, Z: (ip.Z + crp.Z) / 2);
            k.Entry["25"] = k.Entry["25"].Select(x => x.Crp == "south" ? (x.Crp, x.Via, (ValueTuple<double, double>?)wp) : x).ToList();
            Telemetry At(double x, double z, double hdg = 0) => new(k.Elev + k.PatternFt * Ft, k.PatternFt * Ft, 150 * Kt, hdg * Math.PI / 180, x, z, 0, 0, 760);
            var w = new Tower(k, "Enfield 1-1");
            w.Tick(At(crp.X, crp.Z), none, 0);
            (w.Phase, w.Runway, w.entry, w.nav, w.navName) = (Phase.Inbound, "25", "south", crp, "C R P south");
            var r1 = w.OnTranscript("Kutaisi Approach, Enfield 11, C R P south", At(crp.X, crp.Z), none, 2);
            bool first = w.navName == "the turning point" && w.nav is { } n1 && Dist(n1.X, n1.Z, wp.X, wp.Z) < 2 && r1.Count == 1 && r1[0].Text.Contains("proceed to initial runway two five via the turning point");
            var r2 = new List<Msg>();
            double hd = Bearing(crp.X, crp.Z, wp.X, wp.Z), len = Dist(crp.X, crp.Z, wp.X, wp.Z);
            for (double s = 5; s * 77 < len; s += 5) r2.AddRange(w.Tick(At(crp.X + s * 77 * Math.Cos(hd * Math.PI / 180), crp.Z + s * 77 * Math.Sin(hd * Math.PI / 180), hd), none, 2 + s));
            Chk(first && w.navName == "initial" && w.nav is { } n2 && Dist(n2.X, n2.Z, ip.X, ip.Z) < 2 && r2.Count(m => m.Text.Contains(" to initial.")) == 1, $"Knickpunkt ({w.Phase}, {w.navName}): " + J(r1) + " / " + J(r2));
            n += 2;
        }

        // K22: handover to the Tower about 2 minutes before the C R P; the point is reported to the Tower, who leads on without "contact Tower"
        {
            var k = Airfield.Kutaisi();
            var c = k.Crp["north"];
            Telemetry At(double x, double z) => new(k.Elev + k.PatternFt * Ft, k.PatternFt * Ft, 150 * Kt, 180 * Math.PI / 180, x, z, 0, 0, 760);
            var w = new Tower(k, "Enfield 1-1");
            w.Tick(At(c.X + 10 * NM, c.Z), none, 0);
            (w.Phase, w.Runway, w.entry, w.nav, w.navName) = (Phase.Inbound, "25", "north", c, "C R P north");
            var msgs = new List<Msg>();
            double x = c.X + 4 * NM, s = 1;
            for (; s < 400 && w.Phase == Phase.Inbound; s += 5, x -= 77) msgs.AddRange(w.Tick(At(x, c.Z), none, s));
            double dH = (x - c.X) / NM;
            var ho = msgs.FirstOrDefault(m => m.Role == "Approach");
            var r1 = w.OnTranscript("Kutaisi Tower, Enfield 11, inbound", At(x, c.Z), none, s);
            for (s += 5, x -= 77; x > c.X + 0.2 * NM; s += 5, x -= 77) msgs.AddRange(w.Tick(At(x, c.Z), none, s));   // on to the point
            var r2 = w.OnTranscript("Kutaisi Tower, Enfield 11, C R P north", At(x, c.Z), none, s);
            Chk(ho != null && ho.Text.StartsWith("Enfield one one, contact Kutaisi Tower ") && ho.Text.EndsWith("report C R P north.") && dH is > 1.5 and < 3.5 &&
                r1.Count == 1 && r1[0].Role == "Tower" && r1[0].Text.EndsWith("report C R P north.") && r2.Count == 1 && r2[0].Role == "Tower" && r2[0].Text.StartsWith("Enfield one one, proceed overhead") && !r2[0].Text.Contains("contact"),
                $"Übergabe vor dem CRP ({dH:0.0} NM, {w.Phase}): " + ho?.Text + " / " + J(r1) + " / " + J(r2));
            n += 3;
        }

        // #49 (Log Nellis): the handover comes about one minute before the point (K22 was 2 minutes); "pushing Tower" acknowledges it, no "contact Tower now" afterwards,
        // also not while the point is still ahead; without any acknowledgement the reminder only comes at the point
        {
            var k = Airfield.Kutaisi();
            var c = k.Crp["north"];
            Telemetry At(double x) => new(k.Elev + k.PatternFt * Ft, k.PatternFt * Ft, 150 * Kt, 180 * Math.PI / 180, x, c.Z, 0, 0, 760);
            Tower Handed(out double x, out double s)
            {
                var w = new Tower(k, "Enfield 1-1");
                w.Tick(At(c.X + 10 * NM), none, 0);
                (w.Phase, w.Runway, w.entry, w.nav, w.navName) = (Phase.Inbound, "25", "north", c, "C R P north");
                (x, s) = (c.X + 4 * NM, 1);
                for (; s < 400 && w.Phase == Phase.Inbound; s += 5, x -= 77) w.Tick(At(x), none, s);
                return w;
            }
            bool Nag(IEnumerable<Msg> m) => m.Any(g => g.Text.Contains("contact Kutaisi Tower now"));
            var wa = Handed(out var xa, out var sa);
            var ack = wa.OnTranscript("Enfield 11, pushing Tower", At(xa), none, sa + 2);
            var nagAck = Nag(wa.Tick(At(xa), none, sa + 70));
            var wb = Handed(out var xb, out var sb);
            var nagFar = Nag(wb.Tick(At(xb), none, sb + 70));
            var nagAt = Nag(wb.Tick(At(c.X + 0.5 * NM), none, sb + 75));
            Chk(ack.Count == 0 && !nagAck && !nagFar && nagAt, $"#49 Übergabe: pushing Tower still, keine Erinnerung vor dem Punkt ({nagAck}/{nagFar}), am Punkt ohne Meldung ({nagAt}): " + J(ack));
            n += 3;
        }

        // Forum (Lt_Jaeger, Nellis MINTT): charts.jsonc route on request ("Mint" = MINTT), fixes with altitudes, points in capitals said by name, silently on from fix to fix,
        // handover before the last point as at a C R P, the point reported to the Tower; a fix report goes on to the next point
        {
            var k = Airfield.Kutaisi();
            var c = k.Crp["north"];
            (double X, double Z) P(double nm) => (c.X + nm * NM, c.Z);
            k.Crp["CRAIG"] = c;
            k.Entry["25"].Insert(0, ("CRAIG", "overhead", null));
            k.Routes["MINTT#1"] = new("MINTT", new[] { "07" }, "CRAIG", new[] { ("YANKEE", P(20).X, P(20).Z, 0.0, "", 0.0) });   // variant for the other runway listed first: 25 in use takes the 25 one
            k.Routes["MINTT"] = new("MINTT", new[] { "25" }, "CRAIG", new[] { ("MINTT", P(25).X, P(25).Z, 15000.0, "at or above", 0.0), ("GASS_PEAK", P(12).X, P(12).Z, 9000.0, "at or above", 0.0) });
            var e25 = k.Ends.First(e => e.Name == "25");
            Telemetry At(double x) => new(k.Elev + 1000, 1000, 150 * Kt, Math.PI, x, c.Z, 0, 0, 760);
            Tower Fly(double x) { var w = new Tower(k, "Enfield 1-1") { FieldWind = (-e25.Dx * 5, -e25.Dz * 5) }; w.Tick(At(x), none, 0); w.Runway = "25"; return w; }
            double x = c.X + 30 * NM, s = 2;
            var w = Fly(x);
            var r1 = w.OnTranscript("Kutaisi Approach, Enfield 11, inbound via mint", At(x), none, s);
            bool clr = r1.Count == 1 && r1[0].Role == "Approach" && r1[0].Text.Contains("cleared Mintt recovery runway two five, proceed direct Mintt") &&
                       r1[0].Text.Contains("cross Mintt at or above 15000, Gass Peak at or above 9000, report Craig.") && w.navName == "Mintt";
            var (seen, msgs) = (new List<string> { w.navName }, new List<Msg>());
            for (; w.Phase == Phase.Inbound && x > c.X; x -= 385) { msgs.AddRange(w.Tick(At(x), none, s += 5)); if (seen[^1] != w.navName) seen.Add(w.navName); }
            var ho = msgs.FirstOrDefault(m => m.Role == "Approach");
            for (; x > c.X + 0.3 * NM; x -= 385) msgs.AddRange(w.Tick(At(x), none, s += 5));
            var r2 = w.OnTranscript("Kutaisi Tower, Enfield 11, Craig", At(x), none, s += 2);
            var wf = Fly(c.X + 14 * NM);
            wf.OnTranscript("Kutaisi Approach, Enfield 11, request mintt recovery", At(c.X + 14 * NM), none, 2);
            var r3 = wf.OnTranscript("Kutaisi Approach, Enfield 11, gass peak", At(c.X + 12 * NM), none, 20);
            Chk(clr && string.Join(",", seen) == "Mintt,Gass Peak,Craig" && ho != null && ho.Text.Contains("contact Kutaisi Tower") && ho.Text.EndsWith("report Craig.") &&
                r2.Count == 1 && r2[0].Role == "Tower" && r2[0].Text.StartsWith("Enfield one one, proceed overhead") &&
                r3.Count == 1 && r3[0].Text == "Enfield one one, roger, report Craig." && wf.navName == "Craig" && Airfield.Say("north") == "C R P north",
                $"Route MINTT ({string.Join(",", seen)}, {w.Phase}): " + J(r1) + " / " + ho?.Text + " / " + J(r2) + " / " + J(r3) + $" ({wf.navName})");
            {   // #36: next fix with a 90 degree turn at 450 kt: the heading to it is spoken before the current fix, not miles behind it
                k.Routes["MINTT"] = new("MINTT", new[] { "25" }, "CRAIG", new[] { ("MINTT", P(25).X, P(25).Z, 15000.0, "at or above", 0.0), ("GASS_PEAK", P(10).X, c.Z + 15 * NM, 9000.0, "at or above", 0.0) });   // 45 degree turn at MINTT
                var wt = Fly(c.X + 40 * NM);
                wt.OnTranscript("Kutaisi Approach, Enfield 11, inbound via mint", At(c.X + 40 * NM), none, 2);
                double tx = c.X + 40 * NM, ts = 2, said = double.NaN;
                for (; tx > c.X + 20 * NM && double.IsNaN(said); tx -= 450 * Kt * 5)
                    if (wt.Tick(new(k.Elev + 1000, 1000, 450 * Kt, Math.PI, tx, c.Z, 0, 0, 760), none, ts += 5).Any(m => m.Text.Contains("Gass Peak"))) said = tx - P(25).X;
                Chk(said > 0, $"Route #36: Kurs zum naechsten Fix vor dem Fix bei 450 kt ({said / NM:0.0} NM davor)");
            }
            // #28 (log): Whisper writes "strike" for the route STRYK; "striker" and other words stay different
            bool Snd(string said, string name) => System.Text.RegularExpressions.Regex.IsMatch(Sq(said), $@"\b{Sq(Rx(name))}\b");
            Chk(Snd("inbound request arco", "ARCOE") && Snd("request strike recovery", "STRYK") &&Snd("request stryk 21 recovery", "STRYK") && Snd("inbound via mint", "MINTT") && Snd("gass peak", "GASS_PEAK") && Snd("sin city", "SIN_CITY")
                && !Snd("request striker recovery", "STRYK") && !Snd("request straight in", "STRYK") && !Snd("request minute", "MINTT"), "Route nach Klang: strike = STRYK");
            {   // #23 (LtJaeger): "say": other spoken names of a route ("ECHO" for ARCOE)
                var ka = w.F.Routes.Values.First();
                w.F.Routes["ARCOE"] = ka with { Name = "ARCOE", Say = new[] { "ECHO" } };
                var (ae, an, unk) = (w.RouteOf("request echo recovery")?.Name, w.RouteOf("request arcoe recovery")?.Name, w.UnknownProc("request echo recovery"));
                w.F.Routes.Remove("ARCOE");
                Chk(ae == "ARCOE" && an == "ARCOE" && unk == null, $"Route-Zweitname (say): {ae} / {an} / {unk}");
            }
            n++;
            n += 5;
        }

        // #97 (LtJaeger diag 2026-12-23, Nellis STRYK recovery): the last fix is the reporting point itself. "Apex" at 519 kt 3.9 NM before it got "roger, report Apex", one second later "contact Tower, report Apex",
        // the next "Apex" on the Approach frequency was answered on the Tower frequency, and "Tower, Apex" got "say again" three times
        {
            var k = Airfield.Kutaisi();
            var c = k.Crp["north"];
            k.Crp["APEX"] = c;
            k.Entry["25"].Insert(0, ("APEX", "overhead", null));
            k.Routes["STRYK"] = new("STRYK", new[] { "25" }, "APEX", new[] { ("STRYK", c.X + 25 * NM, c.Z, 9500.0, "at or above", 0.0), ("APEX", c.X, c.Z, 4500.0, "at or above", 0.0) });
            var e25 = k.Ends.First(e => e.Name == "25");
            Telemetry At(double nm, double kt = 519) => new(k.Elev + 1500, 1500, kt * Kt, Math.PI, c.X + nm * NM, c.Z, 0, 0, 760);
            const double app = 385.4, twr = 327.0;
            (k.Own["Ground"], k.Own["Tower"], k.Own["Approach"], k.Own["Departure"]) = (new[] { 275.8 }, new[] { twr }, new[] { app }, new[] { app });
            // recovery requested at 30 NM, then flown inbound down to the given distance; every spoken line with its distance
            (Tower W, double S, List<(double Nm, Msg M)> Said) Rec(double to, double kt = 519)
            {
                var w = new Tower(k, "Enfield 1-1") { FieldWind = (-e25.Dx * 5, -e25.Dz * 5) };
                w.Tick(At(30, kt), none, 0); w.Runway = "25"; w.CallFreq = app;
                w.OnTranscript("Kutaisi Approach, Enfield 11, request strike recovery", At(30, kt), none, 2);
                var said = new List<(double, Msg)>();
                double s = 2, x = 30;
                while (x > to) { x -= kt / 3600; said.AddRange(w.Tick(At(x, kt), none, ++s).Select(m => (x, m))); }
                return (w, s, said);
            }
            var (w1, s1, a1) = Rec(7);
            var ho = a1.FirstOrDefault(m => m.M.Text.Contains("contact Kutaisi Tower"));
            Chk(ho.M?.Role == "Approach" && ho.M.Text.EndsWith("report Apex.") && ho.Nm is > 8 and < 9 && w1.Phase == Phase.Entering,
                $"#97 letzter Punkt der Strecke = Meldepunkt: Übergabe an den Tower eine Minute vorher wie sonst ({ho.Nm:0.0} NM): " + J(a1.Select(m => m.M)));
            // reported at 3.9 NM (27 s at 519 kt) still on the Approach frequency: Approach answers, no heading from the Tower he cannot hear yet
            (w1, s1, _) = Rec(3.9);
            var r1 = w1.OnTranscript("Enfield 11, Apex", At(3.9), none, ++s1);
            var t1 = w1.Tick(At(3.7), none, ++s1); t1.AddRange(w1.Tick(At(3.5), none, s1 += 2));
            var r2 = w1.OnTranscript("Enfield 11, Apex", At(2.8), none, s1 += 5);
            w1.CallFreq = twr;
            var r3 = w1.OnTranscript("Kutaisi Tower, Enfield 11, Apex", At(1), none, s1 += 13);
            Chk(r1.Count == 1 && r1[0].Role == "Approach" && r1[0].Text.Contains("proceed overhead") && r1[0].Text.Contains("contact Kutaisi Tower") && r1[0].Text.EndsWith("report overhead.") && t1.Count == 0,
                "#97 Punkt bei 519 kt 3,9 NM vorher auf der alten Frequenz gemeldet: Approach antwortet, kein Steuerkurs vom Tower: " + J(r1) + " / " + J(t1));
            Chk(r2.Count == 1 && r2[0].Role == "Approach" && r2[0].Text.Contains("contact Kutaisi Tower"), "#97 noch einmal auf der alten Frequenz: " + J(r2));
            Chk(r3.Count == 1 && r3[0].Role == "Tower" && r3[0].Text.Contains("QNH") && r3[0].Text.EndsWith("report overhead."), "#97 erster Ruf beim Tower mit dem schon gemeldeten Punkt: " + J(r3));
            // first call to the Tower with the point already behind him: not "report Apex" again
            var (w3, s3, _) = Rec(-2); w3.CallFreq = twr;
            var r5 = w3.OnTranscript("Kutaisi Tower, Enfield 11, with you", At(-2), none, ++s3);
            Chk(r5.Count == 1 && r5[0].Role == "Tower" && r5[0].Text.Contains("proceed overhead") && !r5[0].Text.Contains("Apex"), "#97 Punkt liegt beim ersten Ruf schon hinter ihm: nicht noch einmal melden: " + J(r5));
            // slow and far away: the report does not count, the answer to a fix stays; the fix before it is still understood after the lead has moved on
            var (w4, s4, _) = Rec(5, 150);
            var r6 = w4.OnTranscript("Enfield 11, Apex", At(5, 150), none, ++s4);
            var r8 = w4.OnTranscript("Enfield 11, stryk", At(5, 150), none, s4 += 30);
            Chk(r6.Count == 1 && r6[0].Text == "Enfield one one, roger, report Apex." && w4.Phase == Phase.Inbound && !r8.Any(m => m.Text.Contains("say again")), "#97 5 NM vorher bei 150 kt zählt nicht: " + J(r6) + " / " + J(r8));

            // own missed approach: no "go around, no landing clearance" and no deviation one second later
            var (e, w5) = (k.End("25"), new Tower(k, "Enfield 1-1") { FieldWind = (-e25.Dx * 5, -e25.Dz * 5) });
            Telemetry Fin(double nm, double agl) { var p = e.At(nm * NM, 0); return new(k.Elev + agl, agl, 160 * Kt, e.Hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760); }
            w5.Tick(Fin(2, 200), none, 0); (w5.Runway, w5.Phase, w5.landCall) = ("25", Phase.ClearedLand, true);
            var r7 = w5.OnTranscript("Enfield 11, missed approach", Fin(0.75, 80), none, 30);
            var t7 = Enumerable.Range(1, 8).SelectMany(i => w5.Tick(Fin(0.75 - i * 0.05, 80 + i), none, 30 + i)).ToList();
            Chk(r7.Count == 1 && r7[0].Text.Contains("roger") && r7[0].Text.Contains("climb and maintain") && t7.Count == 0, "#97 selbst durchgestartet: keine zweite Anweisung, kein Verstoß: " + J(r7) + " / " + J(t7));

            Chk(Normalize("Clear the line, Lobo 1-2") == Normalize("cleared to land, Lobo 1-2") && Normalize("Fyter wire, Foxtrot") == Normalize("taxi via Foxtrot") && !Normalize("clear the line up area").Contains("land"),
                "#97 Whisper: clear the line = cleared to land, Fyter wire = taxi via");
            n += 7;
        }

        // Forum: charts.jsonc departure on request ("ready for departure, Tiki departure"): takeoff clearance with the fixes and altitudes, silently from fix to fix,
        // after the last fix own navigation; a departure for another runway is refused
        {
            var k = Airfield.Kutaisi();
            var e = k.End("25");
            var (pa, pb) = (e.At(-e.Len - 6 * NM, 0), e.At(-e.Len - 10 * NM, 4 * NM));
            k.Departures["TIKI#1"] = new("TIKI", new[] { "07" }, "", new[] { ("YANKEE", pb.X, pb.Z, 0.0, "", 0.0) });   // variant for the other runway listed first: 25 in use takes the 25 one
            k.Departures["TIKI"] = new("TIKI", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 3000.0, "at or below", 0.0), ("BRAVO", pb.X, pb.Z, 6000.0, "at or above", 0.0) });
            k.Departures["ZULU"] = new("ZULU", new[] { "07" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) });
            var hp = e.At(150, 100);
            Telemetry G0() => new(k.Elev, 0, 0, e.Hdg * Math.PI / 180, hp.X, hp.Z, 0, 0, 760);
            Telemetry Air((double X, double Z) p, double hdg) => new(k.Elev + 500, 500, 150 * Kt, hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
            Tower Hold() { var w = new Tower(k, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(G0(), none, 0); (w.Phase, w.Runway, w.home) = (Phase.TaxiOut, "25", k.Ramps[0]); return w; }
            var rz = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, zulu departure", G0(), none, 10);
            var w = Hold(); w.Squawk = "4321";
            var r1 = w.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, tiki departure", G0(), none, 10);
            bool clr = r1.Any(m => m.Text.Contains("after departure Tiki departure, proceed direct Alpha, cross Alpha at or below 3000, Bravo at or above 6000, then own navigation")) && w.navName == "Alpha";
            var seen = new List<string> { w.navName };
            double s = 12;
            var (start, msgs, ci) = (e.At(-e.Len, 0), new List<Msg>(), new List<Msg>());
            foreach (var (from, to) in new[] { (start, pa), (pa, pb) })
            {
                double len = Dist(from.X, from.Z, to.X, to.Z), hd = Bearing(from.X, from.Z, to.X, to.Z);
                for (double q = 0; q <= len && w.nav != null; q += 385)
                {
                    var at = Air((from.X + (to.X - from.X) * q / len, from.Z + (to.Z - from.Z) * q / len), hd);
                    msgs.AddRange(w.Tick(at, none, s += 5));
                    if (ci.Count == 0 && msgs.Any(m => m.Text.Contains("contact Kutaisi Approach"))) ci = w.OnTranscript("Kutaisi Approach, Enfield 11, airborne", at, none, s += 2);
                    if (w.nav != null && seen[^1] != w.navName) seen.Add(w.navName);
                }
            }
            Chk(rz.Count == 1 && rz[0].Text.Contains("negative, Zulu departure is for runway zero seven") && clr && ci.Any(m => m.Text.Contains("Continue Tiki departure")) &&
                string.Join(",", seen) == "Alpha,Bravo" && w.nav == null && w.depRoute == null,
                $"Abflug TIKI ({string.Join(",", seen)}, {w.Phase}, nav {w.nav != null}, dep {w.depRoute != null}, at {w.depAt}): " + J(rz) + " / " + J(r1) + " / " + J(ci) + " // " + J(msgs));
            {   // #49/#36 (log Nellis: heading to the next departure fix came 30 s after the fix at 400 kt): since #57 a chart departure gets no such call (only 4 NM off the route), the arrival route keeps it
                var wd = Hold();
                wd.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, tiki departure", G0(), none, 10);
                double dsay = double.NaN, ds = 20; var dall = new List<Msg>();
                var dfrom = e.At(-e.Len, 0);
                double dlen = Dist(dfrom.X, dfrom.Z, pa.X, pa.Z), dhd = Bearing(dfrom.X, dfrom.Z, pa.X, pa.Z);
                var a0 = Air(dfrom, dhd);   // takeoff, handover to Departure, check-in; then 450 kt along the route
                wd.Tick(a0, none, 15);
                wd.OnTranscript("Kutaisi Approach, Enfield 11, airborne", a0, none, 17);
                for (double q = 1000; q <= dlen + 3000 && double.IsNaN(dsay); q += 450 * Kt * 5)
                {
                    var at = new Telemetry(k.Elev + 3000, 3000, 450 * Kt, dhd * Math.PI / 180, dfrom.X + (pa.X - dfrom.X) * q / dlen, dfrom.Z + (pa.Z - dfrom.Z) * q / dlen, 0, 0, 760);
                    var dm = wd.Tick(at, none, ds += 5).ToList();
                    dall.AddRange(dm);
                    if (dm.Any(m => m.Text.Contains("Bravo"))) dsay = dlen - q;
                }
                Chk(double.IsNaN(dsay), $"Departure #57 (vorher #49: Kurs zum naechsten Fix nach jedem Fix): auf der Route bei 450 kt keine Kursansage ({dsay / NM:0.0} NM davor, {wd.navName}, {wd.Phase}): " + J(dall));
            }
            // #23 (log 12.11.): a departure asked for by name that the chart does not have is said so; known names, CRPs and ordinary wordings are not
            var ru = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, departure via Dream", G0(), none, 10);
            var hu = Hold();
            Chk(ru.Count == 1 && ru[0].Text.Contains("cleared for takeoff") && ru[0].Text.EndsWith(" Unable Dream departure, not on file.")
                && hu.UnknownProc("request dream recovery") == "Dream recovery" && hu.UnknownProc("request taxi and departure via dream") == "Dream departure"
                && new[] { "ready for departure tiki departure", "request tiki departure", "request taxi for departure", "request immediate departure", "ready for departure",
                           "departure via " + k.Exit["25"][0].ToLowerInvariant(), "request ifr departure", "inbound via the initial" }.All(x => hu.UnknownProc(x) == null)
                && new Tower("Enfield 1-1").UnknownProc("departure via dream") == null,
                "#23 unbekannte Departure angesagt: " + J(ru));
            // #40 (log Nellis 14:40/14:43: "request clearance, dream" / "request clearance to fitter" got the plain runway-heading clearance): the departure named in the clearance request is cleared and kept for takeoff
            k.Departures["FYTTR"] = new("FYTTR", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) });
            var (wc, wf) = (Hold(), Hold());
            var (rc, rf) = (wc.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, tiki departure", G0(), none, 10), wf.OnTranscript("Kutaisi Ground, Enfield 11 with kilo, request clearance to fitter.", G0(), none, 10));
            Chk(rc.Any(m => m.Text.Contains("cleared to Bravo via the Tiki departure, climb and maintain") && !m.Text.Contains("radar vectors") && !m.Text.Contains("airport")) && wc.depRoute?.Name == "TIKI"
                && rf.Any(m => m.Text.Contains("cleared to Alpha via the Fyttr departure, climb and maintain")) && wf.depRoute?.Name == "FYTTR"
                && Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, zulu departure", G0(), none, 10).Any(m => m.Text.Contains("Zulu departure is for runway zero seven")),
                "#40 Clearance mit Departure: " + J(rc) + " / " + J(rf));
            {   // forum Lt_Jaeger 2026-12-01: same departure name, "ifr": false/true variants (IFR one listed first); clearance request = IFR variant, VFR taxi = VFR variant, no key = both, only-variant excluded = fallback
                k.Departures["ROMEO#1"] = new("ROMEO", new[] { "25" }, "", new[] { ("BRAVO", pb.X, pb.Z, 0.0, "", 0.0) }, null, true);
                k.Departures["ROMEO"] = new("ROMEO", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) }, null, false);
                k.Departures["SOLO"] = new("SOLO", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) }, null, true);
                var (vt, ic, it) = (Hold(), Hold(), Hold());
                vt.OnTranscript("Kutaisi Ground, Enfield 11, request taxi, romeo departure", G0(), none, 10);
                ic.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, romeo departure", G0(), none, 10);
                it.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, romeo departure", G0(), none, 10);
                it.OnTranscript("Kutaisi Ground, Enfield 11, request taxi, romeo departure", G0(), none, 30);
                var vs = Hold(); vs.OnTranscript("Kutaisi Ground, Enfield 11, request taxi, solo departure", G0(), none, 10);
                Chk(vt.depRoute?.Pts[0].Fix == "ALPHA" && ic.depRoute?.Pts[0].Fix == "BRAVO" && it.depRoute?.Pts[0].Fix == "BRAVO" && wf.depRoute?.Name == "FYTTR" && vs.depRoute?.Name == "SOLO",
                    $"Lt_Jaeger ifr-Variante: {vt.depRoute?.Pts[0].Fix} / {ic.depRoute?.Pts[0].Fix} / {it.depRoute?.Pts[0].Fix} / {vs.depRoute?.Name}");
                k.Departures.Remove("ROMEO"); k.Departures.Remove("ROMEO#1"); k.Departures.Remove("SOLO");
            }
            // #54 (log Nellis: "ready for departure, Dream departure" -> "negative, no departure via Dream"): DREAM is a CRP and a departure; the departure name is no exit direction.
            // A real non-exit CRP without such a departure is still refused (K20)
            k.Crp["FYTTR"] = k.Crp["north"]; k.Crp["XRAY"] = k.Crp["north"];
            var r54 = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, fyttr departure", G0(), none, 10);
            var t54 = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request taxi, fyttr departure", G0(), none, 10);
            var x54 = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure via xray", G0(), none, 10);
            k.Crp.Remove("FYTTR"); k.Crp.Remove("XRAY");
            Chk(!r54.Any(m => m.Text.Contains("no departure via")) && r54.Any(m => m.Text.Contains("cleared for takeoff")) && !t54.Any(m => m.Text.Contains("no departure via"))
                && x54.Any(m => m.Text.Contains("negative, no departure via")),
                "#54 Departure-Name gleich CRP: " + J(r54) + " / " + J(t54) + " / " + J(x54));
            // #31 (log Nellis, "request clearance to Dream" -> "cleared to North Las Vegas airport"): departure without a named airfield: the limit is its last fix, no airfield, no radar vectors;
            // with a named airfield the wording stays
            var allSv = Tower.All;
            Tower.All = new[] { k, Airfield.FromDcs("Batumi", 90000, 90000, 10, new[] { ("13", -131 * Math.PI / 180, 100.0, 50.0, 2400.0) }) };
            var rn = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance to Batumi, tiki departure", G0(), none, 10);
            Tower.All = allSv;
            Chk(rn.Any(m => m.Text.Contains("cleared to Batumi airport via radar vectors, after departure fly the Tiki departure")),
                "#31: Clearance mit Flugplatz und Departure: " + J(rn));
            // #61: a range as clearance limit (full name, without departure, call-sign form), no "airport"
            var rgSv = Ops.Ranges;
            Ops.Ranges = new() { new("Three Lakes Range", k.X + 20 * 1852, k.Z, 2500, 0), new("R-62A Dogbone Range", -20000, 20000, 2500, 0) };   // Three Lakes 20 NM from the field: no far cruise level
            var rr1 = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance to Three Lakes Range, tiki departure", G0(), none, 10);
            var rr2 = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request IFR clearance to Three Lakes Range", G0(), none, 10);
            var rr3 = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance to Dogbone Range", G0(), none, 10);
            Ops.Ranges = rgSv;
            Chk(rr1.Any(m => m.Text.Contains("cleared to Three Lakes Range via the Tiki departure") && !m.Text.Contains("airport"))
                && rr2.Any(m => m.Text.Contains("cleared to Three Lakes Range via radar vectors") && !m.Text.Contains("airport") && !m.Text.Contains("expect 14000") && !m.Text.Contains("expect 15000"))
                && rr3.Any(m => m.Text.Contains("cleared to R-62A Dogbone Range via radar vectors")),
                "#61: Clearance zu einer Range: " + J(rr1) + " / " + J(rr2) + " / " + J(rr3));
            // #73 (log Nellis: "request clearance, three lakes range via Fyter" -> "unable clearance to Tonopah Test Range"): "range" alone is no name match of a hostile airfield; "Tonopah" still is
            var (rgSv2, allSv2, sdSv) = (Ops.Ranges, Tower.All, k.Side);
            var ton = Airfield.FromDcs("Tonopah Test Range", k.X + 60 * 1852, k.Z, 20, new[] { ("13", 0.0, k.X + 60 * 1852, k.Z, 2500.0) }); ton.Side = 1;
            (k.Side, Tower.All, Ops.Ranges) = (2, new[] { k, ton }, new() { new("Three Lakes Range", k.X + 20 * 1852, k.Z, 2500, 0) });
            Tower Blue() { var w = Hold(); w.Side = 2; return w; }
            var r73 = Blue().OnTranscript("Kutaisi Ground, Enfield 11, request clearance to Three Lakes Range, tiki departure", G0(), none, 10);
            var h73 = Blue().OnTranscript("Kutaisi Ground, Enfield 11, request clearance to Tonopah, tiki departure", G0(), none, 10);
            {   // #97 (Lt_Jaeger diag 20261221-1526): the frequency prefix with the own station name ("Nellis Ground: Taxi via Foxtrot Alpha, hold short 03, Trident 5-1") is no call-up:
                // the taxi readback stays silent instead of repeating the whole taxi clearance
                var pk = new Telemetry(k.Elev, 0, 0, 0, -284246.6, 683966.5, 0, 0, 760);
                var tx = new Tower(k, "Trident 5-1"); tx.Tick(pk, none, 0);
                var a97 = tx.OnTranscript("Kutaisi Ground, Trident 5-1, request taxi", pk, none, 1);
                var b97 = tx.OnTranscript("Kutaisi Ground: Taxi via November Delta, Hold short 25, Trident 5-1.", pk, none, 30);
                var c97 = tx.OnTranscript("Kutaisi Ground: Kutaisi Ground, Trident 5-1, request taxi", pk, none, 60);
                Chk(a97.Count == 1 && b97.Count == 0 && c97.Count == 1 && tx.Phase == Phase.TaxiOut, "#97 Taxi-Rücklesung mit \"Kutaisi Ground:\" davor still, Anruf bleibt Anruf: " + J(b97) + " / " + J(c97));
            }
            var l97 = Blue().OnTranscript("Kutaisi Ground, Enfield 11. Request clearance, three legs range via tiki", G0(), none, 10);   // #97 (LtJaeger diag 20261221-1147): "lakes" heard as "legs"
            var n97 = Normalize("Request clearance, Three Lakes Range, Wirefighter.");
            (k.Side, Tower.All, Ops.Ranges) = (sdSv, allSv2, rgSv2);
            Chk(r73.Any(m => m.Text.Contains("cleared to Three Lakes Range via the Tiki departure")) && h73.Any(m => m.Text.Contains("unable clearance to Tonopah Test Range")),
                "#73: Range-Wort ist kein Flugplatzname: " + J(r73) + " / " + J(h73));
            Chk(l97.Any(m => m.Text.Contains("cleared to Three Lakes Range via the Tiki departure")) && n97.EndsWith("lakes range via fighter"), "#97 three legs range / wirefighter: " + J(l97) + " / " + n97);
            // #73: the chart has FYTTR and FYTTR FIVE: the longer name wins, "fyttr departure" still takes FYTTR
            k.Departures["FYTTR"] = new("FYTTR", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) }, null, false);
            k.Departures["FYTTR FIVE"] = new("FYTTR FIVE", new[] { "25" }, "", new[] { ("BRAVO", pb.X, pb.Z, 0.0, "", 0.0) }, null, true);
            var (f5, f5i, f1) = (Hold(), Hold(), Hold());
            f5.OnTranscript("Kutaisi Ground, Enfield 11, request taxi, fyttr five departure", G0(), none, 10);
            f5i.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, fyttr five departure", G0(), none, 10);
            f1.OnTranscript("Kutaisi Ground, Enfield 11, request taxi, fyttr departure", G0(), none, 10);
            k.Departures.Remove("FYTTR FIVE"); k.Departures["FYTTR"] = new("FYTTR", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) });
            Chk(f5.depRoute?.Name == "FYTTR FIVE" && f5i.depRoute?.Name == "FYTTR FIVE" && f1.depRoute?.Name == "FYTTR", "#73: laengster Departure-Name gewinnt: " + f5.depRoute?.Name + " / " + f5i.depRoute?.Name + " / " + f1.depRoute?.Name);
            // #31 (log Nellis): takeoff clearance after the IFR clearance names the departure only (no second list of fixes); VFR keeps the long form
            var rt = wc.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 20);
            Chk(rt.Any(m => m.Text.Contains("after departure fly the Tiki departure, runway") && m.Text.Contains("cleared for takeoff") && !m.Text.Contains("cross")) && wc.navName == "Alpha"
                && r1.Any(m => m.Text.Contains("proceed direct Alpha, cross Alpha at or below 3000")),
                "#31 Takeoff-Freigabe nach Clearance kurz: " + J(rt));
            // #31: departure with a higher "at or above" fix: cleared altitude raised to the next 1000 ft, no "expect" below it, Departure says the same
            k.Departures["HIGH"] = new("HIGH", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 4000.0, "at or above", 0.0), ("BRAVO", pb.X, pb.Z, 19200.0, "at or above", 0.0), ("CHARLIE", pb.X, pb.Z, 25000.0, "at or below", 0.0) });
            var wh = Hold();
            var rh = wh.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, high departure", G0(), none, 10);
            Chk(rh.Any(m => m.Text.Contains("via the High departure, climb and maintain flight level two zero zero, ") && !m.Text.Contains("expect")) && wh.depFt == 20000 && wh.cruiseFt >= 20000
                && rc.Any(m => m.Text.Contains("expect")),
                $"#31 Hoehe nach Departure: {wh.depFt}/{wh.cruiseFt} " + J(rh));
            // #77 (LtJaeger, "Gate 5 via LATN-W" -> "cleared to Continue Mopar via the C R P GATE 5 via LATN-W departure"): a departure name is no CRP, a CONTINUE_ fix is limited by the point itself
            k.Departures["GATE 5 via LATN-W"] = new("GATE 5 via LATN-W", new[] { "25" }, "", new[] { ("CONTINUE_BRAVO", pb.X, pb.Z, 8000.0, "at or below", 0.0) }, new[] { "GATE 5 via LATN-W" }, false);
            var r77 = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, Gate 5 via LATN-W.", G0(), none, 10);
            Chk(r77.Any(m => m.Text.Contains("cleared to Bravo via the GATE 5 via LATN-W departure,")) && !r77.Any(m => m.Text.Contains("C R P") || m.Text.Contains("Continue")),
                "#77 Departure-Name und Limit: " + J(r77));
            k.Departures.Remove("GATE 5 via LATN-W");
            // #57 (LtJaeger, FYTTR departure with an arc): a point named "_..." is flown but never spoken; ATC corrects a chart departure only when the aircraft is more than 4 NM off the route
            {
                var (start57, sp, bp) = (e.At(-e.Len, 0), e.At(-e.Len - 9 * NM, 0), e.At(-e.Len - 12 * NM, 5.2 * NM));   // ALPHA, silent arc point, BRAVO: 60 degree turn at the silent point
                k.Departures["ZEBRA"] = new("ZEBRA", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0), ("_ARC_SOUTH", sp.X, sp.Z, 8000.0, "at", 0.0), ("BRAVO", bp.X, bp.Z, 12000.0, "at or above", 0.0) });
                k.Departures["MUTE"] = new("MUTE", new[] { "25" }, "", new[] { ("_ONE", pa.X, pa.Z, 0.0, "", 0.0), ("_TWO", sp.X, sp.Z, 8000.0, "at", 0.0) });
                var rg = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, zebra departure", G0(), none, 10);
                var rv = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, zebra departure", G0(), none, 10);
                var rm = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, mute departure", G0(), none, 10);
                var rmt = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, mute departure", G0(), none, 10);
                Chk(rg.Any(m => m.Text.Contains("cleared to Bravo via the Zebra departure")) && !rg.Any(m => m.Text.Contains("Arc") || m.Text.Contains("ARC"))
                    && rv.Any(m => m.Text.Contains("proceed direct Alpha, cross Bravo at or above 12000, then own navigation")) && !rv.Any(m => m.Text.Contains("Arc") || m.Text.Contains("8000")),
                    "#57 stiller Punkt nicht angesagt: " + J(rg) + " / " + J(rv));
                Chk(rm.Any(m => m.Text.Contains("after departure fly the Mute departure")) && !rm.Any(m => m.Text.Contains("Two")) && rmt.Any(m => m.Text.Contains("after departure fly the Mute departure"))
                    && !rmt.Any(m => m.Text.Contains("proceed direct") || m.Text.Contains("Two")), "#57 nur stille Punkte: " + J(rm) + " / " + J(rmt));
                double zs = 20;
                Tower Zeb() { var w0 = Hold(); w0.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, zebra departure", G0(), none, 10); var a = Air(start57, e.Hdg); w0.Tick(a, none, 15); w0.OnTranscript("Kutaisi Approach, Enfield 11, airborne", a, none, 17); return w0; }
                List<Msg> Fly(Tower w0, (double X, double Z) from, (double X, double Z) to, double off = 0)
                {
                    var ms = new List<Msg>(); double len = Dist(from.X, from.Z, to.X, to.Z), hd = Bearing(from.X, from.Z, to.X, to.Z);
                    for (double q = 0; q <= len; q += 772) ms.AddRange(w0.Tick(new Telemetry(k.Elev + 3000, 3000, 300 * Kt, hd * Math.PI / 180, from.X + (to.X - from.X) * q / len, from.Z + (to.Z - from.Z) * q / len, 0, 0, 760), none, zs += 5));
                    return ms;
                }
                var wz = Zeb(); var fz = new List<Msg>();
                foreach (var (from, to) in new[] { (start57, pa), (pa, sp), (sp, bp) }) fz.AddRange(Fly(wz, from, to));
                Chk(!fz.Any(m => m.Text.Contains("fly heading")) && wz.nav == null && wz.depRoute == null, $"#57 genau auf der Route, 60 Grad Knick am stillen Punkt: keine Kursansage ({wz.depAt}): " + J(fz));
                var wo = Zeb(); Fly(wo, start57, pa);
                double hdgLeg = Bearing(pa.X, pa.Z, sp.X, sp.Z) * Math.PI / 180;
                Telemetry Off(double lat) { var p = e.At(-e.Len - 7.5 * NM, lat); return new Telemetry(k.Elev + 3000, 3000, 300 * Kt, hdgLeg, p.X, p.Z, 0, 0, 760); }
                var near = wo.Tick(Off(-3 * NM), none, zs += 60).ToList();   // 3 NM beside the route: left alone
                var far = wo.Tick(Off(-6 * NM), none, zs += 60).ToList();    // 6 NM: heading, naming the next spoken point (the zone watch may speak first)
                if (!far.Any(m => m.Text.Contains("fly heading"))) far.AddRange(wo.Tick(Off(-6 * NM), none, zs += 60));
                Chk(!near.Any(m => m.Text.Contains("fly heading")) && far.Any(m => m.Text.Contains("fly heading") && m.Text.Contains("to Bravo")) && !far.Any(m => m.Text.Contains("Arc")),
                    "#57 Kurskorrektur erst ab 4 NM neben der Route: " + J(near) + " / " + J(far));
                // #79 (Lt_Jaeger, log Nellis 17:46-17:48: "fly heading three five five, 47/41/34 miles to Dream" every 45 s while he flew 355): flying the given heading, no repeat
                var o6 = Off(-6 * NM); var g6 = wo.nav!.Value;
                Telemetry Toward(double dh) => o6 with { Hdg = (Bearing(o6.X, o6.Z, g6.X, g6.Z) + dh) * Math.PI / 180 };
                var rep = wo.Tick(Toward(0), none, zs += 60).Concat(wo.Tick(Toward(0), none, zs += 60)).ToList();
                var turn = wo.Tick(Toward(40), none, zs += 60).ToList();
                Chk(!rep.Any(m => m.Text.Contains("fly heading")) && turn.Any(m => m.Text.Contains("fly heading")),
                    "#79 Kurs wird geflogen: keine Wiederholung, erst bei Abweichung neu: " + J(rep) + " / " + J(turn));
            }
            {   // #73 (LtJaeger, Nellis): an IFR chart departure keeps the radar service past 15 NM up to its last fix (no "resume own navigation" at 15 NM), then one sign-off
                var (lastFix, beyond) = (e.At(-e.Len - 25 * NM, 0), e.At(-e.Len - 28 * NM, 0));
                k.Departures["ROMEO"] = new("ROMEO", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0), ("TANGO", lastFix.X, lastFix.Z, 0.0, "", 0.0) });
                var wr = Hold();
                var cr = wr.OnTranscript("Kutaisi Ground, Enfield 11, request IFR clearance, romeo departure", G0(), none, 10);
                wr.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 12);
                bool clrR = wr.depClr;
                var ar = Air(e.At(-e.Len, 0), e.Hdg); wr.Tick(ar, none, 15); wr.OnTranscript("Kutaisi Approach, Enfield 11, airborne", ar, none, 17);
                var (before, after) = (new List<Msg>(), new List<Msg>()); double rs = 20;
                foreach (var (from, to, list) in new[] { (e.At(-e.Len, 0), e.At(-e.Len - 22 * NM, 0), before), (e.At(-e.Len - 22 * NM, 0), beyond, after) })   // the route ends 1.5 NM before the last fix
                {
                    double len = Dist(from.X, from.Z, to.X, to.Z), hd = Bearing(from.X, from.Z, to.X, to.Z);
                    for (double q = 0; q <= len; q += 772) list.AddRange(wr.Tick(new Telemetry(k.Elev + 3000, 3000, 300 * Kt, hd * Math.PI / 180, from.X + (to.X - from.X) * q / len, from.Z + (to.Z - from.Z) * q / len, 0, 0, 760), none, rs += 5));
                }
                bool Bye(Msg m) => m.Text.Contains("resume own navigation") || m.Text.Contains("radar service terminated") || m.Text.Contains("frequency change approved") || m.Text.Contains("contact ");
                Chk(clrR && cr.Any(m => m.Text.Contains("cleared to")) && !before.Any(Bye) && after.Count(Bye) == 1 && !after.Any(m => m.Text.Contains("proceed direct")),
                    $"#73 IFR-Abflug: Radardienst bis zum letzten Punkt, ein Ende danach ({clrR}): " + J(cr) + " / " + J(before) + " // " + J(after));
                // #79 (LtJaeger, Nellis 2026-12-16 13:32: "cleared VFR departure via the Dream departure, radar service until Dream", ended at 15 NM, 40 NM before DREAM): the same for VFR
                var wvr = Hold();
                var cvr = wvr.OnTranscript("Kutaisi Ground, Enfield 11, request VFR clearance via romeo departure", G0(), none, 10);
                wvr.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 12);
                wvr.Tick(ar, none, 15); wvr.OnTranscript("Kutaisi Approach, Enfield 11, airborne", ar, none, 17);
                var (vb, va) = (new List<Msg>(), new List<Msg>()); rs = 20;
                foreach (var (from, to, list) in new[] { (e.At(-e.Len, 0), e.At(-e.Len - 22 * NM, 0), vb), (e.At(-e.Len - 22 * NM, 0), beyond, va) })
                {
                    double len = Dist(from.X, from.Z, to.X, to.Z), hd = Bearing(from.X, from.Z, to.X, to.Z);
                    for (double q = 0; q <= len; q += 772) list.AddRange(wvr.Tick(new Telemetry(k.Elev + 3000, 3000, 300 * Kt, hd * Math.PI / 180, from.X + (to.X - from.X) * q / len, from.Z + (to.Z - from.Z) * q / len, 0, 0, 760), none, rs += 5));
                }
                Chk(cvr.Any(m => m.Text.Contains("radar service until Tango")) && !vb.Any(Bye) && va.Count(m => m.Text.Contains("radar service terminated")) == 1,
                    "#79 VFR-Abflug: Radardienst bis zum letzten Punkt, nicht bei 15 NM: " + J(cvr) + " / " + J(vb) + " // " + J(va));
            }
            {   // #73 (LtJaeger): heading legs ("fly runway heading until 5800, turn left heading 200 until 12 miles, then direct Bravo"): read in the clearance, done at the altitude / distance from the field
                int hm = (int)Math.Round(e.Hdg - k.MagVar);
                var (f1p, f2p, ap) = (e.At(-e.Len - 30 * NM, 0), e.At(-e.Len - 30 * NM, 10 * NM), e.At(-e.Len - 5 * NM, 0));
                k.Departures["QUEBEC"] = new("QUEBEC", new[] { "25" }, "", new[] { ($"_HDG {hm}", f1p.X, f1p.Z, 5800.0, "hdg", 0.0), ("_HDG 200 left", f2p.X, f2p.Z, 0.0, "hdg", 12.0), ("BRAVO", pb.X, pb.Z, 0.0, "", 0.0) });
                var wq = Hold();
                var tq = wq.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, quebec departure", G0(), none, 10);
                var a0 = Air(e.At(-e.Len, 0), e.Hdg); wq.Tick(a0, none, 15); wq.OnTranscript("Kutaisi Approach, Enfield 11, airborne", a0, none, 17);
                Telemetry Hi(double m, (double X, double Z) p) => new(k.Elev + m, m, 150 * Kt, e.Hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
                double qs = 30; var qm = new List<Msg>();
                int Fl(double m, (double X, double Z) p) { for (int i = 0; i < 3; i++) qm.AddRange(wq.Tick(Hi(m, p), none, qs += 5)); return wq.depAt; }
                int d0 = wq.depAt, d1 = Fl(1000, ap), d2 = Fl(3000, ap), d3 = Fl(3000, e.At(-e.Len - 13 * NM, 0));
                Chk(tq.Any(m => m.Text.Contains("after departure Quebec departure, fly runway heading until") && m.Text.Contains("then turn left heading two zero zero until 12 miles, then proceed direct Bravo")) && (d0, d1, d2, d3) == (0, 0, 1, 2),
                    $"#73 Kursstrecken: Freigabe + Ende bei Hoehe/Entfernung ({d0},{d1},{d2},{d3}, {wq.Phase}, nav {wq.nav != null}): " + J(tq) + " / " + J(qm));
                // #73: "request VFR clearance via Quebec departure": no IFR lock, squawk, radar service up to the last point, then terminated with squawk VFR (not at 15 NM)
                var wv = Hold();
                var cv = wv.OnTranscript("Kutaisi Ground, Enfield 11, request VFR clearance via quebec departure", G0(), none, 10);
                bool lockOk = !wv.depClr && wv.depRoute?.Name == "QUEBEC" && wv.Squawk != null;
                var vtk = wv.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 20);   // #77 (LtJaeger, Nellis): the VFR clearance named the departure, the takeoff clearance only names it again
                wv.Tick(a0, none, 25); var vci = wv.OnTranscript("Kutaisi Approach, Enfield 11, airborne", a0, none, 27);
                var vm = new List<Msg>(); qs = 30;
                foreach (var (m, p) in new[] { (3000.0, ap), (3000.0, e.At(-e.Len - 13 * NM, 0)), (3000.0, pb), (3000.0, pb) })
                    for (int i = 0; i < 3; i++) vm.AddRange(wv.Tick(Hi(m, p), none, qs += 5));
                Chk(cv.Any(m => m.Text.Contains("cleared VFR departure via the Quebec departure, fly runway heading until") && m.Text.Contains("radar service until Bravo, squawk")) && lockOk
                    && vm.Any(m => m.Text.Contains("radar service terminated, squawk 7000, frequency change approved")) && wv.depRoute == null,
                    $"#73 VFR-Freigabe: Radardienst bis zum letzten Punkt ({lockOk}): " + J(cv) + " / " + J(vm));
                // #77: "radar service until Bravo" promised: Tower names the departure only, no "report leaving the control zone", no release at the zone exit
                Chk(vtk.Any(m => m.Text.Contains("after departure fly the Quebec departure, runway") && m.Text.Contains("cleared for takeoff") && !m.Text.Contains("heading") && !m.Text.Contains("proceed direct"))
                    && !vci.Concat(vm).Any(m => m.Text.Contains("control zone") || m.Text.Contains("resume own navigation")),
                    "#77 VFR-Abflug: Tower kurz, kein Ende an der Zonengrenze: " + J(vtk) + " / " + J(vci) + " / " + J(vm));
            }
            {   // #73 (LtJaeger): a heading leg starts where the pilot is when it begins, not at the leg before (chart JSON -> Airfield -> Tower)
                var oc73 = Airfield.OwnChart;
                try
                {
                    var kk = Airfield.Kutaisi(); var ee = kk.End("25");
                    int g1 = (int)Math.Round(ee.Hdg - kk.MagVar), g2 = (g1 + 270) % 360;   // leg 1 runway heading until 3000 ft, leg 2 90 degrees left until 12 NM
                    var tp = ee.At(-ee.Len - 7 * NM, 0);   // the pilot passes 3000 ft here and turns
                    double h2 = (g2 + kk.MagVar) * Math.PI / 180;
                    var bp = (X: tp.X + 11 * NM * Math.Cos(h2), Z: tp.Z + 11 * NM * Math.Sin(h2));
                    Airfield.OwnChart = System.Text.Json.JsonDocument.Parse(FormattableString.Invariant($"{{ \"Kutaisi\": {{ \"departures\": {{ \"ROMEO\": {{ \"rwy\": [\"25\"], \"pts\": [ {{ \"hdg\": {g1}, \"until\": 3000 }}, {{ \"hdg\": {g2}, \"turn\": \"left\", \"untilNm\": 12 }}, {{ \"fix\": \"BRAVO\", \"pos\": [{bp.X:0}, {bp.Z:0}] }} ] }} }} }} }}"), Airfield.ChartOpts).RootElement;
                    kk.ApplyChart();
                    var hq = ee.At(150, 100);
                    Telemetry Gq() => new(kk.Elev, 0, 0, ee.Hdg * Math.PI / 180, hq.X, hq.Z, 0, 0, 760);
                    Tower Dep()
                    {
                        var w0 = new Tower(kk, "Enfield 1-1") { FieldWind = (-ee.Dx * 5, -ee.Dz * 5) }; w0.Tick(Gq(), none, 0); (w0.Phase, w0.Runway, w0.home) = (Phase.TaxiOut, "25", kk.Ramps[0]);
                        w0.OnTranscript("Kutaisi Ground, Enfield 11, request VFR clearance via romeo departure", Gq(), none, 10);   // VFR: radar service up to the last point, no release at the zone edge
                        w0.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", Gq(), none, 20);
                        var a1 = new Telemetry(kk.Elev + 500, 500, 150 * Kt, ee.Hdg * Math.PI / 180, ee.At(-ee.Len, 0).X, ee.At(-ee.Len, 0).Z, 0, 0, 760); w0.Tick(a1, none, 25); w0.OnTranscript("Kutaisi Approach, Enfield 11, airborne", a1, none, 27);
                        return w0;
                    }
                    double ts = 30;
                    Telemetry At(double m, double d, double hdg, (double X, double Z) from) => new(kk.Elev + m, m, 150 * Kt, hdg, from.X + d * Math.Cos(hdg), from.Z + d * Math.Sin(hdg), 0, 0, 760);
                    List<Msg> Climb(Tower w0) { var ms = new List<Msg>(); for (double q = 0; q <= 7 * NM; q += 385) ms.AddRange(w0.Tick(At(500, q, ee.Hdg * Math.PI / 180, ee.At(-ee.Len, 0)), none, ts += 5)); return ms; }   // leg 1 on the runway heading below 3000 ft
                    var wt = Dep(); var mt = Climb(wt);
                    for (double q = 0; q <= 13 * NM && wt.depAt < 2; q += 385) mt.AddRange(wt.Tick(At(1200, q, h2, tp), none, ts += 5));   // turned onto leg 2, holds its heading
                    Chk(!mt.Any(m => m.Text.Contains("heading")) && wt.depAt == 2 && Dist(wt.nav?.X ?? 0, wt.nav?.Z ?? 0, bp.X, bp.Z) < 1,
                        $"#73 zweite Kursstrecke: wer ihren Kurs haelt, bekommt keine Korrektur, Ende bei 12 NM, dann der Punkt ({wt.depAt}): " + J(mt));
                    var wn = Dep(); var mn = Climb(wn);
                    for (int i = 0; i < 14; i++) mn.AddRange(wn.Tick(At(1200, i * 385, ee.Hdg * Math.PI / 180, tp), none, ts += 5));   // keeps the runway heading after leg 1
                    Chk(wn.depAt == 1 && mn.Any(m => m.Text.Contains($"turn left heading {Tower.Digits(g2.ToString("000"))}")) && !mn.Any(m => m.Text.Contains("to Bravo")),
                        $"#73 zweite Kursstrecke: wer nicht eindreht, bekommt den Kurs der Strecke ({wn.depAt}): " + J(mn));
                }
                finally { Airfield.OwnChart = oc73; }
            }
            n += 15;
        }

        // Forum (Heling): chart with entries but no exit (Andersen: no published VFR exits) - departure as without a chart, arrival still from the entries; runway end missing in the chart: as without a chart
        {
            var k = Airfield.Kutaisi();
            k.Exit.Remove("25"); k.Entry.Remove("07"); k.Exit.Remove("07");
            var e = k.End("25");
            var hp = e.At(150, 100);
            Telemetry G0() => new(k.Elev, 0, 0, e.Hdg * Math.PI / 180, hp.X, hp.Z, 0, 0, 760);
            Tower Hold() { var w = new Tower(k, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(G0(), none, 0); (w.Phase, w.Runway, w.home) = (Phase.TaxiOut, "25", k.Ramps[0]); return w; }
            var dn = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure, departure north", G0(), none, 10);
            var dp = Hold().OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 10);
            var far = e.At(-20 * NM, 0);
            Telemetry Fa(string rw) => new(k.Elev + 3000 * Ft, 3000 * Ft, 150 * Kt, 0, far.X, far.Z, 0, 0, 760);
            var wi = new Tower(k, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            wi.Tick(Fa("25"), none, 0);
            (wi.Phase, wi.Runway) = (Phase.Inbound, "25");
            var cs = k.Crp["south"];
            var ia = wi.OnTranscript("Kutaisi Approach, Enfield 11, C R P south", new(k.Elev + 3000 * Ft, 3000 * Ft, 150 * Kt, 0, cs.X, cs.Z, 0, 0, 760), none, 2);
            var w7 = new Tower(k, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            w7.Tick(Fa("07"), none, 0);
            w7.Runway = "07";
            var i7 = w7.OnTranscript("Kutaisi Approach, Enfield 11, C R P north", Fa("07"), none, 2);
            Chk(dn.Count == 1 && dn[0].Text.Contains("cleared for takeoff") && dn[0].Text.Contains("leave the control zone northbound") && !dn[0].Text.Contains("negative") && !dn[0].Text.Contains("C R P north") &&
                dp.Count == 1 && dp[0].Text.Contains("cleared for takeoff") && dp[0].Text.Contains("own navigation") && !dp[0].Text.Contains("negative") &&
                ia.Count == 1 && ia[0].Text.Contains("proceed to initial runway two five") && i7.Count == 1 && i7[0].Text.Contains("no reporting points"),
                "Platz ohne exit: " + J(dn) + " / " + J(dp) + " / " + J(ia) + " / " + J(i7));
            n++;
        }

        // Etappe 4 (K29/K33/K34/K36): taxi, holding point, vacate and return route from the data, every apron x every runway of all airfields (and via radio from the apron)
        int nTaxi = 0;
        foreach (var f in all.Where(a => a.Ramps.Length > 0))
            foreach (var e in f.Ends)
                foreach (var rp in f.Ramps)
                {
                    var (rw, say) = (e.Name, RwSay(e.Name));
                    var tx = TaxiOut(rp, rw, say);
                    bool hasH = rp.Hold.TryGetValue(rw, out var hn), hasTo = rp.To.TryGetValue(rw, out var tv);
                    Chk(tx.StartsWith("taxi to holding point ") && tx.Contains($"runway {say}") && (!hasH || tx.Contains($"holding point {hn}, runway {say}")) && (!hasTo || tv == hn || tx.Contains(tv!)),
                        $"{f.Name} {rp.Name} {rw} Rollweg: {tx}");
                    var tw = new Tower(f, "Enfield 1-1") { home = rp };
                    var vc = tw.Vacate(rw);
                    Chk(vc.Length > 0 && (!rp.Vacate.TryGetValue(rw, out var vv) || vc == $"Vacate {vv}."), $"{f.Name} {rp.Name} {rw} Abrollen: {vc}");
                    bool hasIn = rp.In.TryGetValue(rw, out var iv) || rp.In.TryGetValue("*", out iv);
                    Chk(tw.ParkRoute() == (hasIn ? " via " + iv : ""), $"{f.Name} {rp.Name} {rw} Rückweg: {tw.ParkRoute()}");
                    var g = new Telemetry(f.Elev, 0, 0, e.Hdg * Math.PI / 180, rp.X, rp.Z, 0, 0, 760);
                    var w = new Tower(f, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
                    w.Tick(g, none, 0);
                    (w.Phase, w.Runway) = (Phase.Parked, rw);
                    var r = w.OnTranscript($"{f.StationOf("Ground")}, Enfield 11, request taxi", g, none, 5);
                    Chk(r.Count >= 1 && r[0].Text.Contains(tx) && (!hasH || w.HoldPt(rw, g) is var hp && f.Holds.TryGetValue(hn!, out var ho) && Dist(hp.X, hp.Z, ho.X, ho.Z) < 1),
                        $"{f.Name} {rp.Name} {rw} Funk: {J(r)}");
                    nTaxi++;
                }
        n += nTaxi * 4;
        // fixed words: Batumi/Kobuleti (named holding points, stop-bar hint), stand names from the chart
        if (all.FirstOrDefault(a => a.Name == "Batumi") is { } bt && all.FirstOrDefault(a => a.Name == "Kobuleti") is { } ko)
        {
            Telemetry G(Airfield f, string rw, (double X, double Z) p) => new(f.Elev, 0, 0, f.End(rw).Hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
            Tower T(Airfield f, string rw, Ramp rp, Phase ph) { var e = f.End(rw); var w = new Tower(f, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(G(f, rw, (rp.X, rp.Z)), none, 0); (w.Phase, w.Runway, w.home) = (ph, rw, rp); return w; }
            var a1 = bt.Ramps.First(q => q.Name == "APRON 1");
            var r31 = T(bt, "31", a1, Phase.Parked).OnTranscript("Batumi Ground, Enfield 11, request taxi", G(bt, "31", (a1.X, a1.Z)), none, 5);
            Chk(r31.Count == 1 && r31[0].Text.Contains("taxi to holding point Delta, runway three one") && !r31[0].Text.Contains("Stop bars"), "Batumi 31 benannter Warteplatz: " + J(r31));
            var r13 = T(bt, "13", a1, Phase.Parked).OnTranscript("Batumi Ground, Enfield 11, request taxi", G(bt, "13", (a1.X, a1.Z)), none, 5);
            Chk(r13.Count == 1 && r13[0].Text.Contains("taxi to holding point runway one three via Whiskey, Alpha") && r13[0].Text.EndsWith("Stop bars W one and W two on Whiskey, hold at the stop bar until cleared to cross."), "Batumi 13 Rollweg und Haltebalken: " + J(r13));
            var rp1 = Tower.TaxiNote(a1, "31", true);
            Chk(rp1.Contains("Stop bars W one and W two"), "Batumi Rückweg-Hinweis: " + rp1);
            var kn = ko.Ramps.First(q => q.Name == "North Stands");
            var rk = T(ko, "07", kn, Phase.Parked).OnTranscript("Kobuleti Ground, Enfield 11, request taxi", G(ko, "07", (kn.X, kn.Z)), none, 5);
            Chk(rk.Count == 1 && rk[0].Text.Contains("taxi to holding point November, runway zero seven"), "Kobuleti North Stands 07: " + J(rk));
            var wh = T(ko, "07", kn, Phase.TaxiOut);
            var nov = ko.Holds["November"];
            Chk(wh.AtHold(G(ko, "07", (nov.X, nov.Z))) && Dist(nov.X, nov.Z, wh.HoldPt("07", G(ko, "07", (kn.X, kn.Z))).X, wh.HoldPt("07", G(ko, "07", (kn.X, kn.Z))).Z) < 1, "Kobuleti: Bereitstellung am benannten Warteplatz");
            var sn = new Tower(ko, "Enfield 1-1");
            Chk(sn.StandName(2) == "November four two" && ko.StandChart["2"] == "N42" && !bt.StandChart.ContainsKey("2") && sn.StandName(99) == "niner niner", "Standname aus der Karte: " + sn.StandName(2) + " / " + sn.StandName(99));
            foreach (var f in all.Where(a => a.StandChart.Count > 0)) { var t2 = new Tower(f, "Enfield 1-1"); foreach (var (d, c) in f.StandChart) Chk(t2.StandName(int.Parse(d)).Split(' ').Length == c.Count(char.IsAsciiLetterOrDigit), $"{f.Name} Stand {d}: {t2.StandName(int.Parse(d))}"); }

            // K30/K31: Batumi 13 backtrack: holding point only leads into the middle of the runway -> "backtrack approved, line up", takeoff clearance only after the next "ready"
            var e13 = bt.End("13");
            var hp13 = e13.At(150, 100);
            var wb = T(bt, "13", a1, Phase.TaxiOut);
            var tb = G(bt, "13", hp13);
            wb.Tick(tb, none, 5);
            var b1 = wb.OnTranscript("Batumi Tower, Enfield 11, ready for departure", tb, none, 10);
            bool lined = wb.Phase == Phase.HoldShort && wb.LineUp;
            var run = new List<Msg>();
            double t0 = 15;
            for (int i = 0; i < 12; i++) run.AddRange(wb.Tick(G(bt, "13", e13.At(-100 - i * 40, 0)), none, t0 + 5 * i));
            var b2 = wb.OnTranscript("Batumi Tower, Enfield 11, ready for departure", G(bt, "13", e13.At(-540, 0)), none, t0 + 70);
            Chk(b1.Count == 1 && b1[0].Text.Contains("backtrack approved, line up runway one three") && lined && run.Count == 0 && b2.Count == 1 && b2[0].Text.Contains("cleared for takeoff") && wb.Phase == Phase.ClearedTakeoff,
                $"Batumi 13 Backtrack ({lined}, {wb.Phase}): " + J(b1) + " / " + J(run) + " / " + J(b2));
            var w31 = T(bt, "31", a1, Phase.TaxiOut);
            var hp31 = bt.Holds["Delta"];
            var b31 = w31.OnTranscript("Batumi Tower, Enfield 11, ready for departure", G(bt, "31", (hp31.X, hp31.Z)), none, 10);
            Chk(b31.Count == 1 && !b31[0].Text.Contains("backtrack"), "Batumi 31 ohne Backtrack: " + J(b31));
            n += 11;
            // Krymsk (exit Abinsk with restricted area), Sochi (shelters via Juliet), Beslan (backtrack both ways), Anapa (entry "south" next to exit "exit south")
            if (all.FirstOrDefault(a => a.Name == "Krymsk") is { } kr && all.FirstOrDefault(a => a.Name == "Sochi-Adler") is { } so && all.FirstOrDefault(a => a.Name == "Beslan") is { } be && all.FirstOrDefault(a => a.Name == "Anapa-Vityazevo") is { } an)
            {
                Tower W(Airfield f, string rw, Phase ph) { var e = f.End(rw); var w = new Tower(f, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(new(f.Elev + 500, 500, 150 * Kt, 0, f.X, f.Z, 0, 0, 760), none, 0); (w.Phase, w.Runway) = (ph, rw); return w; }
                Telemetry At(Airfield f, double x, double z, double agl, double hdg) => new(f.Elev + agl, agl, 150 * Kt, hdg * Math.PI / 180, x, z, 0, 0, 760);
                var wkr = T(kr, "22", kr.Ramps[0], Phase.Away);
                wkr.exitDir = "abinsk";
                var tk = wkr.TakeoffClearance(G(kr, "22", (kr.X, kr.Z)), none);
                Chk(tk.Contains("after departure exit via C R P abinsk, then zero four five, stay exactly on track, restricted area UR-R one five two, not above 2100"), "Krymsk 22 Abinsk: " + tk);
                var sh = so.Ramps.First(q => q.Name == "SHELTERS");
                var rs = T(so, "06", sh, Phase.Parked).OnTranscript(so.StationOf("Ground") + ", Enfield 11, request taxi", G(so, "06", (sh.X, sh.Z)), none, 5);
                var r24 = T(so, "24", sh, Phase.Parked).OnTranscript(so.StationOf("Ground") + ", Enfield 11, request taxi", G(so, "24", (sh.X, sh.Z)), none, 5);
                Chk(rs.Count == 1 && rs[0].Text.Contains("taxi to holding point runway zero six via Juliet, cross the runway, Mike, Alpha") && rs[0].Text.Contains("Hold short of the runway at Juliet, cross only when cleared.")
                    && r24.Count == 1 && r24[0].Text.Contains("taxi to holding point Juliet, runway two four") && !r24[0].Text.Contains("cross only"), "Sochi Shelters: " + J(rs) + " // " + J(r24));
                var ra = be.Ramps[0];
                var hb = be.Holds.Values.First();
                var wbe = T(be, "10", ra, Phase.TaxiOut);
                var rb = wbe.OnTranscript(be.StationOf("Tower") + ", Enfield 11, ready for departure", G(be, "10", (hb.X, hb.Z)), none, 10);
                Chk(rb.Count == 1 && rb[0].Text.Contains("backtrack approved, line up runway one zero"), "Beslan 10 Backtrack: " + J(rb));
                var wan = W(an, "04", Phase.Inbound);
                var cs = an.Crp["south"];
                (wan.entry, wan.nav, wan.navName) = ("south", cs, "C R P south");
                var rn2 = wan.OnTranscript(an.StationOf("Approach") + ", Enfield 11, C R P south", At(an, cs.X, cs.Z, 1700 * Ft - an.Elev, 20), none, 2);
                var wx = W(an, "04", Phase.Inbound);
                var rx = wx.OnTranscript(an.StationOf("Approach") + ", Enfield 11, C R P exit south", At(an, cs.X, cs.Z, 1700 * Ft - an.Elev, 20), none, 2);
                Chk(rn2.Count == 1 && rn2[0].Text.Contains("proceed to initial runway zero four") && rx.Count == 1 && rx[0].Text.Contains("exit south is not available for runway zero four"), "Anapa south: " + J(rn2) + " // " + J(rx));
                n += 5;
            }
        }

        // Etappe 6: taxi control with the DCS taxi network of Kutaisi (read from the DCS installation; without it the test is skipped)
        if (all.FirstOrDefault(a => a.Name == "Kutaisi" && a.Charted) is { } ku)
        {
            Rollnetz.LoadAll(new[] { ku }, Program.DcsDir());
            var e7 = ku.End("07");
            var hpos = e7.At(-15, -63);   // taxi node at the start of runway 07, 63 m beside the axis
            var hnode = ku.Net?.Nodes.Length > 0 ? ku.Net.Nodes.MinBy(p => Dist(p.X, p.Z, hpos.Item1, hpos.Item2)) : ((double X, double Z)?)null;
            var rn = ku.Ramps.FirstOrDefault(q => q.Name == "Ramp North");
            if (ku.Net == null) Console.WriteLine("--   Rollnetz Taxikontrolle: DCS fehlt (Test übersprungen)");
            else if (hnode is not { } hd || Dist(hd.X, hd.Z, hpos.Item1, hpos.Item2) > 30 || rn == null) Console.WriteLine("--   Rollnetz Taxikontrolle: Kutaisi-Netz weicht ab (Test übersprungen)");
            else
            {
                ku.Holds["RnTest"] = (hd.X, hd.Z, new[] { "07" });
                try
                {
                    var ramp = new Ramp("Ramp North", rn.X, rn.Z, new(), new() { ["07"] = "RnTest" }, new(), new(), new(), new());
                    Telemetry K(double x, double z, double kt) => new(ku.Elev, 0, kt * Kt, e7.Hdg * Math.PI / 180, x, z, 0, 0, 760);
                    Tower W(double x, double z) { var w = new Tower(ku, "Enfield 1-1") { FieldWind = (-e7.Dx * 5, -e7.Dz * 5) }; w.Tick(K(x, z, 0), none, 0); (w.Phase, w.Runway, w.home) = (Phase.TaxiOut, "07", ramp); return w; }
                    var rt = ku.Net.RouteTo((rn.X, rn.Z), hd, ku.AlongRunway);
                    Chk(rt != null && rt.Lines.Count > 0 && rt.Dist(rn.X, rn.Z) < 100 && rt.Dist(hd.X, hd.Z) < 1, "Rollnetz Kutaisi: Korridor Rampe Nord - Warteplatz");
                    if (rt != null)
                    {
                        // on the route (every point of the corridor away from the holding point and the runway): silent
                        var on = W(rn.X, rn.Z); double s = 1; var quiet = true;
                        on.Tick(K(rn.X, rn.Z, 8), none, s++);
                        foreach (var l in rt.Lines) foreach (var p in l) if (Dist(p.X, p.Z, hd.X, hd.Z) > 120 && !ku.OnRunway(p.X, p.Z)) quiet &= on.Tick(K(p.X, p.Z, 8), none, s++).Count == 0;
                        Chk(quiet && s > 20, $"Rollnetz Kutaisi: auf dem Rollweg keine Meldung ({s} Punkte)");
                        // away from the corridor (300 m beside the runway, the side away from the apron): once after 10 s, then silent
                        var far = new[] { e7.At(0, 300), e7.At(0, -300) }.MaxBy(p => rt.Dist(p.Item1, p.Item2));
                        var off = W(rn.X, rn.Z); off.Tick(K(rn.X, rn.Z, 8), none, 1);
                        var got = new List<(double T, Msg M)>();
                        for (double q = 2; q <= 40; q++) got.AddRange(off.Tick(K(far.Item1, far.Item2, 8), none, q).Select(m => (q, m)));
                        Chk(rt.Dist(far.Item1, far.Item2) > 100 && got.Count == 1 && got[0].T == 12 && got[0].M.Role == "Ground" && got[0].M.Text == "Enfield one one, hold position, say intentions.",
                            $"Rollnetz Kutaisi: Abweichung -> einmal hold position nach 10 s: {rt.Dist(far.Item1, far.Item2):0} m, " + string.Join(" | ", got.Select(g => $"{g.T} {g.M.Text}")));
                        // too slow (standing off the route): nothing
                        var st = W(rn.X, rn.Z); st.Tick(K(rn.X, rn.Z, 8), none, 1);
                        Chk(Enumerable.Range(2, 30).All(q => st.Tick(K(far.Item1, far.Item2, 2), none, q).Count == 0), "Rollnetz Kutaisi: Stillstand abseits des Rollwegs bleibt still");
                        // taxi guidance on the network: progressive along the shortest way -> silent (no left/right, no clock); backwards -> "wrong way, turn around" with the route after 8 s; "say again taxi" -> the route; 90 s stopped on the taxiway -> asked once
                        bool Rw(double x, double z) => ku.OnRunway(x, z);
                        var pth = ku.Net.PathTo((rn.X, rn.Z), hd, ku.Net.Spread(hd, ku.AlongRunway)!, ku.AlongRunway);
                        Telemetry KH(double x, double z, double kt, (double X, double Z) to) => new(ku.Elev, 0, kt * Kt, Math.Atan2(to.Z - z, to.X - x), x, z, 0, 0, 760);
                        Chk(pth is { Count: > 5 }, $"Rollnetz Kutaisi: Weg Rampe Nord - Warteplatz ({pth?.Count} Punkte)");
                        if (pth is { Count: > 5 })
                        {
                            var pg = W(rn.X, rn.Z); pg.ProgStart(true, 0.5); pg.taxiSaid = "taxi to RnTest via Alpha";
                            var said = new List<string>(); double tq = 0;
                            for (int i = 0; i + 1 < pth.Count; i++) if (Dist(pth[i].X, pth[i].Z, hd.X, hd.Z) > 150 && !Rw(pth[i].X, pth[i].Z)) said.AddRange(pg.Tick(KH(pth[i].X, pth[i].Z, 8, pth[i + 1]), none, tq += 11).Select(m => m.Text));
                            Chk(!said.Any(x => x.Contains("turn") || x.Contains("wrong way") || x.Contains("o'clock") && !x.Contains("hold short")), "Rollnetz Kutaisi: keine Richtungsansagen auf dem Weg: " + string.Join(" | ", said));
                            var ag = pg.OnTranscript("Kutaisi Ground, Enfield 11, say again taxi route", KH(pth[2].X, pth[2].Z, 0, pth[3]), none, tq + 1);
                            Chk(ag.Count == 1 && ag[0].Text == "Enfield one one, I say again, taxi to RnTest via Alpha.", "Rollnetz Kutaisi: say again taxi: " + J(ag));
                            int mi = pth.Count / 3;
                            var bk = W(pth[mi].X, pth[mi].Z); bk.ProgStart(true, 0.5); bk.taxiSaid = "taxi to RnTest via Alpha";
                            var bs = Enumerable.Range(1, 20).SelectMany(q => bk.Tick(KH(pth[mi].X, pth[mi].Z, 8, pth[mi - 1]), none, q).Select(m => (q, m.Text))).ToList();
                            Chk(bs.Count == 1 && bs[0].q >= 9 && bs[0].Text.EndsWith("wrong way, turn around, taxi to RnTest via Alpha."), "Rollnetz Kutaisi: falsche Richtung: " + string.Join(" | ", bs.Select(b => $"{b.q} {b.Text}")));
                            if (pth.Skip(1).FirstOrDefault(p => ku.Spots.All(sp => Dist(sp.X, sp.Z, p.X, p.Z) > 150) && Dist(p.X, p.Z, rn.X, rn.Z) > 150 && Dist(p.X, p.Z, hd.X, hd.Z) > 200 && !Rw(p.X, p.Z)) is { } sp)
                            {
                                var sk = W(rn.X, rn.Z); var spots0 = ku.Spots.ToList(); if (ku.Spots.Count == 0) ku.Spots.Add((rn.X, rn.Z, 1, 68));   // without mission data no stands: every position counts as stand
                                var ss = Enumerable.Range(1, 200).SelectMany(q => sk.Tick(K(sp.X, sp.Z, 0), none, q).Select(m => (q, m.Text))).ToList();
                                ku.Spots.Clear(); ku.Spots.AddRange(spots0);
                                Chk(ss.Count == 1 && ss[0].q > 90 && ss[0].Text.Contains("stopped on the taxiway"), "Rollnetz Kutaisi: Stillstand auf dem Rollweg: " + string.Join(" | ", ss.Select(b => $"{b.q} {b.Text}")));
                            }
                        }
                    }
                    // over the holding point towards the runway: once; at the holding point itself: silent
                    double lh = (hd.Z - e7.ThrZ) * e7.Dx - (hd.X - e7.ThrX) * e7.Dz, sg = Math.Sign(lh);
                    var over = W(hd.X, hd.Z);
                    var qh = over.Tick(K(hd.X, hd.Z, 5), none, 1);
                    var qo = over.Tick(K(hd.X + sg * 18 * e7.Dz, hd.Z - sg * 18 * e7.Dx, 5), none, 2);
                    var q2 = over.Tick(K(hd.X + sg * 19 * e7.Dz, hd.Z - sg * 19 * e7.Dx, 5), none, 3);
                    Chk(qh.Count == 0 && qo.Count == 1 && qo[0].Text.Contains("hold position") && q2.Count == 0, "Rollnetz Kutaisi: über den Warteplatz -> einmal hold position: " + J(qh) + " / " + J(qo) + " / " + J(q2));
                    n += 6;
                }
                finally { ku.Holds.Remove("RnTest"); }
            }
        }

        // Issue #51: edge node index >= 0x80000000 became a negative int, passed the range check and crashed Skipped/Spread; synthetic .rn4: nodes at 400/600, edges before
        {
            var rb = new byte[800];
            void W(int o, double v) => BitConverter.GetBytes(v).CopyTo(rb, o);
            void WU(int o, uint v) => BitConverter.GetBytes(v).CopyTo(rb, o);
            void Edge(int p, uint a, uint b) { WU(p - 16, a); WU(p - 12, b); WU(p - 4, 2); W(p, 5000); W(p + 16, 5000); W(p + 24, 5100); W(p + 40, 5000); }
            Edge(100, 0, 1);
            Edge(166, 0xFFFFFFFE, 1);
            for (int k = 0; k < 2; k++)
            {
                int p = 400 + 200 * k;
                W(p - 96, 1); W(p - 56, 1); W(p - 16, 1); W(p, 5000 + 100 * k); W(p + 16, 5000); W(p + 24, 1);
            }
            var rf = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dcstc-rn51-" + Environment.ProcessId + ".rn4");
            try
            {
                File.WriteAllBytes(rf, rb);
                var net = Rollnetz.Read(rf);
                Chk(net != null && net.Nodes.Length == 2 && net.Edges.Length == 1 && net.Edges.All(e => e.A >= 0 && e.B >= 0 && e.A < net.Nodes.Length && e.B < net.Nodes.Length), "Rollnetz: Kante mit Index >= 0x80000000 verworfen: " + net?.Edges.Length);
                try { Chk(net?.RouteTo((5000, 5000), (5100, 5000), (a, b) => false) is { Lines.Count: 1 }, "Rollnetz: RouteTo über das Netz"); }
                catch (Exception ex) { Chk(false, "Rollnetz: RouteTo wirft " + ex.GetType().Name); }
                n += 2;
            }
            finally { File.Delete(rf); }
        }

        // Issue #60: Andersen (X~10000/Z~14000) has zero-filled blocks in the .rn4 that looked like edges ((0,0,0) points, valid a/b): 1828 of 2992 edges, shortcuts in the path search
        {
            var rb = new byte[800];
            void W(int o, double v) => BitConverter.GetBytes(v).CopyTo(rb, o);
            void WU(int o, uint v) => BitConverter.GetBytes(v).CopyTo(rb, o);
            void Edge(int p, double x, double z) { WU(p - 16, 0); WU(p - 12, 1); WU(p - 4, 2); W(p, x); W(p + 16, z); W(p + 24, x + 100); W(p + 40, z); }   // #62: polyline as long as the 100 m between the nodes
            Edge(100, 10000, 14000);
            WU(166 - 16, 0); WU(166 - 12, 1); WU(166 - 4, 2);   // zero-filled block: valid a/b/n, points (0,0,0)
            for (int k = 0; k < 2; k++)
            {
                int p = 400 + 200 * k;
                W(p - 96, 1); W(p - 56, 1); W(p - 16, 1); W(p, 10000 + 100 * k); W(p + 16, 14000); W(p + 24, 1);
            }
            var rf = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dcstc-rn60-" + Environment.ProcessId + ".rn4");
            try
            {
                File.WriteAllBytes(rf, rb);
                var net = Rollnetz.Read(rf);
                Chk(net != null && net.Nodes.Length == 2 && net.Edges.Length == 1 && net.Edges[0].Poly[0].Item1 > 1, "Rollnetz #60: Nullblock ist keine Kante: " + net?.Edges.Length);
                n++;
            }
            finally { File.Delete(rf); }
        }

        // Issue #62 (Andersen): a runway crossing of several short edges (both middle nodes on the runway) must stay passable, only edges ALONG the runway are skipped
        if (all.FirstOrDefault(a => a.Name == "Kutaisi" && a.Charted) is { } k62)
        {
            var r62 = k62.End("07");
            (double X, double Z) P(double s, double l) => (r62.CX + s * r62.Dx + l * r62.Dz, r62.CZ + s * r62.Dz - l * r62.Dx);
            var nd = new List<(double X, double Z)>();
            int N(double s, double l) { nd.Add(P(s, l)); return nd.Count - 1; }
            var ed = new List<(int A, int B, (double X, double Z)[] Poly, double Len)>();
            void E(int a, int b) => ed.Add((a, b, new[] { nd[a], nd[b] }, Dist(nd[a].X, nd[a].Z, nd[b].X, nd[b].Z)));
            int nA = N(0, -60), nR1 = N(0, -4), nR2 = N(0, 4), nS = N(0, 60);        // crossing 1: middle piece 8 m across the runway
            E(nA, nR1); E(nR1, nR2); E(nR2, nS);
            int nA2 = N(100, -60), nR3 = N(100, -3), nR4 = N(100, 2), nS2 = N(100, 60);   // crossing 2: middle piece 5 m
            E(nA2, nR3); E(nR3, nR4); E(nR4, nS2);
            int nD1 = N(r62.Len / 2 + 200, -60), nD2 = N(r62.Len / 2 + 200, 60);      // detour around the runway end
            E(nA, nD1); E(nD1, nD2); E(nD2, nS);
            int nL1 = N(-600, -5), nL2 = N(-500, -5);                                   // along the runway, 100 m
            E(nL1, nL2);
            var net62 = new Rollnetz { Nodes = nd.ToArray(), Edges = ed.ToArray() };
            var dS = net62.Spread(nd[nS], k62.AlongRunway, 1);
            var dS2 = net62.Spread(nd[nS2], k62.AlongRunway, 1);
            var dL = net62.Spread(nd[nL1], k62.AlongRunway, 1);
            Chk(dS != null && dS[nA] < 200 && dS2 != null && dS2[nA2] < 200, $"Rollnetz #62: Bahnkreuzung aus mehreren Kanten bleibt befahrbar: {dS?[nA]:0} / {dS2?[nA2]:0} m");
            var path62 = dS == null ? null : net62.PathTo(P(0, -55), nd[nS], dS, k62.AlongRunway, 20);
            Chk(path62 != null && path62.Any(p => Math.Abs((p.X - r62.CX) * r62.Dz - (p.Z - r62.CZ) * r62.Dx) < 5) && path62.Max(p => Math.Abs((p.X - r62.CX) * r62.Dx + (p.Z - r62.CZ) * r62.Dz)) < 50,
                "Rollnetz #62: Weg von Norden führt über die Bahn, nicht außen herum: " + path62?.Count);
            Chk(dL != null && dL[nL2] > 1e9 && k62.AlongRunway(nd[nL1], nd[nL2]) && !k62.AlongRunway(nd[nR1], nd[nR2]) && !k62.AlongRunway(nd[nA], nd[nR1]), "Rollnetz #62: Kante längs der Bahn bleibt ausgelassen, Querstücke nicht");
            n += 3;
        }

        // Issue #62 with the real nets (DCS needed): Sochi-Adler crossing, Batumi along-runway edge; Read drops edges shorter than half their node distance
        foreach (var (fname, check) in new (string, Action<Airfield>)[] {
            ("Sochi-Adler", f =>
            {
                var s = f.Net!; var a = s.Nodes.Length > 69 ? s.Nodes[55] : default; var b = s.Nodes.Length > 69 ? s.Nodes[69] : default;
                if (Dist(a.X, a.Z, -163872, 462905) > 5 || Dist(b.X, b.Z, -163972, 463561) > 5) { Console.WriteLine("--   Rollnetz #62 Sochi: Netz weicht ab (Test übersprungen)"); return; }
                var d = s.Spread(a, f.AlongRunway, 1);
                Chk(d != null && d[69] < 2000, $"Rollnetz #62 Sochi-Adler: Stand 55 - Stand 69 über die Bahnkreuzung {d?[69]:0} m");
                n++;
            }),
            ("Batumi", f =>
            {
                var s = f.Net!; var ok = s.Nodes.Length > 30 && s.Edges.Any(e => e.A == 27 && e.B == 28 || e.A == 28 && e.B == 27);
                if (!ok) { Console.WriteLine("--   Rollnetz #62 Batumi: Netz weicht ab (Test übersprungen)"); return; }
                var e2 = s.Edges.First(e => e.A == 27 && e.B == 28 || e.A == 28 && e.B == 27);
                var d = s.Spread(s.Nodes[27], f.AlongRunway, 1);
                Chk(f.AlongRunway(s.Nodes[27], s.Nodes[28]) && d != null && d[28] > e2.Len + 1, $"Rollnetz #62 Batumi: Kante 27-28 längs der Bahn bleibt ausgelassen: {d?[28]:0} m, Kante {e2.Len:0} m");
                n++;
            }) })
            if (all.FirstOrDefault(a => a.Name == fname && a.Charted) is { } rf62)
            {
                Rollnetz.LoadAll(new[] { rf62 }, Program.DcsDir());
                if (rf62.Net == null) Console.WriteLine($"--   Rollnetz #62 {fname}: DCS fehlt (Test übersprungen)");
                else check(rf62);
            }
        if (all.FirstOrDefault(a => a.Name == "Kutaisi" && a.Charted) is { } kr62)
        {
            Rollnetz.LoadAll(new[] { kr62 }, Program.DcsDir());
            if (kr62.Net == null) Console.WriteLine("--   Rollnetz #62 Read: DCS fehlt (Test übersprungen)");
            else
            {
                var bad = kr62.Net.Edges.Count(e => { var d = Dist(kr62.Net.Nodes[e.A].X, kr62.Net.Nodes[e.A].Z, kr62.Net.Nodes[e.B].X, kr62.Net.Nodes[e.B].Z); return e.Len < 0.5 * d && d > 20; });
                Chk(bad == 0, $"Rollnetz #62 Read: {bad} Kanten kürzer als die halbe Knotenentfernung (Fehllesung)");
                n++;
            }
        }

        if (err.Count > 0) throw new Exception("PlatzTest: " + string.Join(" | ", err));
        Console.WriteLine($"OK   PlatzTest: {all.Count(a => a.Charted)} Plätze mit Platzverfahren, {n} Prüfungen (Seite, Höhe, CRP, Initial, Ausflug, exit_only, Knickpunkt, Übergabe, Rollweg {nTaxi} Rampe x Bahn, Warteplatz, Backtrack, Standname)");
    }
}
