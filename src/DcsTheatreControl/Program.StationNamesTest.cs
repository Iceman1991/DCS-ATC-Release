namespace DcsTheatreControl;
static partial class Program
{
    /// Discord (Jaeger, 2026-12-08): own station names per controller in frequencies.jsonc ("Names"). Creech has only a Tower, Approach/Departure is Nellis Control
    /// on the Nellis Approach frequency: station names, Departure takes the Approach name, no duplicate warning for one radar, the frequency goes to the field
    /// of the sender (current field, otherwise the nearest), "Nellis Control, …" in a call reaches Creech Approach near Creech and Nellis near Nellis, not after "contact",
    /// the reply names "Nellis Control", invalid entries one line each.
    static void StationNamesTest()
    {
        var (fs0, log0, all0) = (Fields, SimLog, Tower.All);
        var kut = Airfield.Kutaisi();
        var fails = new List<string>();
        void Chk(bool ok, string what) { if (ok) Console.WriteLine("OK   " + what); else { fails.Add(what); Console.WriteLine("FAIL " + what); } }
        Airfield Fs(string name, double nm, double uhf, double vhf) { var a = Airfield.FromDcs(name, kut.X + nm * NM, kut.Z, 570, new[] { ("21", 0.0, kut.X + nm * NM, kut.Z, 3000.0) }); (a.Uhf, a.Vhf) = (uhf, vhf); a.Side = 2; return a; }
        var (nel, cre) = (Fs("Nellis", 0, 327.0, 132.55), Fs("Creech", 30, 360.6, 118.3));
        List<Tx> Take() { var l = new List<Tx>(); while (SayQueue.TryTake(out var t)) l.Add(t); return l; }
        try
        {
            (SimLog, Fields) = (new(), new() { nel, cre });
            Tower.All = Fields;
            Take();
            var (cfg, err) = OwnFreqs("""
                {
                  "Nellis": { "Approach": 385.4, "Names": { "Approach": "Nellis Control" } },
                  "Creech": { "Tower": 360.6, "Approach": 385.4, "Names": { "approach": "Nellis  Control" } },
                }
                """, "Nevada");
            var bad = ApplyFreqs(Fields, cfg);
            Chk(err == null && bad.Count == 0 && cre.StationOf("Approach") == "Nellis Control" && cre.StationOf("Departure") == "Nellis Control" && cre.StationOf("Tower") == "Creech Tower"
                && nel.StationOf("Ground") == "Nellis Ground", $"Stationsnamen: Creech Approach/Departure = Nellis Control, Tower bleibt, keine Doppelt-Warnung für ein Radar: {err} {string.Join(" | ", bad)}");

            var pc = new Pilot { Unit = "N1", Callsign = "Enfield 1-1", Gid = 3, Tel = new Telemetry(1500, 900, 250, 0, cre.X + 8 * NM, cre.Z, 0, 0, 0) };
            var pn = new Pilot { Unit = "N2", Callsign = "Colt 1-1", Gid = 4, Tel = new Telemetry(1500, 900, 250, 0, nel.X - 8 * NM, nel.Z, 0, 0, 0) };
            var (rc, rn, rx) = (FreqRoute(385.4, null, pc), FreqRoute(385.4, null, pn), FreqRoute(385.4, null));
            Chk(rc == (cre, "Approach") && rn == (nel, "Approach") && rx.Via == nel, $"385.4 (ein Radar für zwei Plätze) geht an den Platz des Senders: bei Creech {rc}, bei Nellis {rn}, ohne Sender {rx}");

            var (ac, an, ack) = (OwnNames("Nellis Control, Enfield 1-1, inbound for landing", pc.Tel, null, null), OwnNames("nellis control, colt 1-1, inbound", pn.Tel, null, null),
                                 OwnNames("Contact Nellis Control 385.4, Enfield 1-1", pc.Tel, null, null));
            Chk(ac == "Creech Approach, Enfield 1-1, inbound for landing" && an == "Nellis Approach, colt 1-1, inbound" && ack == "Contact Nellis Control 385.4, Enfield 1-1",
                $"\"Nellis Control\" im Spruch: bei Creech -> Creech Approach, bei Nellis -> Nellis Approach, nach contact unverändert: {ac} / {an} / {ack}");

            // #95 (Lt_Jaeger diagnostics 20.12.): near Creech, Creech on the frequency, "request strike recovery" = Nellis route STRYK (say STRIKE) -> Nellis, not "Unable Strike recovery, not on file"
            nel.Routes["STRYK"] = new Airfield.Route("STRYK", new[] { "21" }, "", new[] { ("STRYK", nel.X + 20 * NM, nel.Z, 9500.0, "at or above", 0.0) }, new[] { "STRIKE", "STRIKE RECOVERY" });
            var (sr, sl) = (OwnNames("Nellis Control, Raider 1-1. Checking in, request, strike recovery.", pc.Tel, cre, cre), OwnNames("Nellis Control, Enfield 1-1, inbound for landing", pc.Tel, cre, cre));
            nel.Routes.Remove("STRYK");
            Chk(sr == "Nellis Approach, Raider 1-1. Checking in, request, strike recovery." && sl == "Creech Approach, Enfield 1-1, inbound for landing",
                $"#95: \"Nellis Control\" + Strike Recovery bei Creech -> Nellis (Route STRYK), ohne Route bleibt Creech: {sr} / {sl}");

            pc.CalledOn = 385.4;
            Request(pc, "Nellis Control, Enfield 1-1, inbound for landing", "T", false, cre);
            var ask = Take().Where(t => t.Role != "Info").ToList();
            // #100 (rmac7664): one approach for two fields, landing call without a field, no flow, no departure field: "say airfield for landing"; the answer "Creech" carries out the call there
            Chk(ask.Count == 1 && ask[0].Text.EndsWith(", Nellis Control, say airfield for landing.") && ask[0].Station == "Nellis Control" && pc.FieldAsk != null,
                $"#100 gemeinsamer Anflug ohne Platz: say airfield for landing: {string.Join(" | ", ask.Select(t => $"{t.Role} {t.Station}: {t.Text}"))}");
            Request(pc, "Nellis Control, Enfield 1-1, Creech", "T", false, cre);
            var rep = Take().Where(t => t.Role != "Info").ToList();
            Chk(rep.Count > 0 && rep[0].Station == "Nellis Control" && rep[0].Text.Contains("Nellis Control") && pc.Active?.F == cre,
                $"Spruch an Nellis Control bei Creech: Creech antwortet als Nellis Control: {string.Join(" | ", rep.Select(t => $"{t.Role} {t.Station}: {t.Text}"))} (aktiv {pc.Active?.F.Name})");

            // #97 (Lt_Jaeger diagnostics 20261221-1526): near Creech on 385.4, "Nellis Control, request strike recovery" (STRYK route of Nellis) goes to Nellis on the same frequency,
            // not "you are on Creech frequency, contact Nellis Control 385.4" (looped four times)
            nel.Routes["STRYK"] = new Airfield.Route("STRYK", new[] { "21" }, "", new[] { ("STRYK", nel.X + 20 * NM, nel.Z, 9500.0, "at or above", 0.0) }, new[] { "STRIKE", "STRIKE RECOVERY" });
            Take();
            Request(pc, "Nellis Control, Enfield 1-1, inbound, request strike recovery", "T", false, cre);
            nel.Routes.Remove("STRYK");
            var rep97 = Take().Where(t => t.Role != "Info").ToList();
            Chk(rep97.Count > 0 && !rep97.Any(t => t.Text.Contains("you are on")) && pc.Active?.F == nel,
                $"#97 Strike Recovery bei Creech auf 385.4 geht an Nellis, kein Frequenzhinweis: {string.Join(" | ", rep97.Select(t => $"{t.Role} {t.Station}: {t.Text}"))} (aktiv {pc.Active?.F.Name})");

            // #100 (rmac7664): a field named anywhere in the call picks it ("inbound for landing at Nellis" near Creech), not only at the start or before Approach/Tower
            (pc.Active, pc.Pinned, pc.PinFreqs, pc.Fresh) = (null, null, null, null); pc.Towers.Clear(); Take();
            Request(pc, "Nellis Control, Enfield 1-1, inbound for landing at Nellis", "T", false, cre);
            var r100 = Take().Where(t => t.Role != "Info").ToList();
            Chk(r100.Count > 0 && !r100.Any(t => t.Text.Contains("say airfield")) && pc.Active?.F == nel,
                $"#100 Platzname irgendwo im Spruch wählt den Platz: {string.Join(" | ", r100.Select(t => $"{t.Role} {t.Station}: {t.Text}"))} (aktiv {pc.Active?.F.Name})");
            // #100: a field after "of"/"from" is a position ("5 miles south of Creech"), not the field for landing: the named destination wins, without one "say airfield for landing"
            (pc.Active, pc.Pinned, pc.PinFreqs, pc.Fresh, pc.FieldAsk) = (null, null, null, null, null); pc.Towers.Clear(); Take();
            Request(pc, "Nellis Control, Enfield 1-1, 5 miles south of Creech, inbound for landing at Nellis", "T", false, cre);
            var pos100 = Take().Where(t => t.Role != "Info").ToList();
            var posAt = pc.Active?.F.Name;
            (pc.Active, pc.Pinned, pc.PinFreqs, pc.Fresh, pc.FieldAsk) = (null, null, null, null, null); pc.Towers.Clear();
            Request(pc, "Nellis Control, Enfield 1-1, 5 miles south of Creech, inbound for landing", "T", false, cre);
            var pos0 = Take().Where(t => t.Role != "Info").ToList();
            Chk(posAt == "Nellis" && !pos100.Any(t => t.Text.Contains("say airfield")) && pos0.Count == 1 && pos0[0].Text.Contains("say airfield for landing"),
                $"#100 \"south of Creech\" ist eine Position: {posAt}: {string.Join(" | ", pos100.Select(t => t.Text))} // ohne Ziel: {string.Join(" | ", pos0.Select(t => t.Text))}");
            pc.FieldAsk = null;

            // #97 (Lt_Jaeger): airborne near Creech after "radar service terminated" on 385.4 (Nellis and Creech): the field he took off from (Nellis), not the nearest (Creech)
            var srs0 = Srs;
            Srs = new SrsListener(5002, Array.Empty<double>(), _ => false, _ => { });
            Srs.OnServerMessage("""{"MsgType":1,"Clients":[{"ClientGuid":"g77","Name":"x77","RadioInfo":{"unitId":77,"radios":[{"freq":385400000}]}}]}""");
            var ph = new Pilot { Unit = "N7", Callsign = "Trident 5-1", Gid = 7, Id = 77, Tel = new Telemetry(4000, 3500, 300, 0, cre.X + 3 * NM, cre.Z, 0, 0, 0) };
            string Pk() { ph.Active = null; ph.Pinned = null; ph.Fresh = null; ph.LastFq = null; ph.Towers.Clear(); return Pick(ph, null)?.F.Name ?? "-"; }
            var (h0, _) = (Pk(), ph.DepField = "Nellis");
            var h1 = Pk();
            ph.DepField = "Creech"; var h2 = Pk();
            // #97: back on 385.4 from another frequency (range, AWACS): the newly tuned frequency serves both fields, the departure field wins there too
            ph.DepField = "Nellis"; (ph.Active, ph.Pinned, ph.Fresh, ph.LastFq) = (null, null, null, new[] { 251.0 }); ph.Towers.Clear();
            var h3 = Pick(ph, null)?.F.Name ?? "-";
            Srs = srs0;
            Chk(h0 == "Creech" && h1 == "Nellis" && h2 == "Creech" && h3 == "Nellis" && ph.Fresh == nel, $"#97 gemeinsame 385.4 in der Luft: Abflugplatz statt nächster: ohne {h0}, ab Nellis {h1}, ab Creech {h2}, zurückgeschaltet {h3}");
            // #97: a call on 385.4 while another field runs (other radio): the departure field, not the nearest; on the ground the nearest
            var pd = new Pilot { Unit = "N8", Callsign = "Trident 6-1", Gid = 8, DepField = "Nellis", Active = new Tower(kut, "Trident 6-1"), Tel = new Telemetry(4000, 3500, 300, 0, cre.X + 3 * NM, cre.Z, 0, 0, 0) };
            var fd1 = FreqRoute(385.4, null, pd).Via;
            pd.Tel = pd.Tel with { Agl = 0 };
            var fd2 = FreqRoute(385.4, null, pd).Via;
            Chk(fd1 == nel && fd2 == cre, $"#97 Ruf auf 385.4 in der Luft: Abflugplatz {fd1?.Name}, am Boden der nächste {fd2?.Name}");

            // #96 (LtJaeger: "Two airfields with identical Ground freq"): whole calls on 275.8 as they arrive from SRS (FreqRoute, then Request), on the ground at Nellis and at Creech, with the three
            // setups seen there: no own names, Creech Ground named "Nellis Ground" (our advice), both named "Ground" (his setup since 18.12.). The field he stands at answers, also when the call
            // names the other one (its name, or as the destination: since 0.99.4 "Ground, request clearance to Creech" at Nellis got "No airfield ground control here (Creech is too far away)").
            foreach (var (setup, nn, cn) in new[] { ("ohne Namen", "", ""), ("Creech = Nellis Ground", "", "\"Ground\": \"Nellis Ground\", "), ("beide Ground", "\"Ground\": \"Ground\", ", "\"Ground\": \"Ground\", ") })
            {
                var w96 = ApplyFreqs(Fields, OwnFreqs($$"""
                    { "Nellis": { "Ground": 275.8, "Tower": 327.0, "Approach": 385.4, "Names": { {{nn}}"Approach": "Nellis Control" } },
                      "Creech": { "Ground": 275.8, "Tower": 360.6, "Approach": 385.4, "Names": { {{cn}}"Approach": "Nellis Control" } } }
                    """, "Nevada").Own);
                var bad96 = new List<string>(w96);
                foreach (var (at, to) in new[] { (nel, cre), (cre, nel) })
                    foreach (var call in new[] { "Nellis Ground, Enfield 2-1, request taxi", "Ground, Enfield 2-1, request taxi", $"Ground, Enfield 2-1, request clearance to {to.Name}", $"Nellis Ground, Enfield 2-1, request clearance to {to.Name}", $"Ground, Enfield 2-1, request taxi, VFR to {to.Name}" })
                    {
                        var pg = new Pilot { Unit = "N9", Callsign = "Enfield 2-1", Gid = 9, CalledOn = 275.8, Tel = new Telemetry(at.Elev, 0, 0, 0, at.X + 900, at.Z + 600, 0, 0, 760) };
                        var (gv, gr) = FreqRoute(275.8, null, pg);
                        Request(pg, $"{gr}: {call}", "SRS", false, gv);
                        var g96 = Take();
                        if (gv != at || gr != "Ground" || pg.Active?.F != at || g96.Count(t => t.Role == "Ground") != 1 || g96.Any(t => t.Role == "Info" || t.Text.Contains("you are on")) || g96[0].Station != at.StationOf("Ground")
                            || !g96[0].Text.Contains(call.Contains("clearance") ? $"cleared to {to.Name}" : "taxi to holding point"))
                            bad96.Add($"{at.Name}: {call} -> {gv?.Name} {gr}, {pg.Active?.F.Name}: {string.Join(" | ", g96.Select(t => $"{t.Role} {t.Station}: {t.Text}"))}");
                    }
                Chk(bad96.Count == 0, $"#96 gemeinsame Ground-Frequenz 275.8 ({setup}): am Boden antwortet der Platz, an dem man steht, ohne Warnung im Log: {string.Join(" // ", bad96)}");
            }

            // #101 (rmac7664): two towers with different names on one frequency (Bitburg and Hahn 122.1), airborne: a call without the field's name goes to the field he works with, then the field
            // of departure, then the nearest; whole calls as from SRS (FreqRoute, then Request), both orders of the field list, with own frequencies and with the map frequencies only
            var (bit, hahn) = (Fs("Bitburg", 0, 260.0, 122.1), Fs("Hahn", 32, 261.0, 122.1));
            foreach (var (order, own) in new[] { (new List<Airfield> { hahn, bit }, true), (new List<Airfield> { bit, hahn }, true), (new List<Airfield> { hahn, bit }, false) })
            {
                Tower.All = Fields = order;
                var b101 = new List<string>(ApplyFreqs(Fields, own ? OwnFreqs("""{ "Bitburg": { "Tower": 122.1, "Approach": 251.5 }, "Hahn": { "Tower": 122.1, "Approach": 251.5 } }""", "GermanyCW").Own : new()));
                Pilot At(double nm, string? dep = null, double agl = 450) => new() { Unit = "N10", Callsign = "Enfield 3-1", Gid = 10, DepField = dep, Tel = new Telemetry(570 / 3.28 + agl, agl, 250, 0, kut.X + nm * NM, kut.Z, 0, 0, 0) };
                string Call(Pilot q, string call, double mhz = 122.1)
                {
                    Take();
                    q.CalledOn = mhz;
                    var (v, r) = FreqRoute(mhz, null, q);
                    Request(q, $"{r ?? "Tower"}: {call}", "SRS", false, v);
                    var a = Take();
                    if (a.Any(t => t.Text.Contains("you are on"))) b101.Add($"{call}: {a[0].Text}");
                    return q.Active?.F.Name ?? "-";
                }
                void Is(string what, string got, string want) { if (got != want) b101.Add($"{what}: {got} statt {want}"); }
                foreach (var (f, o) in new[] { (bit, hahn), (hahn, bit) })
                {
                    var q = At((f.X - kut.X) / NM + 4);
                    Is($"{f.Name} gerufen", Call(q, $"{f.Name} Tower, Enfield 3-1, initial runway 21"), f.Name);
                    Is($"danach ohne Platznamen ({f.Name})", Call(q, "Enfield 3-1, base, gear down, full stop"), f.Name);
                    q.Tel = q.Tel! with { X = o.X + 3 * NM };
                    Is($"{f.Name} im Anflug, näher an {o.Name}", Call(q, "Enfield 3-1, base, gear down, full stop"), f.Name);
                    Is($"{o.Name} gerufen", Call(q, $"{o.Name} Tower, Enfield 3-1, initial runway 21"), o.Name);
                    Is($"danach ohne Platznamen ({o.Name})", Call(q, "Enfield 3-1, base, gear down, full stop"), o.Name);
                    Is($"erster Ruf ohne Namen bei {f.Name}", Call(At((f.X - kut.X) / NM + 4), "Tower, Enfield 3-1, initial runway 21"), f.Name);
                }
                Is("Abflugplatz Bitburg, 17 NM weg, Hahn 15", Call(At(17, "Bitburg"), "Tower, Enfield 3-1, inbound for landing"), "Bitburg");
                Is("Abflugplatz Hahn, 17 NM weg, Bitburg 15", Call(At(15, "Hahn"), "Tower, Enfield 3-1, inbound for landing"), "Hahn");
                Is("Abflugplatz Bitburg 29 NM weg, 3 NM vor Hahn", Call(At(29, "Bitburg"), "Tower, Enfield 3-1, initial runway 21"), "Hahn");
                if (own) Is("Approach 251.5, zwei Stationen", Call(At(28), "Approach, Enfield 3-1, inbound for landing", 251.5), "Hahn");
                hahn.Side = 1;   // enemy field: the own one answers, whatever is nearer
                Is("Hahn feindlich", Call(new Pilot { Unit = "N11", Callsign = "Enfield 3-1", Gid = 11, Coalition = 2, Tel = At(28).Tel }, "Tower, Enfield 3-1, initial runway 21"), "Bitburg");
                hahn.Side = 2;
                Chk(b101.Count == 0, $"#101 zwei Tower auf 122.1 in der Luft ({(own ? "eigene Frequenzen" : "Kartenfrequenzen")}, {order[0].Name} zuerst), keine Warnung: {string.Join(" // ", b101)}");
            }
            Tower.All = Fields = new() { nel, cre };

            var bad2 = ApplyFreqs(Fields, OwnFreqs("""{ "Creech": { "Names": { "Clearance": "Creech Delivery", "Tower": "1" } }, "Nellis": { "Names": "Nellis Control" } }""", "Nevada").Own);
            Chk(bad2.Count == 3 && bad2.Any(b => b.Contains("\"Clearance\"")) && bad2.Any(b => b.Contains("\"Tower\"")) && bad2.Any(b => b.Contains("Nellis") && b.Contains("Names")) && cre.Names.Count == 0 && cre.StationOf("Approach") == "Creech Approach",
                $"Names fehlerhaft: eine Zeile je Fehler, Kartenname bleibt: {string.Join(" | ", bad2)}");

            var dup = ApplyFreqs(Fields, OwnFreqs("""{ "Nellis": { "Approach": 385.4 }, "Creech": { "Approach": 385.4 } }""", "Nevada").Own);
            Chk(dup.Count == 0, $"#101 dieselbe Frequenz an zwei Plätzen ohne gleiche Namen: keine Warnung mehr: {string.Join(" | ", dup)}");
        }
        finally { ApplyFreqs(Fields, new()); (SimLog, Fields, Tower.All) = (log0, fs0, all0); Take(); }
        if (fails.Count > 0) throw new Exception("Stationsnamen: " + string.Join(" / ", fails));
    }
}
