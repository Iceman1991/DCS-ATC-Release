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
            var rep = Take().Where(t => t.Role != "Info").ToList();
            Chk(rep.Count > 0 && rep[0].Station == "Nellis Control" && rep[0].Text.Contains("Nellis Control") && pc.Active?.F == cre,
                $"Spruch an Nellis Control bei Creech: Creech antwortet als Nellis Control: {string.Join(" | ", rep.Select(t => $"{t.Role} {t.Station}: {t.Text}"))} (aktiv {pc.Active?.F.Name})");

            var bad2 = ApplyFreqs(Fields, OwnFreqs("""{ "Creech": { "Names": { "Clearance": "Creech Delivery", "Tower": "1" } }, "Nellis": { "Names": "Nellis Control" } }""", "Nevada").Own);
            Chk(bad2.Count == 3 && bad2.Any(b => b.Contains("\"Clearance\"")) && bad2.Any(b => b.Contains("\"Tower\"")) && bad2.Any(b => b.Contains("Nellis") && b.Contains("Names")) && cre.Names.Count == 0 && cre.StationOf("Approach") == "Creech Approach",
                $"Names fehlerhaft: eine Zeile je Fehler, Kartenname bleibt: {string.Join(" | ", bad2)}");

            var dup = ApplyFreqs(Fields, OwnFreqs("""{ "Nellis": { "Approach": 385.4 }, "Creech": { "Approach": 385.4 } }""", "Nevada").Own);
            Chk(dup.Count == 1 && dup[0].Contains("385.4"), $"ohne gleiche Namen bleibt die Doppelt-Warnung: {string.Join(" | ", dup)}");
        }
        finally { ApplyFreqs(Fields, new()); (SimLog, Fields, Tower.All) = (log0, fs0, all0); Take(); }
        if (fails.Count > 0) throw new Exception("Stationsnamen: " + string.Join(" / ", fails));
    }
}
