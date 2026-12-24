global using static DcsTheatreControl.Ui;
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

public class Config
{
    public int PttKey { get; set; } = 0xA3;          // Virtual-key code, 0xA3 = right Ctrl
    public int PttJoystick { get; set; } = -1;       // joystick ID (DcsTheatreControl --buttons), -1 = off
    public int PttButton { get; set; } = 1;
    public string MicName { get; set; } = "";        // part of the microphone name, empty = Windows default
    public string Callsign { get; set; } = "Enfield 1-1";   // only without mission data (otherwise call sign from DCS)
    public string MyCallsign { get; set; } = "";       // own call sign instead of the one from the DCS slot, "" = from DCS (Settings window)
    public bool CallsignFromUnit { get; set; }         // forum 0.13: call sign from the mission unit name ("VICTORY 9-1", "WOLF-2-1") instead of the DCS slot (Pontiac); other names stay DCS
    public bool CallsignFromPlayer { get; set; }       // #45: call sign from the DCS player name before "|" ("GUARDIAN 1-1 | Christian"), dedicated server with dynamic slots; before CallsignFromUnit
    public bool WheelMouse { get; set; } = true;      // Desktop overlay only, read at startup
    public bool WheelFixed { get; set; }               // #52: radio wheel top level with fixed numbers: all entries of the enabled modules, no filter by flight phase or presence
    public Dictionary<string, double> Frequencies { get; set; } = new(Tower.Freqs) { ["Range"] = 267.5, ["AWACS"] = 251.5, ["Tanker"] = 255.5, ["Carrier"] = 127.5, ["RedCrown"] = Carrier.RedCrownDefault, ["JTAC"] = 133.5, ["OCS"] = 258.5 };   // AWACS/tanker on .5: not on an airfield frequency (Radio.lua whole MHz, K3)
    public Dictionary<string, string> Pronunciation { get; set; } = new();   // word -> respelling for the voice only ("Ramstein": "Rahm-shtine"), Program.ForPiper; radio text stays as written
    public Dictionary<string, string> CenterNames { get; set; } = new();   // Center name per map ("Caucasus": "Tbilisi Control", "Caucasus:red": red side), without entry the table in Tower.CenterName
    public List<CenterSector> CenterSectors { get; set; } = new();   // several Center sectors per map (nearest center point inside RadiusNm): Name, Freq, Lat/Lon (Caucasus only) or X/Z, RadiusNm, Side blue/red
    public bool AwacsBullseye { get; set; } = true;    // LK4: picture and situation updates to all as bullseye; false = everything BRAA from the player (fallback)
    public string[] AwacsBraaTypes { get; set; } = [];   // Issue #72: aircraft type prefixes (F-4E, F-5E; case-insensitive) whose pilot gets AWACS picture replies in BRAA instead of bullseye
    public List<QraEntry> Qra { get; set; } = new();   // A4: alert airfields [{ "Field": "Kutaisi", "Side": "blue", "RangeNm": 80 }]: players of that side parked there are scrambled when an enemy comes within RangeNm
    public string OcsName { get; set; } = "Bossman";   // #66: call sign of the Operation Command Service (tasks from the mission's "TASK ..." trigger zones), frequency: Frequencies "OCS"
    public string GciStyle { get; set; } = "auto";     // A3c: wording of the intercept control: nato, soviet, auto (Soviet for a red player in a MiG / Su without datalink)
    public List<WeaponZone> WeaponZones { get; set; } = new();   // A5b: sectors with a weapons status [{ "Name": "Batumi", "Status": "hold", "Lat": 41.6, "Lon": 41.6, "RadiusNm": 20, "Side": "blue" }]
    public double AwacsNewGroupNm { get; set; } = 200; // AWACS reports new groups (and picture clean) within this radius, 40-200 NM
    public bool TankerMissionFreq { get; set; } = true;  // forum (JSF_Aggie, 2026-12-17): false = DCS Theatre Control's tanker stays on Frequencies "Tanker", the DCS tanker keeps the mission frequency (no double calls on a server)
    public bool AwacsMissionFreq { get; set; } = true;  // forum (JSF_Aggie): false = DCS Theatre Control's AWACS stays on Frequencies "AWACS", whatever frequency the AWACS group has in the mission (DCS's own AWACS calls keep the mission frequency)
    public Dictionary<string, double> OnSpeedAoa { get; set; } = new();   // LSO: on-speed AoA in degrees per type prefix, added to the built-in table (Carrier.OnSpeedDefault) or replacing a value there (calibrate with the log "[LSO] AoA im Mittel")
    public string CarrierOps { get; set; } = "flex";   // carrier recovery: flex (ship turns into the wind on demand) or cyclic (fixed recovery windows, CV NATOPS cyclic ops; Charlie times inside the window, Case fixed per window)
    public int CarrierWindowStart { get; set; } = 30;  // cyclic: windows start at this minute (mission time), counted in CarrierCycle steps from midnight
    public int CarrierWindowLength { get; set; } = 25; // cyclic: window length in minutes
    public int CarrierCycle { get; set; } = 60;        // cyclic: minutes from window to window
    public Dictionary<string, double> CarrierWod { get; set; } = new();   // wind over deck in kt per type prefix the ship steers for (e.g. { "F-14": 30 }), otherwise 27 kt; 10-40
    public string Modulation { get; set; } = "AM";
    public int Coalition { get; set; } = 2;   // SRS coalition for stations without their own (A133: airfields/AWACS/AI transmit with their side)
    /// Voice per controller: Piper model, optional "@pitch" (0.9 = lower)
    public Dictionary<string, string> Voices { get; set; } = new()
    {
        ["Tower"] = "en_US-ryan-medium", ["Ground"] = "en_US-bryce-medium",
        ["Approach"] = "en_US-ryan-medium@1.05", ["Center"] = "en_US-ryan-medium@1.02", ["ATIS"] = "en_US-ryan-medium@0.94",
        ["Range"] = "en_US-ryan-medium@1.06", ["AWACS"] = "en_GB-alan-medium", ["Tanker"] = "en_US-bryce-medium", ["Crew"] = "en_US-ryan-medium", ["JTAC"] = "en_US-bryce-medium@0.94", ["FACA"] = "en_GB-alan-medium@1.04", ["OCS"] = "en_US-ljspeech-medium",
        ["Carrier"] = "en_US-ryan-medium@0.97|en_GB-alan-medium@1.02",   // one per station (Marshal, Tower, Paddles); AWACS/carrier without the pilot model (joe)
    };
    public string ElevenLabsKey { get; set; } = "";    // optional ElevenLabs text-to-speech (own account, API key with Text to Speech, Voices read, User read); "" = off, Piper only
    public Dictionary<string, string> ElevenVoices { get; set; } = new();   // role -> ElevenLabs voice_id ("id1|id2": one per station), "" or missing = Piper voice from Voices; fallback on errors/quota
    public string PilotVoice { get; set; } = "en_US-joe-medium";   // speaks your menu/wheel requests, "" = off
    public double ElevenLabsSpeed { get; set; } = 1.1;   // ElevenLabs speaking rate (own, independent of SpeechRate): 1 = ElevenLabs normal, larger = faster; above 1.2 the rest is done by ffmpeg atempo
    public int SynthWorkers { get; set; } = 1;   // F3 (#85): calls synthesized at the same time (1-8); 1 = one after another (Piper on a weak PC), 3-4 for ElevenLabs/cloud voices on busy servers; per frequency always one after another
    public bool RadioFx { get; set; } = true;          // Radio sound on/off (style: RadioFxStyle)
    public string RadioFxStyle { get; set; } = "realistic";   // radio sound: classic | realistic | strong | extreme; unknown = realistic
    public double[] RadioFxBand { get; set; } = { 300, 2700 };   // radio effect band in Hz [low cut 100-1000, high cut 1500-5000], two filter stages each; invalid = default
    public double RadioFxRatio { get; set; } = 6;      // radio effect compressor ratio (1 = off, higher = harder)
    public bool HintText { get; set; } = true;         // #27: notes of DCS Theatre Control (hints, errors, landing grade, deviations, "ATC: now ...") as text in the game; false = only in atc-log.txt and the debriefing
    public bool RadioText { get; set; } = true;       // #6 (issue): radio calls also as DCS text on screen; false = speech only (notes and calls without SRS unit ID stay text)
    public double Volume { get; set; } = 0.6;          // controller volume in SRS (0–1)
    public string RunwayLights { get; set; } = "silent";   // runway lighting via the DCS Theatre Control menu: silent (airfield stays mute), dcs (DCS controller audible 15 s), off
    public string AltimeterUnit { get; set; } = "auto";   // altimeter setting on the radio: auto (by own type: western inHg/altimeter, otherwise hPa/QNH; ATIS both), hpa, inhg
    public string Warbirds { get; set; } = "auto";     // Warbirds (WWII, 1944) per pilot: auto (WWII map or warbird type), on, off; mph, inHg, no IFR, no squawk/radar, 1944 wording (DCS-ATC-WWII by boatmpls)
    public bool WarbirdCenter { get; set; }            // WWII maps: en-route controller "<sector> Control" (flight following, handover to the tower) for warbird pilots; off = Fighter Control only
    public bool Atis { get; set; } = true;           // continuous ATIS broadcast for airfields with players nearby
    public int MapPort { get; set; } = 18600;          // FI7: situation map in the browser at http://localhost:18600/, 0 = off; only after restart
    public bool MapLan { get; set; } = false;          // FI7: map also from other devices in the network (tablet): http://<PC>:18600/, Windows asks about the firewall
    public bool StationPositions { get; set; } = true;   // FI2: controllers transmit with their position (SRS range and line of sight, if the server has them on)
    public bool RandomNotams { get; set; } = false;   // FI5: at most one NOTAM per airfield and day (ILS out, closed parallel runway, bird activity); ATIS reads it, runway choice and approach follow it
    public Dictionary<string, List<string>> Notams { get; set; } = new();   // FI5: own NOTAMs per airfield ("Kutaisi": ["ILS 25 unserviceable", "runway 07 closed", free text read as written])
    public bool AssignParkingSpot { get; set; } = true;   // forum (Lt_Jaeger): false = after landing Ground names only the ramp from charts.jsonc ("taxi to Ramp West via …"), no stand
    public bool IffCheck { get; set; } = false;      // FI1 (issue #2): controllers check the transponder from SRS (code, ident, 7600, AWACS "parrot sour"); 7700 is always noticed
    public double FinalInterceptNm { get; set; } = 0;  // Issue #45 (Guardian): Approach intercepts the final / hands over to Tower at least this many NM out (straight-in: from touchdown, visual/overhead: from initial); 0 = default (10/8 NM resp. 4 NM from initial)
    public string? AirspaceTerms { get; set; } = "auto";   // #90 (rmac7664): "auto" = FAA airspace terms (Delta airspace, controller calls the exit) on Nevada and Marianas, ICAO "control zone" elsewhere; "faa"; "icao". Per airfield: charts.jsonc "airspace"
    public bool AirspaceWatch { get; set; } = true;    // monitor control zones (N2) and announce violations ("possible pilot deviation") and into the debrief (N4); off: safety warnings only
    public bool DebugLog { get; set; } = true;         // atc-debug.txt for bug reports (speech recognition, airfield selection, phases, telemetry every 10 s), at most 2 × 20 MB
    public bool AsrGpu { get; set; } = true;           // GPU1: speech recognition on a dedicated graphics card (Vulkan), CPU without one or if it fails; false = always CPU
    public bool AsrServer { get; set; } = true;        // speech recognition stays loaded in one background whisper-server (~50 ms per call instead of ~1 s, no stutter from reloading the model); false = whisper-cli per call
    public string AsrApiUrl { get; set; } = "";        // #11: speech recognition over an OpenAI-compatible endpoint (.../v1/audio/transcriptions: cloud or a whisper server on another PC), "" = local whisper; on errors local
    public string AsrApiKey { get; set; } = "";        // #11: Bearer key for AsrApiUrl ("" = none, e.g. own server)
    public string AsrApiModel { get; set; } = "whisper-1";   // #11: model name at AsrApiUrl
    public bool LlmFallback { get; set; } = false;    // F2 (#81): call not understood ("say again") -> an OpenAI-compatible model maps it onto a radio wheel entry that fits now; off = as before
    public string LlmApiUrl { get; set; } = "https://api.openai.com/v1/chat/completions";   // F2: chat completions endpoint (cloud or own server)
    public string LlmApiKey { get; set; } = "";        // F2: Bearer key, "" = the AsrApiKey
    public string LlmModel { get; set; } = "gpt-6-luna";   // F2: small model is enough, it only runs for calls that were not understood
    public double LlmMinConfidence { get; set; } = 0.6;   // F2: below it "say again" as before
    public int LlmTimeoutMs { get; set; } = 3000;      // F2: slower = "say again"
    public bool UpdateCheck { get; set; } = true;      // ask GitHub at start whether a newer release exists (log line, button in the settings window); nothing is downloaded without the button
    public bool KneeboardPages { get; set; } = true;   // kneeboard pages into Saved Games\DCS\Kneeboard on mission start (every map, interface language)
    public bool F10Drawings { get; set; } = true;      // control zones, reporting points and named routes drawn on the F10 map on mission start (Program.DrawLine)
    public Dictionary<string, double> AtisFreqs { get; set; } = new();   // A35: own ATIS frequency per airfield (airfield name -> MHz), if the airfield is missing: Frequencies["ATIS"]; only after restart
    public int WheelKey { get; set; } = 0xDE;          // selection wheel: key (0xDE = Ä), 0 = off
    public int WheelJoystick { get; set; } = -1;       // selection wheel on the HOTAS: button opens, coolie hat selects
    public int WheelButton { get; set; } = 1;
    // Discord kurdes (2026-12-15): own buttons/keys for the open wheel (up, down, select, back), e.g. a coolie hat that reports buttons or sits on another device; -1/0 = unused
    public int WheelUpJoystick { get; set; } = -1;
    public int WheelUpButton { get; set; }
    public int WheelUpKey { get; set; }
    public int WheelDownJoystick { get; set; } = -1;
    public int WheelDownButton { get; set; }
    public int WheelDownKey { get; set; }
    public int WheelSelectJoystick { get; set; } = -1;
    public int WheelSelectButton { get; set; }
    public int WheelSelectKey { get; set; }
    public int WheelBackJoystick { get; set; } = -1;
    public int WheelBackButton { get; set; }
    public int WheelBackKey { get; set; }
    public string WheelInGame { get; set; } = "auto";   // radio wheel additionally as in-game text: auto (when DCS is in VR mode), on, off; window = as a picture in a DCS window (#30, also in the headset)
    public double WheelSize { get; set; } = 0.45;       // radio wheel: fraction of the DCS window height, adjustable in the wheel with + / -
    public string WheelScreen { get; set; } = "";      // radio wheel: monitor it is shown on ("DISPLAY2"), "" = middle of the DCS window, on one monitor if DCS covers several (Wheel.Area)
    public int CommsKey { get; set; } = 0x2B;          // DCS radio menu key as scancode (0x2B = backslash US, # DE). With it the app presses the tanker menu (basket/boom) and, for lighting at dusk/night/poor visibility, "Inbound" or on the ground "Request startup", 0 = off
    public bool SrsListen { get; set; } = true;        // listen to all players' radio calls via SRS (instead of own PTT key)
    public double SpeechRate { get; set; } = 0.85;     // controller speaking rate: 1 = Piper default (too slow for radio), larger = slower
    public double ReplyPause { get; set; } = 1.5;      // seconds of pause between two radio calls on a frequency
    public bool AiChatter { get; set; } = true;        // AI flights also transmit audibly (request, reply, readback)
    public string AiFlightComms { get; set; } = "voll"; // AI flights in combat: full (Fox, Splash, Tally …), tactical (only Fox/Splash/Bingo/Defending/Guard), off
    public double AiFlightRadiusNm { get; set; } = 60; // AI radio only from flights this close to a player of the same side
    public bool JtacKeypad { get; set; }       // forum (buur): 9-line line 6 as 1 km grid square and keypad ("grid 37 T, G H, 26, 21, keypad 7") for every aircraft
    public int JtacMarkOffsetM { get; set; } = 100;   // forum (buur): smoke / WP mark lands this far beside the target, the JTAC gives direction and distance from the smoke; 0 = on the target
    public bool TankerVectors { get; set; }    // tanker itself guides the receiver with join vectors until "visual" (N38); off: AWACS vectors or "request vector" only
    public bool AiOwnWingmen { get; set; } = false;    // players' AI wingmen also transmit (DCS already speaks for them)
    public bool AiFollowAwacs { get; set; } = true;    // LD1: AI fighters fly the AWACS assignment (AttackGroup in the mission script), off = radio only
    public string Mode { get; set; } = "host";         // "client" = radio wheel only for fellow players (requests via DCS chat to the host)
    public bool Dedicated { get; set; } = false;       // dedicated server without a player at the PC: no radio wheel/overlay/keys/microphone, only mission data + SRS; automatic when DCS_server runs without DCS
    public string SrsPath { get; set; } = @"C:\Program Files\DCS-SimpleRadio-Standalone";
    public bool SrsStart { get; set; } = true;   // start SRS server and client if they are not running; false = start neither (server admins with their own SRS server, forum Killg0re NL)
    public bool SrsAutoConnect { get; set; } = true;   // connect SRS client to the local SRS server after start (like the SRS DCS hook), only if not yet connected
    public int TelemetryPort { get; set; } = 18500;
}

/// One player. With mission data every client (multiplayer), otherwise only you (Export.lua).
class Pilot
{
    public string Unit = "", Callsign = "", Name = "", Type = "";
    public string SlotCallsign = "";                  // call sign from the DCS slot (Callsign = own from the settings if set)
    public string Modex = "";                         // #12: board number from the mission editor (onboard_num), carrier stations call it instead of the call sign
    public bool Heli;                                 // Helicopter (mission: P line, N50)
    public int Gid;                                   // DCS group ID for in-game text, 0 = to all
    public Telemetry? Tel;
    public readonly Dictionary<int, (double Since, double Last)> Form = new();   // traffic id -> start / last tick of its formation streak (Program.Escorts)
    public DateTime Seen;
    public readonly Dictionary<string, Tower> Towers = new();   // one separate sequence per airfield
    public Tower? Active;
    public Pilot? Lead;                               // in formation with the group lead: its sequence applies
    public Checkride? Ride;                           // FI4: checkride in progress
    public int FlightSize = 1;
    public uint Id;                                   // DCS unit ID (to match SRS radio calls)
    public double CalledOn;                           // K2: frequency of the last SRS radio call (MHz), 0 = none
    public int Coalition = 2;
    public readonly Ops Ops = new();                  // Range, AWACS, tanker, debriefing
    public readonly Carrier Boat = new();             // carrier: Marshal, Paddles (M5)
    public Phase LastPhase;
    public DateTime? Airborne;                        // start of the flight (debrief)
    public string? DepField;                          // #97 (Lt_Jaeger): airfield the aircraft last stood on; airborne on a frequency shared by several fields (Nellis/Creech 385.4) that one is meant
    public readonly Dictionary<(int, string), double> LitAt = new();   // (airfield ID, atc|dep) -> time of the last DCS Theatre Control request (lighting)
    public string? Arrival;                           // Warbirds part 4: Ch B arrival field (voice, wheel, mayday), null = mission destination
    public Tower? Pinned;                           // airfield selected in the radio wheel, valid until the next landing
    public double[]? PinFreqs;                        // Pinned by a call on the airfield frequency: SRS frequencies included, valid until turning away from the airfield (null = selected in the radio wheel)
    public double[]? LastFq; public Airfield? Fresh;   // last reported SRS frequencies; airfield most recently tuned in (wins when several are tuned)
    public double TankMenuAt = -1e9, TankFq;         // R304: last press in the DCS tanker menu; frequency DCS (Easy Comms) tuned itself afterwards (mission frequency of the tanker, 0 = none)
    public (string Text, double Until)? FieldAsk;   // #100: "say airfield for landing" asked for this call (one radar for several fields)
    public (double Mhz, bool Field)? SharedPick;      // shared frequency (airfield = AWACS/tanker/...): last choice by station name, unnamed calls go there
    public (double Mhz, string Role)? OpsPick;        // issue #3: AWACS and tanker on one frequency: last station named there
    public (string Role, double At)? LastOps;         // R393: Range/AWACS/tanker spoke last (an airfield call clears it): "say again" without a station goes there
    public string? OnBoat;                            // carrier selected in the radio wheel: radio calls without a target go to Marshal/Paddles
    public bool Crew;                                // ground crew stands at the aircraft (mission: C;unit;crew|back)
    public double Fuel = 1;                          // tank 0–1 (mission), low fuel -> priority in the landing order
    public readonly HashSet<string> HostileTold = new();   // N1: enemy airfields with a "no air traffic control" notice (per flight, new from takeoff)
    public double AtcAt = -1e9;                       // N2: last radio contact with a controller (call or controller call, guard not)
    public (string Role, string Ask, double Until)? Expect;   // open question/report from a controller to the player (radio wheel Enter, Expect.cs)
    public double TrafficAt = -1e9;                   // R307: last traffic advisory to the player (radio wheel Traffic, Expect.cs)
}

/// Output: in-game text (to group Gid) and speech via SRS. Role "Info" = text only.
/// Prio: 0 urgent (before everything else), 1 normal, 2 AI radio. Standby: "…, stand by" beforehand if the frequency is still busy.
record Tx(string Text, string Role, string Station, int Gid, bool Pilot = false, string? Voice = null, uint Unit = 0, double[]? Freqs = null,   // Unit: intercom target (Role "Crew")
          int Prio = 1, Tx? Standby = null, double MaxAge = 0, bool Stress = false, int Side = 0, Func<string?>? Live = null, Action<double>? Aired = null, bool NoFx = false)   // NoFx: without radio filter (mission DCSTC.say fx "none"); MaxAge: afterwards text only (0 = per prio); Stress: combat voice; Side: SRS coalition of the sender (A133), 0 = Cfg.Coalition; Aired: when it goes out (Approach vectoring)

{
    public long Enq { get; init; } = Environment.TickCount64;   // issue #85: creation time (ms), SpeakLoop drops what is already too old before the synthesis
}

class AtisInfo
{
    public char Letter = 'A';
    public string Key = "", Call = "";
    public double Clk, TempC;
    public (double X, double Z) W;
    public AtisBulletin Bulletin = new("");
    public string Text => Bulletin.Text;
}

sealed class AtisBulletin(string text)
{
    public string Text { get; } = text;
    public (byte[] Mp3, double Seconds)? Audio;   // shared by frequencies for this text only; accessed under lock(this)
}

static partial class Program
{
    const double NM = 1852;
    internal static string Root = FindRoot();   // not readonly: DiagnoseTest writes the real log into a temp directory
    static readonly string Ffmpeg = File.Exists(Path.Combine(Root, "tools", "ffmpeg", "ffmpeg.exe")) ? Path.Combine(Root, "tools", "ffmpeg", "ffmpeg.exe") : "ffmpeg";   // bundled, otherwise PATH
    internal static Config Cfg = new();
    static List<Airfield> Fields = new();
    static readonly Dictionary<string, Pilot> Pilots = new();
    static readonly Pilot Solo = new() { Unit = "#solo" };   // without mission data
    static readonly object TowerLock = new();
    static readonly BlockingCollection<Tx> SayQueue = new();
    static Telemetry? Tel;
    static DateTime TelTime = DateTime.MinValue;
    static double HostAoa = double.NaN;   // angle of attack in degrees (Export.lua, own aircraft only) for the LSO
    static IReadOnlyList<Traffic> TrafficList = Array.Empty<Traffic>();
    static DateTime TrafficTime = DateTime.MinValue;

    static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        UseInstance(args);   // before anything reads %TEMP% files, the config or the logs
        SetErrorMode(0x0003);   // #8 (issue): SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX, inherited by child processes - a crashing ExternalAudio exits quietly instead of an "Unknown Hard Error" box over DCS
        if (args.Contains("--auto") && !args.Contains("--detached") && Detach(Environment.ProcessPath!, string.Join(" ", args.Append("--detached")))) return 0;   // #87: started by the hook, see Detach
        var lang = Path.Combine(AppContext.BaseDirectory, "lang.txt");   // Installer: UI language
        Ui.En = File.Exists(lang) && File.ReadAllText(lang).Trim() == "en";
        if (args is ["--installation-report"]) { Console.Write(Settings.InstallationReport(Root)); return 0; }
        if (args.FirstOrDefault() == "--radio-selftest")
        {
            if (args.Length is < 2 or > 3) { Console.Error.WriteLine("DcsTheatreControl --radio-selftest <WAV> [<DCS Theatre Control folder>]"); return 2; }
            var package = args.ElementAtOrDefault(2) ?? Root;
            Cfg = RadioCheckConfig(package, Console.Error.WriteLine);
            return RadioSelfTest(package, -1, args[1], Cfg.SrsPath ?? "", Cfg.Voices?.GetValueOrDefault("Tower") ?? "random", Cfg.AsrGpu,
                Console.WriteLine, CancellationToken.None).GetAwaiter().GetResult() ? 0 : 1;
        }
        Tower.FreeLevel = FreeLevel;
        Ops.Callsigns = AiCallsign;
        TestRun = args.Any(a => a is "--selftest" or "--anflugtest" or "--mptest" or "--asr-test" or "--srs-test" or "--platztest" or "--replay");
        if (args.Length >= 1 && args[0] == "--charttest") { if (args.Length > 1) Airfield.ChartFile = args[1]; ChartTest(); return 0; }   // chart data check, optionally a file instead of the embedded one
        if (args.Contains("--platztest")) { Tower.PlatzTest(Airfield.Load(Path.Combine(Root, "airfields.txt"))); return 0; }
        if (args.Contains("--selftest")) { RadioTest(); ChartTest(); Tower.PlatzTest(Airfield.Load(Path.Combine(Root, "airfields.txt"))); QueueTest(); SideTest(); FreqTest(); CaptureTest(); ControlAiTest(); RwyTaxiTest(); QraTest(); FunkTest(); ConfigTest(); ServerInstancesTest(); ParallelInstancesTest(); ConfigTypoTest(); FlightCheckTest(); DiagnoseTest(); ClientVersionTest(); ElevenSpeedTest(); ChildPriorityTest(); DetachTest(); RunTimeoutTest(); TmpCleanTest(); TelemetryLoopTest(); MissionResetTest(); ReasonTest(); SpeakOrderTest(); RadioGraphTest(); Update.Test(); Update.HashCacheTest(); LlmFallback.SelfTest(); LlmRequestTest(); OcsTest(); StationNamesTest(); Tower.FlightPlanTest(); MapFolderTest(); Tower.AckTest(); Tower.AirspaceTest(); Tower.ApproachTest(); AtisTest(); CrewTest(); MissionSayTest(); MissionOptsTest(); VoiceFileTest(); ExpectTest(); PromptTest(); GpuTest(); int rc = Tower.SelfTest(); ReplayTest(); return rc; }   // ReplayTest last: it runs the app loop (TickAll) and leaves static state behind
        if (LoadConfig() is { } configError)
        {
            var message = configError + L("\nDatei korrigieren, speichern und DCS Theatre Control erneut starten.", "\nCorrect the file, save it and restart DCS Theatre Control.");
            Console.Error.WriteLine(message);
            if (args.Contains("--settings") && MessageBox.Show(message + L("\n\nDatei im Editor öffnen?", "\n\nOpen the file in Notepad?"),
                    "DCS Theatre Control", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { ConfigPath } });
            return 2;
        }
        if (args.Length == 2 && args[0] == "--preview") { Preview(args[1]); return 0; }   // Test: DcsTheatreControl --preview random (PC speakers, as the play button in the settings)
        if (args.Contains("--settings")) { Dedicated = DedicatedNow(); Settings.Show(Cfg); return 0; }   // language then also in the server's Saved Games
        if (args.Contains("--buttons")) { ShowButtons(); return 0; }
        if (args.Contains("--keys")) { SetupKeys(); return 0; }
        if (args.Contains("--updatetest")) return Update.NetTest();
        if (args.Contains("--frequencies")) { LoadFields(); Console.WriteLine(FreqPath); return 0; }   // create/extend frequencies.jsonc without DCS (e.g. server admin)
        if (args.Length >= 1 && args[0] == "--asr-test") return AsrTest(args.Length > 1 ? args[1] : Path.Combine(Root, "debrief", "asr"));
        if (args.Length >= 2 && args[0] == "--wheel-png") { Wheel.Snapshot(Cfg, args[1], args.ElementAtOrDefault(2)); return 0; }   // Preview: --wheel-png file.png ["role: suggestion"]
        if (args.Length >= 2 && args[0] == "--settings-png") { if (args.Length > 2) Ui.En = args[2] == "en"; Settings.Snapshot(Cfg, args[1], args.Length > 3 ? int.Parse(args[3]) : 0); return 0; }   // Preview: --settings-png file.png [de|en]
        if (args.Length == 2 && args[0] == "--wheel-live") { Wheel.LiveShot(Cfg, args[1]); return 0; }
        if (args.Length >= 1 && args[0] == "--kneeboard")   // DcsTheatreControl --kneeboard <folder>
        {
            LoadFields();
            Kneeboard.Write(args.Length > 1 ? args[1] : Path.Combine(Root, "kneeboard"), Fields, Cfg);
            return 0;
        }
        if (args.Contains("--charts"))   // chart editor without DCS: airfields of the last mission at http://localhost:MapPort/chart; DCS Theatre Control already running = its page
        {
            int port = Cfg.MapPort > 0 ? Cfg.MapPort : 18600;
            bool own = true;
            try { Lagebild.Start(port, false); } catch (SocketException) { own = false; }
            if (own) { LoadFields(); Lagebild.Charts = () => ChartState(Fields); }
            Process.Start(new ProcessStartInfo($"http://localhost:{port}/chart") { UseShellExecute = true });
            if (!own) return 0;
            Console.WriteLine(L($"Verfahrens-Editor im Browser: http://localhost:{port}/chart – dieses Fenster schließen beendet ihn.", $"Chart editor in the browser: http://localhost:{port}/chart – closing this window ends it."));
            Thread.Sleep(Timeout.Infinite);
        }
        if (args.Length >= 1 && args[0] == "--anflugtest") { TerrainDir = TestTerrainDir(); LoadFields(); LoadTerrain(); return Tower.AnflugTest(Fields, args[1..]); }   // airfields from the repo airfields.txt, terrain from the fixed snapshot tests\terrain (not the last mission in %TEMP%)
        if (args.Length == 2 && args[0] == "--replay") return ReplayCli(args[1]);   // a reporter's atc-debug.txt through this build
        if (args.Length >= 1 && args[0] == "--mptest") { TerrainDir = TestTerrainDir(); LoadFields(); LoadTerrain(); return MpTest(args[1..]); }   // multiple players + AI via the app logic

        ScrubKey(TracePath, Cfg.AsrApiKey); ScrubKey(Path.ChangeExtension(TracePath, ".old.txt"), Cfg.AsrApiKey);   // older logs: key from before it was masked
        ScrubKey(TracePath, Cfg.ElevenLabsKey); ScrubKey(Path.ChangeExtension(TracePath, ".old.txt"), Cfg.ElevenLabsKey);
        TraceOn = Cfg.DebugLog;   // live from here: debug log (tests above without file)
        Dedicated = DedicatedNow();
        Trace("START", $"{DateTime.Now:yyyy-MM-dd} DCS Theatre Control {System.Windows.Forms.Application.ProductVersion} {string.Join(" ", args)} | {MaskKey(JsonSerializer.Serialize(Cfg), "***")}");
        try { Console.Title = ConsoleTitle(Update.Own); } catch (Exception) { }   // Discord Killg0re NL: version in the console title bar (no console when started hidden)
        bool auto = args.Contains("--auto");   // started by the DCS hook at mission start
        using var single = new Mutex(true, "DcsTheatreControl" + (Instance != "" ? "-" + Instance : ""), out bool first);   // one app per instance
        if (!first && !args.Contains("--say") && !args.Contains("--srs-test"))
        {
            if (auto) return 0;   // already running
            Console.WriteLine(L("DCS Theatre Control läuft bereits in einem anderen Fenster. Taste drücken zum Schließen.", "DCS Theatre Control is already running in another window. Press a key to close."));
            Console.ReadKey(true);
            return 1;
        }
        if (Cfg.ElevenLabsKey != "") _ = Task.Run(ElevenLabs.QuotaLoop);   // remaining characters, asynchronous
        new Thread(() =>   // in the background: GitHub may be slow or unreachable
            {
                Update.Clean();
                if (Cfg.UpdateCheck && Update.Check().Available is { } up)
                    Log(L($"[ATC] Neue Version {up.Version} verfügbar (installiert: {Update.Own}). Einstellungen -> Allgemein -> \"Jetzt aktualisieren\".",
                          $"[ATC] New version {up.Version} available (installed: {Update.Own}). Settings -> General -> \"Update now\"."));
            }) { IsBackground = true }.Start();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);   // radio wheel error: no WinForms dialog, but crash -> restart
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Crash(e.ExceptionObject as Exception, args);
        AsrServer.KillOrphans();   // left over after a crash (only here, behind the single-instance mutex)
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            AsrServer.Stop();
            if (!Monitor.TryEnter(TowerLock, 250)) return;
            try { liveDebriefs?.Retry(); } finally { Monitor.Exit(TowerLock); }
        };
        if (auto)
        {
            if (Session()[0] == "client") Cfg.Mode = "client";
            new Thread(() =>   // left mission or DCS closed: app too
            {
                SetThreadExecutionState(0x80000000 | 0x1 | 0x2);   // ES_CONTINUOUS | SYSTEM | DISPLAY: no standby while DCS runs (HOTAS input does not count as activity for Windows); ends with the thread
                while (Session()[0] != "stop" && RunningDcs().Length > 0) Thread.Sleep(2000);
                DeleteBoardPages();   // pages of another map or switched off: gone from the next mission on (not earlier, DCS already listed them)
                Environment.Exit(0);
            }) { IsBackground = true }.Start();
        }
        if (Cfg.Mode == "client") return ClientMode();

        StartSrs();
        Directory.CreateDirectory(Path.Combine(Root, "tmp"));
        CleanTmp(Path.Combine(Root, "tmp"));   // F7 (review no. 14)
        RotateLog(Path.Combine(Root, InstanceFile("atc-log.txt")), 5_000_000); RotateLog(Path.Combine(Root, InstanceFile("crash-log.txt")), 1_000_000);
        SrsListener.UseOpusFrom(Cfg.SrsPath);
        if (args.Contains("--srs-test"))   // log radio calls via SRS (without DCS)
        {
            LoadFields();
            new SrsListener(SrsPort, Cfg.Frequencies.Where(f => f.Key != "ATIS").Select(f => f.Value).Append(249.95), _ => false, tx =>
                Console.WriteLine($"{tx.FreqMHz:0.0} unit {tx.UnitId} '{tx.Name}' {tx.Pcm.Length / 16000.0:0.0}s: {Transcribe(SaveWav(tx.Pcm))}")).Start();   // (text, confidence)
            Thread.Sleep(Timeout.Infinite);
        }
        if (args.Length == 2 && args[0] == "--say")   // Test: DcsTheatreControl --say "Kutaisi Tower, radio check"
        {
            SayQueue.Add(new Tx(args[1], "Tower", "Kutaisi Tower", 0)); SayQueue.CompleteAdding(); SpeakLoop();
            return 0;
        }
        LoadFields();
        new Thread(TelemetryLoop) { IsBackground = true }.Start();
        new Thread(SpeakLoop) { IsBackground = true }.Start();
        if (Cfg.MapPort > 0)   // FI7
            for (int mp = Cfg.MapPort, tries = 0; ; mp++, tries++)
                try { Lagebild.State = MapState; Lagebild.Charts = () => ChartState(Fields); Lagebild.Start(mp, Cfg.MapLan); Log(L($"[Lagebild] im Browser: http://localhost:{mp}/", $"[Map] in the browser: http://localhost:{mp}/")); break; }
                catch (SocketException e) when (Instance != "" && tries < 9) { _ = e; }   // second instance with the same config: next port
                catch (SocketException e) { Log(L($"[Lagebild] Port {mp} belegt, kein Lagebild: {e.Message}", $"[Map] port {mp} in use, no map: {e.Message}")); break; }
        StartAtis();
        if (Cfg.SrsListen)
        {
            Srs = new SrsListener(SrsPort, Cfg.Frequencies.Where(f => f.Key != "ATIS").Select(f => f.Value), IsOwnStation, OnSrs);
            Srs.Start();
            new Thread(AsrWarm) { IsBackground = true }.Start();
        }
        if (!Dedicated) Wheel.Start(Cfg, text => { lock (TowerLock) Request(Host(), text, "RAD", true); }, () =>   // dedicated server: no radio wheel, no key hook
        {
            lock (TowerLock) { var h = Host(); var q = h?.Lead ?? h; Wheel.Field = q?.OnBoat ?? q?.Active?.F.Name ?? "ATC"; return Expected(h, h?.Ops.CasSuggest() ?? (q != null && (q.OnBoat != null || h!.Boat.Stage > 0 || h.Boat.Launching) ? h!.Boat.Suggest(q.Tel) : q?.Active?.Suggest(q.Tel))); }   // CAS contact: the next JTAC step first   // A76: at the carrier the suggestion of the carrier stage, not from the land tower; R24: on the deck nothing, on departure Departure; open question first (Expect.cs)
        });
        Wheel.Fits = () => { lock (TowerLock) return WheelFits(Host()); };   // R307: only matching entries
        Wheel.FreqOf = role =>
        {
            lock (TowerLock)
            {
                var h = Host(); var f = (h?.Lead ?? h)?.Active?.F;
                if (role == "AWACS" && h != null && Ops.AwacsFreqOf(h.Ops.MyAwacs(TrafficFor(h), MeOf(h)), MeOf(h)) is > 0 and var af) return af;   // mission AWACS (LA15: the one he checked in with)
                if (role == "Tanker" && h != null && h.Ops.TankerFreqFor(TrafficFor(h), MeOf(h)) is > 0 and var tf) return tf;   // TP7: mission tanker
                if (role == "Range" && h != null && h.Ops.RangeFor(MeOf(h)) is { Freq: > 0 } rz) return rz.Freq;   // #56: own frequency of the range (checked-in or nearest)
                if (role == "JTAC" && h != null && h.Ops.JtacFreqFor(MeOf(h)) is > 0 and var jf) return jf;   // K3 (#7): mission JTAC instead of the config value
                if (role == "OCS") return Ops.OcsFreq;   // #66
                if (role == "Center") return h?.Tel is { } ct && Tower.CenterFor(h.Coalition, ct.X, ct.Z) is { } cc ? cc.Freq : null;   // Center: sector or map frequency
                if (role == "Carrier" && h?.Tel is { } ht && Carrier.Boats.Where(b => b.Freq > 0 && b.Coalition == h.Coalition).MinBy(b => Dist(ht.X, ht.Z, b.X, b.Z)) is { } cb) return cb.Freq;
                return f != null && SpokenFreq(f, h!, (h!.Lead ?? h).Active!.Dep(role)) is > 0 and var sf ? sf : null;   // K4: tuned airfield frequency, otherwise VHF (= map); approach on departure: Departure (AirfieldFrequencies)
            }
        };
        Wheel.Untuned = (role, f) =>   // SRS knows the player's frequencies and none fits (airfield: UHF or VHF)
        {
            lock (TowerLock)
            {
                var h = Host(); var fld = (h?.Lead ?? h)?.Active?.F;
                var fs = (fld != null ? FreqsFor(h!.Lead ?? h, fld, (h.Lead ?? h).Active!.Dep(role)) : null) ?? new[] { f };
                return h != null && Srs?.TunedFreqs(h.Id) is { } fq && !fs.Any(x => fq.Any(m => Math.Abs(m - x) < 0.005));
            }
        };
        Wheel.AllPlaces = () => { lock (TowerLock) { var h = Host(); return Fields.Where(f => Served(h?.Coalition ?? 2, f)).Select(f => f.Name).ToArray(); } };   // #71: Ch B can be any airfield of the map
        Wheel.Near = () =>
        {
            lock (TowerLock) { var h = Host(); return NearPlaces(h?.Tel, h?.Coalition ?? 2); }
        };
        Wheel.Up = () =>
        {
            lock (TowerLock) { var h = Host(); return h == null ? (false, false) : Ops.WheelUp(TrafficFor(h), MeOf(h)); }
        };
        Wheel.Cv = () => Carrier.Boats.Count > 0;
        Wheel.Wb = () => { lock (TowerLock) return Host() is { } h && Warbirds.Is(h.Type); };   // Warbirds (WWII): 1944 wheel for this pilot
        Wheel.Crystals = () => { lock (TowerLock) return Host() is { } h && Warbirds.Mode != "off" && Warbirds.Cry.ContainsKey(h.Unit); };   // Warbirds part 4
        Wheel.Cen =() => { lock (TowerLock) { var h = Host(); return h != null && Tower.CenterName(h.Coalition) != null; } };   // Center: the map has one for the own side (module on)
        Wheel.Jtac = () => { lock (TowerLock) { var h = Host(); return h != null && Ops.Leaders.Any(l => l.Alive && l.Side == h.Coalition); } };   // J11
        Wheel.Ocs = () => { lock (TowerLock) { var h = Host(); return h != null && Ops.Tasks.Any(t => t.For(h.Coalition)); } };   // #66: a task zone for the own side
        Wheel.Jtacs = () => { lock (TowerLock) { var h = Host(); return h == null ? Array.Empty<(string, double)>() : Ops.JtacList(h.Coalition, h.Tel); } };   // several JTAC / FAC(A): check in picks one
        Wheel.Log = Log;   // screenshot (press with wheel open) into atc-log
        Wheel.InGame = text =>   // VR: headset shows only DCS, wheel additionally as in-game text (mission reads .cmd every 0.25 s)
        {
            if (Cfg.WheelInGame is "off" or "window" || Cfg.WheelInGame != "on" && !VrOn()) return;   // "window": the picture in the game instead of the text (Wheel.ToGame)
            string? u;
            lock (TowerLock) u = Host()?.Unit;
            if (!string.IsNullOrEmpty(u)) AiCmd($"WHEEL;{u};{text}", false);
        };

        Console.WriteLine("DCS Theatre Control  |  " + string.Join("  ", Cfg.Frequencies.Select(f => $"{f.Key} {f.Value:0.0}")) + $" {Cfg.Modulation}");
        if (Dedicated) Console.WriteLine(L("Dedicated Server: kein Funkrad, keine Tasten, kein Mikrofon. Mitspieler sprechen über SRS oder nutzen ihr Funkrad (Client-Modus).",
                                           "Dedicated server: no radio wheel, no keys, no microphone. Players talk over SRS or use their radio wheel (client mode)."));
        else Console.WriteLine((Cfg.SrsListen ? L("Sprechen: einfach über SRS auf der Lotsen-Frequenz (alle Spieler). Ohne SRS-Verbindung: ", "Talk: just use SRS on the controller frequency (all players). Without SRS: ") : "") +
                          L("Push-to-Talk: Taste ", "Push-to-talk: key ") + $"0x{Cfg.PttKey:X2}" + (Cfg.PttJoystick >= 0 ? L($" oder Joystick {Cfg.PttJoystick} Knopf {Cfg.PttButton}", $" or joystick {Cfg.PttJoystick} button {Cfg.PttButton}") : ""));
        if (Cfg.WheelKey != 0 && !Dedicated) Console.WriteLine(L("Auswahlrad: Taste ", "Radio wheel: key ") + Wheel.KeyName(Cfg.WheelKey) +
                                                 (Cfg.WheelJoystick >= 0 ? L($" oder Joystick {Cfg.WheelJoystick} Knopf {Cfg.WheelButton}", $" or joystick {Cfg.WheelJoystick} button {Cfg.WheelButton}") : ""));
        Console.WriteLine(L("Fenster offen lassen. Beenden mit Strg+C.\n", "Keep this window open. Quit with Ctrl+C.\n"));

        WaveInEvent? rec = null;
        WaveFileWriter? writer = null;
        var stopped = new ManualResetEventSlim();
        var pressed = DateTime.MinValue;
        var nextTick = Clock;
        var nextMenu = Clock;
        if (Directory.Exists(MenuDir)) foreach (var f in Directory.GetFiles(MenuDir)) File.Delete(f);   // Legacy items
        bool down = false;
        int n = 0;

        while (true)
        {
            bool p = !Dedicated && PttDown() && Srs?.Connected != true;   // SRS listens -> do not evaluate own key twice; dedicated server: no microphone
            if (p && !down)
            {
                var wav = Path.Combine(Root, "tmp", $"ptt{++n % 4}.wav");
                rec = new WaveInEvent { DeviceNumber = MicDevice(), WaveFormat = new WaveFormat(16000, 16, 1) };
                writer = new WaveFileWriter(wav, rec.WaveFormat);
                var w = writer;
                rec.DataAvailable += (_, e) => w.Write(e.Buffer, 0, e.BytesRecorded);
                stopped.Reset();
                rec.RecordingStopped += (_, _) => stopped.Set();
                rec.StartRecording();
                pressed = Clock;
                Console.Write("[PTT] ...");
            }
            else if (!p && down && rec != null && writer != null)
            {
                Thread.Sleep(150);   // do not cut off the end of the sentence
                rec.StopRecording();
                stopped.Wait(1000);
                var file = writer.Filename;
                writer.Dispose(); rec.Dispose();
                Console.Write("\r");
                if ((Clock - pressed).TotalSeconds > 0.5)
                    Task.Run(() => Guard("Funkspruch", () => Handle(file)));
            }
            down = p;

            if (Clock >= nextMenu)
            {
                nextMenu = Clock.AddMilliseconds(250);
                lock (TowerLock) ReadState();
                PollMenu();
                FlightComms();
                try { Directory.CreateDirectory(MenuDir); File.WriteAllText(Path.Combine(MenuDir, "alive"), ""); } catch (IOException) { }   // heartbeat for the mission
            }
            if (Clock >= nextTick)
            {
                nextTick = Clock.AddSeconds(1);
                if (!auto && Session()[0] == "client" && File.GetLastWriteTime(Path.Combine(Tmp, "DcsTheatreControl-Session.txt")) > Process.GetCurrentProcess().StartTime)
                {   // started by hand, then joined someone else's server: the host has the mission, this one would be a second ATC without AWACS/carrier -> client mode
                    Log(L("[ATC] Mitspieler auf fremdem Server: Neustart im Client-Modus", "[ATC] Joined another server: restart in client mode"));
                    single.ReleaseMutex();
                    Process.Start(Environment.ProcessPath!, "--auto");
                    Environment.Exit(0);
                }
                if (Clock >= nextScriptCheck) { nextScriptCheck = Clock.AddSeconds(15); CheckMissionScripting(); }
                if (File.GetLastWriteTimeUtc(ConfigPath) != cfgAt) ReloadLive();
                if (FreqStamp() != freqAt) lock (TowerLock) { ApplyOwnFreqs(); Log("[ATC] frequencies.jsonc übernommen"); }   // own airfield frequencies immediately (airfield selection, monitoring, handovers, ATIS)
                TickAll();
            }
            Thread.Sleep(20);
        }
    }

    // follow along: console + atc-log.txt in the project folder
    static bool logDated;   // issue #7: date once per start, so a flight can be found
    /// First line of a run in atc-log.txt: date and app version (a bug report shows which build wrote the log).
    internal static string LogHeader() => $"===== {DateTime.Now:yyyy-MM-dd} DCS Theatre Control {Update.Own} =====";
    internal static void Log(string s) { if (SimLog != null) { SimLog.Add(s); return; } Console.WriteLine(s); Trace("LOG", s); try { File.AppendAllText(Path.Combine(Root, InstanceFile("atc-log.txt")), (logDated ? "" : LogHeader() + "\r\n") + $"{Clock:HH:mm:ss} {s}\r\n"); logDated = true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }

    // Debug log for bug reports: atc-debug.txt "HH:mm:ss.fff [KAT] Text", rolls over to atc-debug.old.txt via TraceMax. Live only with Config.DebugLog (TraceOn), tests without file.
    internal static bool TraceOn;
    internal static string TracePath = Path.Combine(Root, "atc-debug.txt");
    internal static long TraceMax = 20_000_000;
    static readonly object traceLock = new();
    internal static void Trace(string kat, string text)
    {
        if (!TraceOn || SimLog != null) return;
        lock (traceLock)
            try
            {
                if (new FileInfo(TracePath) is { Exists: true } fi && fi.Length > TraceMax)
                    try { File.Move(TracePath, Path.ChangeExtension(TracePath, ".old.txt"), true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // .old open (editor): keep appending instead of losing everything
                File.AppendAllText(TracePath, $"{Clock:HH:mm:ss.fff} [{kat}] {text}\r\n");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    /// Non-empty "AsrApiKey" value in serialized config text -> to ("" in the zip's config.jsonc, "***" in logs); empty stays empty (shows whether a key is set)
    internal static string MaskKey(string text, string to) => Regex.Replace(text, "(\"(?:AsrApiKey|ElevenLabsKey|LlmApiKey)\"\\s*:\\s*)\"(?:[^\"\\\\]|\\\\.)+\"", m => m.Groups[1].Value + "\"" + to + "\"");
    /// Remove the key from a log file in place (only written if it occurs); never throws
    internal static void ScrubKey(string file, string key)
    {
        if (key == "") return;
        try { var t = File.ReadAllText(file); if (t.Contains(key)) File.WriteAllText(file, t.Replace(key, "***")); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    static string Fq(IEnumerable<double>? f) => f == null ? "?" : string.Join("/", f.Select(x => x.ToString("0.0##", CultureInfo.InvariantCulture)));

    /// Debug log per second (TickAll): state changes per player (airfield, phase per airfield, pin, carrier stage, AWACS, flight, new debrief lines) and telemetry every 10 s.
    /// why: trigger ("Tick" or the radio call with recognized intent); a call less than 2 s before is named.
    static readonly Dictionary<string, string> traced = new();
    static readonly Dictionary<string, (string Text, double At)> tracedReq = new();
    static double tracedTel = -1e9;
    static bool tracedMission;
    static double tracedBadState = -1e9;   // broken state line at most every 10 s (state 4×/s)
    static void TraceState(string why)
    {
        if (!TraceOn || SimLog != null) return;
        if (MissionData != tracedMission) { tracedMission = MissionData; Trace("MISSION", MissionData ? "Missionsdaten da" : "Missionsdaten weg (nur Export.lua)"); }
        foreach (var p in MissionData ? Pilots.Values.ToList() : new() { Solo })
        {
            var req = why == "Tick" && tracedReq.TryGetValue(p.Unit, out var r) && Now() - r.At < 2 ? FormattableString.Invariant($", Spruch vor {Now() - r.At:0.0} s: \"{r.Text}\"") : "";
            var now = new Dictionary<string, string>
            {
                ["Platz"] = p.Active?.F.Name ?? "-", ["Pin"] = p.Pinned == null ? "-" : p.Pinned.F.Name + (p.PinFreqs != null ? " (per Ruf, " + Fq(p.PinFreqs) + ")" : " (Funkrad/Notfall)"),
                ["Träger"] = $"{p.OnBoat ?? "-"} Stufe {p.Boat.Stage}", ["AWACS"] = p.Ops.AwacsIn ? "eingecheckt" : "-", ["Flug"] = p.Lead?.Callsign ?? "-",
                ["Tanker"] = p.Ops.TankerGroup == "" ? "-" : $"{p.Ops.TankerGroup} ({TrafficFor(p).FirstOrDefault(a => a.Group == p.Ops.TankerGroup)?.Type ?? "?"})",   // LA24: type (boom/basket) checkable in the log
            };
            foreach (var t in p.Towers.Values) now["Phase " + t.F.Name] = t.Phase.ToString();
            foreach (var (k, v) in now)
                if (traced.TryGetValue(p.Unit + "|" + k, out var o) ? o != v : v != "-" && v != "Parked" && !v.StartsWith("- Stufe 0"))
                {
                    Trace(k.StartsWith("Phase") ? "PHASE" : "ZUSTAND", $"{p.Callsign} {k}: {o ?? "-"} -> {v} ({why}{req})");
                    traced[p.Unit + "|" + k] = v;
                }
            int dn = traced.TryGetValue(p.Unit + "|#deb", out var ds) ? int.Parse(ds) : 0;
            if (dn > p.Ops.Debrief.Count) dn = 0;   // ResetDebrief (new sortie): from the start again
            foreach (var d in p.Ops.Debrief.Skip(dn)) Trace("DEBRIEF", $"{p.Callsign}: {d}");
            traced[p.Unit + "|#deb"] = p.Ops.Debrief.Count.ToString();
        }
        if (why != "Tick" || Now() - tracedTel < 10) return;
        tracedTel = Now();
        foreach (var p in ActivePilots())
        {
            if (p.Tel is not { } t) continue;
            var nf = Fields.MinBy(f => Dist(t.X, t.Z, f.X, f.Z));
            Trace("TEL", FormattableString.Invariant($"{p.Callsign} ({p.Type}, unit {p.Id}, gid {p.Gid}, Seite {p.Coalition}) X {t.X:0} Z {t.Z:0} {t.AltMsl / 0.3048:0} ft MSL {t.Agl / 0.3048:0} ft AGL {t.Ias / 0.514444:0} kt Kurs {((t.Hdg * 180 / Math.PI) % 360 + 360) % 360:000} ")
                + FormattableString.Invariant($"| nächster {nf?.Name} {(nf == null ? 0 : Dist(t.X, t.Z, nf.X, nf.Z) / NM):0.0} NM | aktiv {(p.Lead ?? p).Active?.F.Name ?? "-"} {(p.Lead ?? p).Active?.Phase} | SRS {Fq(Srs?.TunedFreqs(p.Id))} gerufen {p.CalledOn:0.0##} | Sprit {p.Fuel:0.00}")
                + (t.Agl < 3 && nf != null ? " | " + nf.RwyDiag(t.X, t.Z, ((t.Hdg * 180 / Math.PI) % 360 + 360) % 360) : ""));
        }
    }

    /// Debug log: why Pick chose this airfield (after Pick, same order as there).
    static string PickWhy(Pilot p, string? text, Tower t)
    {
        var fq = Srs?.TunedFreqs(p.Id);
        bool on = fq != null && FieldFreqs(t.F, "*") is { } fs && fs.Any(x => fq.Any(m => Math.Abs(m - x) < 0.005));
        return (text != null && Called(text, p.Tel, null) == t.F ? "gerufen"
              : p.Pinned == t ? (p.PinFreqs != null ? "Pin (auf Platzfrequenz gerufen)" : "Pin (Funkrad/Notfall)")
              : on ? (t == p.Active ? "Frequenz gerastet, laufender Ablauf" : "Frequenz neu gerastet")
              : t == p.Active ? "laufender Ablauf" : "nächster Platz") + $", SRS {Fq(fq)}";
    }
    static string? pickWhy;   // Request -> switch

    static double Now() => (double.IsNaN(pausedAt) ? Wall : pausedAt) - pauseOff;
    static double Wall => SimSec >= 0 ? SimSec : Environment.TickCount64 / 1000.0;
    /// LA17 (log 14.10.: 5 min identical telemetry at 536 kt, "turn right heading 175" every 35 s): own aircraft in the air at speed, same position 3 ticks in a row = game paused
    /// (Export keeps sending, the mission clock stands) -> Now() stands too: no reminders, all timers (tower, AWACS, tanker) continue afterwards as before.
    static void PauseCheck(Telemetry? t)
    {
        frozen = t is { Ias: > 50 * 0.514444, Agl: >= 3 } && frozenTel is { } f && (t.X, t.Z, t.AltMsl) == (f.X, f.Z, f.AltMsl) ? frozen + 1 : 0;
        frozenTel = t;
        if (frozen >= 3 && double.IsNaN(pausedAt)) pausedAt = Wall;
        else if (frozen == 0 && !double.IsNaN(pausedAt)) (pauseOff, pausedAt) = (pauseOff + Wall - pausedAt, double.NaN);
    }
    static double pauseOff, pausedAt = double.NaN;
    static int frozen;
    static Telemetry? frozenTel;
    static double SimSec = -1;   // --mptest: simulation clock (s), otherwise real time
    static DateTime Clock => SimSec >= 0 ? new DateTime(2000, 1, 1).AddSeconds(SimSec) : DateTime.Now;
    static List<string>? SimLog;   // --mptest: collect log instead of console/file
    internal static Action<string>? AiHook;   // --mptest: AI commands to the simulated AI instead of the mission

    static Telemetry? CurrentTel() => (Clock - TelTime).TotalSeconds < 3 ? Tel : null;
    static IReadOnlyList<Traffic> CurrentTraffic() => (Clock - TrafficTime).TotalSeconds < 5 ? TrafficList : Array.Empty<Traffic>();
    static double Dist(double x1, double z1, double x2, double z2) => Math.Sqrt((x1 - x2) * (x1 - x2) + (z1 - z2) * (z1 - z2));

    /// Run a fire-and-forget action: Task.Run would swallow its exception, the pilot just got no answer. Logs it in full, never throws.
    internal static void Guard(string tag, Action a)
    {
        try { a(); }
        catch (Exception e) { Log($"[{tag}] {e}"); }
    }

    static void Handle(string wav)
    {
        var (text, conf) = Transcribe(wav);
        if (!string.IsNullOrWhiteSpace(text)) lock (TowerLock) Request(Host(), text, "DU ", false, conf: conf);
    }

    // ------------------------------------------------------------ session from the DCS hook (%TMP%\DcsTheatreControl-Session.txt: role, own name)
    static string[] session = { "", "" };
    static DateTime sessionRead;

    static string[] Session()
    {
        if ((Clock - sessionRead).TotalSeconds < 1) return session;
        sessionRead = Clock;
        try { var l = File.ReadAllLines(Path.Combine(Tmp, "DcsTheatreControl-Session.txt")); session = new[] { l.ElementAtOrDefault(0) ?? "", l.ElementAtOrDefault(1) ?? "" }; }
        catch (IOException) { }
        return session;
    }

    // ------------------------------------------------------------ DCS updates reset MissionScripting.lua (the mod's line is missing)
    static DateTime nextScriptCheck = DateTime.MinValue;
    static bool fixAsked;

    // DCS installation: reported by the hook (lfs.currentdir), registry (also OpenBeta, dedicated server), Steam libraries; first with bin\DCS.exe or bin\DCS_server.exe
    const string DefaultDcs = @"C:\Program Files\Eagle Dynamics\DCS World";
    internal static string DcsDir() => DcsDirs().Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => Path.TrimEndingDirectorySeparator(d!.Trim()))
                                       .FirstOrDefault(DcsExe) ?? DefaultDcs;
    internal static bool DcsExe(string dir) => DcsProcs.Any(n => File.Exists(Path.Combine(dir, "bin", n + ".exe")));

    // ------------------------------------------------------------ DCS process: game (DCS.exe) or dedicated server (DCS_server.exe)
    internal static readonly string[] DcsProcs = { "DCS", "DCS_server" };
    static string[] RunningDcs() => DcsProcs.Where(n => Process.GetProcessesByName(n).Length > 0).ToArray();
    /// Dedicated server without a player at the PC: DCS_server runs, the game does not (both on one PC = player present, as before).
    internal static bool ServerOnly(IEnumerable<string> running) =>
        running.Contains("DCS_server", StringComparer.OrdinalIgnoreCase) && !running.Contains("DCS", StringComparer.OrdinalIgnoreCase);
    internal static bool Dedicated;   // background operation: no radio wheel/overlay/key hook/microphone, Host() = nobody
    static bool DedicatedNow() => Cfg.Dedicated || ServerOnly(RunningDcs());

    static IEnumerable<string?> DcsDirs()
    {
        string? Reg(string key, string name) => Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\" + key, name, null) as string;
        string Text(string f) { try { return File.ReadAllText(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ""; } }
        yield return Text(Path.Combine(Tmp, "DcsTheatreControl-DcsDir.txt"));
        yield return Reg(@"Eagle Dynamics\DCS World", "Path");
        yield return Reg(@"Eagle Dynamics\DCS World OpenBeta", "Path");
        if (Reg(@"Valve\Steam", "SteamPath") is string steam)
            foreach (var lib in SteamLibraries(Text(Path.Combine(steam, "steamapps", "libraryfolders.vdf"))).Prepend(steam))
                yield return Path.Combine(lib, "steamapps", "common", "DCSWorld");
        yield return DefaultDcs + " OpenBeta";
        yield return DefaultDcs;
        yield return Reg("DCS Theatre Control", "ServerDcs");   // dedicated server (chosen in the installer) only after all game installations
        yield return Reg(@"Eagle Dynamics\DCS World Server", "Path");
    }

    /// Steam libraries from libraryfolders.vdf ("path"  "D:\\SteamLibrary").
    internal static IEnumerable<string> SteamLibraries(string vdf) => Regex.Matches(vdf, @"""path""\s+""([^""]+)""").Select(m => m.Groups[1].Value.Replace(@"\\", @"\"));

    /// Saved Games\DCS (or DCS.openbeta): chosen by the installer (HKCU\Software\DCS Theatre Control), otherwise Known Folder (movable in Windows), otherwise %USERPROFILE%\Saved Games.
    /// Dedicated server: the server's Saved Games (ServerSavedGames).
    internal static string SavedGamesDcs()
    {
        const string sf = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\", id = "{4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4}";
        var sg =ShellFolder(Microsoft.Win32.Registry.GetValue(sf + "User Shell Folders", id, null) as string)
              ?? ShellFolder(Microsoft.Win32.Registry.GetValue(sf + "Shell Folders", id, null) as string)
              ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games");
        if (Dedicated)
        {
            string? hook = null;
            try { hook = File.ReadAllText(Path.Combine(Tmp, "DcsTheatreControl-WriteDir.txt")); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return ServerSavedGames(sg, hook, Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\DCS Theatre Control", "ServerSavedGames", null) as string);
        }
        return ClientSavedGames(sg, Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\DCS Theatre Control", "SavedGames", null) as string);
    }

    /// Forum 0.16: Saved Games\DCS (DCS.openbeta if only that is there) of the Windows Saved Games folder, the one DCS uses (also when moved);
    /// if both exist (old openbeta install still in use), the one whose Logs\dcs.log was written last (DCS rewrites it at every start), tie -> DCS;
    /// the folder chosen in setup only when that is missing (a stale choice after moving Saved Games used to win until uninstall).
    internal static string ClientSavedGames(string sg, string? chosen)
    {
        DateTime Log(string d) => File.GetLastWriteTimeUtc(Path.Combine(sg, d, "Logs", "dcs.log"));
        var beta = Directory.Exists(Path.Combine(sg, "DCS.openbeta")) && (!Directory.Exists(Path.Combine(sg, "DCS")) || Log("DCS.openbeta") > Log("DCS"));
        var own = Path.Combine(sg, beta ? "DCS.openbeta" : "DCS");
        return !Directory.Exists(own) && !string.IsNullOrWhiteSpace(chosen) && Directory.Exists(chosen) ? chosen : own;
    }

    /// Saved Games of the dedicated server: reported by the hook (lfs.writedir(), also valid with start parameter -w <name>), otherwise chosen in the installer,
    /// otherwise the first existing default folder (DCS.server; newer server installers DCS.dcs_serverrelease/DCS.release_server), otherwise DCS.server.
    internal static string ServerSavedGames(string sg, params string?[] known) =>
        known.Select(d => d?.Trim()).FirstOrDefault(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)) is { } k ? Path.TrimEndingDirectorySeparator(k)
        : ServerDirs.Select(n => Path.Combine(sg, n)).FirstOrDefault(Directory.Exists) ?? Path.Combine(sg, ServerDirs[0]);
    /// Forum (Killg0re NL): Scripts\DcsTheatreControl of the current instance and of every server instance the installer set up (HKCU ServerInstances, | list), existing ones only.
    internal static IEnumerable<string> ServerScriptDirs(string current, string? instances) =>
        (instances ?? "").Split('|').Select(d => d.Trim().TrimEnd('\\', '/')).Where(d => d != "").Select(d => Path.Combine(d, "Scripts", "DcsTheatreControl")).Prepend(current)
            .Select(Path.TrimEndingDirectorySeparator).Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists);
    internal static readonly string[] ServerDirs = { "DCS.server", "DCS.dcs_serverrelease", "DCS.release_server", "DCS.openbeta_server" };

    internal static string? ShellFolder(string? v) => string.IsNullOrWhiteSpace(v) ? null : Environment.ExpandEnvironmentVariables(v);   // REG_EXPAND_SZ: %USERPROFILE%\…

    // Retribution/Liberation copy their own MissionScripting.lua (resources\scripts) over DCS's while their app is open, the original comes back on exit:
    // add the line to their copy too (no admin), so the mission keeps DCS Theatre Control. Their copy has sanitizing commented out -> line at the end.
    const string MissionLine = "pcall(function() local f = lfs.writedir() .. 'Scripts/DcsTheatreControl/DcsTheatreControlMission.lua' if lfs.attributes(f) then dofile(f) end end)   -- DCS Theatre Control (Mod)";
    internal static string? WithMissionLine(string t) => t.Contains("DcsTheatreControlMission") ? null : System.Text.RegularExpressions.Regex.Replace(t, @"^[^\r\n]*DcsAtcMission[^\r\n]*(\r\n|\n|$)", "", System.Text.RegularExpressions.RegexOptions.Multiline).TrimEnd() + $"\r\n\r\n{MissionLine}\r\n";   // a line of the old name (DcsAtcMission) goes in the same step
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, System.Text.StringBuilder name, ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    /// #87 (Lt_Jaeger): the hook starts the app with os.execute (cmd start), which hands it every open DCS handle, VAICOM's socket too. The port stayed taken after
    /// VAICOM closed it, so after Quit -> Fly VAICOM could not listen again until the app had exited. ShellExecute hands over no handles; show 7 = SW_SHOWMINNOACTIVE like "start /min" (DCS keeps the focus).
    internal static bool Detach(string exe, string args, int show = 7) => (long)ShellExecuteW(IntPtr.Zero, null, exe, args, AppContext.BaseDirectory, show) > 32;
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr ShellExecuteW(IntPtr hwnd, string? op, string file, string? args, string? dir, int show);
    /// Path of a running exe. Process.MainModule fails with "access denied" when the other program runs as admin (Retribution/Liberation often do,
    /// they write into the DCS folder); the limited query right is enough for the path.
    internal static string ExePath(int pid)
    {
        var h = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION
        if (h == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
        try
        {
            var sb = new System.Text.StringBuilder(1024);
            int n = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString(0, n) : throw new System.ComponentModel.Win32Exception();
        }
        finally { CloseHandle(h); }
    }

    static bool campaignErr;
    static void PatchCampaignTool()
    {
        foreach (var p in Process.GetProcessesByName("retribution_main").Concat(Process.GetProcessesByName("liberation_main")))
            try
            {
                var f = Path.Combine(Path.GetDirectoryName(ExePath(p.Id))!, "resources", "scripts", "MissionScripting.lua");
                if (File.Exists(f) && WithMissionLine(File.ReadAllText(f)) is { } n)
                {
                    File.WriteAllText(f, n);
                    Log(L($"[ATC] DCS-Theatre-Control-Zeile in {f} eingetragen (Retribution/Liberation ersetzt damit MissionScripting.lua)",
                          $"[ATC] DCS Theatre Control line added to {f} (Retribution/Liberation replaces MissionScripting.lua with it)"));
                }
            }
            catch (Exception e) when (!campaignErr)
            {
                campaignErr = true;
                Log(L($"[ATC] Retribution/Liberation: Vorlage nicht angepasst ({e.Message})", $"[ATC] Retribution/Liberation: template not patched ({e.Message})"));
            }
            catch (Exception) { }
    }

    /// #98 (Alexpasss): switched off with a clean DCS installation (DcsTheatreControl-Off.ps1 -Off): the files wait in <app>\dcs-off.
    internal static bool CleanOff => File.Exists(Path.Combine(Root, "dcs-off", "off.txt"));

    /// #98: runs DcsTheatreControl-Off.ps1 -Off/-On (it asks for admin rights itself for MissionScripting.lua and autoexec.lua).
    internal static void SwitchClean(bool on)
    {
        var ps = Path.Combine(Root, "DcsTheatreControl-Off.ps1");
        if (!File.Exists(ps)) return;
        try
        {
            Process.Start(new ProcessStartInfo("powershell", $"-NoProfile -ExecutionPolicy Bypass -File \"{ps}\" {(on ? "-On" : "-Off")} -Saved \"{SavedGamesDcs()}\" -App \"{Root.TrimEnd('\\')}\" -Dcs \"{DcsDir()}\"")
                { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden });
            Log(on ? L("[ATC] DCS Theatre Control wieder in DCS eingebaut (Hook, Skripte, Export.lua, MissionScripting.lua).", "[ATC] DCS Theatre Control put back into DCS (hook, scripts, Export.lua, MissionScripting.lua).")
                   : L("[ATC] DCS Theatre Control aus DCS entfernt (Hook, Skripte, Export.lua, MissionScripting.lua), liegt in dcs-off.", "[ATC] DCS Theatre Control removed from DCS (hook, scripts, Export.lua, MissionScripting.lua), kept in dcs-off."));
        }
        catch (Exception e) { Log($"[ATC] DcsTheatreControl-Off.ps1: {e.Message}"); }
    }

    static void CheckMissionScripting()
    {
        PatchCampaignTool();
        var f = Path.Combine(DcsDir(), "Scripts", "MissionScripting.lua");
        var a = Path.Combine(DcsDir(), "Scripts", "autoexec.lua");   // wingmen by voice (DcsTheatreControlWing.lua), game only
        var fix = Path.Combine(Root, "DcsTheatreControl-Patch.ps1");
        try
        {
            if (fixAsked || CleanOff || !File.Exists(f) || !File.Exists(fix) || File.ReadAllText(f).Contains("DcsTheatreControlMission")
                && (!File.Exists(a) || !File.Exists(Path.Combine(DcsDir(), "bin", "DCS.exe")) || File.ReadAllText(a).Contains("DcsTheatreControlWing"))) return;
            fixAsked = true;   // ask only once per app start
            Log(L("[ATC] DCS-Theatre-Control-Zeile in MissionScripting.lua oder autoexec.lua fehlt (DCS-Update, neue Version) -> Admin-Abfrage (UAC). DCS danach neu starten.",
                  "[ATC] DCS Theatre Control line missing in MissionScripting.lua or autoexec.lua (DCS update, new version) -> admin prompt (UAC). Restart DCS afterwards."));
            Process.Start(new ProcessStartInfo("powershell", $"-NoProfile -ExecutionPolicy Bypass -File \"{fix}\" -DetectedDcs \"{Path.GetDirectoryName(Path.GetDirectoryName(f))}\"")
                { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden });
        }
        catch (Exception e)
        {
            Log(L($"[ATC] MissionScripting.lua nicht angepasst ({e.Message}) -> Startmenü: DCS Theatre Control -> \"Nach DCS-Update reparieren\".",
                  $"[ATC] MissionScripting.lua not patched ({e.Message}) -> Start menu: DCS Theatre Control -> \"Repair after DCS update\"."));
        }
    }

    // ------------------------------------------------------------ Save session: app crash/restart mid-flight (phase, check-ins, debriefing are kept)
    record PilotSave(double X, double Z, string? Pinned, string? OnBoat, DateTime? Airborne, string? Field, Tower.State? Tower, Carrier.State Boat, Ops.State Ops,
                     double Sec = -1, Dictionary<string, char>? Atis = null);   // LA21: mission run time and ATIS identifiers at saving
    static string? sessionFile;
    static string SessionFile { get => sessionFile ?? Path.Combine(Tmp, "DcsTheatreControl-Session.json"); set => sessionFile = value; }
    static Dictionary<string, PilotSave>? saved;   // loaded at the first player, applied once per unit
    static double savedAt = -99, savedAge;   // savedAge: s between the last save and the restart

    static void SaveSession()
    {
        if (SimSec >= 0 || saved == null || Now() - savedAt < 5) return;   // not before the first player read the old state: the empty start would overwrite it
        savedAt = Now();
        var d = Pilots.Values.Where(p => p.Tel != null).ToDictionary(p => p.Unit, p => new PilotSave(p.Tel!.X, p.Tel.Z, p.Pinned?.F.Name, p.OnBoat, p.Airborne,
                    p.Active?.F.Name, p.Active?.Save(), p.Boat.Save(), p.Ops.Save(), missionSec, Atis.ToDictionary(a => a.Key, a => a.Value.Letter)));
        try { File.WriteAllText(SessionFile + ".tmp", JsonSerializer.Serialize(d)); File.Move(SessionFile + ".tmp", SessionFile, true); } catch (IOException e) { Trace("FEHLER", $"Sitzung sichern: {e.Message}"); }
    }

    /// New player: take over the pre-crash state if the file is younger than 10 min and he is still flying there (otherwise mission restart).
    static void RestoreSession(Pilot p)
    {
        if (saved == null)
        {
            saved = new();
            try { if ((savedAge = (Clock - File.GetLastWriteTime(SessionFile)).TotalSeconds) < 600) saved = JsonSerializer.Deserialize<Dictionary<string, PilotSave>>(File.ReadAllText(SessionFile)) ?? new(); }
            catch (Exception e) when (e is IOException or JsonException) { Trace("FEHLER", $"Sitzung laden: {e.GetType().Name}: {e.Message}"); }
        }
        // LA21 (log: "ClearedTakeoff" and 2 debrief entries taken into the restarted mission): mission run time smaller than at saving = new mission, nothing to take over
        if (p.Tel is not { } t || !saved.Remove(p.Unit, out var s) || missionSec < s.Sec) return;
        foreach (var (fn, l) in s.Atis ?? new()) Atis.TryAdd(fn, new AtisInfo { Letter = l });   // LA21 (log: November -> Victor in the same mission): identifier stays, no announcement
        if (Dist(t.X, t.Z, s.X, s.Z) > (3 + savedAge * 0.2) * NM) return;   // 0.2 NM/s (720 kt): a jet flies on during the restart
        Airfield? F(string? name) => Fields.FirstOrDefault(f => f.Name == name && Served(p.Coalition, f));   // N1: do not take over hostile (captured)
        if (s.Tower != null && F(s.Field) is { } af) { p.Active = TowerFor(p, af); p.Active.Load(s.Tower, t, Now()); }
        p.Pinned = F(s.Pinned) is { } pf ? TowerFor(p, pf) : null;
        (p.OnBoat, p.Airborne) = (s.OnBoat, s.Airborne);
        p.Boat.Load(s.Boat);
        p.Ops.Load(s.Ops);
        Log($"[ATC] {p.Callsign}: Stand von vor dem Neustart übernommen ({s.Field} {s.Tower?.Phase}, Träger-Stufe {s.Boat.Stage}, {s.Ops.Debrief.Count} Wertungen)");
    }

    /// Crash: crash log; session is saved (every 5 s), app restarts after 3 s – not if it already crashes at startup.
    static void Crash(Exception? e, string[] args)
    {
        try { File.AppendAllText(Path.Combine(Root, InstanceFile("crash-log.txt")), $"{Clock:yyyy-MM-dd HH:mm:ss} {e}\r\n\r\n"); } catch (IOException) { }
        if ((Clock - Process.GetCurrentProcess().StartTime).TotalSeconds < 60 || Environment.ProcessPath is not { } exe) return;
        Process.Start(new ProcessStartInfo("cmd", $"/c timeout /t 3 /nobreak >nul & start \"\" \"{exe}\" {string.Join(" ", args.Select(a => $"\"{a}\""))}")
            { CreateNoWindow = true, UseShellExecute = false });
    }

    static void Switch(Pilot p, Tower t)
    {
        if (t == p.Active) return;
        t.SetCallsign(p.Active?.Callsign ?? p.Callsign);
        if (p.Active != null) { t.TakeCenter(p.Active); t.Squawk = p.Active.Squawk ?? t.Squawk; p.Active.Squawk = null; }   // V15: flight following moves along, A90: transponder code per flight too
        Trace("PLATZ", $"{p.Callsign}: {p.Active?.F.Name ?? "-"} -> {t.F.Name} ({pickWhy ?? PickWhy(p, null, t)})");
        pickWhy = null;
        p.Active = t;
        Log($"[ATC] {p.Callsign}: jetzt {t.F.Name}");
    }

    // ------------------------------------------------------------ F10 menu of the mission (KutaisiATC.lua): "unit|text"
    static string MenuDir => Path.Combine(Tmp, "DcsTheatreControl-Menu");

    /// "@Hawk|~version 0.23.18-alpha" (client hook, sent after joining): not a radio request, only a log line; true = handled.
    internal static bool ClientVersion(string text, string own)
    {
        int bar = text.IndexOf('|');
        if (bar < 0 || !text[(bar + 1)..].StartsWith("~version ")) return false;
        Log(ClientVersionLine(text[..bar].TrimStart('@'), text[(bar + 10)..].Trim(), own));
        return true;
    }

    internal static string ConsoleTitle(string own) => $"DCS Theatre Control {own}" + (Instance != "" ? $" [{Instance}]" : "") + (Dedicated ? " (server)" : "");

    /// Several DCS server instances on one PC at the same time (Killg0re NL, Discord): every instance gets its own DCS Theatre Control, started with "--instance <name>"
    /// (the hook does that when DcsTheatreControlOptions.lua of the instance says instance = "<name>"). Per instance: exchange folder %TEMP%\DcsTheatreControl-<name>
    /// (state, events, commands, chat, wheel), config-<name>.jsonc (first start: copy of config.jsonc), atc-log-<name>.txt / atc-debug-<name>.txt / crash-log-<name>.txt,
    /// its own single-instance mutex. Without the option everything stays as before (one instance, %TEMP%, config.jsonc).
    internal static string Instance = "";
    static string? instTmp;
    internal static string Tmp => instTmp ?? Path.GetTempPath();
    internal static string InstanceName(string s) => Regex.Replace(s, "[^A-Za-z0-9_-]", "");
    /// "atc-log.txt" -> "atc-log-server2.txt" with an instance, unchanged without.
    internal static string InstanceFile(string name) => Instance == "" ? name : Path.GetFileNameWithoutExtension(name) + "-" + Instance + Path.GetExtension(name);
    /// "--instance <name>" from the command line: folders and files of that instance (see Instance); false = none given.
    internal static bool UseInstance(string[] args, string? tempRoot = null)
    {
        var i = Array.IndexOf(args, "--instance");
        var n = i >= 0 && i + 1 < args.Length ? InstanceName(args[i + 1]) : "";
        (Instance, instTmp) = (n, null);
        if (n == "") return false;
        instTmp = Path.Combine(tempRoot ?? Path.GetTempPath(), "DcsTheatreControl-" + n);
        try { Directory.CreateDirectory(instTmp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        TracePath = Path.Combine(Root, InstanceFile("atc-debug.txt"));
        var cfg = Path.Combine(Root, InstanceFile("config.jsonc"));
        try { if (!File.Exists(cfg) && File.Exists(Path.Combine(Root, "config.jsonc"))) File.Copy(Path.Combine(Root, "config.jsonc"), cfg); } catch (IOException) { }
        cfgFile = cfg;
        return true;
    }

    internal static string ClientVersionLine(string name, string client, string own)
    {
        var rel = Update.Newer(own, client) ? L("älter", "older") : Update.Newer(client, own) ? L("neuer", "newer") : L("gleich", "same");
        return L($"[ATC] Mitspieler {name}: DCS Theatre Control {client} (Server {own}, {rel})", $"[ATC] Player {name}: DCS Theatre Control {client} (server {own}, {rel})");
    }

    static void PollMenu()
    {
        if (!Directory.Exists(MenuDir)) return;
        foreach (var f in Directory.GetFiles(MenuDir, "*.txt").Order())
        {
            string text;
            try { text = File.ReadAllText(f).Trim(); File.Delete(f); } catch (IOException) { continue; }
            int bar = text.IndexOf('|');
            if (ClientVersion(text, Update.Own)) continue;
            Trace("MISSION", "Menü " + text);
            Pilot? p;
            var key = bar > 0 ? text[..bar] : "";
            lock (TowerLock)   // "unit|..." (F10), "@spielername|..." (radio wheel of a teammate via DcsTheatreControlHook.lua)
                p = bar <= 0 || !MissionData ? Host()
                  : key.StartsWith("@") ? Pilots.Values.FirstOrDefault(x => x.Name == key[1..]) : Pilots.GetValueOrDefault(key);
            Request(p, bar > 0 ? text[(bar + 1)..] : text, key.StartsWith("@") ? "RAD" : "F10", true);
        }
        foreach (var f in Directory.GetFiles(MenuDir, "*.evt").Order())
        {
            string line;
            try { line = File.ReadAllText(f).Trim(); File.Delete(f); } catch (IOException) { continue; }
            Trace("MISSION", "Ereignis " + line);
            OnEvent(line);
        }
    }

    static int wavNo;
    static string SaveWav(short[] pcm)
    {
        var wav = Path.Combine(Root, "tmp", $"srs{Interlocked.Increment(ref wavNo) % 32}.wav");   // #11: 32, calls now queue for whisper
        using var w = new WaveFileWriter(wav, new WaveFormat(16000, 16, 1));
        w.WriteSamples(pcm, 0, pcm.Length);
        return wav;
    }

    // ------------------------------------------------------------ Telemetry from DCS (DcsTheatreControlExport.lua): own aircraft
    /// S;alt;agl;ias;hdg;x;z;windx;windz;pressure[;aoa[;lockx;lockz;lockalt]] -> telemetry (lock: first locked target) and AoA in rad.
    static (Telemetry Tel, double Aoa) ParseSelf(string msg)
    {
        var v = msg.Split(';').Skip(1).Select(s => double.Parse(s, CultureInfo.InvariantCulture)).ToArray();
        return (new Telemetry(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], Lock: v.Length >= 13 ? (v[10], v[11], v[12]) : null), v.Length > 9 ? v[9] : 0);
    }

    static void TelemetryLoop()
    {
        UdpClient udp;
        try { udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, Cfg.TelemetryPort)); }
        catch (SocketException e)   // F7: port taken (second instance, other tool): no telemetry, but no crash either
        {
            Log(L($"[Telemetrie] Port {Cfg.TelemetryPort} nicht verfügbar ({e.SocketErrorCode}), ohne Telemetrie weiter. TelemetryPort in config.jsonc ändern oder das andere Programm schließen.",
                  $"[Telemetry] port {Cfg.TelemetryPort} not available ({e.SocketErrorCode}), going on without telemetry. Change TelemetryPort in config.jsonc or close the other program."));
            return;
        }
        using var _ = udp;
        var ep = new IPEndPoint(IPAddress.Any, 0);
        bool first = true;
        var prev = new Dictionary<int, (double X, double Z, DateTime T)>();
        double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
        while (true)
        {
            string msg;
            try { msg = System.Text.Encoding.UTF8.GetString(udp.Receive(ref ep)); }
            catch (SocketException e) { Trace("FEHLER", $"Telemetrie: {e.SocketErrorCode} {e.Message}"); Thread.Sleep(100); continue; }   // F7: e.g. ConnectionReset after an ICMP message; the loop goes on
            try
            {
                if (msg.StartsWith("S;"))
                {
                    (Tel, var aoa) = ParseSelf(msg);
                    HostAoa = aoa != 0 ? AoaDeg(aoa) : double.NaN;
                    TelTime = Clock;
                    if (first) { Console.WriteLine(L("      Telemetrie von DCS empfangen.", "      Telemetry from DCS received.")); first = false; }
                }
                else if (msg.StartsWith("T;"))   // T;id,type,x,z,alt,hdg;id,... (used only without mission data)
                {
                    var now = Clock;
                    var list = new List<Traffic>();
                    foreach (var item in msg.Split(';').Skip(1).Where(s => s.Length > 0))
                    {
                        var f = item.Split(',');
                        int id = int.Parse(f[0]);
                        double x = D(f[2]), z = D(f[3]), speed = 0;
                        if (prev.TryGetValue(id, out var p) && (now - p.T).TotalSeconds > 0.2)
                            speed = Math.Sqrt((x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z)) / (now - p.T).TotalSeconds;
                        prev[id] = (x, z, now);
                        list.Add(new Traffic(id, f[1], x, z, D(f[4]), D(f[5]), speed));
                    }
                    TrafficList = list;
                    TrafficTime = now;
                }
            }
            catch (Exception e) { Console.WriteLine(L("      Telemetrie unlesbar: ", "      Telemetry unreadable: ") + e.Message); }
        }
    }

    // ------------------------------------------------------------ Push-to-talk
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
    [DllImport("kernel32.dll")] static extern uint SetErrorMode(uint mode);
    [DllImport("winmm.dll")] static extern int joyGetPosEx(int id, ref JOYINFOEX info);

    [StructLayout(LayoutKind.Sequential)]
    public struct JOYINFOEX
    {
        public int dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos, dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2;
    }

    /// Buttons (bitmask) and coolie hat (hundredths of a degree, 0 = front, 65535 = center) of a joystick.
    public static (int Buttons, int Pov) Joy(int id) => JoyState(id) ?? (0, 65535);
    /// null = the device did not answer (not ready yet, unplugged): not the same as "no button pressed".
    public static (int Buttons, int Pov)? JoyState(int id)
    {
        var j = new JOYINFOEX { dwSize = Marshal.SizeOf<JOYINFOEX>(), dwFlags = 0x80 | 0x40 };   // JOY_RETURNBUTTONS | JOY_RETURNPOV
        return joyGetPosEx(id, ref j) == 0 ? (j.dwButtons, j.dwPOV) : null;
    }

    static bool PttDown() =>
        (GetAsyncKeyState(Cfg.PttKey) & 0x8000) != 0 ||
        (Cfg.PttJoystick >= 0 && (Joy(Cfg.PttJoystick).Buttons & (1 << (Cfg.PttButton - 1))) != 0);

    /// Setup/start menu: set radio wheel and PTT key by pressing (keyboard or HOTAS), writes config.jsonc.
    static void SetupKeys()
    {
        var path = ConfigPath;   // with --instance: config-<name>.jsonc
        var cfg = File.ReadAllText(path);
        Console.WriteLine(L("DCS Theatre Control – Tasten festlegen. Gewünschte Taste oder HOTAS-Knopf drücken, Esc = unverändert.\n", "DCS Theatre Control – set keys. Press the key or HOTAS button you want, Esc = keep.\n"));
        cfg = Bind(cfg, L($"Funkrad öffnen/schließen (jetzt {Wheel.KeyName(Cfg.WheelKey)})", $"Open/close radio wheel (now {Wheel.KeyName(Cfg.WheelKey)})"), "Wheel");
        cfg = Bind(cfg, L($"Push-to-Talk – nur nötig ohne SRS-Sprechtaste (jetzt {Wheel.KeyName(Cfg.PttKey)})", $"Push-to-talk – only needed without the SRS PTT key (now {Wheel.KeyName(Cfg.PttKey)})"), "Ptt");
        // Discord kurdes (2026-12-15): own buttons for moving in the open wheel (a coolie hat that reports buttons, or one on another device); Esc keeps the hat/arrow keys
        foreach (var (n, de, en) in new[] { ("WheelUp", "hoch", "up"), ("WheelDown", "runter", "down"), ("WheelSelect", "auswählen", "select"), ("WheelBack", "zurück", "back") })
            cfg = Bind(cfg, L($"Funkrad {de} (optional, sonst Coolie-Hat/Pfeiltasten; Esc = unverändert)", $"Radio wheel {en} (optional, otherwise coolie hat/arrow keys; Esc = keep)"), n);
        File.WriteAllText(path, cfg);
        Console.WriteLine(L("\nGespeichert. Gilt ab dem nächsten Start von DCS Theatre Control. Taste drücken zum Schließen.", "\nSaved. Takes effect the next time DCS Theatre Control starts. Press a key to close."));
        Thread.Sleep(500);
        Console.ReadKey(true);
    }

    internal static string ConfigPath => cfgFile ?? Path.Combine(Root, "config.jsonc");
    static string? cfgFile;   // selftest only (R392): another config for ReloadLive
    /// Saved Games\DCS (or DCS.openbeta if only that is there)
    internal static string DcsSaved => SavedGamesDcs();
    /// DCS in VR mode: start parameters --force_enable_VR / --force_disable_VR (Logs\dcs.log "Command line:") before Config\options.lua, VR = { … ["enable"] = true … }
    internal static bool VrOn(string? options = null, string? log = null)
    {
        static string Head(string f, int n)   // DCS keeps dcs.log open
        {
            try
            {
                using var r = new StreamReader(new FileStream(Path.Combine(SavedGamesDcs(), f), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
                var b = new char[n];
                return new string(b, 0, r.ReadBlock(b, 0, n));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ""; }
        }
        var cmd = Regex.Match(log ?? Head(@"Logs\dcs.log", 8192), "Command line:.*").Value;
        if (cmd.Contains("--force_disable_VR", StringComparison.OrdinalIgnoreCase)) return false;
        if (cmd.Contains("--force_enable_VR", StringComparison.OrdinalIgnoreCase)) return true;
        return Regex.IsMatch(options ?? Head(@"Config\options.lua", 1 << 20), @"\[""VR""\]\s*=\s*\{[^}]*?\[""enable""\]\s*=\s*true\b");
    }

    /// Set a value (JSON: number, true/false, "text") in config.jsonc (comments stay); if the key is missing, insert after "after".
    internal static void SetConfigValue(string key, string value, string after)
    {
        try { File.WriteAllText(ConfigPath, WithConfigValue(File.ReadAllText(ConfigPath), key, value, after)); }
        catch (IOException) { }
    }

    internal static string WithConfigValue(string c, string key, string value, string after)
    {
        var re = new Regex($@"(""{key}""\s*:\s*)(-?[\d.]+|true|false|""(?:[^""\\]|\\.)*"")");
        if (re.IsMatch(c)) return re.Replace(c, m => m.Groups[1].Value + value, 1);
        var at = new Regex($@"""{after}""\s*:\s*(-?[\d.]+|true|false|""(?:[^""\\]|\\.)*"")\s*,");   // insert after it, otherwise right after "{"
        var m = at.Match(c) is { Success: true } a ? a : Regex.Match(c, @"\{");
        return c.Insert(m.Index + m.Length, $"\n  \"{key}\": {value},");
    }

    /// "Enfield11", "viper 1 1" -> "Enfield 1-1", "Viper 1-1"; no callsign -> null.
    internal static string? NormCallsign(string s) => Regex.Match(s.Trim(), @"^([A-Za-z]+)\s*(\d)\s*-?\s*(\d)$") is { Success: true } m
        ? $"{char.ToUpperInvariant(m.Groups[1].Value[0])}{m.Groups[1].Value[1..]} {m.Groups[2].Value}-{m.Groups[3].Value}" : null;

    /// Forum 0.13: mission unit name as call sign, "VICTORY 9-1", "WOLF-2-1" -> "Victory 9-1", "Wolf 2-1"; ME default (Aerial-1-1, Rotary-1-1) and other names -> null
    internal static string? UnitCallsign(string unit) => Regex.Match(unit.Trim(), @"^(?!(?i:aerial|rotary)\b)([A-Za-z]+(?: [A-Za-z]+)?)[\s-]*(\d)\s*-\s*(\d)$") is { Success: true } m   // one or two words ("HOWLING PUPPIES 1-1")
        ? $"{Regex.Replace(m.Groups[1].Value.ToLowerInvariant(), @"\b[a-z]", c => c.Value.ToUpperInvariant())} {m.Groups[2].Value}-{m.Groups[3].Value}" : null;

    // Issue #70: the Lua side (DcsTheatreControlMission.lua clean) turns "|" into a space, so "WICHITA 5-1 | MONTY" arrives as "WICHITA 5-1   MONTY": split on "|" or 2+ spaces.
    /// #45: callsign wanted for a player: own one (host) > DCS player name before "|" ("GUARDIAN 1-1 | Christian") > mission unit name > DCS slot callsign.
    static string WantCallsign(Pilot pl) =>
        Cfg.MyCallsign != "" && Host() == pl ? Cfg.MyCallsign
        : Cfg.CallsignFromPlayer && UnitCallsign(Regex.Split(pl.Name, @"\||\s{2,}")[0]) is { } pc ? pc
        : Cfg.CallsignFromUnit && UnitCallsign(pl.Unit) is { } uc ? uc : pl.SlotCallsign;

    /// Forum (Abr): CallsignFromUnit for AI too: a flight, AWACS or tanker whose mission unit is named like a call sign ("SENTRY 1-1") is called that, otherwise the DCS call sign
    internal static string AiCs(string unit, string dcs) => Cfg.CallsignFromUnit && UnitCallsign(unit) is { } uc ? uc : dcs;

    static void Rename(Pilot p, string cs)
    {
        if (p.Callsign != "") Log($"[ATC] {p.Callsign}: Rufzeichen jetzt {cs}");
        p.Callsign = cs;
        foreach (var t in p.Towers.Values) t.SetCallsign(cs);
    }

    /// Settings window has saved: apply immediately what works without restart (microphone, keys, language, SRS only at the next start).
    static void ReloadLive()
    {
        var mo = missionOpts;   // B3: the mission's options come off the config values being reloaded, back on afterwards
        DropMissionOpts();
        try { ReloadLive2(); } finally { if (mo != null) ApplyMissionOpts(mo); }
    }

    static void ReloadLive2()
    {
        var old = Cfg;
        if (LoadConfig() is { } error)
        {
            if (error != lastConfigError) Log(error + L(" Aktuelle Einstellungen bleiben aktiv.", " Current settings remain active."));
            lastConfigError = error;
            return;
        }
        lastConfigError = null;
        var n = Cfg;
        Cfg = old;
        (Cfg.MyCallsign, Cfg.Volume, Cfg.SpeechRate, Cfg.ReplyPause, Cfg.RadioFx, Cfg.RadioText, Cfg.PilotVoice, Cfg.AiChatter, Cfg.AiFlightComms, Cfg.Atis, Cfg.AltimeterUnit, Cfg.WheelInGame, Cfg.AirspaceWatch, Cfg.RunwayLights, Cfg.CallsignFromUnit, Cfg.CallsignFromPlayer, Cfg.WheelFixed, Cfg.WheelScreen) =   // R392: RunwayLights is read per call (line ~995), applies immediately
            (n.MyCallsign, n.Volume, n.SpeechRate, n.ReplyPause, n.RadioFx, n.RadioText, n.PilotVoice, n.AiChatter, n.AiFlightComms, n.Atis, n.AltimeterUnit, n.WheelInGame, n.AirspaceWatch, n.RunwayLights, n.CallsignFromUnit, n.CallsignFromPlayer, n.WheelFixed, n.WheelScreen);
        Cfg.HintText = n.HintText;
        (Cfg.RadioFxBand, Cfg.RadioFxRatio, Cfg.RadioFxStyle) = (n.RadioFxBand, n.RadioFxRatio, n.RadioFxStyle);
        if (Cfg.ElevenLabsKey != n.ElevenLabsKey || !Cfg.ElevenVoices.OrderBy(x => x.Key).SequenceEqual(n.ElevenVoices.OrderBy(x => x.Key))) { ElevenLabs.Disabled = false; ElevenLabs.Remaining = -1; if (n.ElevenLabsKey != "") { Cfg.ElevenLabsKey = n.ElevenLabsKey; _ = Task.Run(ElevenLabs.QuotaLoop); } }   // new key or voices: try again, quota read first
        (Cfg.ElevenLabsKey, Cfg.ElevenVoices, Cfg.ElevenLabsSpeed) = (n.ElevenLabsKey, n.ElevenVoices, n.ElevenLabsSpeed);
        (Cfg.IffCheck, Cfg.StationPositions) = (n.IffCheck, n.StationPositions);   // Tower.IffCheck is set by LoadConfig, StationPositions is read per transmission
        (Cfg.RandomNotams, Cfg.Notams) = (n.RandomNotams, n.Notams);
        SetNotams();
        Flights.Mode = Cfg.AiFlightComms;   // Tower.AltimeterUnit, Flights.Cmd/Follow and the modules are set by LoadConfig
        (Cfg.DebugLog, TraceOn) = (n.DebugLog, n.DebugLog);
        Log("[ATC] Einstellungen übernommen");
    }

    /// #37: buttons that went from released to pressed since the last good reading; no earlier reading (device silent at the start) = baseline only, so a latched switch never counts
    internal static int NewPress(int? last, int now) => last is { } l ? now & ~l : 0;

    static string Bind(string cfg, string what, string name)
    {
        static string Set(string c, string key, int v) => WithConfigValue(c, key, v.ToString(CultureInfo.InvariantCulture), "WheelButton");   // also adds a key an older config.jsonc lacks
        static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;
        Console.Write(what + ": ");
        while (Enumerable.Range(8, 247).Any(Down)) Thread.Sleep(20);   // release the previous key first
        var prev = new int?[16];
        for (int i = 0; i < 15; i++)   // 300 ms settle: a device may report stale 0 buttons on its first polls; whatever is seen pressed meanwhile counts as already on
        {
            for (int id = 0; id < 16; id++) if (JoyState(id) is var (sb, _)) prev[id] = (prev[id] ?? 0) | sb;
            Thread.Sleep(20);
        }
        while (true)
        {
            foreach (var vk in Enumerable.Range(8, 247).Where(vk => vk is not (0x10 or 0x11 or 0x12) && Down(vk)))   // Shift/Ctrl/Alt left/right only
            {
                if (vk == 0x1B) { Console.WriteLine(L("unverändert", "unchanged")); return cfg; }
                Console.WriteLine(Wheel.KeyName(vk));
                return Set(cfg, name + "Key", vk);
            }
            for (int id = 0; id < 16; id++)
            {
                if (JoyState(id) is not var (b, _)) continue;   // silent device: keep the last good reading
                int now = NewPress(prev[id], b);
                prev[id] = b;
                if (now == 0) continue;
                int k = System.Numerics.BitOperations.TrailingZeroCount(now) + 1;
                Console.WriteLine(L($"Joystick {id}, Knopf {k}", $"Joystick {id}, button {k}"));
                return Set(Set(cfg, name + "Joystick", id), name + "Button", k);
            }
            Thread.Sleep(20);
        }
    }

    static void ShowButtons()
    {
        Console.WriteLine(L("Drück Knöpfe an Joystick/HOTAS – ID und Knopfnummer werden angezeigt. Beenden mit Strg+C.", "Press joystick/HOTAS buttons – ID and button number are shown. Quit with Ctrl+C."));
        var prev = new int[16];
        while (true)
        {
            for (int id = 0; id < 16; id++)
            {
                int b = Joy(id).Buttons;
                for (int k = 0; k < 32; k++)
                    if ((b & ~prev[id] & (1 << k)) != 0) Console.WriteLine($"Joystick = {id}, Button = {k + 1}");
                prev[id] = b;
            }
            Thread.Sleep(30);
        }
    }

    static int MicDevice()
    {
        if (Cfg.MicName == "") return -1;   // WAVE_MAPPER = Windows default
        for (int i = 0; i < WaveInEvent.DeviceCount; i++)
            if (WaveInEvent.GetCapabilities(i).ProductName.Contains(Cfg.MicName, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    // ------------------------------------------------------------ Start
    /// tests\terrain of the repo: walk up from the exe (Root only finds the repo when models\ exists, e.g. not in a fresh worktree).
    static string TestTerrainDir()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "tests", "terrain"))) return Path.Combine(d.FullName, "tests", "terrain");
        throw new DirectoryNotFoundException("tests\\terrain not found");
    }
    static string FindRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "models"))) return d.FullName;
        return AppContext.BaseDirectory;
    }

    /// Old defaults in installed configs (the installer does not overwrite them): low pitch voices, slow pace, AWACS/tanker frequency. Own values stay.
    internal static readonly (string Old, string New)[] ConfigMigrations =
    {
        ("\"Ground\": \"en_US-ryan-medium@0.88\"", "\"Ground\": \"en_US-bryce-medium\""),
        ("\"Tanker\": \"en_US-joe-medium@0.9\"", "\"Tanker\": \"en_US-bryce-medium\""),
        ("\"Crew\": \"en_US-joe-medium@0.82\"", "\"Crew\": \"en_US-ryan-medium\""),
        ("\"AWACS\": 251.0, \"Tanker\": 255.0", "\"AWACS\": 251.5, \"Tanker\": 255.5"),   // K3: were on Krasnodar-Center/Gelendzhik UHF
        ("\"SpeechRate\": 1.0,", "\"SpeechRate\": 0.85,"),   // old default spoke too slowly (not 1.1: that is how Settings writes a chosen pace 1.10)
        ("\"AWACS\": \"en_US-joe-medium@1.1|en_US-ljspeech-medium\"", "\"AWACS\": \"en_GB-alan-medium|en_US-ljspeech-medium\""),   // A142: AWACS/carrier not with the pilot voice (joe)
        ("\"AWACS\": \"en_US-joe-medium@1.1\"", "\"AWACS\": \"en_GB-alan-medium\""),
        ("\"Carrier\": \"en_US-ryan-medium@0.97|en_US-joe-medium@1.02\"", "\"Carrier\": \"en_US-ryan-medium@0.97|en_GB-alan-medium@1.02\""),
        ("\"AwacsBullseye\": false,    // AWACS-Picture als Bullseye statt BRAA vom Spieler (false = BRAA)", "\"AwacsBullseye\": true,     // AWACS-Picture und Lage-Updates an alle als Bullseye (Mission mit Bullseye); false = alles BRAA vom Spieler"),   // LK4: old default BRAA
    };

    static DateTime cfgAt;   // State of config.jsonc (ReloadLive)
    static string? lastConfigError;

    /// Modules picked in the installer or the settings window: modules.txt next to the exe ("atc,awacs,…"), mission script: DcsTheatreControlModules.txt. Missing file = all on.
    internal static readonly (string Id, string De, string En)[] Modules =
    {
        ("atc", "Flugsicherung", "Air traffic control"), ("range", "Schießplatz", "Range"), ("awacs", "AWACS", "AWACS"), ("tanker", "Tanker", "Tanker"),
        ("carrier", "Flugzeugträger", "Carrier"), ("ai", "KI-Funk", "AI radio"), ("crew", "Bodenpersonal", "Ground crew"), ("jtac", "JTAC / FAC(A)", "JTAC / FAC(A)"),
        ("center", "Center (Streckenkontrolle)", "Center (en-route control)"), ("gci", "GCI / Bodenradar", "GCI / ground radar"),
        ("csar", "CSAR (Rettung)", "CSAR (rescue)"), ("checkride", "Prüfflug / Fluglehrer", "Checkride / instructor"),
        ("wingman", "Wingman-Sprachbefehle", "Wingman voice orders"), ("mission", "Missionsskripte", "Mission scripts"),   // short labels: two columns in the settings page
        ("ocs", "Aufträge (OCS)", "Tasking (OCS)"),   // #66
    };
    static HashSet<string>? Mods;
    internal static bool On(string m) => Mods == null || Mods.Contains(m);
    static bool Off(string m, string text) { if (On(m)) return false; Log($"[ATC] Modul {m} aus: {text}"); return true; }
    static bool RoleOn(string role) => role switch
    {
        "Ground" or "Tower" or "Approach" or "Departure" or "ATIS" => On("atc"),
        "AWACS" or "Tanker" or "Range" or "Crew" => On(role.ToLowerInvariant()),
        "JTAC" or "FACA" => On("jtac"), "Center" => On("center"), "OCS" => On("ocs"),
        "Carrier" or "RedCrown" => On("carrier"), "Flight" => On("ai"), _ => true,
    };
    /// Radio wheel entry by its text: prefix = module, unprefixed = ATC (emergency, weather, ATIS); radio check, say again, debrief, settings always.
    internal static bool TextOn(string t) =>
        t.StartsWith("Range:") ? On("range") : t.StartsWith("AWACS:") ? On("awacs") && (t != "AWACS: vector to tanker" || On("tanker"))
        : t.StartsWith("CSAR:") ? On("csar") : t == "checkride" ? On("checkride") : t.StartsWith("Flight:") ? On("wingman")
        : t == "Ground: alert five" ? On("gci") && On("atc")
        : t.StartsWith("Tanker:") ? On("tanker") : t.StartsWith("Carrier:") ? On("carrier") : t.StartsWith("JTAC:") ? On("jtac") : t.StartsWith("Center:") ? On("center")
        : t.StartsWith("OCS:") ? On("ocs")   // #66
        : t is "radio check" or "say again" or "debrief" or "mark log" or "settings" || On("atc");
    /// A list without the marker m4 predates gci, csar, checkride, wingman and mission: they count as on (the installer and the settings window write m4); without m5 the same for ocs.
    internal static void LoadModules(string? text)
    {
        Mods = text?.ToLowerInvariant().Split(new[] { ',', ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (Mods != null && !Mods.Contains("m4")) Mods.UnionWith(new[] { "gci", "csar", "checkride", "wingman", "mission" });
        if (Mods != null && !Mods.Contains("m5")) Mods.Add("ocs");   // #66: a list from before the OCS keeps it on
    }

    static string? LoadConfig()
    {
        var path = ConfigPath;
        var stamp = File.GetLastWriteTimeUtc(path);
        try
        {
            string text = File.ReadAllText(path), mig = text;
            foreach (var (o, n) in ConfigMigrations) mig = mig.Replace(o, n);
            Cfg = JsonSerializer.Deserialize<Config>(mig,
                new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) ?? throw new JsonException(null, null, 0, 0);
            if (mig != text && !TestRun) try { File.WriteAllText(path, mig); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        catch (FileNotFoundException) { }   // fresh installation: use defaults
        catch (JsonException e)
        {
            cfgAt = stamp;   // retry after the next edit
            return L($"Ungültige Konfiguration in {path} (Zeile {e.LineNumber + 1}, Byte {e.BytePositionInLine + 1}).",
                     $"Invalid configuration in {path} (line {e.LineNumber + 1}, byte {e.BytePositionInLine + 1}).");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return L($"Konfiguration nicht lesbar: {path}.", $"Cannot read configuration: {path}.");
        }
        cfgAt = stamp;
        var def = new Config();
        foreach (var p in typeof(Config).GetProperties()) if (p.CanWrite && p.GetValue(Cfg) == null) p.SetValue(Cfg, p.GetValue(def));   // "Voices": null in the file: defaults instead of a NullReferenceException later
        if (Cfg.MapPort is < 0 or > 65535) { Log(L($"MapPort {Cfg.MapPort} ungültig, nehme {def.MapPort}.", $"MapPort {Cfg.MapPort} invalid, using {def.MapPort}.")); Cfg.MapPort = def.MapPort; }   // would throw ArgumentOutOfRange at startup
        if (Cfg.TelemetryPort is < 1 or > 65535) { Log(L($"TelemetryPort {Cfg.TelemetryPort} ungültig, nehme {def.TelemetryPort}.", $"TelemetryPort {Cfg.TelemetryPort} invalid, using {def.TelemetryPort}.")); Cfg.TelemetryPort = def.TelemetryPort; }
        var mf = Path.Combine(AppContext.BaseDirectory, "modules.txt");
        LoadModules(File.Exists(mf) && !TestRun ? File.ReadAllText(mf) : null);
        foreach (var kv in new Config().Frequencies) Cfg.Frequencies.TryAdd(kv.Key, kv.Value);
        foreach (var kv in new Config().Voices) Cfg.Voices.TryAdd(kv.Key, kv.Value);
        (Tower.CenterNames, Tower.CenterSectors) = (new(Cfg.CenterNames, StringComparer.OrdinalIgnoreCase), Cfg.CenterSectors.Concat(OwnSectors).ToList());
        (Tower.CenterOn, Tower.QnhOf) = (() => On("center"), FieldQnhOf);
        Cfg.Voices.TryAdd("Departure", Cfg.Voices["Approach"]);   // AirfieldFrequencies: Departure speaks with the Approach voice
        Cfg.SrsPath = FindSrs(Cfg.SrsPath);
        Tower.AltimeterUnit = Cfg.AltimeterUnit.ToLowerInvariant();
        Warbirds.Mode = Cfg.Warbirds.ToLowerInvariant(); Warbirds.Center = Cfg.WarbirdCenter;
        (Ops.AwacsBullseye, Ops.NewGroupNm) = (Cfg.AwacsBullseye, Math.Clamp(Cfg.AwacsNewGroupNm, 40, 200)); Ops.AwacsBraaTypes = Cfg.AwacsBraaTypes ?? [];
        Ops.Qra = Cfg.Qra ?? []; Ops.GciStyle = Cfg.GciStyle ?? "auto"; Ops.WeaponZones = Cfg.WeaponZones ?? [];
        Ops.OcsName = string.IsNullOrWhiteSpace(Cfg.OcsName) ? "Bossman" : Cfg.OcsName.Trim(); Ops.OcsFreq = Cfg.Frequencies.GetValueOrDefault("OCS", 258.5);   // #66
        Carrier.OnSpeedAoa = new(Carrier.OnSpeedDefault);
        foreach (var kv in Cfg.OnSpeedAoa) Carrier.OnSpeedAoa[kv.Key] = kv.Value;
        Carrier.OpsMode = Cfg.CarrierOps?.Trim().ToLowerInvariant() == "cyclic" ? "cyclic" : "flex";
        (Carrier.WinStart, Carrier.WinLen, Carrier.WinEvery) = (Cfg.CarrierWindowStart, Cfg.CarrierWindowLength, Cfg.CarrierCycle);
        Carrier.WodByType = new(Cfg.CarrierWod ?? new(), StringComparer.OrdinalIgnoreCase);
        Ops.Vectors = Cfg.TankerVectors;
        (Ops.Keypad, Ops.MarkOffsetM) = (Cfg.JtacKeypad, Math.Clamp(Cfg.JtacMarkOffsetM, 0, 500));
        Tower.Watch = Cfg.AirspaceWatch && On("atc");
        Tower.FinalInterceptNm = Math.Clamp(Cfg.FinalInterceptNm, 0, 30);
        Tower.IffCheck = Cfg.IffCheck;
        Tower.ParkSpot = Cfg.AssignParkingSpot;
        (Flights.Mode, Flights.RadiusNm, Flights.OwnWingmen) = (Cfg.AiFlightComms, Cfg.AiFlightRadiusNm, Cfg.AiOwnWingmen);
        if (!TestRun) Flights.Cmd = l => AiCmd(l);   // was only set by ReloadLive: without a config change the AI never got ENGAGE/RTB
        Flights.Follow = Cfg.AiFollowAwacs && On("awacs");   // LD1 ENGAGE only with AiFollowAwacs, LD7 RTB always
        Wheel.SaveSize = v => SetConfigValue("WheelSize", v.ToString(CultureInfo.InvariantCulture), "WheelButton");
        return null;
    }

    /// SRS folder: configured path, otherwise from the SRS installation (registry) or the running SRS (other drive/directory, forum 0.9.5).
    internal static string FindSrs(string path) =>
        SrsRoot(path) ?? SrsRoot(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\DCS-SR-Standalone", "SRPathStandalone", null) as string) ??
        new[] { "SR-ClientRadio", "SRS-Server", "SR-Server" }.SelectMany(Process.GetProcessesByName)
            .Select(p => { try { return SrsRoot(p.MainModule!.FileName); } catch (Exception) { return null; } }).FirstOrDefault(d => d != null) ?? path;
    internal static bool SrsOk(string? dir) => SrsFile(dir, "ExternalAudio", "DCS-SR-ExternalAudio.exe") != null;
    /// SRS folder for a path that may also point to Client\, Server\ or an SRS exe (users like to enter it that way, also with quotation marks from "Als Pfad kopieren").
    internal static string? SrsRoot(string? p)
    {
        if (string.IsNullOrWhiteSpace(p = p?.Trim().Trim('"'))) return null;
        p = Path.TrimEndingDirectorySeparator(p);
        return new[] { p, Path.GetDirectoryName(p), Path.GetDirectoryName(Path.GetDirectoryName(p)) }.FirstOrDefault(SrsOk);
    }
    /// SRS file in both layouts: from SRS 2.2 in subfolders (Client\SR-ClientRadio.exe, Server\SRS-Server.exe, ExternalAudio\DCS-SR-ExternalAudio.exe), up to 2.1 everything in the SRS folder (server there SR-Server.exe).
    internal static string? SrsFile(string? dir, string sub, params string[] names) =>
        string.IsNullOrWhiteSpace(dir) ? null : names.SelectMany(n => new[] { Path.Combine(dir, sub, n), Path.Combine(dir, n) }).FirstOrDefault(File.Exists);
    /// Number from an SRS .cfg (INI, "KEY=value"), otherwise def.
    internal static int SrsCfgInt(string file, string key, int def)
    {
        try { foreach (var l in File.ReadLines(file)) if (l.Split('=', 2) is [var k, var v] && k.Trim() == key && int.TryParse(v.Trim(), out int n)) return n; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return def;
    }

    static int SrsPort = 5002;   // SERVER_PORT from the server.cfg next to the server exe, otherwise SRS default

    static void StartSrs()
    {
        string? server = SrsFile(Cfg.SrsPath, "Server", "SRS-Server.exe", "SR-Server.exe"), client = SrsFile(Cfg.SrsPath, "Client", "SR-ClientRadio.exe");
        if (server != null) SrsPort = SrsCfgInt(Path.Combine(Path.GetDirectoryName(server)!, "server.cfg"), "SERVER_PORT", 5002);
        foreach (var (name, full) in new[] { ("SRS-Server", server), ("SRS-Client", client) }.Take(Dedicated ? 1 : 2))   // Dedicated server: no SRS client (nobody listens at the PC)
        {
            if (full == null) { Console.WriteLine("      " + L($"{name} nicht gefunden in \"{Cfg.SrsPath}\" – SrsPath in config.jsonc bzw. Einstellungen prüfen.", $"{name} not found in \"{Cfg.SrsPath}\" – check SrsPath in config.jsonc or the settings.")); continue; }
            if (!Cfg.SrsStart) { Console.WriteLine("      " + L("SRS wird nicht gestartet (SrsStart aus).", "SRS is not started (SrsStart off).")); break; }
            if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(full)).Length > 0 || (full == server && (PortOpen(SrsPort) || Process.GetProcessesByName("SRS-Server").Length + Process.GetProcessesByName("SR-Server").Length > 0))) continue;   // already running (also command-line server, or started from another folder)
            Process.Start(new ProcessStartInfo(full) { WorkingDirectory = Path.GetDirectoryName(full)!, UseShellExecute = true });
            Console.WriteLine($"      {Path.GetFileName(full)} " + L("gestartet.", "started."));
            if (full == server)   // wait until the server accepts connections
                for (int i = 0; i < 30 && !PortOpen(SrsPort); i++) Thread.Sleep(500);
            else Thread.Sleep(2000);
        }
        if (Cfg.SrsAutoConnect && !Dedicated && client != null) new Thread(() => SrsAutoConnect(client)) { IsBackground = true }.Start();
    }

    /// Connect client to the local server the way of the SRS DCS hook (Scripts\DCS-SRS\Scripts\DCS-SRSGameGUI.lua, SRS.sendConnect):
    /// UDP "host:port\n" to 127.0.0.1:DCSAutoConnectUDP (global.cfg next to the client exe, default 5069). Not connected: SRS 2.2+ connects without prompt
    /// (up to 2.1 with "Auto Connect Prompt" a yes/no question). Already connected (even to a foreign server): send nothing, otherwise the mismatch prompt would appear.
    static void SrsAutoConnect(string client)
    {
        int udp = SrsCfgInt(Path.Combine(Path.GetDirectoryName(client)!, "global.cfg"), "DCSAutoConnectUDP", 5069);
        int[] Pids() => Process.GetProcessesByName(Path.GetFileNameWithoutExtension(client)).Select(p => p.Id).ToArray();
        for (int i = 0; i < 60 && !(PortOpen(SrsPort) && Pids().Length > 0 && System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Any(e => e.Port == udp)); i++)
            Thread.Sleep(500);   // until server open, client running and listening (30 s at most)
        if (!PortOpen(SrsPort)) return;   // no local server
        for (int n = 0; n < 4; n++)   // the client listens before its window accepts messages: repeat up to three times
        {
            var pids = Pids();
            if (pids.Length == 0) return;
            if (TcpPeers(pids).Any(port => port is not (80 or 443)))   // connected (80/443: update check)
            {
                if (n > 0) Console.WriteLine("      " + L($"SRS-Client mit 127.0.0.1:{SrsPort} verbunden.", $"SRS client connected to 127.0.0.1:{SrsPort}."));
                return;
            }
            SendSrsConnect(udp, SrsPort);
            Thread.Sleep(3000);
        }
        Console.WriteLine("      " + L($"SRS-Client hat sich nicht verbunden – im Client 127.0.0.1:{SrsPort} eintragen und Connect drücken.", $"SRS client did not connect – enter 127.0.0.1:{SrsPort} in the client and press Connect."));
    }

    internal static void SendSrsConnect(int udpPort, int serverPort)
    {
        using var u = new UdpClient();
        var b = System.Text.Encoding.UTF8.GetBytes($"127.0.0.1:{serverPort}\n");
        u.Send(b, b.Length, "127.0.0.1", udpPort);
    }

    [DllImport("iphlpapi.dll")] static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool order, int af, int tableClass, int reserved);
    /// Remote ports of the existing IPv4 TCP connections of these processes (TCP_TABLE_OWNER_PID_CONNECTIONS; row MIB_TCPROW_OWNER_PID: state, local addr/port, remote addr/port, pid).
    // ponytail: IPv4 only – a client via IPv6 to a foreign server would count as unconnected, SRS then asks (mismatch prompt) instead of switching silently
    internal static List<int> TcpPeers(int[] pids)
    {
        var res = new List<int>();
        int size = 0;
        GetExtendedTcpTable(IntPtr.Zero, ref size, false, 2, 4, 0);
        size += 4096;   // Table can grow between calls
        var buf = Marshal.AllocHGlobal(size);
        try
        {
            if (GetExtendedTcpTable(buf, ref size, false, 2, 4, 0) != 0) return res;
            for (int i = 0, n = Marshal.ReadInt32(buf); i < n; i++)
            {
                var row = buf + 4 + i * 24;
                if (Marshal.ReadInt32(row) == 5 && pids.Contains(Marshal.ReadInt32(row, 20)))   // 5 = ESTABLISHED
                    res.Add((ushort)IPAddress.NetworkToHostOrder(Marshal.ReadInt16(row, 16)));
            }
        }
        finally { Marshal.FreeHGlobal(buf); }
        return res;
    }

    static bool PortOpen(int port)
    {
        try { using var c = new TcpClient(); return c.ConnectAsync("127.0.0.1", port).Wait(300) && c.Connected; }
        catch { return false; }
    }
}

/// UI language (installer writes lang.txt next to the exe); radio is always English.
static class Ui
{
    public static bool En;
    public static string L(string de, string en) => En ? en : de;
    /// Radio wording variants with the same content; tests always get the first (canonical) one.
    public static string OneOf(params string[] a) => Program.TestRun ? a[0] : a[Random.Shared.Next(a.Length)];
}
