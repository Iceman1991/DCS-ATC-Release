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
            var (plans, cs, bad) = FlightPlans.Load("""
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
            Chk(rc.Any(m => m.Text.Contains("cleared to Bty via the Fyttr departure, flight plan North Ranges, climb and maintain") && m.Text.Contains("expect flight level one niner zero") && m.Text.Contains("squawk"))
                && w.fplan?.Plan.Name == "NORTH RANGES" && w.depRoute?.Pts.Select(p => p.Fix).SequenceEqual(new[] { "ALPHA", "BTY" }) == true && w.dest == null && w.depClr,
                "#79 Freigabe aus dem Flugplan (für das Rufzeichen hinterlegt): " + J(rc));
            var rt = w.OnTranscript("Kutaisi Tower, Enfield 11, ready for departure", G0(), none, 20);
            Chk(rt.Any(m => m.Text.Contains("after departure fly the Fyttr departure, then flight plan route")), "#79 Startfreigabe: " + J(rt));

            var w2 = Hold();
            var (rb, rn, rs) = (w2.OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan bad", G0(), none, 10), Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan zulu", G0(), none, 10),
                                Hold().OnTranscript("Kutaisi Ground, Enfield 11, request clearance, flight plan sochi", G0(), none, 10));
            Chk(rb.Any(m => m.Text.Contains("unable flight plan Bad")) && w2.Reason?.Hint?.Contains("NOWHERE") == true && rn.Any(m => m.Text.Contains("no flight plan on file"))
                && rs.Any(m => m.Text.Contains("departs from Sochi Adler")), "#79 unbekannter Punkt / Plan / anderer Startplatz: " + J(rb) + " / " + J(rn) + " / " + J(rs) + " / " + w2.Reason?.Hint);

            // end of the departure (last fix flown, beyond 15 NM): handover to the plan's agency, then the return leg
            (w.Phase, w.handedOff, w.depRoute, w.nav) = (Phase.Away, true, null, null);
            var far = e.At(-e.Len - 20 * NM, 0);
            Telemetry Air((double X, double Z) p, double alt) => new(k.Elev + alt, alt, 300 * Kt, e.Hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
            var ho = w.Tick(Air(far, 5000), none, 400).ToList();
            Chk(ho.Any(m => m.Text.Contains("radar service terminated, contact Nellis Control three eight five decimal four")) && FlightPlans.Returning.Contains("Enfield 1-1") && w.fplan == null,
                "#79 Übergabe am Ende des Abflugs an Nellis Control: " + J(ho));
            var back = w.OnTranscript("Kutaisi Approach, Enfield 11, checking in, inbound", Air(far, 5000), none, 900);
            Chk(back.Any(m => m.Text.Contains("cleared Apex recovery")), "#79 Rückweg: nach dem Wiedereinchecken die Recovery aus dem Flugplan: " + J(back));
        }
        finally { All = all0; FlightPlans.SetMission(null); FlightPlans.Active.Clear(); FlightPlans.Returning.Clear(); }
        if (err.Count > 0) throw new Exception("Flugpläne: " + string.Join(" / ", err));
    }
}
