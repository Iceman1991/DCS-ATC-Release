namespace DcsTheatreControl;

public partial class Tower
{
    /// #79 (LtJaeger): flight plans stage 1. File/mission format with errors per entry, route string (departure, fixes, handover marker, recovery and its transition),
    /// plan by name ("flight plan range 2 3 4") or filed for the callsign (flight Enfield 1 = Enfield 1-1), clearance from the plan (limit = last fix before the handover,
    /// cruise level, departure), unknown plan / unknown fix refused with a hint, takeoff clearance "then flight plan route", handover to the agency at the end of the departure,
    /// return leg: the next check-in at the plan's airfield gets the plan's recovery.
    public static void FlightPlanTest()
    {
        var err = new List<string>();
        void Chk(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) err.Add(what); }
        var none = Array.Empty<Traffic>();
        string J(IEnumerable<Msg> ms) => string.Join(" / ", ms.Select(m => m.Text));
        var all0 = All;
        var k = Airfield.Kutaisi();
        var e = k.End("25");
        var (pa, pb, pc) = (e.At(-e.Len - 6 * NM, 0), e.At(-e.Len - 25 * NM, 4 * NM), e.At(-e.Len - 40 * NM, 0));
        k.Departures["FYTTR"] = new("FYTTR", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) });
        k.Departures["FLEX"] = new("FLEX", new[] { "25" }, "", new[] { ("ALPHA", pa.X, pa.Z, 0.0, "", 0.0) });
        k.Routes["APEX"] = new("APEX", new[] { "25" }, k.Crp.Keys.First(), new[] { ("APEX", pb.X, pb.Z, 0.0, "", 0.0) });
        k.Holds["BTY"] = (pc.X, pc.Z, new[] { "25" });
        var hp = e.At(150, 100);
        Telemetry G0() => new(k.Elev, 0, 0, e.Hdg * Math.PI / 180, hp.X, hp.Z, 0, 0, 760);
        Tower Hold() { var w = new Tower(k, "Enfield 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(G0(), none, 0); (w.Phase, w.Runway, w.home) = (Phase.TaxiOut, "25", k.Ramps[0]); return w; }
        try
        {
            All = new List<Airfield> { k };
            var (plans, cs, bad, _) = FlightPlans.Load("""
                {
                  // comments and a trailing comma are fine
                  "callsigns": { "ENFIELD-1": "NORTH RANGES", "COLT-2": "NOPE" },
                  "flightplans": {
                    "NORTH RANGES": { "rules": "IFR", "from": "Kutaisi", "to": "UGKO", "route": "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX", "level": 190, "handover_agency": "Nellis Control", "handover_freq": 385.4, "tankers": ["AR641A"] },
                    "RANGE 234": { "from": "Kutaisi", "route": "FYTTR..BTY..*R234*", "level": 150 },
                    "BAD": { "from": "Kutaisi", "route": "FYTTR..NOWHERE", "rules": "XYZ" },
                    "NOROUTE": { "from": "Kutaisi" },
                  },
                }
                """);
            Chk(plans.Count == 3 && cs.Count == 2 && bad.Count == 3 && bad.Any(b => b.Contains("XYZ")) && bad.Any(b => b.Contains("NOROUTE")) && bad.Any(b => b.Contains("NOPE"))
                && plans["NORTH RANGES"] is { Level: 190, Agency: "Nellis Control", AgencyFreq: 385.4, Rules: "IFR" } && plans["north ranges"].Tankers is ["AR641A"],
                $"#79 Datei: 3 Pläne, Fehler je Eintrag: {string.Join(" | ", bad)}");
            var leg = FlightPlans.Parse(plans["NORTH RANGES"].Route, k, k, All);
            Chk(leg is { Departure: "FYTTR", Hand: "RANGE", Recovery: "APEX", Out: ["BTY"], Back: [], RecFixes: ["BTY"], Bad: [] }
                && FlightPlans.Parse("FYTTR..NOWHERE..*X*", k, k, All).Bad is ["NOWHERE"] && FlightPlans.Parse("BTY..APEX", k, k, All) is { Departure: null, Out: ["BTY"], Recovery: "APEX" },
                $"#79 Route: Departure {leg.Departure}, hin {string.Join(",", leg.Out)}, Übergabe {leg.Hand}, Recovery {leg.Recovery} über {string.Join(",", leg.RecFixes)}");

            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "callsigns": { "ENFIELD-1": "NORTH RANGES" }, "flightplans": { "NORTH RANGES": { "from": "Kutaisi", "to": "UGKO", "route": "FLEX.FYTTR..BTY..*RANGE*..BTY.APEX", "level": 190, "handover_agency": "Nellis Control", "handover_freq": 385.4 }, "RANGE 234": { "from": "Kutaisi", "route": "FYTTR..BTY..*R234*" }, "BAD": { "from": "Kutaisi", "route": "FYTTR..NOWHERE" }, "SOCHI": { "from": "Sochi-Adler", "route": "FYTTR" } } }""").RootElement);
            Chk(FlightPlans.Named(Normalize("request clearance, flight plan North Ranges"))?.Name == "NORTH RANGES" && FlightPlans.Named(Normalize("request clearance flightplan range 234"))?.Name == "RANGE 234"
                && FlightPlans.Named(Normalize("request clearance to Batumi")) == null && FlightPlans.ForCallsign("Enfield 1-1")?.Name == "NORTH RANGES" && FlightPlans.ForCallsign("Enfield 1-2")?.Name == "NORTH RANGES"
                && FlightPlans.ForCallsign("Colt 1-1") == null, "#79 Plan nach Name (auch Ziffern einzeln) und nach Rufzeichen (Flug Enfield 1)");

            var w = Hold();
            var rc = w.OnTranscript("Kutaisi Ground, Enfield 11, request clearance", G0(), none, 10);
            Chk(rc.Any(m => m.Text.Contains("cleared to Bty via the Fyttr departure, then as filed, climb and maintain") && !m.Text.Contains("North Ranges") && m.Text.Contains("expect flight level one niner zero") && m.Text.Contains("squawk"))
                && w.fplan?.Plan.Name == "NORTH RANGES" && w.depRoute?.Pts.Select(p => p.Fix).SequenceEqual(new[] { "ALPHA", "BTY" }) == true && w.dest == null && w.depClr,
                "#79 Freigabe aus dem Flugplan (für das Rufzeichen hinterlegt): " + J(rc));
            var rt = w.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 20);
            Chk(rt.Any(m => m.Text.Contains("after departure fly the Fyttr departure, then flight plan route")), "#79 Startfreigabe: " + J(rt));

            var w2 = Hold();
            var (rb, rn, rs) = (w2.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan bad", G0(), none, 10), Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan zulu", G0(), none, 10),
                                Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan sochi", G0(), none, 10));
            Chk(rb.Any(m => m.Text.Contains("unable flight plan Bad")) && w2.Reason?.Hint?.Contains("NOWHERE") == true && rn.Any(m => m.Text.Contains("no flight plan on file"))
                && rs.Any(m => m.Text.Contains("departs from Sochi Adler")), "#79 unbekannter Punkt / Plan / anderer Startplatz: " + J(rb) + " / " + J(rn) + " / " + J(rs) + " / " + w2.Reason?.Hint);

            // #79 (LtJaeger 2026-12-15): last fix of the departure passed 2.5 NM abeam -> counts as flown, no "proceed direct" back to it
            {
                var wp = Hold();
                wp.OnTranscript("Kutaisi Ground, Enfield 11, request clearance", G0(), none, 10);
                var dr = wp.depRoute!; var (a0, b0) = ((dr.Pts[0].X, dr.Pts[0].Z), (dr.Pts[1].X, dr.Pts[1].Z));
                double ux = b0.Item1 - a0.Item1, uz = b0.Item2 - a0.Item2, ul = Math.Sqrt(ux * ux + uz * uz); (ux, uz) = (ux / ul, uz / ul);
                var pos = (X: b0.Item1 + ux * 2.5 * NM - uz * 2.5 * NM, Z: b0.Item2 + uz * 2.5 * NM + ux * 2.5 * NM);
                (wp.Phase, wp.handedOff, wp.depAt, wp.nav, wp.navName, wp.lastVector, wp.fplan) = (Phase.Away, true, 1, b0, "Bty", 0, null);   // without plan handover (that comes 10 NM before, test below)
                var hd = Math.Atan2(uz, ux); if (hd < 0) hd += 2 * Math.PI;
                var t1 = new Telemetry(k.Elev + 5000, 5000, 300 * Kt, hd, pos.X, pos.Z, 0, 0, 760); (wp.lastTel, wp.lastSeen) = (t1, 299);   // same flight, no respawn
                var pm = wp.Tick(t1, none, 300).ToList();
                var pos2 = (X: pos.X + ux * 3 * NM, Z: pos.Z + uz * 3 * NM);
                pm.AddRange(wp.Tick(new Telemetry(k.Elev + 5000, 5000, 300 * Kt, hd, pos2.X, pos2.Z, 0, 0, 760), none, 305));
                Chk(!pm.Any(m => m.Text.Contains("Bty")) && wp.depAt == 2, $"#79 letzter Abflugpunkt 2.5 NM seitlich passiert = geflogen, kein Zurückschicken (depAt {wp.depAt}): " + J(pm));
            }
            // #79 (LtJaeger 2026-12-16): handover to the plan's agency about 10 NM before the clearance limit, not at it; 12 NM before: not yet
            {
                var wh = Hold();
                wh.OnTranscript("Kutaisi Ground, Enfield 11, request clearance", G0(), none, 10);
                var dr = wh.depRoute!; var (a0, b0) = ((dr.Pts[0].X, dr.Pts[0].Z), (dr.Pts[1].X, dr.Pts[1].Z));
                double ux = b0.Item1 - a0.Item1, uz = b0.Item2 - a0.Item2, ul = Math.Sqrt(ux * ux + uz * uz); (ux, uz) = (ux / ul, uz / ul);
                var hd = Math.Atan2(uz, ux); if (hd < 0) hd += 2 * Math.PI;
                Telemetry Before(double nm) => new(k.Elev + 5000, 5000, 300 * Kt, hd, b0.Item1 - ux * nm * NM, b0.Item2 - uz * nm * NM, 0, 0, 760);
                (wh.Phase, wh.handedOff, wh.depAt, wh.nav, wh.navName, wh.lastVector, wh.lastTel, wh.lastSeen) = (Phase.Away, true, 1, b0, "Bty", 299, Before(12), 299);
                var h12 = wh.Tick(Before(12), none, 300).ToList();
                var h8 = wh.Tick(Before(8), none, 310).ToList();
                Chk(!h12.Any(m => m.Text.Contains("Nellis Control")) && h8.Any(m => m.Text.Contains("radar service terminated, contact Nellis Control three eight five decimal four")) && FlightPlans.Returning.Contains("Enfield 1-1"),
                    "#79 Übergabe 10 NM vor der Freigabegrenze (12 NM: noch nicht): " + J(h12) + " / " + J(h8));
                FlightPlans.Returning.Clear();
            }
            // end of the departure (last fix flown, beyond 15 NM): handover to the plan's agency, then the return leg
            (w.Phase, w.handedOff, w.depRoute, w.nav) = (Phase.Away, true, null, null);
            var far = e.At(-e.Len - 20 * NM, 0);
            Telemetry Air((double X, double Z) p, double alt) => new(k.Elev + alt, alt, 300 * Kt, e.Hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
            var ho = w.Tick(Air(far, 5000), none, 400).ToList();
            Chk(ho.Any(m => m.Text.Contains("radar service terminated, contact Nellis Control three eight five decimal four")) && FlightPlans.Returning.Contains("Enfield 1-1") && w.fplan == null,
                "#79 Übergabe am Ende des Abflugs an Nellis Control: " + J(ho));
            var back = w.OnTranscript("Kutaisi Approach, Enfield 11, checking in, inbound", Air(far, 5000), none, 900);
            Chk(back.Any(m => m.Text.Contains("cleared Apex recovery")), "#79 Rückweg: nach dem Wiedereinchecken die Recovery aus dem Flugplan: " + J(back));

            // #79 (LtJaeger, 2026-12-10): own waypoints in the plan file / mission, no chart entry needed; bad entries are named
            var zp = e.At(-e.Len - 30 * NM, -5 * NM);
            var (_, _, pbad, ppts) = FlightPlans.Load($$"""{ "points": { "ZULU": [{{zp.X.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, {{zp.Z.ToString(System.Globalization.CultureInfo.InvariantCulture)}}], "YANKEE": "42°10.0'N 042°20.0'E", "XRAY": "somewhere" } }""");
            Chk(ppts.Count == 2 && pbad is [var pb1] && pb1.Contains("XRAY"), "#79 Wegpunkte: 2 gültig, XRAY abgelehnt: " + string.Join(" | ", pbad));
            Chk(FlightPlans.Parse("FYTTR..ZULU..*X*", k, k, All).Bad is ["ZULU"], "#79 ohne Wegpunktliste ist ZULU unbekannt");
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse($$"""{ "points": { "zulu": [{{zp.X.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, {{zp.Z.ToString(System.Globalization.CultureInfo.InvariantCulture)}}], "YANKEE": "42°10.0'N 042°20.0'E" }, "flightplans": { "WP": { "from": "Kutaisi", "route": "FYTTR..ZULU..YANKEE..*X*" } } }""").RootElement);
            var wl = FlightPlans.Parse("FYTTR..ZULU..YANKEE..*X*", k, k, All);
            var wr = FlightPlans.DepRoute(wl, k, All, "25");
            Chk(wl.Bad.Length == 0 && wr?.Pts.Select(p => p.Fix).SequenceEqual(new[] { "ALPHA", "ZULU", "YANKEE" }) == true && Math.Abs(wr.Pts[1].X - zp.X) < 1 && Math.Abs(wr.Pts[1].Z - zp.Z) < 1,
                "#79 Wegpunkte aus der Mission: Route über ZULU ([x, z]) und YANKEE (Breite/Länge) ohne Chart-Eintrag: " + string.Join(",", wl.Bad) + " / " + string.Join(",", wr?.Pts.Select(p => p.Fix) ?? Array.Empty<string>()));

            // #79 (LtJaeger, 2026-12-12): handover block over several points, both spellings; VFR "at or below"
            var hb = FlightPlans.Parse("FYTTR..BTY..*DOG-S..DOG-C..DOG-N..R-61*..BTY.APEX", k, k, All);
            var hb2 = FlightPlans.Parse("FYTTR..BTY..*DOG-S*..*DOG-C*..*R-61*..BTY.APEX", k, k, All);
            Chk(hb is { Hand: "DOG-S..DOG-C..DOG-N..R-61", Out: ["BTY"], Back: [], Recovery: "APEX", Bad: [] } && hb2 is { Hand: "DOG-S..DOG-C..R-61", Bad: [] }
                && FlightPlans.Parse("FYTTR..*A*..BTY..*B*", k, k, All) is { Hand: "A", Back: ["BTY"], Bad: ["*B*"] },
                $"#79 Übergabeblock: {hb.Hand} ({string.Join(",", hb.Bad)}) / {hb2.Hand} ({string.Join(",", hb2.Bad)})");
            var (lp, _, lbad, _) = FlightPlans.Load("""{ "flightplans": { "V1": { "rules": "VFR", "from": "Kutaisi", "route": "BTY", "level": { "below": 100 } }, "V2": { "from": "Kutaisi", "route": "BTY", "level": "at or below 95" }, "V3": { "from": "Kutaisi", "route": "BTY", "level": "high" } } }""");
            Chk(lp["V1"] is { Level: 100, Below: true } && lp["V2"] is { Level: 95, Below: true } && lp["V3"] is { Level: 0, Below: false } && lbad is [var lb1] && lb1.Contains("V3"),
                "#79 Höhe \"at or below\": " + string.Join(" | ", lbad));
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "flightplans": { "LOW RANGE": { "rules": "VFR", "from": "Kutaisi", "route": "FYTTR..BTY..*R234*", "level": { "below": 100 } } } }""").RootElement);
            var rv = Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan low range", G0(), none, 10);
            Chk(rv.Any(m => m.Text.Contains("cleared VFR departure") && m.Text.Contains("maintain at or below 10000")), "#79 VFR-Freigabe mit \"at or below\": " + J(rv));

            // #79 (LtJaeger, 2026-12-12): short radio names per plan
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "flightplans": { "KLSV-FLEX-DOGBONE-R61": { "from": "Kutaisi", "route": "BTY", "say": ["R61", "dogbone north"] }, "KLSV-FLEX-R61-DOGBONE": { "from": "Kutaisi", "route": "BTY", "say": "dogbone south" } } }""").RootElement);
            Chk(Normalize("request clearance, flat panel north ranges") == "request clearance flight plan north ranges", "#79 flat panel = flight plan: " + Normalize("request clearance, flat panel north ranges"));
            Chk(FlightPlans.Named(Normalize("request clearance to R61, flight plan"))?.Name == "KLSV-FLEX-DOGBONE-R61" && FlightPlans.Named(Normalize("request clearance, flight plan dogbone south"))?.Name == "KLSV-FLEX-R61-DOGBONE"
                && FlightPlans.Named(Normalize("request clearance, flight plan dogbone north"))?.Name == "KLSV-FLEX-DOGBONE-R61" && FlightPlans.Named(Normalize("request clearance to R 61 flight plan"))?.Name == "KLSV-FLEX-DOGBONE-R61" && FlightPlans.Named(Normalize("request clearance to R61")) == null,
                "#79 Kurznamen \"say\" für den Funk: " + Normalize("request clearance to R61, flight plan"));
            // #79 (LtJaeger 2026-12-13): callsigns may name a plan by a "say" name; "flight plan on request" without a name = the plan filed for the callsign
            var (_, _, sbad, _) = FlightPlans.Load("""{ "callsigns": { "RAIDER-1": "Gate 1 DREAM" }, "flightplans": { "KLSV-DREAM4-GATE1": { "from": "Kutaisi", "route": "BTY", "say": ["CAP SOUTH DREAM", "GATE 1 DREAM"] } } }""");
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "callsigns": { "ENFIELD-1": "Gate 1 DREAM" }, "flightplans": { "KLSV-DREAM4-GATE1": { "from": "Kutaisi", "route": "BTY", "say": ["CAP SOUTH DREAM", "GATE 1 DREAM"] } } }""").RootElement);
            var ror = Hold().OnTranscript("Kutaisi Ground, Enfield 1, request clearance, flight plan on request", G0(), none, 10);
            Chk(sbad.Count == 0 && FlightPlans.ForCallsign("Enfield 1-1")?.Name == "KLSV-DREAM4-GATE1" && ror.Any(m => m.Text.Contains("as filed")) && !ror.Any(m => m.Text.Contains("no flight plan")),
                "#79 callsigns mit say-Namen, \"flight plan on request\": " + string.Join(" | ", sbad) + " / " + J(ror));
            // #99 (LucaMoretti89): IFF codes per plan instead of a random squawk; wrong codes are reported
            var (qp, _, qbad, _) = FlightPlans.Load("""{ "flightplans": { "Q1": { "from": "Kutaisi", "route": "BTY", "squawk": "4289" }, "Q2": { "from": "Kutaisi", "route": "BTY", "squawk": "7700", "mode1": "48" } } }""");
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "callsigns": { "ENFIELD-1": "SQ" }, "flightplans": { "SQ": { "from": "Kutaisi", "route": "BTY", "squawk": "4216", "mode1": "23" } } }""").RootElement);
            var wq = Hold();
            var rq = wq.OnTranscript("Kutaisi Ground, Enfield 11, request clearance", G0(), none, 10);
            var rqb = wq.OnTranscript("Cleared to BTY as filed, climb and maintain 3000, squawk mode one two three, mode three four two one six, Enfield 1-1", G0(), none, 14);
            Chk(rq.Any(m => m.Text.Contains("squawk mode one two three, mode three four two one six")) && wq.Squawk == "4216" && qbad.Count == 3 && qp["Q1"].Squawk == null && qp["Q2"] is { Squawk: null, Mode1: null } && rqb.Any(m => m.Text.Contains("readback correct")),
                "#99 IFF-Codes aus dem Flugplan: " + string.Join(" | ", qbad) + " / " + J(rq) + " / " + J(rqb));
            // #99 (LtJaeger): codes per callsign in "callsigns"/preplanned.jsonc, the plan itself stays shared
            var (_, qcs, qcb, _) = FlightPlans.Load("""{ "callsigns": { "A-1": { "plan": "X", "squawk": "9999" }, "B-1": { "squawk": "1234" } }, "flightplans": { "X": { "from": "Kutaisi", "route": "BTY" } } }""");
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "callsigns": { "Enfield 1-1": { "plan": "SHARED", "squawk": "5301", "mode1": "12" }, "Enfield 1-2": "SHARED" }, "flightplans": { "SHARED": { "from": "Kutaisi", "route": "BTY", "squawk": "4000" } } }""").RootElement);
            var (c11, c12) = (FlightPlans.ForCallsign("Enfield 1-1"), FlightPlans.ForCallsign("Enfield 1-2"));
            Chk(c11 is { Name: "SHARED", Squawk: "5301", Mode1: "12" } && c12 is { Squawk: "4000", Mode1: null } && qcb.Count == 1 && qcs.Count == 2,
                $"#99 Codes je Rufzeichen: {c11?.Squawk}/{c11?.Mode1}, {c12?.Squawk} / " + string.Join(" | ", qcb));
            // #99 (LtJaeger 2026-12-21): only callsign and codes ("plan": ""), no plan: the normal clearance uses the codes, no "not found" error
            var (_, ocs, obad, _) = FlightPlans.Load("""{ "callsigns": { "VIKING 1-1": { "plan": "", "squawk": "6101", "mode1": "21" }, "TRIDENT 5-1": { "plan": "", "squawk": "6501", "mode1": "" } } }""");
            FlightPlans.SetMission(System.Text.Json.JsonDocument.Parse("""{ "callsigns": { "Enfield 1-1": { "plan": "", "squawk": "6101", "mode1": "21" } } }""").RootElement);
            var wo = Hold();
            var ro = wo.OnTranscript("Kutaisi Ground, Enfield 11, request IFR clearance to Senaki", G0(), none, 10);
            Chk(obad.Count == 0 && ocs.Count == 2 && FlightPlans.ForCallsign("Enfield 1-1") == null && wo.Squawk == "6101" && ro.Any(m => m.Text.Contains("mode one two one, mode three six one zero one")),
                "#99 nur Rufzeichen und Codes: " + string.Join(" | ", obad) + " / " + J(ro));
        }
        finally { All = all0; FlightPlans.SetMission(null); FlightPlans.Active.Clear(); FlightPlans.Returning.Clear(); }
        if (err.Count > 0) throw new Exception("Flugpläne: " + string.Join(" / ", err));
    }
}
