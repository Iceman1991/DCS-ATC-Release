using System.Text.Json;

namespace DcsTheatreControl;

static partial class Program
{
    /// #95 (LtJaeger): maps\<map>\ with charts*.jsonc, frequencies.jsonc, pronunciation.jsonc, flightplans.jsonc, points.jsonc; each optional, map entries win over the shared files.
    internal static void MapFolderTest()
    {
        var (root0, theatre0, sl0) = (Root, Airfield.Theatre, SimLog);
        var dir = Path.Combine(Path.GetTempPath(), "dcstc-mapfolder-" + Guid.NewGuid().ToString("N")[..8]);
        var log = new List<string>();
        try
        {
            Directory.CreateDirectory(dir);
            Root = dir;
            SimLog = log;
            Airfield.Theatre = "Nevada";
            if (MapFolder.Dir() != null) throw new Exception("#95: Kartenordner ohne maps\\ gefunden");
            var nv = Directory.CreateDirectory(Path.Combine(dir, "maps", "nevada")).FullName;   // case does not matter (Windows)
            if (MapFolder.Dir() is not { } md || Path.GetFileName(md) != "nevada") throw new Exception("#95: neu angelegter Kartenordner nevada für Nevada nicht gefunden: " + MapFolder.Dir());
            Airfield.Theatre = "Caucasus";
            if (MapFolder.Dir() != null) throw new Exception("#95: Ordner nevada für Caucasus benutzt");
            Airfield.Theatre = "Nevada";

            // pronunciation.jsonc: wins over config "Pronunciation", the config stays for other words
            Cfg.Pronunciation["Nellis"] = "Nell-iss-config";
            Cfg.Pronunciation["Tonopah"] = "Toe-no-pah";
            File.WriteAllText(Path.Combine(nv, "pronunciation.jsonc"), "// NTTR\n{ \"Nellis\": \"Nel-liss\", \"Creech\": \"Kreetch\", }");
            var say = ForPiper("Nellis Tower, Creech, Tonopah");
            if (say != "Nel-liss Tower, Kreetch, Toe-no-pah") throw new Exception("#95: pronunciation.jsonc im Kartenordner: " + say);
            Airfield.Theatre = "Caucasus";
            var sayC = ForPiper("Nellis Tower, Creech");
            Airfield.Theatre = "Nevada";
            if (sayC != "Nell-iss-config Tower, Creech") throw new Exception("#95: Aussprache von Nevada auf Caucasus benutzt: " + sayC);

            // frequencies.jsonc: whole file for this map, its airfield wins over the shared entry; a change of either file reloads
            File.WriteAllText(FreqPath, "{\n// ===== Nevada =====\n\"Nellis\": { \"Tower\": 300.0 },\n\"Creech\": { \"Tower\": 301.0 }\n}");
            var st0 = FreqStamp();
            var nf = Path.Combine(nv, "frequencies.jsonc");
            File.WriteAllText(nf, "{ \"Nellis\": { \"Tower\": 327.0 }, }");
            File.SetLastWriteTimeUtc(nf, st0.AddMinutes(1));
            if (FreqStamp() == st0) throw new Exception("#95: Änderung von maps\\Nevada\\frequencies.jsonc löst kein Neuladen aus");
            var mf = MapFreqs();
            var (shared, _) = OwnFreqs(File.ReadAllText(FreqPath), "Nevada");
            foreach (var (k, v) in mf) shared[k] = v;
            if (mf.Count != 1 || shared["Nellis"].GetProperty("Tower").GetDouble() != 327.0 || shared["Creech"].GetProperty("Tower").GetDouble() != 301.0)
                throw new Exception("#95: frequencies.jsonc im Kartenordner: " + string.Join(", ", shared.Select(x => x.Key + "=" + x.Value.GetRawText())));

            // flightplans.jsonc + points.jsonc: plans of both files, the map's plan of the same name wins, points usable in routes
            File.WriteAllText(FlightPlans.FilePath, "{ \"flightplans\": { \"SHARED\": { \"from\": \"Nellis\", \"route\": \"AAA\" }, \"R61\": { \"from\": \"Nellis\", \"route\": \"OLD\" } } }");
            File.WriteAllText(Path.Combine(nv, "flightplans.jsonc"), "{ \"flightplans\": { \"R61\": { \"from\": \"Nellis\", \"route\": \"BTY\" } } }");
            File.WriteAllText(Path.Combine(nv, "points.jsonc"), "// NavPoints\n{ \"BTY\": [1000, 2000], \"BAD\": \"nowhere\" }");
            FlightPlans.Refresh(Log);
            var (r61, sh, pos) = (FlightPlans.Named("flight plan R61"), FlightPlans.Named("flight plan SHARED"), FlightPlans.Pos(new List<Airfield>(), "BTY"));
            if (r61?.Route != "BTY" || sh == null || pos is not { X: 1000.0, Z: 2000.0 }) throw new Exception($"#95: Flugpläne/Punkte im Kartenordner: R61 {r61?.Route}, SHARED {sh != null}, BTY {pos}");
            if (!log.Any(l => l.Contains(Path.Combine("maps", "nevada", "points.jsonc")) && l.Contains("\"BAD\""))) throw new Exception("#95: falscher Punkt in points.jsonc nicht gemeldet: " + string.Join(" | ", log));

            // LtJaeger #95 18.12.: preplanned.jsonc (shared and in the map folder) assigns plans to callsigns; the map's wins
            File.WriteAllText(FlightPlans.PrePath, "// mission 1\n{ \"SPEAR-6\": \"SHARED\", \"Raider 1\": \"SHARED\" }");
            File.WriteAllText(Path.Combine(nv, "preplanned.jsonc"), "{ \"Raider-1\": \"R61\" }");
            FlightPlans.Refresh(Log);
            var (sp, ra) = (FlightPlans.ForCallsign("Spear 6-2")?.Name, FlightPlans.ForCallsign("Raider 1-1")?.Name);
            File.Delete(FlightPlans.PrePath);
            File.Delete(Path.Combine(nv, "preplanned.jsonc"));
            FlightPlans.Refresh(Log);
            if (sp != "SHARED" || ra != "R61" || FlightPlans.ForCallsign("Spear 6-2") != null || log.Any(l => l.Contains("preplanned.jsonc") && l.Contains("not in this file"))) throw new Exception($"#95: preplanned.jsonc: Spear {sp}, Raider {ra}");

            // LtJaeger diagnostics 18.12.: "pronounciation.jsonc" (misspelt) is read too, when the right name is missing
            File.Delete(Path.Combine(nv, "pronunciation.jsonc"));
            File.WriteAllText(Path.Combine(nv, "pronounciation.jsonc"), "{ \"Nellis\": \"Nel-lees\" }");
            var sayTypo = ForPiper("Nellis Tower");
            if (!sayTypo.Contains("Nel-lees")) throw new Exception("#95: pronounciation.jsonc (Tippfehler) nicht gelesen: " + sayTypo);
            // LtJaeger diagnostics 18.12.: Joshua Control with "pos" and "Gci": true without module gci was never listened to, and the log said nothing
            var (mods0, sec0, tcs0) = (Mods, OwnSectors, Tower.CenterSectors);   // ApplyFreqs also sets Tower.CenterSectors: left behind, it broke MissionOptsTest
            try
            {
                Mods = new() { "atc", "center", "awacs" };
                var sb = ApplyFreqs(new List<Airfield>(), OwnFreqs("""{ "CenterSectors": [ { "Name": "Joshua Control", "Freq": 381.9, "pos": [-475632, -236341], "RadiusNm": 83, "Side": "blue", "Gci": true } ] }""", "Nevada").Own);
                if (!sb.Any(l => l.Contains("Joshua Control") && l.Contains("\"pos\"")) || !sb.Any(l => l.Contains("Joshua Control") && l.Contains("gci")) || !sb.Any(l => l.Contains("0/0")))
                    throw new Exception("#95: CenterSectors-Fehler nicht gemeldet: " + string.Join(" | ", sb));
                var ok = ApplyFreqs(new List<Airfield>(), OwnFreqs("""{ "CenterSectors": [ { "Name": "Joshua Control", "Freq": 381.9, "X": -475632, "Z": -236341, "RadiusNm": 83 } ] }""", "Nevada").Own);
                if (ok.Count != 0) throw new Exception("#95: richtiger CenterSectors-Eintrag gemeldet: " + string.Join(" | ", ok));
            }
            finally { (Mods, OwnSectors, Tower.CenterSectors) = (mods0, sec0, tcs0); }

            // charts*.jsonc in the map folder come first
            var shCh = Path.Combine(dir, "charts.jsonc");
            File.WriteAllText(shCh, "{ \"Kutaisi\": { \"pattern_ft\": 1111 }, \"Batumi\": { \"pattern_ft\": 2222 } }");
            File.WriteAllText(Path.Combine(nv, "charts-nttr.jsonc"), "{ \"Kutaisi\": { \"pattern_ft\": 6666 } }");
            var oc = OwnChart(shCh, MapFolder.Dir());
            int P(string n) => oc is { } o && o.TryGetProperty(n, out var a) && a.TryGetProperty("pattern_ft", out var p) ? p.GetInt32() : 0;
            if (P("Kutaisi") != 6666 || P("Batumi") != 2222) throw new Exception($"#95: charts*.jsonc im Kartenordner: Kutaisi {P("Kutaisi")}, Batumi {P("Batumi")}");
            Console.WriteLine("OK   #95 Kartenordner maps\\<Karte>\\: Aussprache, Frequenzen, Flugpläne, Punkte und Charts je Karte, vor den gemeinsamen Dateien");
        }
        finally
        {
            Cfg.Pronunciation.Remove("Nellis");
            Cfg.Pronunciation.Remove("Tonopah");
            (Root, Airfield.Theatre, SimLog) = (root0, theatre0, sl0);
            FlightPlans.Refresh(_ => { });
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}
