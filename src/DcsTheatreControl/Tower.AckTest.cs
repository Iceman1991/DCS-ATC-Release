using System.Text.RegularExpressions;

namespace DcsTheatreControl;

public partial class Tower
{
    /// #89 (rmac7664, Nellis server log): standard acknowledgements and readbacks stay silent instead of "say again": "I sure will" after "report ready to taxi",
    /// the taxiway alone after the taxi clearance ("Gulf Alpha"), the frequency after a handover ("3-7-5, decimal zero" was taken as "ready"); "number one" at the holding point is ready for departure.
    public static void AckTest()
    {
        var err = new List<string>();
        void Chk(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) err.Add(what); }
        var none = Array.Empty<Traffic>();
        string J(IEnumerable<Msg> ms) => ms.Count() == 0 ? "(still)" : string.Join(" / ", ms.Select(m => $"{m.Role}: {m.Text}"));
        var all0 = All;
        var k = Airfield.Kutaisi();
        var e = k.End("25");
        var ramp = k.Ramps[0];
        Telemetry Park() => new(k.Elev, 0, 0, e.Hdg * Math.PI / 180, ramp.X, ramp.Z, 0, 0, 760);
        var hp = e.At(150, 100);
        Telemetry Hp() => new(k.Elev, 0, 0, e.Hdg * Math.PI / 180, hp.X, hp.Z, 0, 0, 760);
        try
        {
            All = new List<Airfield> { k };
            var w = new Tower(k, "Wichita 5-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            w.Tick(Park(), none, 0);
            var st = w.OnTranscript("Kutaisi Ground, Wichita 5-1, request startup", Park(), none, 5);
            var ack = w.OnTranscript("Wichita 5-1, I sure will.", Park(), none, 12);
            Chk(ack.Count == 0, $"#89 \"I sure will\" nach {J(st)} -> {J(ack)}");
            var tx = w.OnTranscript("Kutaisi Ground, Wichita 5-1, ready to taxi", Park(), none, 40);
            Console.WriteLine("     Rollfreigabe: " + J(tx));
            var tw = Regex.Match(tx.FirstOrDefault()?.Text ?? "", @"via ([A-Za-z]+(?: [A-Za-z]+)?)").Groups[1].Value;
            var rb = w.OnTranscript($"Wichita 5-1, {tw}.", Park(), none, 60);
            Chk(tw != "" && rb.Count == 0, $"#89 Rollweg \"{tw}\" als Readback -> {J(rb)}");
            var fq = w.OnTranscript("Wichita 5-1, 2-6-5, decimal zero.", Park(), none, 70);
            Chk(fq.Count == 0, $"#89 Frequenz-Readback nach \"contact Tower\" -> {J(fq)}");
            var tq = w.OnTranscript("Wichita 5-1, Bravo.", Park(), none, 75);
            Chk(tq.Count > 0, $"#89 fremder Rollweg ist kein Readback -> {J(tq)}");
            (w.Phase, w.Runway) = (Phase.TaxiOut, "25");
            var n1 = w.OnTranscript("Kutaisi Tower, Wichita 5-1, number one, runway two five", Hp(), none, 120);
            Chk(n1.Any(m => m.Text.Contains("cleared for take") || m.Text.Contains("line up") || m.Text.Contains("hold short") || m.Text.Contains("hold position")) && !n1.Any(m => m.Text.EndsWith("say again.")),
                $"#89 \"number one\" am Haltepunkt = bereit -> {J(n1)}");
            // #79 (Lt_Jaeger, log Nellis): "Foxtrot Alpha holding short" right after the taxi clearance is the readback, not the report at the holding point
            var j = new Tower(k, "Raider 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            j.Tick(Park(), none, 0);
            var jt = j.OnTranscript("Kutaisi Ground, Raider 1-1, request taxi", Park(), none, 10);
            var jw = Regex.Match(jt.FirstOrDefault()?.Text ?? "", @"via ([A-Za-z]+(?:,? [A-Za-z]+)?)").Groups[1].Value.Replace(",", "");
            var jr = j.OnTranscript($"{jw} holding short, Raider 1-1.", Park(), none, 30);
            Chk(jw != "" && jr.Count == 0, $"#79 \"{jw} holding short\" nach der Rollfreigabe ({J(jt)}) = Readback -> {J(jr)}");
            var jh = j.OnTranscript($"{jw} holding short, Raider 1-1.", Hp(), none, 200);
            Chk(jh.Count > 0, $"#79 \"{jw} holding short\" am Haltepunkt bleibt die Meldung -> {J(jh)}");
            // Lt_Jaeger diagnostics 16.12.: airborne "Continue Dream, Raider 1-1" / "Continuing, Dream departure" after a vector to Dream -> "say again"/"say intentions"
            Telemetry Up() => new(k.Elev + 1500, 1500, 140, e.Hdg * Math.PI / 180, k.X + 9000, k.Z + 9000, 0, 0, 760);
            var d = new Tower(k, "Raider 1-1") { FieldWind = (-e.Dx * 5, -e.Dz * 5) };
            d.Tick(Up(), none, 0);
            d.Phase = Phase.Away;
            d.last = new Msg("Approach", "Raider one one, Kutaisi Departure, fly heading zero niner zero, 4 miles to Dream.");
            var dc = d.OnTranscript("Continue Dream, Raider 1-1.", Up(), none, 20);
            var dd = d.OnTranscript("Continuing, Dream departure, Raider 1-1.", Up(), none, 30);
            Chk(dc.Count == 0 && dd.Count == 0, $"Jaeger 16.12. \"Continue Dream\" / \"Continuing, Dream departure\" in der Luft = Readback -> {J(dc)} | {J(dd)}");
            // #97 (Lt_Jaeger, diagnostics 18.12.): "pushing Blackjack" / "switching to Blackjack" / "frequency change to Blackjack" after "contact Blackjack ..." -> 4x "say again"
            d.last = new Msg("Approach", "Raider one one, radar service terminated, contact Blackjack three seven seven decimal eight.");
            var pb = new[] { "Raider 1-1, pushing blackjack, Raider 1-1.", "Switching to Blackjack, Raider 1-1.", "Frequency change to Blackjack, Raider 1-1." }.Select((x, i) => J(d.OnTranscript(x, Up(), none, 50 + i * 8))).ToList();
            Chk(pb.All(x => x == "(still)"), "#97 \"pushing/switching to Blackjack\" nach \"contact Blackjack\" = Quittung -> " + string.Join(" | ", pb));
            d.last = new Msg("Approach", "Raider one one, Kutaisi Departure, fly heading zero niner zero, 4 miles to Dream.");
            var dx = d.OnTranscript("Continuing, Bravo departure, Raider 1-1.", Up(), none, 40);
            Chk(dx.Count > 0, $"Jaeger 16.12. fremder Punkt mit \"continuing\" ist kein Readback -> {J(dx)}");
        }
        finally { All = all0; }
        if (err.Count > 0) throw new Exception($"#89 Quittungen: {err.Count} Fehler");
    }
}
