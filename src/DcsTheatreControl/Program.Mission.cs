using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using NAudio.Wave;

namespace DcsTheatreControl;
static partial class Program
{
    // ------------------------------------------------------------ Mission data (KutaisiATC.lua -> %TMP%\DcsTheatreControl-State.txt)
    static string StateFile => Path.Combine(Tmp, "DcsTheatreControl-State.txt");
    static DateTime stateStamp, stateTime = DateTime.MinValue;
    static bool lsoWarm;
    static List<Traffic> Ai = new();
    static double aiAt;   // Time of the last AI state (climb rate)
    static Dictionary<string, (double Wx, double Wz, double TempC, double Pa)> Wx = new();
    static (bool Clouds, double BaseM, double VisM) Sky = (false, 0, 80000);
    static bool MissionData => (Clock - stateTime).TotalSeconds < 5;

    // B3: options of the mission (DCSTC_CONFIG in a trigger -> "CFG;{json}" from DcsTheatreControlMission.lua). Applied on top of config.jsonc for this mission only, never written to disk;
    // dropped at the next mission start (SESSION line, run time jump back). Whitelist: Frequencies (existing keys), CenterSectors, Notams, CarrierOps/CarrierWindowStart/CarrierWindowLength/CarrierCycle. Mission authors write it: anything odd is ignored.
    static string? missionOpts;
    static Dictionary<string, double>? baseFreqs;
    static Dictionary<string, List<string>>? baseNotams;
    static List<CenterSector> missionSectors = new();
    static bool missionNotams;
    static (string Ops, int Start, int Len, int Every)? baseCarrier;

    internal static void DropMissionOpts()
    {
        if (missionOpts == null) return;
        missionOpts = null;
        if (baseFreqs != null) { Cfg.Frequencies.Clear(); foreach (var x in baseFreqs) Cfg.Frequencies[x.Key] = x.Value; }
        var notams = missionNotams;
        missionNotams = false;
        if (baseNotams != null) Cfg.Notams = baseNotams;
        (baseFreqs, baseNotams) = (null, null);
        if (baseCarrier is { } bc) (Carrier.OpsMode, Carrier.WinStart, Carrier.WinLen, Carrier.WinEvery) = bc;
        baseCarrier = null;
        missionSectors = new();
        FlightPlans.SetMission(null);   // #79
        Tower.CenterSectors = Cfg.CenterSectors.Concat(OwnSectors).ToList();
        if (notams) SetNotams();
        Log("[Mission] options from the mission dropped, config.jsonc values again");
    }

    internal static void ApplyMissionOpts(string json)
    {
        DropMissionOpts();
        var notes = new List<string>();
        JsonElement root;
        try { root = JsonDocument.Parse(json).RootElement; } catch (JsonException) { Log("[Mission] options from the mission: not valid JSON, ignored"); return; }
        if (root.ValueKind != JsonValueKind.Object) { Log("[Mission] options from the mission: not a table, ignored"); return; }
        missionOpts = json;
        baseFreqs = new(Cfg.Frequencies);
        baseNotams = Cfg.Notams;
        Cfg.Notams = Cfg.Notams.ToDictionary(x => x.Key, x => x.Value);
        baseCarrier = (Carrier.OpsMode, Carrier.WinStart, Carrier.WinLen, Carrier.WinEvery);
        bool notamsChanged = false;
        foreach (var (key, v) in root.EnumerateObject().Select(x => (x.Name, x.Value)))
        {
            if (key == "Frequencies" && v.ValueKind == JsonValueKind.Object)
                foreach (var f in v.EnumerateObject())
                {
                    var k = Cfg.Frequencies.Keys.FirstOrDefault(c => c.Equals(f.Name, StringComparison.OrdinalIgnoreCase));
                    if (k != null && f.Value.ValueKind == JsonValueKind.Number && f.Value.GetDouble() is >= 30 and <= 400 and var mhz) { Cfg.Frequencies[k] = mhz; notes.Add($"{k}={mhz.ToString("0.0##", CultureInfo.InvariantCulture)}"); }
                    else notes.Add($"Frequencies.{f.Name} ignored");
                }
            else if (key == "CenterSectors" && v.ValueKind == JsonValueKind.Array)
                foreach (var e in v.EnumerateArray().Take(20))
                {
                    CenterSector? s = null;
                    try { s = e.Deserialize<CenterSector>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch (JsonException) { }
                    if (s != null && s.Name.Trim() != "" && s.Freq is >= 30 and <= 400 && s.RadiusNm is > 0 and <= 1000 && s.Side.ToLowerInvariant() is "" or "blue" or "red") { missionSectors.Add(s); notes.Add($"sector {s.Name}{(s.Gci ? " (GCI)" : "")}"); }
                    else notes.Add("a CenterSectors entry ignored");
                }
            else if (key == "Notams" && v.ValueKind == JsonValueKind.Object)
                foreach (var f in v.EnumerateObject())
                {
                    var af = Fields.FirstOrDefault(a => a.Name.Equals(f.Name, StringComparison.OrdinalIgnoreCase));
                    var list = f.Value.ValueKind == JsonValueKind.Array ? f.Value.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(x => x != "" && x.Length <= 200).Take(10).ToList() : new();
                    if (af != null && list.Count > 0) { Cfg.Notams[af.Name] = list; notamsChanged = true; notes.Add($"NOTAM {af.Name} x{list.Count}"); }
                    else notes.Add($"Notams.{f.Name} ignored");
                }
            else if (key == "CarrierOps" && v.ValueKind == JsonValueKind.String && v.GetString()!.Trim().ToLowerInvariant() is var ops && ops is "flex" or "cyclic") { Carrier.OpsMode = ops; notes.Add($"CarrierOps={ops}"); }
            else if (key is "CarrierWindowStart" or "CarrierWindowLength" or "CarrierCycle" && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var min) && min is >= 0 and <= 1440)
            {
                if (key == "CarrierWindowStart") Carrier.WinStart = min; else if (key == "CarrierWindowLength") Carrier.WinLen = min; else Carrier.WinEvery = min;
                notes.Add($"{key}={min}");
            }
            else if (key == "FlightPlans" && v.ValueKind == JsonValueKind.Object)   // #79: flight plans of the mission (win over flightplans.jsonc)
            {
                foreach (var b in FlightPlans.SetMission(v)) notes.Add("FlightPlans: " + b);
                notes.Add("flight plans " + string.Join(", ", FlightPlans.MissionNames));
            }
            else notes.Add($"{key} ignored (unknown or wrong type)");
        }
        Tower.CenterSectors = Cfg.CenterSectors.Concat(OwnSectors).Concat(missionSectors).ToList();
        if (notamsChanged) { missionNotams = true; SetNotams(); }
        Log("[Mission] options from the mission: " + string.Join("; ", notes));
    }

    static double missionSec = -1;   // Mission run time (timer.getTime) of the last state
    /// R120: mission run time jumps back = new mission or restart: old identifiers gone, the first ATIS with fresh weather gets exactly one identifier.
    /// Not after a wall-clock gap: pause (ESC) halts the mission clock and writing, the identifier stays.
    static void MissionGap(double sec)
    {
        if (sec < missionSec && Atis.Count > 0) { Atis.Clear(); Log("[ATIS] neue Mission (Laufzeit zurückgesprungen) -> Kennungen neu"); }
        if (sec < missionSec) { DropMissionOpts(); Tower.Sky = null; Carrier.NewMission(); Ops.NewMission(); Flights.Reset(); NewMissionState(); Tower.NewMission(); }   // unit ids are reused in the new mission: Flights.Reset also clears Abm; new mission: weather of the old one is gone   // Review l4: R229 "99" state reset per ship
        missionSec = sec;
    }

    /// F7: state of the old mission that would carry over (same group names, new units): AI traffic, holds and queues, carrier turn, JTAC console line.
    static void NewMissionState()
    {
        aiSent.Clear(); lastAiStart.Clear(); AiCallsign.Clear(); aiStage.Clear(); AiGid.Clear(); ArrQueue.Clear(); AiFuel.Clear(); Holds.Clear();
        boatInWind.Clear(); boatTurnAt.Clear(); JtacSeen.Clear();
    }

    /// J/Q/N lines of the state file (JTAC-PLAN, interface mission-app): J;id;kind;cs;side;x;z;alt;freq;mod;code;alive  Q;id;group;type;count;x;z;alt;moving;flak;mgrs;lat;lon;fx;fz  N;side;name;x;z
    internal static void JtacLine(string[] p, List<Ops.Leader> jl, List<Ops.Trg> jt, List<(int, string, double, double)> jn)
    {
        double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
        double F(int i) => p[i] == "" ? double.NaN : D(i);
        if (p[0] == "J" && p.Length >= 12) jl.Add(new(p[1], p[2], p[3], (int)D(4), D(5), D(6), D(7), p[8] == "" ? 0 : D(8), p[9], p[10], p[11] == "1"));
        else if (p[0] == "Q" && p.Length >= 15) jt.Add(new(p[1], p[2], p[3], (int)D(4), D(5), D(6), D(7), p[8] == "1", p[9] == "1", p[10], D(11), D(12), F(13), F(14), p.Length > 15 ? p[15] : ""));   // field 15 (types of the whole group) optional: old state files have none
        else if (p[0] == "N" && p.Length >= 5) jn.Add(((int)D(1), p[2], D(3), D(4)));
    }

    /// #56: Z;x;z;r[;zone name] -> range; the generic names ("Range", "Range-2") get NATO names in the order of the generic ones (`so far` = the zones before it).
    internal static Ops.Zone ZoneLine(string[] p, List<Ops.Zone> sofar)
    {
        double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
        var gen = sofar.Count(z => z.Name.StartsWith("Range ") && Array.IndexOf(Ops.NatoNames, z.Name[6..]) >= 0);
        return Ops.ParseRange(p.Length > 4 ? string.Join(";", p[4..]) : "Range", gen, D(1), D(2), D(3));
    }

    /// F;group;freq[;t]: AWACS (or tanker "t") frequency of the mission; AwacsMissionFreq=false: AWACS stays on Frequencies "AWACS" (key kept for callsign recognition)
    internal static readonly HashSet<string> TankerRetuned = new();   // tanker groups switched to the "Tanker" frequency in this mission (TankerMissionFreq=false)
    internal static void FreqLine(string[] p)
    {
        var f = double.Parse(p[2], CultureInfo.InvariantCulture);
        if (p.Length > 3 && p[3] == "t")
        {
            var own = Cfg.Frequencies.GetValueOrDefault("Tanker", 255.5);
            Ops.TankerFreq[p[1]] = Cfg.TankerMissionFreq ? f : own;
            // forum (JSF_Aggie 2026-12-18): the basket comes from the DCS tanker, and it only hears "Intent to refuel"/"Ready pre-contact" on its own frequency -> switch it to ours (once per mission)
            if (!Cfg.TankerMissionFreq && Math.Abs(f - own) > 0.001 && TankerRetuned.Add(p[1])) AiCmd($"TFREQ;{p[1]};{own.ToString("0.000", CultureInfo.InvariantCulture)}");
        }
        else Ops.AwacsFreq[p[1]] = Cfg.AwacsMissionFreq ? f : Cfg.Frequencies.GetValueOrDefault("AWACS", 251.5);
    }

    static readonly HashSet<string> JtacSeen = new();
    static void ReadState()
    {
        if (!File.Exists(StateFile)) return;
        var stamp = File.GetLastWriteTimeUtc(StateFile);
        if (stamp == stateStamp || DateTime.UtcNow - stamp > TimeSpan.FromSeconds(5)) return;
        string[] lines;
        try { lines = File.ReadAllLines(StateFile); } catch (IOException) { return; }
        stateStamp = stamp;
        stateTime = Clock;
        var ai = new List<Traffic>();
        var wx = new Dictionary<string, (double, double, double, double)>();
        var det = new Dictionary<int, Dictionary<int, bool>>();   // Radar picture per side (V9)
        var gci = new HashSet<int>();
        var stn = new Dictionary<int, List<Ops.Station>>(); var noAlt = new HashSet<int>();   // A1/A2: ground radar stations per side, units only 2D radars see
        var sams = new Dictionary<int, List<Ops.Sam>>();   // A5a: missile zones per side
        var wzs = new List<Ops.Wz>();                      // A5b: weapons status zones
        var tasks = new List<Ops.OcsTask>();               // #66: task zones of the Operation Command Service
        var boats = new List<Carrier.Boat>();
        var radars = new List<Carrier.RadarShip>();
        var fu = new Dictionary<string, Flights.Unit>();
        var llg = new List<(double, double, double, double)>();   // FI2: L lines
        var jl = new List<Ops.Leader>(); var jt = new List<Ops.Trg>(); var jn = new List<(int, string, double, double)>();   // J/Q/N: JTAC leaders, their targets, navigation points
        var rz = new List<Ops.Zone>();   // A17: mission without range zone (mission change) -> no range controller any more
        var cry = new Dictionary<string, Warbirds.Crystals>();
        var gnd = new List<Warbirds.Gnd>();
        foreach (var line in lines)
        {
            var p = line.Split(';');
            double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
            try
            {
                switch (p[0])
                {
                    case "G" when p.Length >= 4: Sky = (D(1) > 0, D(2), D(3)); Carrier.Ceiling = p.Length < 5 || D(4) > 0; break;
                    case "S" when p.Length >= 2: MissionGap(D(1)); break;   // R120: mission runtime
                    case "J" or "Q" or "N": JtacLine(p, jl, jt, jn); break;   // J1-J3: JTAC leaders, their targets, navigation points
                    case "L" when p.Length >= 5: llg.Add((D(1), D(2), D(3), D(4))); break;   // FI2: lat/lon grid (x;z;lat;lon)
                    case "Z" when p.Length >= 4: rz.Add(ZoneLine(p, rz)); break;     // #56: Z;x;z;r[;zone name] (without name: older mission = "Range Alpha")
                    case "B" when p.Length >= 3: Ops.Bulls[p.Length >= 4 && int.TryParse(p[3], out var bs) ? bs : 0] = (D(1), D(2)); break;   // Bullseye per side
                    case "K" when p.Length >= 3:                                                 // Tanker TACAN[;track]
                        Ops.Beacons[p[1]] = p[2];
                        if (p.Length > 3 && p[3] != "") Ops.Tracks[p[1]] = p[3];
                        break;
                    case "X" when Warbirds.ParseX(p) is { } wc: cry[p[1]] = wc; break;   // Warbirds part 4: X;unit;type;home;dest;A;B;C;D crystals of a warbird slot
                    case "H" when p.Length >= 8: gnd.Add(new(int.Parse(p[1]), p[2], int.Parse(p[3]), p[4] == "1", D(5), D(6), D(7))); break;   // Warbirds part 5: H;side;cat;count;moving;x;z;hdg enemy ground/ship group
                    case "F" when p.Length >= 3: FreqLine(p); break;   // AWACS radio frequency (mission), "t": tanker (TP7)
                    case "C" when p.Length >= 12:   // C;unit;group;type;x;z;hdg;speed;side;freq;tacan;icls;wx;wz;pa;noTurn (carrier)
                        boats.Add(new(p[1], p[2], p[3], D(4), D(5), D(6), D(7), int.Parse(p[8]), D(9), p[10], p[11], p.Length > 13 ? D(12) : 0, p.Length > 13 ? D(13) : 0, p.Length > 14 ? D(14) : 0, p.Length > 15 && p[15] == "1"));
                        break;
                    case "Y" when p.Length >= 2: Carrier.Clock = D(1); Carrier.Skew = Carrier.Clock - Now(); Carrier.Sun = p.Length >= 3 && p[2] != "" ? D(2) : double.NaN; Ops.Year = p.Length >= 4 ? (int)D(3) : 0;
                        Carrier.Night = p.Length >= 5 && p[4] is "0" or "1" ? p[4] == "1" : null; break;   // Mission clock[;sun elevation at the carrier;year;night = ½ h after sunset to ½ h before sunrise]
                    case "R" when p.Length >= 8: radars.Add(new(p[1], p[2], p[3], D(4), D(5), int.Parse(p[6]), D(7))); break;   // R;unit;group;type;x;z;side;freq (Red Crown ship, Carrier.RadarShips); the GCI line below has two fields
                    case "R" when p.Length >= 2: gci.Add((int)D(1)); break;                    // Side with ground radar (GCI, V19)
                    case "D" when p.Length >= 2:                                                 // D;side[;unit;type known]
                        if (!det.TryGetValue((int)D(1), out var ds)) det[(int)D(1)] = ds = new();
                        if (p.Length >= 4) ds[p[2].GetHashCode()] = p[3] == "1";
                        if (p.Length >= 5 && p[4] == "0") noAlt.Add(p[2].GetHashCode());
                        break;
                    case "E" when p.Length >= 8: { var (es, st) = Ops.StationLine(p); if (!stn.TryGetValue(es, out var el)) stn[es] = el = new(); el.Add(st); break; }   // A1: E;side;group;type;x;z;dim;freq;units seen
                    case "M" when p.Length >= 6: { var (ms, s) = Ops.SamLine(p); if (!sams.TryGetValue(ms, out var sl)) sams[ms] = sl = new(); sl.Add(s); break; }   // A5a/A5d: M;side;group;x;z;reach[;heard x;z;radar type]
                    case "V" when p.Length >= 6: wzs.Add(Ops.WzLine(p)); break;   // A5b: V;side;status;x;z;r;name
                    case "O" when Ops.TaskLine(p, tasks) is { } tk: tasks.Add(tk); break;   // #66: O;side;type;x;z;r;name;on;red;blue;doneflag;brief[;objective...]
                    case "W" when p.Length >= 6:   // W;name;wx;wz;t;p[;side]
                        wx[p[1]] = (D(2), D(3), D(4), D(5));
                        if (p.Length > 6) FieldSide(p[1], (int)D(6));
                        break;
                    case "T" when p.Length >= 11:   // T;unit;group;type;x;z;alt;hdg;speed;inAir;flag;coalition;callsign;fuel;gid;freq;ammo;kind;fuelkg;task[;m]
                        ai.Add(new Traffic(p[1].GetHashCode(), p[3], D(4), D(5), D(6), D(7), D(8), p[2], p[10], p[9] == "1", p.Length > 11 ? int.Parse(p[11]) : 0,
                            Cs: p.Length > 12 ? AiCs(p[1], p[12]) : "", Fuel: p.Length > 13 ? D(13) : 1, Heli: p.Length > 17 && p[17] == "h", Mission: p.Length > 20 && p[20] == "m"));   // Callsign and fuel per unit (ball call), AiCallsign/AiFuel per group only
                        if (p.Length > 12) AiCallsign[p[2]] = AiCs(p[1], p[12]);
                        if (p.Length > 13) AiFuel[p[2]] = D(13);
                        if (p.Length > 14) AiGid[p[2]] = (int)D(14);
                        if (p.Length > 16)   // AI radio: flight frequency, ammunition fox3/fox1/fox2/gun/air-to-ground
                            fu[p[1]] = new Flights.Unit(p[1], p[2], p[3], AiCs(p[1], p[12]), int.Parse(p[11]), D(4), D(5), D(6), p[9] == "1", D(13), D(15),
                                p[16].Split('/', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray(), p[10], (int)D(14), D(7), p.Length > 18 ? D(18) : 0,
                                p.Length > 19 ? p[19] : "", p.Length > 17 && p[17] == "h");   // D(7): heading (rad) for commit/RTB; D(18): internal tank kg (LK15 ops check); p[19]: editor task (R376)
                        break;
                    case "P" when p.Length >= 17:   // P;unit;gid;callsign;player;type;x;z;alt;agl;speed;hdg;windx;windz;pressure;vy;inAir;id;coalition;fuel;gear;kind (h/a)
                    {
                        bool fresh = !Pilots.TryGetValue(p[1], out var pl);
                        if (fresh)
                        {
                            Pilots[p[1]] = pl = new Pilot { Unit = p[1], Callsign = CallsignFrom(p[3], p[4]) };
                            pl.SlotCallsign = pl.Callsign;
                        }
                        pl.Gid = int.Parse(p[2]);
                        pl.Name = p[4];
                        pl.Type = p[5];
                        if (p.Length > 18) { pl.Id = uint.Parse(p[17]); pl.Coalition = int.Parse(p[18]); }
                        if (p.Length > 19) pl.Fuel = D(19);
                        pl.Heli = p.Length > 21 && p[21] == "h";   // N50: category h/a
                        pl.Modex = p.Length > 22 ? p[22].Trim() : "";   // #12: board number
                        bool air = p[16] == "1";
                        pl!.Tel = new Telemetry(D(8), air ? Math.Max(D(9), 3.5) : 0, D(10), D(11), D(6), D(7), D(12), D(13), D(14), D(15), p.Length > 20 ? D(20) : -1);
                        pl.Seen = Clock;
                        if (WantCallsign(pl) is var want && want != pl.Callsign) { if (fresh) pl.Callsign = want; else Rename(pl, want); }   // own callsign (settings)
                        if (fresh) Log($"[ATC] Spieler {p[4]} ({p[5]}) als {pl.Callsign}");
                        if (fresh) RestoreSession(pl);
                        break;
                    }
                }
            }
            catch (FormatException e) { if (Now() - tracedBadState >= 10) { tracedBadState = Now(); Trace("FEHLER", $"State-Zeile {line}: {e.Message}"); } }
        }
        LearnMain(Ai, ai, wx);
        double dt = Now() - aiAt; aiAt = Now();
        Ai = ai.Select(a => dt is > 0.2 and < 30 && Ai.FirstOrDefault(o => o.Id == a.Id) is { } o ? a with { Vs = (a.AltMsl - o.AltMsl) / dt } : a).ToList();   // Climb rate from the last state
        Wx = wx;
        Warbirds.Cry = cry;
        Warbirds.Ground = gnd;
        foreach (var (es, el) in stn) Ops.NameStations(el, es, Tower.All);
        (Ops.Stations, Ops.NoAlt, Ops.Sams, Ops.MissionWz) = (stn, noAlt, sams, wzs); Ops.SetTasks(tasks);   // #66: SetTasks reopens a completed task switched off and on
        Ops.OcsFreq = Cfg.Frequencies.GetValueOrDefault("OCS", 258.5);   // #66: also from DCSTC_CONFIG
        WriteGciPage();
        Ops.Detected = det;
        Ops.Gci = gci;
        Ops.Ranges = rz;
        (Ops.Leaders, Ops.Targets, Ops.NavPts) = (jl, jt, jn);
        if (llg.Count > 0) LlGrid = llg.ToArray();
        Ops.DefFreq = Cfg.Frequencies.GetValueOrDefault("JTAC", 133.5);
        Ops.GciFreq = Cfg.Frequencies.GetValueOrDefault("AWACS", 251.5);
        foreach (var l in jl.Where(l => l.Alive && JtacSeen.Add(l.Id)))   // forum Killg0re NL: one console line per controller (also one a script spawns later), so he sees it was recognised
            Log($"[JTAC] {l.Cs} ({Ops.KindTxt(l)}, {l.Id}) {Ops.FreqTxt(l)}");
        JtacSeen.IntersectWith(jl.Where(l => l.Alive).Select(l => l.Id));
        LogStations();
        Carrier.Boats = boats;
        Carrier.RadarShips = radars;
        Flights.Units = fu;
        Carrier.Air = ai;
        Carrier.Decks = Pilots.Values.Where(o => o.Tel != null && (Clock - o.Seen).TotalSeconds <= 3).Select(o => new Traffic(o.Unit.GetHashCode(), o.Type, o.Tel!.X, o.Tel.Z, o.Tel.AltMsl, o.Tel.Hdg, o.Tel.Ias, o.Unit, "", o.Tel.Agl > 0, o.Coalition)).ToList();   // Player for foul deck only
        Carrier.Sky = Sky;
        if (boats.Count > 0 && !lsoWarm)   // Pre-render LSO phrases: groove calls without Piper pause (SynthCache)
        {
            lsoWarm = true;
            var lv = VoiceFor("Carrier", "Paddles");
            Task.Run(() => { int i = 0; foreach (var s in Carrier.LsoLines) try { Synth(s, lv, Path.Combine(Root, "tmp", $"warm{i++}.mp3")); } catch (Exception e) { Trace("FEHLER", $"LSO vorab: {e.GetType().Name}: {e.Message}"); } });
        }
        var host = Host();
        if (host?.Tel != null && CurrentTel()?.Lock is { } lk) host.Tel = host.Tel with { Lock = lk };   // locked target (Export.lua) for own aircraft only: declare
        foreach (var pl in Pilots.Values) pl.Boat.Sample(pl.Tel, Now(), pl == host && CurrentTel() != null ? HostAoa : double.NaN, pl.Type);   // LSO: groove at ~2 Hz
        foreach (var k in Pilots.Where(kv => (Clock - kv.Value.Seen).TotalSeconds > 30).Select(kv => kv.Key).ToList())
        {
            Log($"[ATC] Spieler {Pilots[k].Name} weg");
            Pilots[k].Ops.Leave();   // Range free again; before the debriefing, a pass without "off" is still in it then (R58)
            if (Pilots[k].Airborne != null || Pilots[k].Ops.Debrief.Count > 0) DebriefTx(Pilots[k], true);
            Pilots[k].Boat.Leave();
            Pilots.Remove(k);
        }
        foreach (var pl in Pilots.Values.Where(pl => (Clock - pl.Seen).TotalSeconds > 3)) pl.Tel = null;
    }

    /// N1: side of an airfield from the W line (every 10 s, capture). Only the field: rewriting the Airfields file triggered LoadFields and cleared Towers/Active/Pinned of all players.
    static void FieldSide(string name, int side)
    {
        if (Fields.FirstOrDefault(f => f.Name == name) is not { } f || f.Side == side) return;
        Log($"[ATC] {name}: Seite {f.Side} -> {side}");
        f.Side = side;
    }

    /// "Enfield11" -> "Enfield 1-1"; without a DCS callsign the player name.
    static string CallsignFrom(string dcs, string player)
    {
        if (NormCallsign(dcs) is { } cs) return cs;
        // Slot without a western callsign (e.g. single player): callsign from config.jsonc, for further players the name
        return Pilots.Values.Any(p => p.Callsign == Cfg.Callsign) ? player : Cfg.Callsign;
    }

    static List<Pilot> ActivePilots()
    {
        if (MissionData) return Pilots.Values.Where(p => p.Tel != null).ToList();
        // Mission data stalls (over 5 s, e.g. pause during rollout): the own mission player keeps flying with Export.lua. Solo, a second flow would be
        // with its own tower ("jetzt Dubai Intl", reset on the runway, takeoff clearance during rollout)
        if (Pilots.Values.Where(p => (Clock - p.Seen).TotalMinutes < 10).ToList() is var mp && (mp.FirstOrDefault(p => p.Name != "" && p.Name == Session()[1]) ?? (mp.Count == 1 ? mp[0] : null)) is { } me)
        {
            me.Tel = CurrentTel();
            return new() { me };
        }
        Solo.Tel = CurrentTel();
        if ((Cfg.MyCallsign != "" ? Cfg.MyCallsign : Cfg.Callsign) is var want && want != Solo.Callsign) Rename(Solo, want);
        return new() { Solo };
    }

    /// Flight: players of the same group close to the lead (lowest callsign) fly as one flight with its flow
    /// (Ground -> Tower -> Approach together). Joins under 1 NM, separated over 3 NM -> own flow again.
    static void FormFlights(List<Pilot> pilots)
    {
        foreach (var g in pilots.Where(p => p.Gid > 0 && p.Tel != null).GroupBy(p => p.Gid))
        {
            var members = g.OrderBy(p => p.Callsign, StringComparer.Ordinal).ToList();
            var lead = members[0];
            lead.Lead = null;
            bool split = lead.Active?.Separate == true;   // V17: separate landing / radar trail
            foreach (var m in members.Skip(1))
            {
                double d = Dist(m.Tel!.X, m.Tel.Z, lead.Tel!.X, lead.Tel.Z);
                bool own = m.Lead == null && m.Active?.Emergency == true;   // R293: own emergency (separate) remains its own sequence
                var nl = !split && !own && d < (m.Lead == lead ? 3 : 1) * NM ? lead : null;
                if (nl == m.Lead) continue;
                Log(nl != null ? $"[ATC] {m.Callsign} fliegt im Flug von {lead.Callsign}"
                               : $"[ATC] {m.Callsign} hat den Flug von {lead.Callsign} verlassen -> eigener Ablauf");
                if (nl == null) { m.Towers.Clear(); m.Active = null; }
                m.Lead = nl;
            }
            lead.FlightSize = 1 + members.Count(m => m.Lead == lead);
        }
    }

    /// You: the player at the position from Export.lua, otherwise the only player. Dedicated server: nobody (no DCS keys, no own callsign, no lighting via the menu).
    static Pilot? Host()
    {
        if (Dedicated) return null;
        if (!MissionData) return ActivePilots()[0];
        var players = Pilots.Values.Where(p => p.Tel != null).ToList();
        var me = Session()[1];   // own player name from the DCS hook
        if (me != "" && players.FirstOrDefault(p => p.Name == me) is { } mine) return mine;
        var tel = CurrentTel();
        if (tel != null)
        {
            var best = players.MinBy(p => Dist(p.Tel!.X, p.Tel.Z, tel.X, tel.Z));
            if (best != null && Dist(best.Tel!.X, best.Tel.Z, tel.X, tel.Z) < 300) return best;
        }
        return players.Count == 1 ? players[0] : null;
    }

    /// Traffic for a player: AI + all other players.
    static IReadOnlyList<Traffic> TrafficFor(Pilot p)
    {
        if (!MissionData) return CurrentTraffic();
        var list = Ai.Where(a => p.Gid == 0 || AiGid.GetValueOrDefault(a.Group) != p.Gid)   // not own AI flight members
                     .Select(a => a.Flag.StartsWith("arr-hold") && aiStackFt.TryGetValue(a.Group, out var hf) ? a with { AsgFt = hf } : a).ToList();   // R216: AI in holding at assigned altitude
        foreach (var o in Pilots.Values.Where(o => o != p && o.Lead != p && o.Tel != null))
            list.Add(new Traffic(o.Unit.GetHashCode(), o.Type, o.Tel!.X, o.Tel.Z, o.Tel.AltMsl, o.Tel.Hdg, o.Tel.Agl < 15 ? Tower.Gs(o.Tel) : o.Tel.Ias, o.Unit,   // R331: on the ground over ground
                o.Active is { HoldArrived: true } ? "hold:" + o.Active.F.Name :
                o.Active is { Phase: not Phase.Away } tw ? "twr:" + tw.F.Name : "", o.Tel.Agl > 0, o.Coalition, o.Tel.Vs, Heli: o.Heli,   // R270: "hold:" only at the holding point (on the way there like approach)
                AsgFt: o.Active?.AsgFt ?? 0));
        return list;
    }

    /// Escort/formation partner: in the air within 2.5 NM, 1500 ft and 45 deg of the pilot for >= 60 s (gaps under 20 s while it cuts a turn don't break the streak).
    /// Radar advisories skip it (Tower.Escorts); TrafficFor stays unfiltered (AWACS, tanker, sequencing).
    internal static HashSet<int> Escorts(Dictionary<int, (double Since, double Last)> form, Telemetry? t, IReadOnlyList<Traffic> traffic, double now)
    {
        if (t == null || t.Agl <= 0) { form.Clear(); return new(); }
        foreach (var a in traffic)
        {
            double dh = Math.Abs(a.Hdg - t.Hdg) % (2 * Math.PI);
            if (dh > Math.PI) dh = 2 * Math.PI - dh;
            if (!a.InAir || Dist(a.X, a.Z, t.X, t.Z) >= 2.5 * NM || Math.Abs(a.AltMsl - t.AltMsl) >= 1500 * 0.3048 || dh >= Math.PI / 4) continue;
            form[a.Id] = (form.TryGetValue(a.Id, out var f) && now - f.Last <= 20 ? f.Since : now, now);
        }
        foreach (var id in form.Where(kv => now - kv.Value.Last > 20).Select(kv => kv.Key).ToList()) form.Remove(id);
        return form.Where(kv => now - kv.Value.Since >= 60).Select(kv => kv.Key).ToHashSet();
    }

}
