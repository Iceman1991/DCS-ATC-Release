namespace DcsTheatreControl;
static partial class Program
{
    /// #66 Operation Command Service: task zones from the mission (O lines) -> tasking station: briefing with objectives, intel and handover, only tasks of the own side
    /// that are active and suit the aircraft, entering the area, on station, targets gone, task complete (doneflag for the mission, BDA), completed by another pilot,
    /// cancelled by the mission, new tasking, no OCS without task zones; Request on the OCS frequency / from the wheel.
    static void OcsTest()
    {
        var (tasks0, lead0, mv0, name0, freq0, clk0, fs0, all0) = (Ops.Tasks, Ops.Leaders, Ops.MagVar, Ops.OcsName, Ops.OcsFreq, Carrier.Clock, Fields, Tower.All);
        var fails = new List<string>();
        void Chk(bool ok, string what) { if (ok) Console.WriteLine("OK   " + what); else { fails.Add(what); Console.WriteLine("FAIL " + what); } }
        string Txt(List<Ops.Call> l) => string.Join(" | ", l.Select(c => c.Text));
        try
        {
            (Ops.MagVar, Ops.OcsName, Ops.OcsFreq, Carrier.Clock) = (6, "Bossman", 258.5, 36000);
            Ops.NewMission();
            // O lines as DcsTheatreControlMission.lua writes them: unnamed zones get NATO names per type, unknown type is dropped
            var parsed = new List<Ops.OcsTask>();
            foreach (var l in new[] { $"O;0;CAS;{40 * NM};0;3000;;1;3;0;77;Support troops in contact near Gori;Destroy the armour;Return safely", "O;1;SEAD;0;0;1000;;1;0;0;;",
                                      $"O;2;CAP;{60 * NM};{30 * NM};9000;North;1;0;0;;", $"O;0;STRIKE;{20 * NM};{-20 * NM};2000;Delta;0;4;0;;", "O;0;BOMBING;0;0;1;X;1;0;0;;", $"O;0;CAS;{80 * NM};0;3000;;1;0;0;;" })
                if (Ops.TaskLine(l.Split(';'), parsed) is { } t) parsed.Add(t);
            Chk(string.Join(",", parsed.Select(t => $"{t.Side}:{t.Label}:{(t.On ? 1 : 0)}")) == "0:CAS Alpha:1,1:SEAD Alpha:1,2:CAP North:1,0:STRIKE Delta:0,0:CAS Bravo:1"
                && parsed[0].Goals.SequenceEqual(new[] { "Destroy the armour", "Return safely" }) && parsed[0].DoneFlag == "77" && parsed[0].Red == 3 && parsed[0].Brief.StartsWith("Support"),
                "#66 O-Zeilen: Typ, Seite, Name (leer -> Alpha/Bravo je Typ), aktiv, Ziele, doneflag; unbekannter Typ fällt weg: " + string.Join(",", parsed.Select(t => t.Label)));
            Ops.Tasks = parsed;
            Ops.Leaders = new() { new("j1", "jtac", "Axeman 1-1", 2, 41 * NM, 0, 0, 133.5, "", "1688", true) };
            Chk(Ops.RoleOf("bossman enfield 1 1 request tasking") == "OCS" && Ops.RoleOf("boss man enfield 1 1 on station") == "OCS" && Ops.RoleOf("enfield 1 1 request tasking") == "OCS"
                && Ops.RoleOf("overlord enfield 1 1 request tasking") == "AWACS" && Ops.RoleOf("kutaisi tower enfield 1 1 inbound") == null,
                "#66 Rolle: Rufname (auch \"boss man\") oder \"request tasking\" -> OCS, AWACS mit Namen bleibt AWACS");

            var air = new List<Traffic> { new(4, "E-3A", -60 * NM, 0, 9000, 0, 150, "Overlord", "", true, 2) };
            var fields = new List<Airfield>();
            Telemetry At(double x, double z, double agl = 3000) => new(agl, agl, 150, 0, x, z, 0, 0, 0);
            var hawg = new Ops.Me("Hawg 1-1", At(0, 0), "A-10C_2", 2);
            var eagle = new Ops.Me("Dodge 1-1", At(0, 0), "F-15C", 2);
            var heli = new Ops.Me("Hog 2-1", At(0, 0), "UH-1H", 2);
            var red = new Ops.Me("Ivan 1-1", At(0, 0), "Su-25T", 1);
            var (oa, oe, oh, or) = (new Ops(), new Ops(), new Ops(), new Ops());
            var a1 = oa.OnTranscript("OCS", "Bossman, Hawg 1-1, checking in, request tasking", hawg, air, fields, 10);
            Chk(Txt(a1) == "Hawg one one, Bossman, tasking CAS Alpha. Support troops in contact near Gori. Objective one: Destroy the armour. Objective two: Return safely. "
                + "Task area bears three five four, 40 miles. Three enemy ground targets reported in the area. Contact Axeman one one, one three three decimal five, for terminal control. Report on station."
                && a1[0].Freq == 258.5 && a1[0].Station == "Bossman" && a1[0].Role == "OCS" && oa.OcsTaskLabel == "CAS Alpha" && oa.Debrief.Any(d => d.Contains("CAS Alpha")),
                "#66 Auftrag A-10: nächster passender, Kurzbriefing, Ziele, Weg, Lage, Übergabe an JTAC im Gebiet, auf 258.5: " + Txt(a1));
            var e1 = oe.OnTranscript("OCS", "Bossman, Dodge 1-1, request tasking", eagle, air, fields, 10);
            Chk(Txt(e1).StartsWith("Dodge one one, Bossman, tasking CAP North. Task area bears") && Txt(e1).EndsWith("Contact Overlord two five one decimal five for control. Report on station."),
                "#66 Auftrag F-15C: nur CAP, Übergabe an AWACS: " + Txt(e1));
            var h1 = oh.OnTranscript("OCS", "Bossman, Hog 2-1, request CAP tasking", heli, air, fields, 10);
            var h2 = oh.OnTranscript("OCS", "Bossman, Hog 2-1, request tasking", heli, air, fields, 11);
            var r1 = or.OnTranscript("OCS", "Bossman, Ivan 1-1, say available tasks", red, air, fields, 10);
            var l1 = oe.OnTranscript("OCS", "Bossman, Dodge 1-1, say available tasks", eagle, air, fields, 12);
            Chk(Txt(h1).StartsWith("Hog two one, Bossman, tasking CAP North.") && Txt(h2).StartsWith("Hog two one, Bossman, tasking CAP North.") && Txt(r1) == "Ivan one one, Bossman, tasks available: CAS Alpha, SEAD Alpha, CAS Bravo."
                && Txt(l1) == "Dodge one one, Bossman, tasks available: CAS Alpha, CAP North, CAS Bravo.",
                "#66 Typ genannt geht vor, schon im Auftrag -> Briefing nochmal, Liste nur eigene Seite und aktive: " + Txt(h1) + " / " + Txt(r1) + " / " + Txt(l1));
            var s1 = oh.OnTranscript("OCS", "Bossman, Hog 2-1, request SEAD tasking", heli, air, fields, 12);
            var x1 = oe.OnTranscript("OCS", "Bossman, Dodge 1-1, banana split", eagle, air, fields, 12);
            Chk(Txt(s1) == "Hog two one, Bossman, no SEAD tasking at this time. Continue with CAP North." && Txt(x1).EndsWith("say again. Request tasking, report on station, task complete, or checking out.") && oe.Reason?.StartsWith("OCS:") == true,
                "#66 kein SEAD für Blau, Unverstandenes -> say again mit Grund: " + Txt(s1));

            // the A-10 flies into the area, reports on station, the targets die, he reports complete
            var tick0 = oa.Tick(hawg with { Tel = At(30 * NM, 0) }, air, 20);
            var tick1 = oa.Tick(hawg with { Tel = At(40 * NM - 1000, 0) }, air, 21);
            var tick2 = oa.Tick(hawg with { Tel = At(40 * NM - 900, 0) }, air, 22);
            Chk(tick0.Count == 0 && Txt(tick1) == "Hawg one one, Bossman, entering task area CAS Alpha, report on station." && tick2.Count == 0 && tick1[0].Freq == 258.5,
                "#66 Einflug ins Aufgabengebiet: einmal \"entering task area\": " + Txt(tick1));
            var st = oa.OnTranscript("OCS", "Bossman, Hawg 1-1, on station", hawg with { Tel = At(40 * NM, 0) }, air, fields, 30);
            Chk(Txt(st) == "Hawg one one, Bossman, copy on station CAS Alpha. Three enemy ground targets reported in the area. Report task complete.", "#66 on station: " + Txt(st));
            Ops.Tasks = Ops.Tasks.Select(t => t.Label == "CAS Alpha" ? t with { Red = 0 } : t).ToList();
            var clr = oa.Tick(hawg with { Tel = At(40 * NM, 0) }, air, 40);
            var clr2 = oa.Tick(hawg with { Tel = At(40 * NM, 0) }, air, 41);
            Chk(Txt(clr) == "Hawg one one, Bossman, no further enemy ground targets reported in task area CAS Alpha. Report task complete." && clr2.Count == 0, "#66 Ziele weg -> einmal Hinweis: " + Txt(clr));
            // a second A-10 holds the same task; the first reports complete -> doneflag for the mission, BDA, the second is told
            var hawg2 = new Ops.Me("Hawg 1-2", At(0, 0), "A-10C_2", 2);
            var ob = new Ops();
            Ops.Tasks = Ops.Tasks.Select(t => t.Label == "CAS Alpha" ? t with { Red = 3 } : t.Label == "CAS Bravo" ? t with { On = false } : t).ToList();   // CAS Bravo off: otherwise the free task goes first
            var b1 = ob.OnTranscript("OCS", "Bossman, Hawg 1-2, request CAS tasking", hawg2, air, fields, 42);
            Ops.Tasks = Ops.Tasks.Select(t => t.Label == "CAS Alpha" ? t with { Red = 0 } : t.Label == "CAS Bravo" ? t with { On = true } : t).ToList();
            var done = oa.OnTranscript("OCS", "Bossman, Hawg 1-1, task complete", hawg with { Tel = At(40 * NM, 0) }, air, fields, 10 + 23 * 60);
            var other = ob.Tick(hawg2 with { Tel = At(10 * NM, 0) }, air, 10 + 23 * 60 + 1);
            Chk(Txt(b1).StartsWith("Hawg one two, Bossman, tasking CAS Alpha.") && Txt(done) == "Hawg one one, Bossman, copy task CAS Alpha complete. Three targets destroyed. Good work. Report ready for further tasking or RTB."
                && oa.Cmds.Contains("FLAG;77;1") && oa.OcsTaskLabel == "" && oa.Debrief.Any(d => d.Contains("CAS Alpha") && d.Contains("23"))
                && Txt(other) == "Hawg one two, Bossman, task CAS Alpha is complete, Hawg one one reported it. Report ready for further tasking." && ob.OcsTaskLabel == "",
                "#66 Auftrag erledigt: Flag 77 an die Mission, BDA, Logbuch, zweiter Pilot im selben Auftrag erfährt es: " + Txt(done) + " / " + Txt(other));
            var again = oa.OnTranscript("OCS", "Bossman, Hawg 1-1, request CAS tasking", hawg with { Tel = At(40 * NM, 0) }, air, fields, 2000);
            Chk(Txt(again).StartsWith("Hawg one one, Bossman, tasking CAS Bravo."), "#66 erledigter Auftrag wird nicht wieder vergeben: " + Txt(again));
            // the mission switches a task off (flag) -> cancelled; a task switched on -> "new tasking" to a checked-in pilot without one
            Ops.Tasks = Ops.Tasks.Select(t => t.Label == "CAS Bravo" ? t with { On = false } : t).ToList();
            var cnl = oa.Tick(hawg with { Tel = At(50 * NM, 0) }, air, 2010);
            var quiet = oa.Tick(hawg with { Tel = At(50 * NM, 0) }, air, 2011);
            Ops.Tasks = Ops.Tasks.Select(t => t.Label == "STRIKE Delta" ? t with { On = true } : t).ToList();
            var nw = oa.Tick(hawg with { Tel = At(50 * NM, 0) }, air, 2012);
            var nw2 = oa.Tick(hawg with { Tel = At(50 * NM, 0) }, air, 2013);
            Chk(Txt(cnl) == "Hawg one one, Bossman, task CAS Bravo cancelled. Report ready for further tasking." && quiet.Count == 0
                && Txt(nw) == "Hawg one one, Bossman, new tasking available, STRIKE Delta. Report ready for tasking." && nw2.Count == 0,
                "#66 Mission schaltet ab -> cancelled, schaltet zu -> new tasking (je einmal): " + Txt(cnl) + " / " + Txt(nw));
            var co = oa.OnTranscript("OCS", "Bossman, Hawg 1-1, checking out", hawg, air, fields, 2020);
            var after = oa.Tick(hawg with { Tel = At(50 * NM, 0) }, air, 2021);
            Chk(Txt(co) == "Hawg one one, Bossman, copy checking out. Good day." && !oa.OcsIn && after.Count == 0, "#66 checking out: " + Txt(co));
            // Skydogs PM 20.12.: the completed CAS Alpha stays closed while it stays on; switched off and on again by the mission it is open again
            var oc = new Ops(); var hawg3 = hawg with { Callsign = "Hawg 1-3" };
            Ops.SetTasks(Ops.Tasks.ToList()); var still = oc.OnTranscript("OCS", "Bossman, Hawg 1-3, request CAS tasking", hawg3 with { Tel = At(40 * NM, 0) }, air, fields, 2030);
            Ops.SetTasks(Ops.Tasks.Select(t => t.Label == "CAS Alpha" ? t with { On = false } : t).ToList());
            Ops.SetTasks(Ops.Tasks.Select(t => t.Label == "CAS Alpha" ? t with { On = true, Red = 2 } : t).ToList());
            var reopen = oc.OnTranscript("OCS", "Bossman, Hawg 1-3, request CAS tasking", hawg3 with { Tel = At(40 * NM, 0) }, air, fields, 2040);
            Chk(!Txt(still).Contains("tasking CAS Alpha") && Txt(reopen).StartsWith("Hawg one three, Bossman, tasking CAS Alpha."), "#66 erledigter Auftrag nach Aus/An wieder offen: " + Txt(still) + " / " + Txt(reopen));
            // no task zone in the mission: no OCS role
            Ops.Tasks = new();
            Chk(Ops.RoleOf("bossman enfield 1 1 request tasking") == null && Ops.RoleOf("enfield 1 1 request tasking") == null, "#66 ohne Aufgabenzone keine OCS-Rolle");

            // Program: the wheel / the OCS frequency reach the station, the reply goes out on 258.5; without task zones no answer
            Ops.Tasks = parsed;
            var kut = Airfield.Kutaisi();
            Fields = new() { kut }; Tower.All = Fields;
            List<Tx> Take() { var l = new List<Tx>(); while (SayQueue.TryTake(out var t)) l.Add(t); return l; }
            Take();
            var pl = new Pilot { Unit = "OCS1", Callsign = "Hawg 1-1", Type = "A-10C_2", Gid = 5, Coalition = 2, Tel = At(kut.X + 30 * NM, kut.Z) };
            Request(pl, "OCS: checking in, request tasking", "RAD", true);
            var wq = Take().Where(t => !t.Pilot && t.Role != "Info").ToList();
            Ops.Tasks = new();
            Request(new Pilot { Unit = "OCS2", Callsign = "Hawg 1-2", Type = "A-10C_2", Gid = 6, Coalition = 2, Tel = At(kut.X + 30 * NM, kut.Z) }, "OCS: Bossman, Hawg 1-2, request tasking", "SRS", false);
            var nq = Take().Where(t => !t.Pilot && t.Role != "Info").ToList();
            Chk(wq.Count == 1 && wq[0].Role == "OCS" && wq[0].Text.StartsWith("Hawg one one, Bossman, tasking ") && wq[0].Freqs?.SequenceEqual(new[] { 258.5 }) == true && nq.Count == 0
                && Wheel.All.Any(i => i.Id == "OCS" && i.Sub!.Length <= 9 && i.Sub.All(s => s.Text!.StartsWith("OCS: "))),
                "#66 Funkrad/Frequenz -> OCS antwortet auf 258.5, ohne Aufgabenzone keine Antwort: " + string.Join(" | ", wq.Select(t => t.Text)));
        }
        finally
        {
            (Ops.Tasks, Ops.Leaders, Ops.MagVar, Ops.OcsName, Ops.OcsFreq, Carrier.Clock, Fields, Tower.All) = (tasks0, lead0, mv0, name0, freq0, clk0, fs0, all0);
            Ops.NewMission();
        }
        if (fails.Count > 0) throw new Exception("OCS (#66): " + string.Join(" / ", fails));
    }
}
