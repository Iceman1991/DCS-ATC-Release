using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// Landing direction of a runway. Hdg = true landing heading (degrees), CX/CZ = runway center.
public record RwyEnd(string Name, double ThrX, double ThrZ, double Hdg, double Len, double CX, double CZ)
{
    public double Dx => Math.Cos(Hdg * Math.PI / 180);
    public double Dz => Math.Sin(Hdg * Math.PI / 180);
    /// Point a meters before the threshold (approach side > 0), l meters left of the approach line.
    public (double X, double Z) At(double a, double l) => (ThrX - a * Dx + l * Dz, ThrZ - a * Dz - l * Dx);
}

/// Apron point from the chart data (charts/caucasus.jsonc): per runway taxiway to it (To), named holding point (Hold), vacate instruction after landing (Vacate), taxiway back (In, "*" = any runway),
/// hints spoken with the taxi clearance out (Note) and to the apron (InNote): crossing a runway, stop bars, last chance ("*" = any runway).
public record Ramp(string Name, double X, double Z, Dictionary<string, string> To, Dictionary<string, string> Hold, Dictionary<string, string> Vacate, Dictionary<string, string> In,
                   Dictionary<string, string> Note, Dictionary<string, string> InNote);

public class Airfield
{
    const double Ft = 0.3048;

    public string Name = "";
    public int Id;                            // DCS airdrome ID
    public int Side;                          // Coalition (0 neutral, 1 red, 2 blue; mission)
    public double Uhf, Vhf;                   // Airfield frequency from DCS (Ground/Tower/Approach shared), 0 = unknown
    public bool HasFreq => Uhf > 0 || Vhf > 0;   // Radio.lua knows an airfield frequency (Gulf: often VHF only, e.g. OMAA 119.2, or UHF only)
    public string Callsign = "";              // Call name from Radio.lua ("Kolkhi" for Senaki-Kolkhi), "" = name without hyphen
    public Dictionary<string, (double Mhz, string Id)> Ils = new();   // Runway -> localizer (Beacons.lua)
    public int Tacan, Prmg, Rsbn;             // Channels (TACAN X), 0 = none; PRMG/RSBN only for the kneeboard
    public double Vor;                        // MHz, 0 = none
    public List<(string Id, int Khz)> Ndb = new();   // NDB/homer in file order (K16): kneeboard/NavText only, no NDB approach
    public string TacanId = "", VorId = "";
    public static string Theatre = "Caucasus";
    /// Local time of the map vs. UTC in hours (DCS without daylight saving); null = unknown map.
    public static double? UtcOffset => Theatre switch
    {
        "Caucasus" or "PersianGulf" => 4, "Syria" or "Kola" or "Iraq" => 3, "Nevada" => -8, "MarianaIslands" => 10, "Normandy" or "TheChannel" or "GermanyCW" => 1,
        "SinaiMap" => 2, "Afghanistan" => 4.5, "Falklands" => -3, _ => null
    };
    /// Forum request: own frequencies from frequencies.jsonc (Program.ApplyFreqs): role (ATIS, Ground, Tower, Departure, Approach) -> MHz, override the map.
    public Dictionary<string, double[]> Own = new();
    /// frequencies.jsonc "OnlyListed": no own entry -> DCS Theatre Control is silent here (Program.Served is false: not picked, no calls, no ATIS, not offered). Reset on every ApplyFreqs.
    public bool Off;
    public static readonly string[] Roles = { "Ground", "Tower", "Approach", "Departure" };
    /// Frequencies of a controller: own (Own), otherwise the map frequencies (UHF, VHF; Ground/Tower/Approach shared), Departure without own like Approach;
    /// "*" = all controllers of the airfield (locked?). null = none (without Radio.lua: config per controller).
    public double[]? FreqsOf(string role) =>
        role == "*" ? (Roles.SelectMany(r => FreqsOf(r) ?? Array.Empty<double>()).Distinct().ToArray() is { Length: > 0 } all ? all : null)
        : Own.TryGetValue(role, out var o) ? o
        : role == "Departure" ? FreqsOf("Approach")
        : role is "Ground" or "Tower" or "Approach" && HasFreq ? new[] { Uhf, Vhf }.Where(x => x > 0).ToArray() : null;
    public string Station => StationOf("Tower");
    public string StationOf(string role) => NameOf(role) ?? DefaultStation(role);
    /// Station name from the map ("Creech Approach"), without an own name.
    public string DefaultStation(string role) => (Callsign != "" ? Callsign : Name.Replace('-', ' ')) + " " + role;
    /// Discord (Jaeger, 2026-12-08): own station name per controller from frequencies.jsonc "Names" ("Approach": "Nellis Control" at Creech, "Buechel Radar"), reset on every ApplyFreqs.
    public Dictionary<string, string> Names = new();
    /// Own name of a controller; Departure without own name and without own frequency takes the Approach name (one radar for both). null = map name.
    public string? NameOf(string role) => Names.TryGetValue(role, out var n) ? n : role == "Departure" && !Own.ContainsKey("Departure") && Names.TryGetValue("Approach", out var a) ? a : null;
    public double X, Z, Elev;                 // Airfield reference point, elevation in m
    public double MagVar;                     // Degrees east
    public double PatternFt, MaxFt;           // Traffic pattern / control zone max. (MSL)
    public List<RwyEnd> Ends = new();
    public Dictionary<string, (double X, double Z)> Crp = new();   // Compulsory reporting points (map only)
    public Ramp[] Ramps = Array.Empty<Ramp>();
    public string Icao = "";   // #32: chart "icao" (built in for the Caucasus), destination by ICAO code ("request IFR clearance to Echo Tango Mike November")
    /// #90 (rmac7664): airspace around the field. chart "airspace": "B", "C", "D" or "E" = FAA class (Tower says "Nellis Delta airspace", the controller calls the exit),
    /// "CTR" = ICAO control zone. Without it: config AirspaceTerms ("auto" = FAA class D on the US maps Nevada and Marianas, ICAO elsewhere; "faa"; "icao").
    public string? AirspaceSet;
    public static readonly string[] UsMaps = { "Nevada", "MarianaIslands" };
    public string Airspace => AirspaceSet is "B" or "C" or "D" or "E" ? AirspaceSet : AirspaceSet == "CTR" ? ""
        : (Program.Cfg.AirspaceTerms ?? "auto").ToLowerInvariant() switch { "faa" => "D", "icao" => "", _ => UsMaps.Contains(Theatre) ? "D" : "" };
    public bool Faa => Airspace != "";
    /// "Delta" / "Charlie" / "Bravo" / "Echo"; "" = ICAO.
    public string ClassWord => Airspace switch { "B" => "Bravo", "C" => "Charlie", "D" => "Delta", "E" => "Echo", _ => "" };
    public bool RampOnly;   // forum (Lt_Jaeger): chart "ground": { "ramp_only": true }: after landing Ground names only the ramp here, no stand (all airfields: config AssignParkingSpot false)
    public Rollnetz? Net;                     // DCS taxi network (Rollnetz.LoadAll, from the user's DCS installation), null = none
    public Rollnetz? TaxiNet;                 // Developer request 2026-11-27: network of every airfield (also uncharted ones), only for RunwayTaxi; Net stays charted-only
    readonly Dictionary<(string, int, int), bool> rwyTaxiMemo = new();
    readonly Dictionary<string, bool> rwyTaxiField = new();
    /// Developer request 2026-11-27: the way from the apron to the departure holding point of rw leads over the runway itself (no taxiway): chart "backtrack", or in the DCS network
    /// the holding point (named, else the threshold) cannot be reached without the runway edges but can with them. false: unknown / without network.
    /// Only on a field where the MAJORITY of the apron has that problem (RunwayTaxiField): one odd apron of a field with taxiways (Bagram) does not make the field a runway-taxi field.
    public bool RunwayTaxi(string rw, double x, double z) => Backtrack.Contains(rw) || RunwayTaxiField(rw) && OverRunway(rw, x, z);
    bool OverRunway(string rw, double x, double z)
    {
        if (TaxiNet is not { } n || !Ends.Any(e => e.Name == rw)) return false;
        var key = (rw, (int)Math.Round(x / 50), (int)Math.Round(z / 50));
        if (rwyTaxiMemo.TryGetValue(key, out var r)) return r;
        var e = End(rw);
        var to = RampAt(x, z) is { } rp && rp.Hold.TryGetValue(rw, out var hn) && Holds.TryGetValue(hn, out var h) ? (h.X, h.Z) : (e.ThrX, e.ThrZ);
        return rwyTaxiMemo[key] = n.RouteTo((x, z), to, AlongStrip(rw), 200) == null && n.RouteTo((x, z), to, (_, _) => false, 200) != null;
    }
    /// Field level: the MAJORITY of the apron (every DCS parking spot, else the charted ramps) has no taxiway to the holding point of rw.
    public bool RunwayTaxiField(string rw)
    {
        if (Backtrack.Contains(rw)) return true;
        if (rwyTaxiField.TryGetValue(rw, out var r)) return r;
        var ps = (Spots.Count > 0 ? Spots.Select(s => (s.X, s.Z)) : Ramps.Select(q => (q.X, q.Z))).ToList();   // every parking spot, memoized per runway
        int over = 0, clear = 0;   // #78: stop as soon as the majority is decided (every stand costs two route searches)
        foreach (var p in ps) { if (OverRunway(rw, p.X, p.Z)) over++; else clear++; if (over * 2 > ps.Count || clear * 2 >= ps.Count) break; }
        return rwyTaxiField[rw] = over * 2 > ps.Count;
    }
    /// Taxi edge along the strip of rw (rw and its opposite end only): other runways (parallel, crossing) may serve as taxiway, that is not "taxiing on the runway" of rw.
    public Func<(double X, double Z), (double X, double Z), bool> AlongStrip(string rw)
    {
        var strip = Ends.Where(e => e.Name == rw || e.Name == Opposite(rw)).ToList();
        return (a, b) => strip.Any(e => AlongRunway(e, a, b));
    }
    public Dictionary<string, (double X, double Z, string[] Rwy)> Holds = new();   // Named holding points (map)
    public Dictionary<string, string> HandOf = new();                          // Runway -> "right hand"/"left hand" (map)
    public Dictionary<string, List<(string Crp, string Via, (double X, double Z)? Wp)>> Entry = new();   // Runway -> entry CRPs (last = default without position), via "overhead"/"initial", Wp = knee point on the way to the initial
    public Dictionary<string, List<string>> Exit = new();                      // Runway -> exit CRPs (first = default)
    public HashSet<string> ExitOnly = new();                                   // CRPs for departures only: never offered or accepted as entry
    public Dictionary<(string Rw, string Crp), string> ExitNote = new();       // Hint for a departure via this CRP ("then 354 to the CRP")
    public Dictionary<string, string> SideOf = new();                          // Runway -> side of the pattern ("south", "southwest")
    public Dictionary<string, double> InitialNm = new();                       // Runway -> initial point before the threshold in NM
    public HashSet<string> Backtrack = new();                                  // Runways whose holding point leads only to the middle: backtrack on the runway
    public List<string> Notes = new();                                         // Airfield notes (English) from the chart
    public Dictionary<string, string> StandChart = new();                      // DCS stand (Term_Index) -> stand name on the chart, only where unambiguous
    public record Route(string Name, string[] Rwy, string To, (string Fix, double X, double Z, double Ft, string Cross, double Ft2)[] Pts, string[]? Say = null, bool? Ifr = null);   // Ifr (forum Lt_Jaeger 2026-12-01): variant only with (true) / without (false) an IFR clearance, null = both   // Say: other spoken names (#23: "ECHO" for ARCOE, which the speech recognition does not get)   // Cross: "at or above", "at", "at or below", "between" (Ft..Ft2) (Ft 0 = none)
    public Dictionary<string, Route> Routes = new();                           // Forum (Lt_Jaeger): named arrival chains (charts.jsonc "routes"), after the last point the CRP "to" = handover to Tower
    public Dictionary<string, Route> Departures = new();                       // Forum: named departure chains (charts.jsonc "departures"), after the last fix own navigation (To unused)
    /// #77: a route / departure name is no CRP: as written when it has lowercase ("GATE 5 via LATN-W"), otherwise like a fix.
    public static string SayName(string n) => n.Any(char.IsLower) ? n : Say(n);
    /// #77: "CONTINUE_MOPAR" is an instruction in the chart, as clearance limit only the point itself ("Mopar").
    public static string SayLimit(string k) => Say(k.StartsWith("CONTINUE_") ? k[9..] : k);
    /// Chart point written in capitals ("CRAIG", "GASS_PEAK") = named fix, said by its name ("Gass Peak"); otherwise "C R P north".
    public static string Say(string k) => k.Any(char.IsLower) || !k.Any(char.IsLetter) ? "C R P " + k.Replace('_', ' ')
        : string.Join(' ', k.Replace('_', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w[0] + w[1..].ToLowerInvariant()));
    /// The same point as written on the F10 map and the kneeboard: "CRP north", "GASS PEAK".
    public static string Label(string k) => ((k.Any(char.IsLower) || !k.Any(char.IsLetter) ? "CRP " : "") + k.Replace('_', ' ')).Trim();
    /// #57 (LtJaeger): a route point named "_ARC_SOUTH" (or "silent": true in the chart) is flown, monitored and drawn, but never said.
    public static bool Silent(string k) => k.StartsWith('_');
    double? ctrTopFt;
    public List<(double X, double Z, int Num, int Type)> Spots = new();   // Parking positions from DCS (Airbase:getParking): Term_Index, Term_Type (16 runway, 40 helicopter)
    public bool Charted => Crp.Count > 0;     // procedures per DCS kneeboard chart (charts/caucasus.jsonc)
    /// A100: control zone (ICAO Annex 11): with map, farthest CRP + 0.5 NM (Kutaisi about 9 NM), otherwise 5 NM; up to 3000 ft above the airfield.
    public double CtrNm => Charted ? Crp.Values.Max(p => Math.Sqrt((p.X - X) * (p.X - X) + (p.Z - Z) * (p.Z - Z))) / 1852 + 0.5 : 5;
    public double CtrTopFt => ctrTopFt ?? Elev / Ft + 3000;

    public RwyEnd End(string name) => Ends.First(e => e.Name == name);
    /// Apron point of the chart data nearest to the position (Tower and AI radio).
    public bool OnRunway(double x, double z, double halfWidth = 30, double beyond = 50) => Ends.Any(e =>
    {
        double along = (x - e.CX) * e.Dx + (z - e.CZ) * e.Dz, lat = Math.Abs((x - e.CX) * e.Dz - (z - e.CZ) * e.Dx);
        return Math.Abs(along) < e.Len / 2 + beyond && lat < halfWidth;
    });
    /// Issue #62: taxi edge that runs ALONG a runway (both nodes on its rectangle, longer than 10 m, within 30 deg of its axis). Crossing pieces (steep) and tiny pieces
    /// (direction is noise) are no along-runway edges: a crossing often consists of several edges, dropping the short middle one would make the runway impassable.
    public bool AlongRunway((double X, double Z) a, (double X, double Z) b) => Ends.Any(e => AlongRunway(e, a, b));
    static bool AlongRunway(RwyEnd e, (double X, double Z) a, (double X, double Z) b)
    {
        bool In((double X, double Z) p) => Math.Abs((p.X - e.CX) * e.Dx + (p.Z - e.CZ) * e.Dz) < e.Len / 2 + 50 && Math.Abs((p.X - e.CX) * e.Dz - (p.Z - e.CZ) * e.Dx) < 30;
        double dx = b.X - a.X, dz = b.Z - a.Z, l = Math.Sqrt(dx * dx + dz * dz);
        return l > 10 && In(a) && In(b) && Math.Abs(dx * e.Dz - dz * e.Dx) / l < 0.5;   // sin(30 deg) = 0.5, direction-insensitive
    }
    public Ramp? RampAt(double x, double z) => Ramps.OrderBy(r => (r.X - x) * (r.X - x) + (r.Z - z) * (r.Z - z)).FirstOrDefault();
    public Dictionary<int, string> Stands = new();   // DCS stand name by Term_Index ("F125" as in the ME/kneeboard), from the hook
    /// DcsTheatreControl-Stands.txt (DcsTheatreControlHook.lua): "M;theatre", then "S;airdrome id;Term_Index;name". Other map = stale file, ignored.
    /// Also "R;airdrome id;Hz;Hz;..." (all frequencies of the airfield as DCS lists them): fills UHF (225-400 MHz) and VHF (116-156 MHz) that Radio.lua does not have
    /// (Gulf: VHF only there). Returns true if a frequency was filled in.
    public static bool LoadStands(IEnumerable<Airfield> fields, string file)
    {
        var lines = File.Exists(file) ? File.ReadAllLines(file) : Array.Empty<string>();
        if (lines.FirstOrDefault() != "M;" + Theatre) return false;
        var byId = fields.Where(f => f.Id > 0).ToLookup(f => f.Id);
        bool filled = false;
        foreach (var p in lines.Select(l => l.Split(';')))
            if (p.Length >= 4 && p[0] == "S" && int.TryParse(p[1], out var id) && int.TryParse(p[2], out var ix))
                foreach (var f in byId[id]) f.Stands[ix] = p[3];
            else if (p.Length >= 3 && p[0] == "R" && int.TryParse(p[1], out var rid))
            {
                var mhz = p.Skip(2).Select(h => long.TryParse(h, out var hz) ? Math.Round(hz / 1e6, 3) : 0).ToList();
                foreach (var f in byId[rid])
                {
                    if (f.Uhf == 0 && mhz.FirstOrDefault(m => m is >= 225 and <= 400) is > 0 and var u) (f.Uhf, filled) = (u, true);
                    if (f.Vhf == 0 && mhz.FirstOrDefault(m => m is >= 116 and <= 156) is > 0 and var v) (f.Vhf, filled) = (v, true);
                }
            }
        return filled;
    }
    /// Debug log (TEL on the ground, forum Sinai): runway with the smallest lateral offset in the direction of travel, along from its center, heading difference, nearest DCS runway spawn point
    public string RwyDiag(double x, double z, double hdg) =>
        (Ends.Where(e => Diff(hdg, e.Hdg) < 90).MinBy(e => Math.Abs((x - e.CX) * e.Dz - (z - e.CZ) * e.Dx)) is { } e
            ? FormattableString.Invariant($"Bahn {e.Name} quer {(x - e.CX) * e.Dz - (z - e.CZ) * e.Dx:0} m längs {(x - e.CX) * e.Dx + (z - e.CZ) * e.Dz:0} m (halbe Länge {e.Len / 2:0}) Kurs {e.Hdg:0.0} Kursdiff {Diff(hdg, e.Hdg):0.0}")
            : "keine Bahn")
        + (Spots.Where(s => s.Type == 16).Select(s => Math.Sqrt((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z))).DefaultIfEmpty(-1).Min() is var d and >= 0
            ? FormattableString.Invariant($", Bahnspawnpunkt {d:0} m") : ", kein Bahnspawnpunkt");

    /// Emergency (R37, A15 AWACS): nearest own/neutral airfield with a runway, preferably from 1800 m; null = none.
    public static Airfield? Emergency(IEnumerable<Airfield> fields, double x, double z, int side)
    {
        var own = fields.Where(f => f.Ends.Count > 0 && !f.Off && (f.Side == 0 || f.Side == side)).ToList();
        return (own.Any(f => f.Ends.Max(e => e.Len) >= 1800) ? own.Where(f => f.Ends.Max(e => e.Len) >= 1800) : own).MinBy(f => (f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z));
    }

    // ------------------------------------------------------------------ Terrain (mission: DcsTheatreControl-Terrain-<Id>.txt)
    float[,]? terrain;                        // highest point per cell (m)
    double tx0, tz0, tCell;

    /// Header line "Name;x0;z0;Zelle;n", then n lines with n heights (m), line = x index.
    public void LoadTerrain(string file)
    {
        var lines = File.ReadAllLines(file);
        var h = lines[0].Split(';');
        double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
        int n = int.Parse(h[4]);
        var g = new float[n, n];
        for (int i = 0; i < n; i++)
        {
            var row = lines[i + 1].Split(',');
            for (int j = 0; j < n; j++) g[i, j] = float.Parse(row[j], CultureInfo.InvariantCulture);
        }
        (tx0, tz0, tCell, terrain) = (D(h[1]), D(h[2]), D(h[3]), g);
    }
    public bool HasTerrain => terrain != null;
    /// Coarse grid over the whole map (mission, V15): fallback outside the airfield grid.
    public static readonly Airfield Map = new() { Name = "Map" };
    public void SetTerrain(float[,] g, double x0, double z0, double cell) => (terrain, tx0, tz0, tCell) = (g, x0, z0, cell);   // Tests

    /// Landing runway as in DCS Theatre Control, because that is the only one the AI lands on: up to 3.5 m/s wind the main runway, otherwise the one with the most headwind
    /// (forum tests Anapa/Krymsk/Maykop/Mozdok: 3 m/s main runway, 4 m/s headwind; Senaki 3.1 m/s crosswind -> AI observed on 27).
    /// wx, wz: wind vector at the airfield (toward, m/s).
    /// Parallel runways: landing is on the runway matching the main runway (Main or its reciprocal, Program learns it from the AI), otherwise the first from getRunways.
    /// FI5: closed runways (NOTAM) are skipped; dcs = as the DCS AI picks it, it ignores NOTAMs.
    /// Forum (Lt_Jaeger): charts.jsonc land_rwy/dep_rwy picks the parallel runway (the strip, either end) for landing/departure, not for the AI (dcs).
    /// Forum (RedeyeStorm, log Nellis): dep = departure: in light wind DepMain (learned from AI takeoffs, e.g. Nellis 03R out / 21L in) if set, otherwise Main; above 3.5 m/s the headwind decides for both.
    public string BestRunway(double wx, double wz, bool dcs = false, bool dep = false)
    {
        var open = dcs || Ends.All(e => Closed.Contains(e.Name)) ? Ends : Ends.Where(e => !Closed.Contains(e.Name)).ToList();
        // forum (Nellis): with tailwind_kt the chart end (land_rwy/dep_rwy) is used as named while its tailwind is within the limit
        if (!dcs && TailwindKt is { } tk && Ends.FirstOrDefault(e => e.Name == (dep ? DepRwy : LandRwy)) is { } ce && !Closed.Contains(ce.Name)
            && wx * ce.Dx + wz * ce.Dz <= tk * 0.514444) return ce.Name;
        var m = open.FirstOrDefault(e => e.Name == Main);
        if (dep && open.FirstOrDefault(e => e.Name == DepMain) is { } md) m = md;
        var b = Math.Sqrt(wx * wx + wz * wz) < 3.5 && m != null ? m : open.MaxBy(e => -(wx * e.Dx + wz * e.Dz))!;
        var pref = (dcs ? null : Ends.FirstOrDefault(e => e.Name == (dep ? DepRwy : LandRwy))) ?? m;
        return open.Where(e => Diff(e.Hdg, b.Hdg) < 10).OrderBy(e => pref != null && e.CX == pref.CX && e.CZ == pref.CZ ? 0 : 1).First().Name;
    }
    public string LandRwy = "", DepRwy = "";
    public double? TailwindKt;
    /// Chart "overhead_kt" (issue #86): speed for vectors to the initial/overhead below 10,000 ft instead of the 250 kt cap, 0 = not set (not for slow types).
    public int OverheadKt;
    /// DCS main runway = named direction from Airbase:getRunways (correct at all test airfields). Program corrects it
    /// when an AI takes off/lands differently in light wind.
    public string Main = "";
    /// Forum (RedeyeStorm, log Nellis): main departure runway learned from AI takeoffs only ("" = same as Main, which is learned from AI landings only).
    public string DepMain = "";

    /// FI5: NOTAMs of the day as the ATIS speaks them; Closed = runway ends out of use (whole strip), IlsOut = runways whose ILS is unserviceable.
    public List<string> Notams = new();
    public HashSet<string> Closed = new(), IlsOut = new();
    public bool IlsOn(string rw) => Ils.ContainsKey(rw) && !IlsOut.Contains(rw);

    /// FI5: own NOTAMs (config Notams: airfield -> texts), with random in addition at most one per airfield and day (40 %, same seed all day: a restart keeps it):
    /// ILS out, closed parallel runway (only one the DCS AI does not use: it ignores NOTAMs), bird activity.
    public static void SetNotams(IEnumerable<Airfield> fields, Dictionary<string, List<string>> own, bool random, DateTime day)
    {
        foreach (var f in fields)
        {
            (f.Notams, f.Closed, f.IlsOut) = (new(), new(), new());
            foreach (var s in own.GetValueOrDefault(f.Name) ?? new()) f.Notam(s);
            if (!random) continue;
            int seed = day.Year * 1000 + day.DayOfYear;
            foreach (var c in f.Name) seed = unchecked(seed * 31 + c);   // string.GetHashCode differs per process
            var r = new Random(seed);
            if (r.NextDouble() >= 0.4) continue;
            var m = f.Ends.FirstOrDefault(e => e.Name == f.Main);
            var pick = f.Ils.Keys.Order().Select(k => $"ILS {k} unserviceable")
                .Concat(f.Ends.Where(e => m != null && Diff(e.Hdg, m.Hdg) < 10 && (e.CX != m.CX || e.CZ != m.CZ)).Select(e => $"runway {e.Name} closed"))
                .Append("bird activity").ToList();
            f.Notam(pick[r.Next(pick.Count)]);
        }
    }

    static readonly Regex NotamRwy = new(@"^(?:runway|rwy)\s*(\d{1,2}[LRC]?)(?:\s*/\s*\d{1,2}[LRC]?)?\s+(?:closed|clsd)$", RegexOptions.IgnoreCase),
                          NotamIls = new(@"^ILS\s*(?:runway\s*|rwy\s*)?(\d{1,2}[LRC]?)\s+(?:unserviceable|u/s|out of service|out)$", RegexOptions.IgnoreCase);
    /// One NOTAM: "runway 07 closed" (also "rwy 7/25 clsd", closes the strip), "ILS 25 unserviceable" (u/s, out), "bird activity"; anything else the ATIS reads as written.
    void Notam(string s)
    {
        s = s.Trim().TrimEnd('.');
        static string Rw(Match x) => x.Groups[1].Value.ToUpperInvariant() is var n && (n.Length < 2 || !char.IsDigit(n[1])) ? "0" + n : n;
        if (s == "") return;
        if (NotamRwy.Match(s) is { Success: true } a && Ends.FirstOrDefault(e => e.Name == Rw(a)) is { } c)
        {
            var strip = Ends.Where(e => e.CX == c.CX && e.CZ == c.CZ).Select(e => e.Name).ToList();
            Closed.UnionWith(strip);
            Notams.Add($"runway {string.Join(", ", strip.Select(Tower.RwSay))} closed");
        }
        else if (NotamIls.Match(s) is { Success: true } i && Ils.ContainsKey(Rw(i)))
        {
            IlsOut.Add(Rw(i));
            Notams.Add($"ILS runway {Tower.RwSay(Rw(i))} unserviceable");
        }
        else Notams.Add(s.StartsWith("bird", StringComparison.OrdinalIgnoreCase) ? "caution, bird activity in the vicinity of the airfield" : s);
    }

    /// Highest (low: lowest) terrain (ft) in the cells touching the circle of rNm around (x, z). Without terrain data/outside: very negative.
    public double TerrainFt(double x, double z, double rNm, bool low = false)
    {
        if (terrain is not { } g) return this == Map ? float.MinValue : Map.TerrainFt(x, z, rNm, low);
        double r = rNm * 1852;
        int n = g.GetLength(0), k = (int)Math.Ceiling(r / tCell);
        int ci = (int)Math.Floor((x - tx0) / tCell), cj = (int)Math.Floor((z - tz0) / tCell);
        float none = low ? float.MaxValue : float.MinValue, max = none;
        for (int i = Math.Max(0, ci - k); i <= Math.Min(n - 1, ci + k); i++)
            for (int j = Math.Max(0, cj - k); j <= Math.Min(n - 1, cj + k); j++)
            {
                double dx = Math.Clamp(x, tx0 + i * tCell, tx0 + (i + 1) * tCell) - x, dz = Math.Clamp(z, tz0 + j * tCell, tz0 + (j + 1) * tCell) - z;
                if (dx * dx + dz * dz <= r * r) max = low ? Math.Min(max, g[i, j]) : Math.Max(max, g[i, j]);
            }
        return max != none ? max / Ft : this != Map ? Map.TerrainFt(x, z, rNm, low) : float.MinValue;
    }

    /// Minimum altitude (ft MSL) for radar vectoring: highest terrain within 3 NM + 1000 ft (in mountains + 2000 ft as in ICAO PANS-OPS:
    /// more than 3000 ft elevation difference within 10 NM, i.e. not on a flat plateau), rounded up to 100 ft.
    /// Without terrain data or outside the grid: 0 (= no restriction).
    public double MvaFt(double x, double z) => TerrainFt(x, z, 3) is var t && t < -1e6 ? 0
        : Math.Ceiling((t + (t - TerrainFt(x, z, 10, true) > 3000 ? 2000 : 1000)) / 100) * 100;

    /// Minimum altitude along a route (samples every 1 NM).
    public double MvaLeg(double x1, double z1, double x2, double z2)
    {
        double len = Math.Sqrt((x2 - x1) * (x2 - x1) + (z2 - z1) * (z2 - z1)), m = 0;
        int k = (int)Math.Ceiling(len / 1852);
        for (int i = 0; i <= k; i++) m = Math.Max(m, MvaFt(x1 + (x2 - x1) * i / Math.Max(k, 1), z1 + (z2 - z1) * i / Math.Max(k, 1)));
        return m;
    }

    /// Map: as charted (Kutaisi always south: 07 right, 25 left). Otherwise left, unless on the right the terrain in the pattern is more than 300 ft lower
    /// (downwind 1.5 NM abeam to 2 NM before the threshold, base).
    public string Hand(string rw) =>
        HandOf.TryGetValue(rw, out var h) ? h : SideFt(rw, -1) < SideFt(rw, 1) - 300 ? "right hand" : "left hand";

    /// Highest terrain (ft) of the pattern on one side (1 left, -1 right): downwind 1.5 NM abeam to 2 NM before the threshold, base.
    double SideFt(string rw, int s)
    {
        var e = End(rw);
        return new[] { (-e.Len - 1852, 1.5), (-e.Len / 2, 1.5), (0, 1.5), (1852, 1.5), (2 * 1852, 1.5), (2 * 1852, 0.75) }
            .Max(p => e.At(p.Item1, s * p.Item2 * 1852) is var (x, z) ? TerrainFt(x, z, 0.5) : 0);
    }

    /// Pattern flyable: on the hand side the terrain is at least 500 ft below pattern altitude (as at the initial, Tower.Excess).
    /// Khasab (fjord, over 1800 ft on both sides at 1500 ft pattern): no -> straight-in instead of overhead and pattern.
    public bool PatternOk(string rw) => Charted || SideFt(rw, Hand(rw) == "right hand" ? -1 : 1) <= PatternFt - 500;

    // ------------------------------------------------------------------ Kutaisi (UGKO), kneeboard charts
    public static Airfield Kutaisi(bool chart = true)
    {
        double t07x = -285234.1, t07z = 682655.1, t25x = -284545.3, t25z = 685049.4;
        double len = Math.Sqrt((t25x - t07x) * (t25x - t07x) + (t25z - t07z) * (t25z - t07z));
        double h07 = Math.Atan2(t25z - t07z, t25x - t07x) * 180 / Math.PI;
        double cx = (t07x + t25x) / 2, cz = (t07z + t25z) / 2;
        return new Airfield
        {
            Name = "Kutaisi", X = cx, Z = cz, Elev = 45, MagVar = 6, Main = "25",   // DCS getRunways: "25"
            Ends = { new("07", t07x, t07z, h07, len, cx, cz), new("25", t25x, t25z, h07 + 180, len, cx, cz) },
        } is var k && chart ? k.ApplyChart() : k;
    }

    // ------------------------------------------------------------------ Kneeboard chart data (charts/caucasus.jsonc, PLATZVERFAHREN-PLAN.md)
    static JsonDocument? chart;
    internal static string? ChartFile;   // --charttest <file>
    internal static JsonElement? OwnChart;   // forum 0.15: charts.jsonc in the DCS Theatre Control folder, an airfield in there replaces the built-in entry (own procedures)
    internal static Dictionary<string, string> OwnAlias = new();   // #28: DCS name -> charts.jsonc name ("Nellis AFB" for DCS "Nellis"), Program.ChartAlias
    internal static readonly JsonDocumentOptions ChartOpts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    internal static JsonElement Chart => (chart ??= JsonDocument.Parse(ChartFile != null ? File.OpenRead(ChartFile) : typeof(Airfield).Assembly.GetManifestResourceStream("caucasus.jsonc")!,
        ChartOpts)).RootElement;

    /// Procedures from the chart data if the airfield is in there; without entry everything stays as before (E5). Built-in data Caucasus only, charts.jsonc on every map (forum 0.20).
    /// The airfield's chart entry as written: charts.jsonc, otherwise built in (Caucasus); null = none.
    public JsonElement? ChartEntry()
    {
        JsonElement a = default;
        return OwnChart?.TryGetProperty(OwnAlias.GetValueOrDefault(Name, Name), out a) == true || Theatre == "Caucasus" && Chart.TryGetProperty(Name, out a) ? a : null;
    }
    /// False for the Kutaisi that Load puts first on every map (placeholder outside the Caucasus).
    public bool OnMap => Name != "Kutaisi" || Theatre == "Caucasus";

    public Airfield ApplyChart()
    {
        if (ChartEntry() is not { } a) return this;
        static Dictionary<string, string> Strs(JsonElement e, string key) =>
            e.TryGetProperty(key, out var v) ? v.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!) : new();
        if (a.TryGetProperty("icao", out var ic)) Icao = ic.GetString()!.Trim().ToUpperInvariant();
        if (a.TryGetProperty("airspace", out var asp))
            AirspaceSet = asp.GetString()!.Trim().ToUpperInvariant() is var av && av is "B" or "C" or "D" or "E" or "CTR" ? av : throw new FormatException($"{Name}: \"airspace\": \"{asp.GetString()}\" (B, C, D, E or CTR)");
        if (a.TryGetProperty("pattern_ft", out var p)) PatternFt = p.GetDouble();
        if (a.TryGetProperty("arrdep_max_ft", out var m)) MaxFt = m.GetDouble();
        if (a.TryGetProperty("ctr_top_ft", out var ct)) ctrTopFt = ct.GetDouble();
        if (a.TryGetProperty("crp", out var crp)) foreach (var c in crp.EnumerateObject()) Crp[c.Name] = Pos(c.Value, c.Name);
        if (a.TryGetProperty("exit_only", out var eo)) ExitOnly = eo.EnumerateArray().Select(v => v.GetString()!).ToHashSet();
        if (a.TryGetProperty("notes", out var nt)) Notes = nt.EnumerateArray().Select(v => v.GetString()!).ToList();
        foreach (var (key, set) in new (string, Action<string>)[] { ("land_rwy", v => LandRwy = v), ("dep_rwy", v => DepRwy = v) })
            if (a.TryGetProperty(key, out var pr))
                set(Ends.Count == 0 || Ends.Any(e => e.Name == pr.GetString()) ? pr.GetString()! : throw new FormatException($"{Name}: \"{key}\": \"{pr.GetString()}\" ({string.Join(", ", Ends.Select(e => e.Name))})"));
        if (a.TryGetProperty("tailwind_kt", out var twk)) TailwindKt = twk.GetDouble();
        if (a.TryGetProperty("overhead_kt", out var ohk)) OverheadKt = ohk.GetInt32();
        if (a.TryGetProperty("rwy", out var rwy))
            foreach (var r in rwy.EnumerateObject())
            {
                if (Ends.Count > 0 && Ends.All(e => e.Name != r.Name) && !ChartNotes.Any(n => n.StartsWith($"{Name}: \"rwy\": \"{r.Name}\"")))   // F7 (review no. 9): "7L" for "07L" was ignored silently
                    ChartNotes.Add($"{Name}: \"rwy\": \"{r.Name}\" " + L($"gibt es auf diesem Platz nicht ({string.Join(", ", Ends.Select(e => e.Name))}), Eintrag wird nicht benutzt",
                                                                               $"is not a runway of this airfield ({string.Join(", ", Ends.Select(e => e.Name))}), entry not used"));
                if (r.Value.TryGetProperty("hand", out var h)) HandOf[r.Name] = h.GetString() is "left" or "right" ? h.GetString() + " hand" : throw new FormatException($"{Name} {r.Name}: \"hand\": \"{h.GetString()}\" (left or right)");
                if (r.Value.TryGetProperty("side", out var sd)) SideOf[r.Name] = sd.GetString()!;
                if (r.Value.TryGetProperty("initial_nm", out var ini)) InitialNm[r.Name] = ini.GetDouble();
                if (r.Value.TryGetProperty("backtrack", out var bt) && bt.GetBoolean()) Backtrack.Add(r.Name);
                if (r.Value.TryGetProperty("entry", out var en))
                    Entry[r.Name] = en.EnumerateObject().Select(e => (e.Name, e.Value.GetProperty("via").GetString() is var v && v is "overhead" or "initial" ? v!
                        : throw new FormatException($"{Name} {r.Name} entry {e.Name}: \"via\": \"{v}\" (overhead or initial)"),
                        e.Value.TryGetProperty("wp", out var wp) ? Pos(wp) : ((double X, double Z)?)null)).ToList();
                if (r.Value.TryGetProperty("exit", out var ex))
                {
                    Exit[r.Name] = ex.EnumerateObject().Select(e => e.Name).ToList();
                    foreach (var e in ex.EnumerateObject()) if (e.Value.TryGetProperty("note", out var nn)) ExitNote[(r.Name, e.Name)] = nn.GetString()!;
                }
            }
        if (Entry.Values.SelectMany(e => e.Select(x => x.Crp)).Concat(Exit.Values.SelectMany(x => x)).FirstOrDefault(k => !Crp.ContainsKey(k)) is { } miss)
            throw new FormatException($"{Name}: entry/exit \"{miss}\" is not in \"crp\"");
        foreach (var (key, dep) in new[] { ("routes", false), ("departures", true) })
            if (a.TryGetProperty(key, out var rts))
                foreach (var r in rts.EnumerateObject())
                foreach (var (rv, vi) in (r.Value.ValueKind == JsonValueKind.Array ? r.Value.EnumerateArray().ToArray() : new[] { r.Value }).Select((v, i) => (v, i)))   // Forum (Lt_Jaeger): "STRYK": [ {...}, {...} ] = one name, one variant per runway
                {
                    var (to, rws) = (dep ? "" : rv.GetProperty("to").GetString()!, rv.GetProperty("rwy").EnumerateArray().Select(v => v.GetString()!).ToArray());
                    var pts = (rv.TryGetProperty("pts", out var ptj) ? ptj.EnumerateArray().ToArray() : Array.Empty<JsonElement>()).Select(p =>
                    {
                        if (p.TryGetProperty("hdg", out var hg))   // #73 (LtJaeger): heading leg { "hdg": 266, "until": 5800 | "untilNm": 12, "turn": "left" }, departures only; position is set below
                            return ($"_HDG {hg.GetInt32()}{(p.TryGetProperty("turn", out var tn) ? " " + tn.GetString() : "")}", 0.0, 0.0, p.TryGetProperty("until", out var ul) ? ul.GetDouble() : 0.0, "hdg",
                                p.TryGetProperty("untilNm", out var un) ? un.GetDouble() : 0.0);
                        var (x, z) = Pos(p.GetProperty("pos"));
                        var (cross, ft) = new[] { ("above", "at or above"), ("at", "at"), ("below", "at or below") }
                            .Select(k => p.TryGetProperty(k.Item1, out var v) ? (k.Item2, v.GetDouble()) : default).FirstOrDefault(k => k.Item1 != null, ("", 0));
                        double ft2 = 0;
                        if (p.TryGetProperty("above", out var lo) && p.TryGetProperty("below", out var hi))   // #31 (LtJaeger): both keys = between
                        {
                            (cross, ft, ft2) = ("between", lo.GetDouble(), hi.GetDouble());
                            if (ft > ft2) throw new FormatException($"{Name} {key} {r.Name}: fix \"{p.GetProperty("fix").GetString()}\": \"above\" {ft:0} is higher than \"below\" {ft2:0}");
                        }
                        var fix = p.GetProperty("fix").GetString()!;
                        return (p.TryGetProperty("silent", out var sl) && sl.ValueKind == JsonValueKind.True && !Silent(fix) ? "_" + fix : fix, x, z, ft, cross, ft2);   // #57
                    }).ToArray();
                    if (rv.TryGetProperty("after", out var aft))   // #73 (LtJaeger): "after": "FYTTR FIVE" = the points of that (earlier) entry for this runway come first, "pts" continue it
                        pts = ((dep ? Departures : Routes).Values.FirstOrDefault(o => string.Equals(o.Name, aft.GetString(), StringComparison.OrdinalIgnoreCase) && o.Rwy.Intersect(rws).Any())
                            ?? throw new FormatException($"{Name} {key} {r.Name}: \"after\": \"{aft.GetString()}\" is not defined above for runway {string.Join("/", rws)}")).Pts.Concat(pts).ToArray();
                    for (int i = 0; i < pts.Length; i++)   // #73: heading leg = a far point on that heading from the point before (the field), steered to until the altitude / distance is reached
                        if (pts[i].Item5 == "hdg")
                        {
                            if (!dep || pts[i].Item4 <= 0 && pts[i].Item6 <= 0) throw new FormatException($"{Name} {key} {r.Name}: \"hdg\" only in departures and with \"until\" (ft) or \"untilNm\"");
                            var (px, pz, b) = (i > 0 ? pts[i - 1].Item2 : X, i > 0 ? pts[i - 1].Item3 : Z, (int.Parse(Regex.Match(pts[i].Item1, @"\d+").Value) + MagVar) * Math.PI / 180);
                            pts[i] = (pts[i].Item1, px + 30 * 1852 * Math.Cos(b), pz + 30 * 1852 * Math.Sin(b), pts[i].Item4, "hdg", pts[i].Item6);
                        }
                    if (pts.Length == 0) throw new FormatException($"{Name} {key} {r.Name}: \"pts\" is empty");
                    if (!dep && rws.FirstOrDefault(rw => !(Entry.TryGetValue(rw, out var en) && en.Any(e => e.Crp == to))) is { } bad)
                        throw new FormatException($"{Name} route {r.Name}: \"to\": \"{to}\" is no entry of runway {bad}");
                    var say = rv.TryGetProperty("say", out var sy) ? (sy.ValueKind == JsonValueKind.Array ? sy.EnumerateArray().Select(v => v.GetString()!).ToArray() : new[] { sy.GetString()! }) : null;
                    var (tgt, slot) = (dep ? Departures : Routes, vi == 0 ? r.Name : $"{r.Name}#{vi}");
                    for (int dn = 2; tgt.ContainsKey(slot); dn++) slot = $"{r.Name}#{vi}.{dn}";   // #77: the same name twice in one object (IFR block, VFR block) keeps both
                    tgt[slot] = new(r.Name, rws, to, pts, say, rv.TryGetProperty("ifr", out var ifr) && ifr.ValueKind is JsonValueKind.True or JsonValueKind.False ? ifr.GetBoolean() : null);
                }
        if (a.TryGetProperty("ground", out var g) && g.TryGetProperty("holds", out var holds))
            foreach (var h in holds.EnumerateObject()) { var (x, z) = Pos(h.Value.GetProperty("pos")); Holds[h.Name] = (x, z, h.Value.GetProperty("rwy").EnumerateArray().Select(v => v.GetString()!).ToArray()); }
        if (a.TryGetProperty("ground", out g) && g.TryGetProperty("ramps", out var ramps))
            Ramps = ramps.EnumerateObject().SelectMany(r =>
            {
                var (to, hold, vac, inb) = (Strs(r.Value, "to"), Strs(r.Value, "hold"), Strs(r.Value, "vacate"), Strs(r.Value, "in"));
                var (note, inNote) = (Strs(r.Value, "note"), Strs(r.Value, "in_note"));
                return r.Value.GetProperty("pts").EnumerateArray().Select(q => { var (x, z) = Pos(q); return new Ramp(r.Name, x, z, to, hold, vac, inb, note, inNote); });
            }).ToArray();
        if (a.TryGetProperty("ground", out g) && g.TryGetProperty("ramp_only", out var ro)) RampOnly = ro.GetBoolean();
        // K32: chart stand name only for a single DCS stand (a range "23-43" = "1-21" does not give the order)
        if (a.TryGetProperty("ground", out g) && g.TryGetProperty("stands", out var stands))
            foreach (var s in stands.EnumerateArray())
                if (s.GetProperty("dcs").GetString() is { } dn && s.GetProperty("chart").GetString() is { } cn && dn.All(char.IsAsciiDigit) && !cn.Contains('-')) StandChart[dn] = cn;
        if (a.TryGetProperty("approaches", out var aps)) ParseApproaches(aps);
        return this;
    }

    /// #91 (rmac7664): published instrument approach point. Cross/Ft/Ft2 as in routes; Faf = final approach fix, Map = missed approach point; HoldIn = inbound course of the published hold (magnetic), null = none.
    public record ApPt(string Fix, double X, double Z, double Ft, string Cross, double Ft2, bool Faf = false, bool Map = false, double? HoldIn = null, string HoldTurn = "right");
    /// #91: published approach (charts.jsonc "approaches"): runways, type (TACAN, VOR, NDB, RNAV), spoken names, IAF, the points to the MAP, the missed approach. Stage 1: arc and heading legs are skipped (the pilot flies them from the plate).
    public record Appr(string Name, string[] Rwy, string Type, string[] Say, ApPt Iaf, ApPt[] Pts, ApPt[] Missed)
    {
        /// Final approach fix: the "faf" point, otherwise the last point before the MAP, otherwise the IAF.
        public ApPt Faf => Pts.FirstOrDefault(p => p.Faf) ?? Pts.TakeWhile(p => !p.Map).LastOrDefault() ?? Iaf;
    }
    public Dictionary<string, Appr> Approaches = new(StringComparer.OrdinalIgnoreCase);

    internal void ParseApproaches(JsonElement aps)
    {
        (double X, double Z)? Known(string fix)
        {
            if (Crp.FirstOrDefault(c => c.Key.Equals(fix, StringComparison.OrdinalIgnoreCase)) is { Key: not null } c) return c.Value;
            foreach (var r in Routes.Values.Concat(Departures.Values))
                if (r.Pts.FirstOrDefault(q => q.Fix.TrimStart('_').Equals(fix, StringComparison.OrdinalIgnoreCase) && q.Cross != "hdg") is { Fix: not null } q) return (q.X, q.Z);
            if (Holds.FirstOrDefault(h => h.Key.Equals(fix, StringComparison.OrdinalIgnoreCase)) is { Key: not null } h) return (h.Value.X, h.Value.Z);
            foreach (var ap in Approaches.Values)
                if (ap.Pts.Concat(ap.Missed).Append(ap.Iaf).FirstOrDefault(q => q.Fix.Equals(fix, StringComparison.OrdinalIgnoreCase)) is { } q) return (q.X, q.Z);
            return null;
        }
        foreach (var ae in aps.EnumerateObject())
        {
            var where = $"{Name} approach {ae.Name}";
            ApPt? Pt(JsonElement p)
            {
                if (!p.TryGetProperty("fix", out var fj)) return null;   // stage 1: arc / heading legs are flown from the plate
                var fix = fj.GetString()!.Trim();
                var (x, z) = p.TryGetProperty("pos", out var pj) ? Pos(pj, fix) : Known(fix) ?? throw new FormatException($"{where}: fix \"{fix}\" has no \"pos\" and is no point of this airfield's chart");
                var (cross, ft, ft2) = p.TryGetProperty("above", out var lo) && p.TryGetProperty("below", out var hi) ? ("between", lo.GetDouble(), hi.GetDouble())
                    : p.TryGetProperty("at", out var at) && at.ValueKind == JsonValueKind.Number ? ("at", at.GetDouble(), 0.0)
                    : p.TryGetProperty("above", out lo) ? ("at or above", lo.GetDouble(), 0.0) : p.TryGetProperty("below", out hi) ? ("at or below", hi.GetDouble(), 0.0) : ("", 0.0, 0.0);
                double? hin = null; var turn = "right";
                if (p.TryGetProperty("hold", out var hj))
                {
                    if (hj.ValueKind == JsonValueKind.Object) { if (hj.TryGetProperty("inbound", out var ib)) hin = ib.GetDouble(); if (hj.TryGetProperty("turn", out var tj)) turn = tj.GetString() == "left" ? "left" : "right"; }
                    else if (hj.ValueKind == JsonValueKind.True) hin = -1;   // published hold, course on the plate
                }
                return new ApPt(fix, x, z, ft, cross, ft2, p.TryGetProperty("faf", out var fa) && fa.ValueKind == JsonValueKind.True, p.TryGetProperty("map", out var mp) && mp.ValueKind == JsonValueKind.True, hin, turn);
            }
            var o = ae.Value;
            var rws = o.TryGetProperty("rwy", out var rj) ? rj.EnumerateArray().Select(v => v.GetString()!).ToArray() : throw new FormatException($"{where}: \"rwy\" missing");
            if (Ends.Count > 0 && rws.FirstOrDefault(r => Ends.All(e => e.Name != r)) is { } br) throw new FormatException($"{where}: runway \"{br}\" ({string.Join(", ", Ends.Select(e => e.Name))})");
            var iaf = o.TryGetProperty("iaf", out var ij) ? Pt(ij) : null;
            var pts = o.TryGetProperty("pts", out var pj2) ? pj2.EnumerateArray().Select(Pt).OfType<ApPt>().ToArray() : Array.Empty<ApPt>();
            if (iaf == null && pts.Length == 0) throw new FormatException($"{where}: needs \"iaf\" or \"pts\"");
            iaf ??= pts[0];
            var mis = o.TryGetProperty("missed", out var mj) ? mj.EnumerateArray().Select(Pt).OfType<ApPt>().ToArray() : Array.Empty<ApPt>();
            var type = o.TryGetProperty("type", out var tj2) ? tj2.GetString()!.Trim().ToUpperInvariant() : Regex.Match(ae.Name.ToUpperInvariant(), @"TACAN|VOR|NDB|RNAV|GPS|LOC").Value;
            var say = o.TryGetProperty("say", out var sj) ? (sj.ValueKind == JsonValueKind.Array ? sj.EnumerateArray().Select(v => v.GetString()!).ToArray() : new[] { sj.GetString()! }) : Array.Empty<string>();
            Approaches[ae.Name] = new Appr(ae.Name, rws, type, say, iaf, pts, mis);
        }
    }

    /// Point as printed ("42°15.924'N 042°30.086'E") or DCS [x, z].
    internal static (double X, double Z) PointPos(JsonElement v, string what = "") => Pos(v, what);   // #79: flight plan waypoints
    static (double X, double Z) Pos(JsonElement v, string what = "")   // what: name of the point for the error message (F7)
    {
        if (v.ValueKind == JsonValueKind.Array) return (v[0].GetDouble(), v[1].GetDouble());
        var m = Regex.Match(v.GetString()!, @"(\d+)°([\d.]+)'([NS])\s+(\d+)°([\d.]+)'([EW])");
        if (!m.Success) throw new FormatException((what == "" ? "" : $"\"{what}\": ") + "Kartenkoordinate: " + v.GetString());
        double D(int i) => double.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
        return Ll2Xz((D(1) + D(2) / 60) * (m.Groups[3].Value == "S" ? -1 : 1), (D(4) + D(5) / 60) * (m.Groups[6].Value == "W" ? -1 : 1));
    }

    /// WGS84 -> DCS x/z. Caucasus: Transverse Mercator lon_0 33°, k0 0.9996 (selftest against Beacons.lua: 164 beacons under 1 m).
    /// Other maps (forum 0.20, charts.jsonc): same projection, central meridian and offset fitted to the map's Beacons.lua (Proj).
    public static (double X, double Z) Ll2Xz(double lat, double lon)
    {
        var (l0, dx, dz) = Theatre == "Caucasus" ? (33, -4998115.0, -99517.0) : Proj(Theatre) is { } q ? (q.Lon0, q.Dx, q.Dz)
            : throw new FormatException($"latitude/longitude unknown on {Theatre} (DCS installation or Beacons.lua not found), use DCS coordinates [x, z]");
        var (n, e) = Tm(lat, lon, l0);
        return (n + dx, e + dz);
    }

    static (string Map, (int Lon0, double Dx, double Dz, double Err)? P)? proj;
    static (int Lon0, double Dx, double Dz, double Err)? Proj(string map) =>
        (proj?.Map == map ? proj : proj = (map, FitProj(Path.Combine(TerrainDir(Program.DcsDir(), map), "Beacons.lua")))).Value.P;

    /// Central meridian (whole degree) and offset with the smallest error over all beacons with positionGeo; null = no file or no fit under 50 m.
    internal static (int Lon0, double Dx, double Dz, double Err)? FitProj(string beacons)
    {
        if (!File.Exists(beacons)) return null;
        var pts = Regex.Matches(File.ReadAllText(beacons), @"position = \{ ([-\d.]+), [-\d.]+, ([-\d.]+) \};(?:(?!position)[\s\S])*?positionGeo = \{ latitude = ([-\d.]+), longitude = ([-\d.]+) \}")
            .Select(m => Enumerable.Range(1, 4).Select(i => double.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture)).ToArray()).ToList();
        if (pts.Count < 3) return null;
        var best = Enumerable.Range(-180, 361).Select(l0 =>
        {
            var d = pts.Select(p => Tm(p[2], p[3], l0) is var (n, e) ? (X: p[0] - n, Z: p[1] - e) : default).ToList();
            var (dx, dz) = (d.Average(v => v.X), d.Average(v => v.Z));
            return (l0, dx, dz, d.Max(v => Math.Sqrt((v.X - dx) * (v.X - dx) + (v.Z - dz) * (v.Z - dz))));
        }).MinBy(r => r.Item4);
        return best.Item4 < 50 ? best : null;
    }

    /// Transverse Mercator WGS84, k0 0.9996, Snyder series: (northing, easting) in m without false offsets.
    static (double N, double E) Tm(double lat, double lon, double lon0)
    {
        const double a = 6378137, f = 1 / 298.257223563, k0 = 0.9996, e2 = f * (2 - f), ep2 = e2 / (1 - e2);
        double p = lat * Math.PI / 180, s = Math.Sin(p), c = Math.Cos(p), t = Math.Tan(p);
        double n = a / Math.Sqrt(1 - e2 * s * s), T = t * t, C = ep2 * c * c, A = (lon - lon0) * Math.PI / 180 * c;
        double M = a * ((1 - e2 / 4 - 3 * e2 * e2 / 64 - 5 * e2 * e2 * e2 / 256) * p - (3 * e2 / 8 + 3 * e2 * e2 / 32 + 45 * e2 * e2 * e2 / 1024) * Math.Sin(2 * p)
                        + (15 * e2 * e2 / 256 + 45 * e2 * e2 * e2 / 1024) * Math.Sin(4 * p) - 35 * e2 * e2 * e2 / 3072 * Math.Sin(6 * p));
        double east = k0 * n * (A + (1 - T + C) * Math.Pow(A, 3) / 6 + (5 - 18 * T + T * T + 72 * C - 58 * ep2) * Math.Pow(A, 5) / 120);
        double north = k0 * (M + n * t * (A * A / 2 + (5 - T + 9 * C + 4 * C * C) * Math.Pow(A, 4) / 24 + (61 - 58 * T + T * T + 600 * C - 330 * ep2) * Math.Pow(A, 6) / 720));
        return (north, east);
    }

    // ------------------------------------------------------------------ all others: data from DCS (Airbase:getRunways)
    /// rwys: (name, course rad, center x, z, length). DCS course is the negative heading of the named direction.
    public static Airfield FromDcs(string name, double x, double z, double elev,
                                   IEnumerable<(string Name, double Course, double X, double Z, double Len)> rwys)
    {
        var f = new Airfield { Name = name, X = x, Z = z, Elev = elev };
        var vars = new List<double>();
        foreach (var r in rwys)
        {
            var n = Pad(r.Name.Split('-')[0].Trim());
            if (!int.TryParse(new string(n.TakeWhile(char.IsDigit).ToArray()), out int num)) continue;
            double h = ((-r.Course * 180 / Math.PI) % 360 + 360) % 360;
            if (Diff(h, num * 10) > 90) h = (h + 180) % 360;
            double dx = Math.Cos(h * Math.PI / 180), dz = Math.Sin(h * Math.PI / 180);
            // Duplicate runway (Abu Dhabi: "31" 3907 m and "31" 3032 m on the same centerline): same heading, under 50 m lateral, overlapping -> one, the longer
            int d = f.Ends.FindIndex(e => Diff(e.Hdg, h) < 10 && Math.Abs((r.X - e.CX) * e.Dz - (r.Z - e.CZ) * e.Dx) < 50 && Math.Abs((r.X - e.CX) * e.Dx + (r.Z - e.CZ) * e.Dz) < (e.Len + r.Len) / 2);
            if (d >= 0)
            {
                if (r.Len > f.Ends[d].Len)
                    (f.Ends[d], f.Ends[d ^ 1]) = (new(f.Ends[d].Name, r.X - r.Len / 2 * dx, r.Z - r.Len / 2 * dz, h, r.Len, r.X, r.Z),
                                                  new(f.Ends[d ^ 1].Name, r.X + r.Len / 2 * dx, r.Z + r.Len / 2 * dz, (h + 180) % 360, r.Len, r.X, r.Z));
                continue;
            }
            f.Ends.Add(new(n, r.X - r.Len / 2 * dx, r.Z - r.Len / 2 * dz, h, r.Len, r.X, r.Z));
            f.Ends.Add(new(Opposite(n), r.X + r.Len / 2 * dx, r.Z + r.Len / 2 * dz, (h + 180) % 360, r.Len, r.X, r.Z));
            vars.Add(((h - num * 10) % 360 + 540) % 360 - 180);
        }
        // Parallel runways: DCS names them without side, one direction per runway (Dubai "30" and "12", Al Dhafra "13" and "31"). Name per landing direction by the
        // lateral position of the other runways with the same heading (±10°, over 50 m apart): L left in landing direction, R right, C between.
        // The opposite direction follows as a mirror image (30R/12L). Sides from DCS stay.
        f.Ends = f.Ends.Select(e => char.IsDigit(e.Name[^1]) && f.Ends.Where(o => Diff(o.Hdg, e.Hdg) < 10).Select(o => (o.CX - e.CX) * e.Dz - (o.CZ - e.CZ) * e.Dx)
            .Where(l => Math.Abs(l) > 50).ToList() is { Count: > 0 } left ? e with { Name = e.Name + (left.All(l => l < 0) ? "L" : left.All(l => l > 0) ? "R" : "C") } : e).ToList();
        f.Main = f.Ends.FirstOrDefault()?.Name ?? "";
        // K26: reference point = mean of the runway centers (the DCS airfield point is up to 1 NM off and shifts all radii)
        if (f.Ends.Count > 0) { f.X = f.Ends.Average(e => e.CX); f.Z = f.Ends.Average(e => e.CZ); }
        // Runway numbers are often old (Batumi "31" -> -4°, real +6°): Caucasus fixed like Kutaisi; live from DCS overrides (Program, export telemetry)
        f.MagVar = Theatre == "Caucasus" ? 6 : vars.Count > 0 ? Math.Clamp(Math.Round(vars.Average()), -20, 20) : 0;
        f.PatternFt = Math.Round((elev / Ft + (Warbirds.WwiiMap ? 1000 : 1500)) / 100) * 100;   // WWII maps: 1000 ft AGL pattern (a chart's pattern_ft overrides)
        f.MaxFt = f.PatternFt + 500;
        return f;
    }

    /// Chart entries of the last Load that failed with the runways known (airfield, message); those airfields are loaded without chart data.
    public static readonly List<(string Name, string Message)> ChartFaults = new();
    /// F7 (review no. 9): chart entries that were used but name something this airfield does not have (runway "7L" for "07L"); logged, the rest of the entry counts.
    public static readonly List<string> ChartNotes = new();

    /// File from the mission script: "A;Name;x;z;elev" followed by "R;Name;course;x;z;length". Kutaisi always from the map, Caucasus airfields with chart data get it (ApplyChart).
    public static List<Airfield> Load(string? file)
    {
        ChartFaults.Clear(); ChartNotes.Clear();
        Airfield kut;
        try { kut = Kutaisi(); }   // F7 (review no. 9): a faulty Kutaisi entry (wrong runway) ended the program at the start
        catch (Exception e) { ChartFaults.Add(("Kutaisi", e.Message)); kut = Kutaisi(false); }
        var list = new List<Airfield> { kut };
        if (file == null || !File.Exists(file)) return list;
        string? name = null;
        double ax = 0, az = 0, el = 0;
        int id = 0, side = 0;
        var rw = new List<(string, double, double, double, double)>();
        var spots = new List<(double X, double Z, int Num, int Type)>();
        void Flush()
        {
            if (name == "Kutaisi") list[0].Spots = spots.ToList();
            else if (name != null && rw.Count > 0)
            {
                Airfield f;
                // (#48, LtJaeger) a faulty chart entry that only shows with the runways (land_rwy not on this airfield) must not end the program
                try { f = FromDcs(name, ax, az, el, rw).ApplyChart(); }
                catch (Exception e)
                {
                    // ponytail: the airfield then has no procedures at all, also not the built-in Caucasus ones; fall back to the built-in entry if that ever matters
                    ChartFaults.Add((name, e.Message));
                    f = FromDcs(name, ax, az, el, rw);
                }
                f.Id = id; f.Side = side; f.Spots = spots.ToList(); list.Add(f);
            }
            spots.Clear();
            rw.Clear();
        }
        foreach (var line in File.ReadAllLines(file))
        {
            var p = line.Split(';');
            double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
            if (p[0] == "M" && p.Length >= 2) Theatre = p[1];
            else if (p[0] == "A" && p.Length >= 5)
            {
                Flush(); name = p[1]; ax = D(2); az = D(3); el = D(4);
                id = p.Length >= 6 && int.TryParse(p[5], out var i) ? i : 0;
                side = p.Length >= 7 && int.TryParse(p[6], out var sd) ? sd : 0;
                if (name == "Kutaisi") (list[0].Id, list[0].Side) = (id, side);
            }
            else if (p[0] == "R" && p.Length >= 6) rw.Add((p[1], D(2), D(3), D(4), D(5)));
            else if (p[0] == "P" && p.Length >= 3) spots.Add((D(1), D(2), p.Length >= 5 ? (int)D(3) : 0, p.Length >= 5 ? (int)D(4) : 0));
        }
        Flush();
        return list;
    }

    /// Airfield frequencies from <DCS>\Mods\terrains\<map>\Radio.lua (radioId 'airfieldNN_0', UHF and VHF_HI, AM) and call name (nato/common, also for Red:
    /// ussr "Krasnodar" is Pashkovsky, nato "Krasnodar" Center). Words only, no ICAO/capitals (Gulf: "OMAA", "KERMAN", "SharjahIntl").
    public static void LoadRadio(IEnumerable<Airfield> fields, string dcsDir)
    {
        var byId = RadioTable(dcsDir, Theatre);
        foreach (var f in fields) if (byId.TryGetValue(f.Id, out var r)) (f.Uhf, f.Vhf, f.Callsign, f.RadioName) = r;
    }

    /// Name from Radio.lua/Beacons.lua (frequencies.jsonc without mission data): DCS comment before radioId, otherwise display_name of the airfield beacons, otherwise call name; "_" -> " ".
    public string RadioName = "";

    /// #19: folder of a map in Mods\terrains: the mission names the map as its entry.lua does (SinaiMap is in Sinai, GermanyCW in GermanyColdWar), otherwise the folder of the same name.
    public static string TerrainDir(string dcsDir, string map)
    {
        var root = Path.Combine(dcsDir, "Mods", "terrains");
        if (map == "" || Directory.Exists(Path.Combine(root, map)) || !Directory.Exists(root)) return Path.Combine(root, map);
        bool Is(string d) => File.Exists(Path.Combine(d, "entry.lua")) && Regex.IsMatch(File.ReadAllText(Path.Combine(d, "entry.lua")), $@"(self_ID|\['id'\])\s*=\s*""{Regex.Escape(map)}""");
        return Directory.GetDirectories(root).FirstOrDefault(Is) ?? Path.Combine(root, map);
    }

    /// Radio.lua of a map: airfields by Id with UHF, VHF_HI, call name (words) and name (RadioName). Empty without file.
    public static Dictionary<int, (double Uhf, double Vhf, string Cs, string Name)> RadioTable(string dcsDir, string map)
    {
        var dir = TerrainDir(dcsDir, map);
        var byId = new Dictionary<int, (double Uhf, double Vhf, string Cs, string Name)>();
        if (!File.Exists(Path.Combine(dir, "Radio.lua"))) return byId;
        var beacons = File.Exists(Path.Combine(dir, "Beacons.lua")) ? File.ReadAllText(Path.Combine(dir, "Beacons.lua")) : "";
        var parts = File.ReadAllText(Path.Combine(dir, "Radio.lua")).Split("radioId");
        for (int i = 1; i < parts.Length; i++)
        {
            var block = parts[i];
            var id = Regex.Match(block, @"^\s*=\s*'airfield(\d+)_0'");
            if (!id.Success) continue;
            double F(string band) => Regex.Match(block, $@"\[{band}\]\s*=\s*\{{\s*MODULATIONTYPE_AM,\s*([\d.]+)") is { Success: true } m
                ? Math.Round(double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 1e6, 3) : 0;
            var cs = Regex.Match(block, @"\[""(?:nato|common)""\]\s*=\s*\{\s*_\(""([A-Z][a-z]{3,}(?: [A-Z][a-z]{3,})*)""\)").Groups[1].Value;
            var name = new[] { Regex.Match(parts[i - 1], @"--[ \t]*([^\r\n]+?)[ \t]*\r?\n\s*$").Groups[1].Value,
                               Regex.Match(beacons, $@"display_name\s*=\s*_\('([^']+)'\);\s*beaconId\s*=\s*'airfield{id.Groups[1].Value}_").Groups[1].Value,
                               Regex.Match(block, @"\[""(?:nato|common)""\]\s*=\s*\{\s*_\(""([^""]+)""\)").Groups[1].Value, $"airfield {id.Groups[1].Value}" }
                       .First(s => s != "").Replace('_', ' ');
            byId[int.Parse(id.Groups[1].Value)] = (F("UHF"), F("VHF_HI"), cs, name);
        }
        return byId;
    }

    /// Navigation aids from <DCS>\Mods\terrains\<map>\Beacons.lua (beaconId 'airfieldNN_k'): ILS per runway, TACAN/VOR/NDB/PRMG/RSBN per airfield.
    /// Localizer stands beyond the runway end, direction points toward the approach: landing heading = direction + 180, runway with the smallest lateral distance (parallel runways).
    public static void LoadBeacons(IEnumerable<Airfield> fields, string dcsDir)
    {
        var file = Path.Combine(TerrainDir(dcsDir, Theatre), "Beacons.lua");
        if (!File.Exists(file)) return;
        var byId = fields.Where(f => f.Id > 0).ToDictionary(f => f.Id);
        foreach (var block in File.ReadAllText(file).Split("beaconId").Skip(1))
        {
            var id = Regex.Match(block, @"^\s*=\s*'airfield(\d+)_\d+'");
            if (!id.Success || !byId.TryGetValue(int.Parse(id.Groups[1].Value), out var f)) continue;
            string S(string re) => Regex.Match(block, re).Groups[1].Value;
            double D(string re) => double.TryParse(S(re), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
            string type = S(@"type\s*=\s*BEACON_TYPE_(\w+)"), cs = S(@"callsign\s*=\s*'([^']*)'");
            double mhz = Math.Round(D(@"frequency\s*=\s*([\d.]+)") / 1e6, 3);
            int ch = (int)D(@"channel\s*=\s*(\d+)");
            switch (type)
            {
                case "ILS_LOCALIZER":
                    double lx = D(@"position\s*=\s*\{\s*([-\d.]+)"), lz = D(@"position\s*=\s*\{\s*[-\d.]+\s*,\s*[-\d.]+\s*,\s*([-\d.]+)");
                    double h = D(@"direction\s*=\s*([-\d.]+)") + 180;
                    var end = f.Ends.Where(r => Diff(r.Hdg, h) < 30).MinBy(r => Math.Abs((lx - r.ThrX) * r.Dz - (lz - r.ThrZ) * r.Dx));
                    if (end != null) f.Ils[end.Name] = (mhz, cs);
                    break;
                case "TACAN": (f.Tacan, f.TacanId) = (ch, cs); break;
                case "VOR": (f.Vor, f.VorId) = (mhz, cs); break;
                case "PRMG_LOCALIZER": f.Prmg = ch; break;
                case "RSBN": f.Rsbn = ch; break;
                case "ILS_FAR_HOMER" or "ILS_NEAR_HOMER" or "AIRPORT_HOMER" or "AIRPORT_HOMER_WITH_MARKER":   // K16: kHz; not doubled on reload
                    var ndb = (cs, (int)Math.Round(mhz * 1000));
                    if (ndb.Item2 > 0 && !f.Ndb.Contains(ndb)) f.Ndb.Add(ndb);
                    break;
            }
        }
    }

    /// "ILS 07 109.75 IKS, TACAN 44X KTS, VOR 113.60 KT, NDB AP 443 / P 215" (kneeboard), "" without aids.
    public string NavText() => string.Join(", ", Ils.OrderBy(i => i.Key).Select(i => FormattableString.Invariant($"ILS {i.Key} {i.Value.Mhz:0.00} {i.Value.Id}"))
        .Concat(Tacan > 0 ? new[] { $"TACAN {Tacan}X {TacanId}" } : Array.Empty<string>())
        .Concat(Vor > 0 ? new[] { FormattableString.Invariant($"VOR {Vor:0.00} {VorId}") } : Array.Empty<string>())
        .Concat(Ndb.Count > 0 ? new[] { "NDB " + NdbText() } : Array.Empty<string>()));
    /// "AP 443 / P 215" (ident, kHz)
    public string NdbText() => string.Join(" / ", Ndb.Select(n => $"{n.Id} {n.Khz}"));

    static double Diff(double a, double b) => Math.Abs(((a - b) % 360 + 540) % 360 - 180);
    static string Pad(string n) => n.Length > 0 && char.IsDigit(n[0]) && (n.Length == 1 || !char.IsDigit(n[1])) ? "0" + n : n;

    /// "07" -> "25", "13L" -> "31R"
    internal static string Opposite(string n)
    {
        int num = int.Parse(new string(n.TakeWhile(char.IsDigit).ToArray()));
        var suffix = n[n.TakeWhile(char.IsDigit).Count()..].Replace("L", "x").Replace("R", "L").Replace("x", "R");
        return ((num + 17) % 36 + 1).ToString("00") + suffix;
    }
}
