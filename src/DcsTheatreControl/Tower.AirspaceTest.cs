namespace DcsTheatreControl;

public partial class Tower
{
    /// #90 (rmac7664): FAA airspace terms. Chart "airspace" B/C/D/E or config AirspaceTerms (auto = class D on Nevada/Marianas): "remain at or below … until clear of the Delta",
    /// no "report leaving" for the pilot, the controller calls "leaving Kutaisi Delta airspace, radar service terminated"; transit "transition approved" and "clear of the Delta" by the controller;
    /// "clear of the Delta" from the pilot is understood; ICAO fields keep "control zone".
    public static void AirspaceTest()
    {
        var err = new List<string>();
        void Chk(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) err.Add(what); }
        var none = Array.Empty<Traffic>();
        string J(IEnumerable<Msg> ms) => ms.Count() == 0 ? "(still)" : string.Join(" / ", ms.Select(m => $"{m.Role}: {m.Text}"));
        var (all0, th0, terms0) = (All, Airfield.Theatre, Program.Cfg.AirspaceTerms);
        var k = Airfield.Kutaisi();
        var e = k.End("25");
        var hp = e.At(150, 100);
        Telemetry Hp() => new(k.Elev, 0, 0, e.Hdg * Math.PI / 180, hp.X, hp.Z, 0, 0, 760);
        Telemetry Air((double X, double Z) p, double alt, double hdg) => new(k.Elev + alt, alt, 200 * Kt, hdg * Math.PI / 180, p.X, p.Z, 0, 0, 760);
        Tower Hold() { var w = new Tower(k, "Wichita 5-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) }; w.Tick(Hp(), none, 0); (w.Phase, w.Runway) = (Phase.TaxiOut, "25"); return w; }
        try
        {
            All = new List<Airfield> { k };
            (Airfield.Theatre, Program.Cfg.AirspaceTerms) = ("Caucasus", "auto");
            var icao = Hold().OnTranscript("Kutaisi Tower, Wichita 5-1, ready for departure", Hp(), none, 10);
            Chk(!k.Faa && J(icao).Contains("control zone") && !J(icao).Contains("Delta"), "#90 ICAO (Caucasus): Startfreigabe mit control zone: " + J(icao));
            Airfield.Theatre = "Nevada";
            Chk(k.Faa && k.ClassWord == "Delta", "#90 auto: Nevada = Klasse D");
            k.AirspaceSet = "CTR";
            Chk(!k.Faa, "#90 Chart \"airspace\": \"CTR\" schlägt die Karte");
            k.AirspaceSet = "D";
            var w = Hold();
            var faa = w.OnTranscript("Kutaisi Tower, Wichita 5-1, ready for departure", Hp(), none, 10);
            Chk(J(faa).Contains("remain at or below") && J(faa).Contains("until clear of the Delta") && !J(faa).Contains("control zone"), "#90 FAA: Startfreigabe: " + J(faa));
            Chk(w.ZoneOf == "Kutaisi Delta airspace" && w.Zone == "Delta airspace", "#90 Wörter: " + w.ZoneOf);

            // VFR departure checked in inside the airspace: no "report leaving", the controller calls the exit
            var inside = e.At(-e.Len - 2 * NM, 0);
            w.Tick(Air(inside, 1500, e.Hdg), none, 100);
            (w.Phase, w.zoneReport, w.handedOff, w.depClr, w.vfrDep, w.Squawk) = (Phase.Away, true, true, false, false, "4677");
            var rc = w.AirRc(Air(inside, 1500, e.Hdg));
            Chk(!rc.Contains("report") && rc.Contains("Continue as cleared"), "#90 FAA: Check-in ohne report leaving: " + rc);
            var outside = e.At(-e.Len - w.CtrM - NM, 0);
            var bye = w.Tick(Air(outside, 2500, e.Hdg), none, 200).ToList();
            Chk(J(bye).Contains("leaving Kutaisi Delta airspace, radar service terminated") && !w.zoneReport, "#90 FAA: Lotse meldet das Verlassen: " + J(bye));

            // pilot reports it anyway in FAA words: understood
            var w2 = Hold();
            w2.Tick(Air(inside, 1500, e.Hdg), none, 290);
            (w2.Phase, w2.zoneReport, w2.handedOff, w2.Squawk) = (Phase.Away, true, true, "4677");
            var cl = w2.OnTranscript("Kutaisi Approach, Wichita 5-1, clear of the Delta", Air(inside, 1500, e.Hdg), none, 300);
            Chk(!w2.zoneReport && J(cl).Contains("frequency change approved"), "#90 \"clear of the Delta\" verstanden: " + J(cl));

            // transit: "transition approved", no report asked, the controller calls "clear of the Delta"
            var w3 = new Tower(k, "Wichita 5-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            var far = e.At(-e.Len - 8 * NM, 0);
            w3.Tick(Air(far, 5000, e.Hdg), none, 0); w3.Phase = Phase.Away;
            var tr = w3.OnTranscript("Kutaisi Approach, Wichita 5-1, request transit northbound", Air(far, 5000, e.Hdg), none, 10);
            Chk(J(tr).Contains("transition approved, overhead the field northbound at or above") && !J(tr).Contains("report clear"), "#90 FAA: Durchflug: " + J(tr));
            w3.transitIn = true;
            var tx = w3.Tick(Air(e.At(w3.CtrM + NM, 0), 5000, e.Hdg), none, 400).ToList();
            Chk(J(tx).Contains("clear of the Delta, frequency change approved") && w3.transitFt == null, "#90 FAA: Lotse meldet clear of the Delta: " + J(tx));
            k.AirspaceSet = "B";
            Chk(new Tower(k, "Wichita 5-1").ZoneOf == "Kutaisi Bravo airspace", "#90 Klasse B");
        }
        finally { (All, Airfield.Theatre, Program.Cfg.AirspaceTerms) = (all0, th0, terms0); }
        if (err.Count > 0) throw new Exception("Luftraum: " + string.Join(" / ", err));
    }
}
