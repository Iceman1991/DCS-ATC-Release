namespace DcsTheatreControl;
static partial class Program
{
    /// A4: alert / scramble. Player parked at an alert field, enemy enters the range -> one scramble call, tower clears him with priority (others hold), after takeoff the station checks him in.
    static void QraTest()
    {
        var (st0, gci0, qra0, mv0, clk0, th0, wm0) = (Ops.Stations, Ops.Gci, Ops.Qra, Ops.MagVar, Carrier.Clock, Airfield.Theatre, Warbirds.Mode);
        var fails = new List<string>();
        void Chk(bool ok, string what) { if (ok) Console.WriteLine("OK   " + what); else { fails.Add(what); Console.WriteLine("FAIL " + what); } }
        try
        {
            var fld = Airfield.Kutaisi();
            var rw = fld.Main;
            var e = fld.End(rw);
            double Hd = e.Hdg * Math.PI / 180;
            var (ap, hs) = (e.At(0, 400), e.At(0, 150));
            var none = Array.Empty<Traffic>();
            Ops.MagVar = 6; Carrier.Clock = 36000;
            var rec = new Ops.Station("Darkstar", "FPS-117", fld.X + 30 * NM, fld.Z, true, 262.1, new()) { Name = "Darkstar" };
            (Ops.Stations, Ops.Gci, Ops.Qra) = (new() { [2] = new() { rec } }, new() { 2 }, new() { new QraEntry { Field = "Kutaisi", Side = "blue" } });
            Pilot Pl(string unit, string cs, (double X, double Z) pos, Phase ph, string type = "FA-18C_hornet", bool heli = false)
            {
                var p = new Pilot { Unit = unit, Callsign = cs, Type = type, Heli = heli, Tel = new Telemetry(fld.Elev, 0, 0, Hd, pos.X, pos.Z, 0, 0, 0) };
                p.Active = new Tower(fld, cs);
                p.Active.Load(new Tower.State(ph, rw, null, false, false, 0, null, "", false, false, false, false, null, 0, 0, null, false, false, null, null, 0, false), p.Tel, 0);
                return p;
            }
            Traffic Mig(int id, double nm, double alt = 6096, double dz = 0) => new(id, "MiG-21Bis", fld.X + nm * NM, fld.Z + dz, alt, Math.PI, 250, "Red " + id, "", true, 1);
            List<Tx> Scr(Pilot p, List<Pilot> all, IReadOnlyList<Traffic> tr, double now)
            {
                Prep(p, p.Active!, all);
                return p.Ops.Scramble(MeOf(p), p.Active!, tr, now) is { } sc ? ScrambleTx(p, p.Active!, sc) : new();
            }

            // enemy outside 80 NM: nothing; inside: exactly one call with vector (bearing field -> contact, magnetic), angels of the contact, station and frequency
            var pA = Pl("PA", "Enfield 1-1", ap, Phase.Parked);
            var pB = Pl("PB", "Colt 1-1", hs, Phase.TaxiOut);
            var both = new List<Pilot> { pA, pB };
            var far = Scr(pA, both, new[] { Mig(77, 90) }, 1);
            var calls = new List<Tx>();
            for (int i = 0; i < 30; i++) calls.AddRange(Scr(pA, both, new[] { Mig(77, 79 - i) }, 2 + i));   // one raid flies on into the range: still one scramble
            Chk(far.Count == 0 && calls.Count == 2 && calls[0].Text == "Enfield one one, scramble, scramble, vector three five four, angels 20, buster, contact Darkstar two six two decimal one." && calls[0].Role == "Tower",
                $"A4 Alarmstart: Feind in 80 NM -> genau ein Aufruf mit Vektor, Angels, Station ({far.Count}/{calls.Count}: {string.Join(" | ", calls.Select(c => c.Text))})");
            // the tower: priority departure right away, the other player at the holding point is held, then released after liftoff
            Chk(calls.Count == 2 && calls[1].Text.StartsWith("Enfield one one, scramble departure, runway ") && calls[1].Text.EndsWith("cleared for takeoff, contact Darkstar airborne.") && pA.Active!.Phase == Phase.ClearedTakeoff,
                $"A4 Tower: Alarmstart-Freigabe mit Vorrang ({calls.LastOrDefault()?.Text})");
            Prep(pB, pB.Active!, both);
            var held = pB.Active!.OnTranscript("Kutaisi Tower, Colt 1-1, ready for departure", pB.Tel, none, 40).Select(m => m.Text).ToList();
            pA.Tel = pA.Tel! with { Ias = 15, X = ap.X + 5 };   // taxiing to the runway: the clearance stays (no withdrawal, no timeout)
            Prep(pA, pA.Active!, both); var taxi = pA.Active.Tick(pA.Tel, none, 200).Select(m => m.Text).ToList();
            Prep(pB, pB.Active!, both); var still = pB.Active.Tick(pB.Tel, none, 201).Select(m => m.Text).ToList();
            Chk(held is [var h0] && h0.Contains("hold short") && h0.Contains("scramble departure in progress") && taxi.Count == 0 && pA.Active.Phase == Phase.ClearedTakeoff && still.Count == 0,
                $"A4 Tower: anderer Verkehr wartet, Freigabe bleibt beim Rollen ({string.Join(" | ", held)} / {taxi.Count} / {pA.Active.Phase} / {still.Count})");
            // airborne: tower lets him go quietly, the other one is cleared, the station checks him in as if he had called, debriefing line with the time
            rec.Seen.Add(pA.Unit.GetHashCode());
            pA.Tel = pA.Tel! with { AltMsl = fld.Elev + 200, Agl = 200, Ias = 160, X = e.At(3000, 0).X, Z = e.At(3000, 0).Z };
            Prep(pA, pA.Active!, both); var up = pA.Active.Tick(pA.Tel, none, 210).Select(m => m.Text).ToList();
            Prep(pB, pB.Active!, both); var go = pB.Active.Tick(pB.Tel, none, 211).Select(m => m.Text).ToList();
            var chk = pA.Ops.Tick(MeOf(pA), none, 215).Select(c => c.Station + ": " + c.Text).ToList();
            Chk(up.Count == 0 && !pA.Active.Scramble && go.Count == 1 && go[0].Contains("cleared for takeoff") && chk.Count == 1 && chk[0].StartsWith("Darkstar: Enfield one one, Darkstar, radar contact")
                && pA.Ops.Debrief.Any(d => d.Contains("09:56:27") && d.Contains("213 s")) && pA.Ops.Tick(MeOf(pA), none, 216).All(c => !c.Text.Contains("checking")),
                $"A4 nach dem Start: Übergabe an die Station, Check-in, Debriefing ({string.Join(" | ", up)} / {string.Join(" | ", go)} / {string.Join(" | ", chk)} / {string.Join(" | ", pA.Ops.Debrief)})");

            // cool-down and once per contact: the same raid does not scramble again, a new one after the pause does
            var o = new Ops(); var tw = new Tower(fld, "Enfield 1-1"); var pq = Pl("PQ", "Enfield 1-1", ap, Phase.Parked);
            Ops.Me MeQ() => MeOf(pq);
            var r1 = o.Scramble(MeQ(), pq.Active!, new[] { Mig(1, 50) }, 10);
            var r2 = o.Scramble(MeQ(), pq.Active!, new[] { Mig(2, 50) }, 100);   // other contact, within the pause
            var r3 = o.Scramble(MeQ(), pq.Active!, new[] { Mig(1, 50) }, 1000);   // same contact, pause over
            var r4 = o.Scramble(MeQ(), pq.Active!, new[] { Mig(3, 50) }, 1000);   // new contact
            Chk(r1 != null && r2 == null && r3 == null && r4 != null, $"A4: ein Kontakt einmal, dann Pause ({r1 != null}/{r2 != null}/{r3 != null}/{r4 != null})");
            // own side, neutral and far contacts do not scramble; a red alert entry does not apply to a blue player
            Ops.Qra = new() { new QraEntry { Field = "Kutaisi", Side = "red" } };
            var rs = new Ops().Scramble(MeQ(), pq.Active!, new[] { Mig(1, 50) }, 10);
            Ops.Qra = new() { new QraEntry { Field = "Kutaisi", Side = "blue", RangeNm = 30 } };
            var rn = new Ops().Scramble(MeQ(), pq.Active!, new[] { Mig(1, 50) }, 10);
            Ops.Qra = new() { new QraEntry { Field = "Kutaisi", Side = "blue" } };
            Chk(rs == null && rn == null, $"A4: Gegenseite/RangeNm nicht ausgelöst ({rs != null}/{rn != null})");

            // module gci off: no scramble, no alert by voice
            LoadModules("core,atc,awacs,m4");
            var off = new Ops().Scramble(MeQ(), pq.Active!, new[] { Mig(1, 50) }, 10);
            var offV = pq.Active!.OnTranscript("Kutaisi Tower, Enfield 1-1, alert five", pq.Tel, none, 1).Select(m => m.Text).ToList();
            LoadModules(null);
            Chk(off == null && !pq.Active.Alert && !offV.Any(t => t.Contains("alert five")), $"A4: Modul gci aus -> kein Alarmstart, kein Alert-Status ({off != null}/{pq.Active.Alert}/{string.Join("|", offV)})");

            // helicopter: no scramble
            var ph = Pl("PH", "Dodge 1-1", ap, Phase.Parked, "UH-1H", true);
            var hel = Scr(ph, new() { ph }, new[] { Mig(1, 50) }, 10);
            Chk(hel.Count == 0, $"A4: Hubschrauber wird nicht alarmiert ({hel.Count})");

            // voice: "alert five" / "set alert status" sets the status at a field without config entry, "cancel alert" takes it back; on alert -> scramble
            Ops.Qra = new();
            var pv = Pl("PV", "Enfield 1-1", ap, Phase.Parked);
            var noAlert = Scr(pv, new() { pv }, new[] { Mig(1, 50) }, 10);
            var say = pv.Active!.OnTranscript("Kutaisi Tower, Enfield 1-1, alert five", pv.Tel, none, 20).Select(m => m.Text).ToList();
            bool on1 = pv.Active.Alert;
            var cancel = pv.Active.OnTranscript("Kutaisi Tower, Enfield 1-1, cancel alert", pv.Tel, none, 30).Select(m => m.Text).ToList();
            bool on2 = pv.Active.Alert;
            var say2 = pv.Active.OnTranscript("Kutaisi Tower, Enfield 1-1, set alert status", pv.Tel, none, 40).Select(m => m.Text).ToList();
            var yes = Scr(pv, new() { pv }, new[] { Mig(1, 50) }, 50);
            Chk(noAlert.Count == 0 && say is ["Enfield one one, roger, alert five."] && on1 && cancel is ["Enfield one one, roger, alert cancelled."] && !on2 && say2.Count == 1 && yes.Count == 2,
                $"A4 Sprache: alert five / cancel alert / set alert status ({noAlert.Count} / {string.Join("|", say)} / {on1} / {string.Join("|", cancel)} / {on2} / {string.Join("|", say2)} / {yes.Count})");
            bool wOn = TextOn("Ground: alert five");
            LoadModules("core,atc,m4");
            bool wOff = TextOn("Ground: alert five");
            LoadModules(null);
            Chk(Wheel.All.First(i => i.Label == "Ground").Sub!.Any(i => i.Text == "Ground: alert five") && wOn && !wOff, "A4 Funkrad: Eintrag nur mit Modul gci");

            // A4b: priority departure on request ("request scramble departure" and variants), no alert and no radar trigger needed
            Ops.Qra = new();
            List<string> Req(Pilot p, List<Pilot> all, IReadOnlyList<Traffic> tr, double now, string say, bool emg = false)
            {
                Prep(p, p.Active!, all);
                p.Active!.OtherEmergency = emg;
                if (p.Active.IntentOf(say, p.Tel) == "scramblereq") p.Active.ScrHint = p.Ops.ScrambleHint(MeOf(p), p.Active, tr, now);
                return p.Active.OnTranscript(say, p.Tel, tr, now).Select(m => m.Text).ToList();
            }
            var ok4 = true; var said4 = new List<string>();
            foreach (var ph4 in new[] { "request scramble departure", "request scramble", "request immediate departure", "request priority departure" })
            {
                var pr = Pl("PR", "Enfield 1-1", ap, Phase.Parked);
                var rr = Req(pr, new() { pr }, none, 300, $"Kutaisi Tower, Enfield 1-1, {ph4}");
                ok4 &= rr is [var r0] && r0.StartsWith("Enfield one one, scramble departure approved, taxi runway ") && r0.EndsWith("airborne.") && !r0.Contains("vector") && pr.Active!.Scramble && pr.Active.Phase == Phase.ClearedTakeoff;
                said4.Add(string.Join("|", rr));
            }
            Chk(ok4, $"A4b: vier Formulierungen -> Alarmstart-Freigabe am Boden ({string.Join(" / ", said4)})");
            var rA4 = Pl("RA", "Enfield 1-1", ap, Phase.Parked); var rB4 = Pl("RB", "Colt 1-1", hs, Phase.TaxiOut);
            var all4 = new List<Pilot> { rA4, rB4 };
            Req(rA4, all4, none, 300, "Kutaisi Tower, Enfield 1-1, request scramble departure");
            var held4 = Req(rB4, all4, none, 301, "Kutaisi Tower, Colt 1-1, ready for departure");
            rA4.Tel = rA4.Tel! with { AltMsl = fld.Elev + 200, Agl = 200, Ias = 160, X = e.At(3000, 0).X, Z = e.At(3000, 0).Z };
            Prep(rA4, rA4.Active!, all4); rA4.Active!.Tick(rA4.Tel, none, 310);
            Prep(rB4, rB4.Active!, all4); var go4 = rB4.Active!.Tick(rB4.Tel, none, 311).Select(m => m.Text).ToList();
            Chk(held4 is [var h4] && h4.Contains("scramble departure in progress") && go4.Count == 1 && go4[0].Contains("cleared for takeoff"), $"A4b: anderer Verkehr wartet, nach dem Start frei ({string.Join("|", held4)} / {string.Join("|", go4)})");
            var pH4 = Pl("PHH", "Enfield 2-1", hs, Phase.HoldShort);
            var vec4 = Req(pH4, new() { pH4 }, new[] { Mig(1, 50) }, 400, "Kutaisi Tower, Enfield 2-1, request scramble departure");
            Chk(vec4 is [var v4] && v4 == "Enfield two one, scramble departure, runway " + Tower.RwSay(pH4.Active!.Runway) + ", cleared for takeoff, vector three five four, angels 20, contact Darkstar airborne.",
                $"A4b: Gegner im Radarbild -> Vektor in der Freigabe ({string.Join("|", vec4)})");
            var pE4 = Pl("PE", "Enfield 3-1", ap, Phase.Parked);
            var em4 = Req(pE4, new() { pE4 }, none, 500, "Kutaisi Tower, Enfield 3-1, request scramble departure", true);
            var st4 = pE4.Active!.Tick(pE4.Tel, none, 510).Select(m => m.Text).ToList();
            bool early4 = pE4.Active.Scramble;
            pE4.Active.OtherEmergency = false;
            var af4 = pE4.Active.Tick(pE4.Tel, none, 520).Select(m => m.Text).ToList();
            Chk(em4 is [var e4] && e4.Contains("unable, emergency in progress, expect delay") && !early4 && !st4.Any(s => s.Contains("scramble")) && af4.Any(s => s.Contains("scramble departure approved")) && pE4.Active.Scramble,
                $"A4b: Notfall hat Vorrang, danach Freigabe ({string.Join("|", em4)} / {string.Join("|", st4)} / {string.Join("|", af4)})");
            var pHe = Pl("PHE", "Dodge 1-1", ap, Phase.Parked, "UH-1H", true);
            var he4 = Req(pHe, new() { pHe }, none, 600, "Kutaisi Tower, Dodge 1-1, request scramble departure");
            Chk(he4 is [var hh4] && hh4.Contains("cleared for takeoff from present position"), $"A4b: Hubschrauber startet von der Position ({string.Join("|", he4)})");
            bool aOn = TextOn("Tower: request scramble departure");
            LoadModules("core,gci,m4");
            bool aOff = TextOn("Tower: request scramble departure");
            LoadModules(null);
            Chk(Wheel.All.First(i => i.Label == "Tower").Sub!.Where(i => i.Sub != null).Any(i => i.Sub!.Any(s => s.Text == "Tower: request scramble departure")) && aOn && !aOff, "A4b Funkrad: Eintrag nur mit Modul atc");

            // Warbirds (WWII map, coastal radar): short wording
            Ops.Qra = new() { new QraEntry { Field = "Kutaisi" } };
            Warbirds.Mode = "auto"; Airfield.Theatre = "Normandy";
            var pw = Pl("PW", "Mustang 1-1", ap, Phase.Parked, "P-51D");
            var bf = new Traffic(5, "Bf-109K-4", fld.X + 40 * NM, fld.Z, 4572, Math.PI, 150, "Red 5", "", true, 1);
            var wb = Scr(pw, new() { pw }, new[] { bf }, 10);
            Chk(wb.Count == 2 && wb[0].Text == "Mustang one one, scramble! Angels one-five, vector three-five-four, bandits 40 miles." && wb[1].Text.Contains("scramble departure") && wb[1].Text.Contains("contact Fighter Control airborne"),
                $"A4 Warbirds: kurze Meldung ({string.Join(" | ", wb.Select(c => c.Text))})");
            var pw2 = Pl("PW2", "Mustang 2-1", ap, Phase.Parked, "P-51D");
            var wr = Req(pw2, new() { pw2 }, none, 700, "Kutaisi Tower, Mustang 2-1, request scramble");
            Chk(wr is [var w4] && w4.StartsWith("Kutaisi Tower, scramble, cleared to take off."), $"A4b Warbirds: kurzer Wortlaut ({string.Join("|", wr)})");
        }
        finally
        {
            (Ops.Stations, Ops.Gci, Ops.Qra, Ops.MagVar, Carrier.Clock, Airfield.Theatre, Warbirds.Mode) = (st0, gci0, qra0, mv0, clk0, th0, wm0);
            LoadModules(null);
        }
        if (fails.Count > 0) throw new Exception("Alarmstart: " + fails.Count + " Pruefungen fehlgeschlagen");
    }
}
