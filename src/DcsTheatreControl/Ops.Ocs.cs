using System.Globalization;
using System.Text.RegularExpressions;
using static DcsTheatreControl.Tower;

namespace DcsTheatreControl;

/// #66 Operation Command Service (OCS): a tasking station with its own call sign (config "OcsName") and frequency (Frequencies "OCS"). The tasks come from the mission:
/// trigger zones "TASK <type> <name>" (CAP, CAS, SEAD, STRIKE, RECON, CSAR; "blue"/"red" in the name: that side only), zone properties brief / objective... / flag / doneflag
/// (O;side;type;x;z;r;name;on;red;blue;doneflag;brief[;objective...] from DcsTheatreControlMission.lua). Without a task zone in the mission there is no OCS.
/// The station briefs and assigns a task, gives the way to the area, takes "on station", "task complete", "unable", "winchester", hands CAS over to a JTAC in the area
/// and CAP to the AWACS / GCI. Speech only: it spawns and tasks nothing; "task complete" sets the zone's doneflag, so the mission can go on with its own triggers.
partial class Ops
{
    public record OcsTask(int Side, string Type, string Name, double X, double Z, double R, bool On, int Red, int Blue, string DoneFlag, string Brief, string[] Goals)
    {
        public string Label => $"{Type} {Name}";
        public bool For(int side) => Side == 0 || Side == side;
        /// Living ground units and statics of the other side in the zone (for a task of both sides: of the pilot's other side).
        public int Enemies(int side) => side == 1 ? Blue : side == 2 ? Red : Red + Blue;
    }
    public static List<OcsTask> Tasks = new();
    public static string OcsName = "Bossman";   // config OcsName (Program)
    public static double OcsFreq = 258.5;       // Frequencies "OCS" (Program, also from DCSTC_CONFIG)
    internal static readonly string[] TaskTypes = { "CAP", "CAS", "SEAD", "STRIKE", "RECON", "CSAR" };
    static readonly Dictionary<string, string> taskDone = new();   // "side|label" -> call sign of the pilot who reported it complete (this mission)
    static readonly HashSet<Ops> ocsAll = new();                   // pilots holding a task (fewest first when two tasks fit)
    static int ocsEpoch;                                           // NewMission: assignments of the old mission end

    /// O line -> task; a zone without a name gets the next NATO name of its type ("TASK CAS" -> "CAS Alpha"). Null for an unknown type.
    internal static OcsTask? TaskLine(string[] p, List<OcsTask> sofar)
    {
        if (p.Length < 12 || Array.IndexOf(TaskTypes, p[2].ToUpperInvariant()) is var ti && ti < 0) return null;
        double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
        var type = TaskTypes[ti];
        var name = Regex.Replace(p[6], @"\s+", " ").Trim();
        if (name == "") name = NatoNames[sofar.Count(t => t.Type == type && Array.IndexOf(NatoNames, t.Name) >= 0) % NatoNames.Length];
        return new(int.Parse(p[1]), type, name, D(3), D(4), D(5), p[7] != "0", (int)D(8), (int)D(9), p[10].Trim(), p.Length > 11 ? p[11].Trim() : "",
                   p.Skip(12).Select(g => g.Trim()).Where(g => g != "").ToArray());
    }

    /// Station name in a call: the configured call sign, also split by Whisper ("Boss man").
    static Regex OcsRx => new($@"\b{string.Join("[ -]?", Normalize(OcsName).Replace(" ", "").Select(ch => Regex.Escape(ch.ToString())))}\b");
    internal static bool OcsCalled(string n) => Tasks.Count > 0 && Normalize(OcsName) != "" && OcsRx.IsMatch(n);
    /// A tasking phrase without a station name (RoleOf, after AWACS / tanker / JTAC): "request tasking", "task complete".
    internal static bool OcsPhrase(string n) => Tasks.Count > 0 && Regex.IsMatch(n, @"\b(?:request(?:ing)?|ready for|available for|say|new|further|next) (?:a )?(?:new )?tasking\b|\b(?:task|tasking) complete\b|\bsay (?:available )?tasks\b");
    static readonly (string Type, string Rx)[] TypeWords =
    {
        ("CAP", @"\b(?:cap|c a p|combat air patrol)\b"), ("CAS", @"\b(?:cas|c a s|kass|close air support)\b"), ("SEAD", @"\b(?:sead|seed|s e a d|suppression)\b"),
        ("STRIKE", @"\bstrike\b"), ("RECON", @"\b(?:recon|recce|reece|reconnaissance)\b"), ("CSAR", @"\b(?:csar|c sar|see sar|combat search|rescue)\b"),
    };
    static string? TypeIn(string n) => TypeWords.FirstOrDefault(w => Regex.IsMatch(n, w.Rx)).Type;
    static bool HeliType(string type) => Regex.IsMatch(type, @"^(UH-|Mi-|Ka-|AH-|CH-|OH|SA342|AS532|MH-60)");
    /// Which tasks a type is offered when it asks without naming one: no CAP or SEAD for helicopters, CSAR only for helicopters, only CAP for pure fighters.
    internal static bool Suits(string acType, string task) =>
        HeliType(acType) ? task is "CAS" or "STRIKE" or "RECON" or "CSAR"
        : Regex.IsMatch(acType, @"^(?:F-15C|Su-27|Su-33|J-11A|MiG-29[AGS]?$|MiG-15|F-86|MiG-19)") ? task == "CAP"
        : task != "CSAR";

    // per pilot
    string ocsTask = "";            // label of the assigned task, "" = none
    int ocsSide, ocsEp, ocsStart;   // side at the assignment; epoch; enemy units in the area at the assignment (BDA)
    bool ocsIn, ocsArea, ocsOnSt, ocsClear;   // checked in; "entering task area" said; "on station" reported; "no further targets" said
    double ocsAt;
    readonly HashSet<string> ocsKnown = new();   // active tasks he has heard of (new tasking call)
    public bool OcsIn => ocsIn;
    public string OcsTaskLabel => ocsTask;

    Call O(string s) => new("OCS", OcsName, s, OcsFreq);
    string OcsHead(Me me) => $"{Cs(me)}, {OcsName}";
    OcsTask? MyTask => ocsTask == "" ? null : Tasks.FirstOrDefault(t => t.Label == ocsTask && t.For(ocsSide));
    static bool Done(int side, OcsTask t) => taskDone.ContainsKey($"{side}|{t.Label}");
    static IEnumerable<OcsTask> Open(Me me) => Tasks.Where(t => t.On && t.For(me.Coalition) && !Done(me.Coalition, t));
    static string Clk(double now) => Carrier.Clock >= 0 ? " " + TimeSpan.FromSeconds((int)Carrier.Clock % 86400).ToString(@"hh\:mm") : "";   // mission clock of the last state
    static string Count(int n, string one, string many) => $"{Cnt(n)} {(n == 1 ? one : many)}";
    static string Up1(string s) => s == "" ? s : char.ToUpperInvariant(s[0]) + s[1..];
    static string Sentence(string s) => (s = s.Trim().TrimEnd('.', '!', ' ')) == "" ? "" : char.ToUpperInvariant(s[0]) + s[1..] + ".";

    void OcsRelease() { ocsTask = ""; ocsArea = ocsOnSt = ocsClear = false; ocsStart = 0; ocsAll.Remove(this); }
    /// A new mission (epoch) ends the assignment and the check-in of the old one.
    void OcsSync() { if (ocsEp == ocsEpoch) return; OcsRelease(); ocsIn = false; ocsKnown.Clear(); ocsEp = ocsEpoch; }

    /// "Task area bears 085, 42 miles." or "You are in the task area."
    static string Where(Me me, OcsTask t) => me.Tel is not { } p ? "" : Dist(p.X, p.Z, t.X, t.Z) <= t.R ? "You are in the task area."
        : $"Task area bears {Brg(Bearing(p.X, p.Z, t.X, t.Z))}, {MilesTxt(Dist(p.X, p.Z, t.X, t.Z))}.";

    /// What is known in the area: enemy ground targets (CAS / STRIKE), SAM sites that have shown their radar (SEAD, A5d), survivors (CSAR).
    static string Intel(Me me, OcsTask t)
    {
        if (t.Type == "SEAD" && Sams.GetValueOrDefault(3 - me.Coalition)?.Count(s => s.Radar != null && Dist(s.X, s.Z, t.X, t.Z) <= t.R) is > 0 and var ns)
            return $" {Up1(Count(ns, "SAM site", "SAM sites"))} reported in the area.";
        if (t.Type is "CAS" or "STRIKE" or "SEAD" && t.Enemies(me.Coalition) is > 0 and var ne) return $" {Up1(Count(ne, "enemy ground target", "enemy ground targets"))} reported in the area.";
        if (t.Type == "CSAR" && Csar.All.Count(s => s.Side == me.Coalition && !s.Rescued && Dist(s.X, s.Z, t.X, t.Z) <= t.R) is > 0 and var nv) return $" {Up1(Count(nv, "survivor", "survivors"))} reported in the area.";
        return "";
    }

    /// Who controls in the area: CAS -> JTAC / FAC(A) of the side within 10 NM of the zone, CAP -> the AWACS / GCI of the side.
    static string Handover(Me me, OcsTask t, IReadOnlyList<Traffic> air)
    {
        if (t.Type == "CAS" && Leaders.Where(l => l.Alive && l.Side == me.Coalition && Dist(l.X, l.Z, t.X, t.Z) <= t.R + 10 * NM).MinBy(l => Dist(l.X, l.Z, t.X, t.Z)) is { } j)
            return $" Contact {SpokenCallsign(j.Cs)}, {FreqSay(j.Freq > 0 ? j.Freq : DefFreq)}, for terminal control.";
        if (t.Type == "CAP" && AwacsContact(air, me, GciFreq) is { } aw) return $" Contact {aw} for control.";
        return "";
    }

    string Brief(Me me, OcsTask t, IReadOnlyList<Traffic> air)
    {
        var goals = t.Goals.Length == 0 ? "" : t.Goals.Length == 1 ? $" Objective: {Sentence(t.Goals[0])}"
            : string.Concat(t.Goals.Select((g, i) => $" Objective {Cnt(i + 1)}: {Sentence(g)}"));
        var brief = t.Brief != "" ? " " + Sentence(t.Brief) : "";
        var where = Where(me, t) is { Length: > 0 } w ? " " + w : "";
        return $"{OcsHead(me)}, tasking {t.Label}.{brief}{goals}{where}{Intel(me, t)}{Handover(me, t, air)} Report on station.";
    }

    List<Call> Assign(Me me, OcsTask t, IReadOnlyList<Traffic> air, double now)
    {
        OcsRelease();
        (ocsTask, ocsSide, ocsAt, ocsStart) = (t.Label, me.Coalition, now, t.Enemies(me.Coalition));
        ocsAll.Add(this);
        ocsArea = me.Tel is { } p && Dist(p.X, p.Z, t.X, t.Z) <= t.R;   // already in it: no "entering" call
        Debrief.Add(L($"Auftrag {t.Label} erhalten{Clk(now)}", $"Tasking {t.Label} assigned{Clk(now)}"));
        return new() { O(Brief(me, t, air)) };
    }

    /// Open tasks for him: a named type first, otherwise what suits his aircraft; fewest holders, then nearest.
    OcsTask? Pick(Me me, string? type, string exclude = "")
    {
        var l = Open(me).Where(t => t.Label != exclude && (type != null ? t.Type == type : Suits(me.Type, t.Type)));
        return l.OrderBy(t => ocsAll.Count(o => o != this && o.ocsTask == t.Label && o.ocsSide == me.Coalition))
                .ThenBy(t => me.Tel is { } p ? Dist(p.X, p.Z, t.X, t.Z) : 0).FirstOrDefault();
    }
    string TaskList(Me me) => string.Join(", ", Open(me).Select(t => t.Label));

    List<Call> OcsCall(string n, Me me, IReadOnlyList<Traffic> air, double now)
    {
        OcsSync();
        var h = OcsHead(me);
        var my = MyTask;
        if (my == null && ocsTask != "") OcsRelease();
        var type = TypeIn(n);
        if (Has(n, "check out", "checking out", "leaving", "good day"))
        {
            var open = my != null ? $" Task {my.Label} remains open." : "";
            if (my != null) Debrief.Add(L($"Auftrag {my.Label} offen abgemeldet", $"Tasking {my.Label} left open at check-out"));
            OcsRelease(); ocsIn = false;
            return new() { O($"{h}, copy checking out.{open} Good day.") };
        }
        if (Regex.IsMatch(n, @"\b(?:task|tasking|mission|objectives?|target) (?:is |are )?(?:complete|completed|done|accomplished)\b") || Regex.IsMatch(n, @"^(?:\S+ ){0,5}complete$"))
        {
            ocsIn = true;
            if (my == null) { Reason = "OCS: Auftrag erledigt ohne Auftrag"; return new() { O($"{h}, negative, you have no task. Request tasking.") }; }
            taskDone[$"{me.Coalition}|{my.Label}"] = me.Callsign;
            if (my.DoneFlag != "") Cmds.Add($"FLAG;{my.DoneFlag};1");
            int left = my.Enemies(me.Coalition), killed = Math.Max(0, ocsStart - left);
            var bda = my.Type is "CAS" or "STRIKE" or "SEAD" && ocsStart > 0 ? $" {Up1(Count(killed, "target", "targets"))} destroyed{(left > 0 ? $", {Cnt(left)} remaining in the area" : "")}." : "";
            var min = (int)Math.Round((now - ocsAt) / 60);
            Debrief.Add(L($"Auftrag {my.Label} erledigt nach {min} min{(bda != "" ? $", {killed} Ziele zerstört" : "")}", $"Tasking {my.Label} complete after {min} min{(bda != "" ? $", {killed} targets destroyed" : "")}"));
            OcsRelease();
            var next = Pick(me, null) != null ? "Report ready for further tasking or RTB." : "No further tasking at this time.";
            return new() { O($"{h}, copy task {my.Label} complete.{bda} Good work. {next}") };
        }
        if (Has(n, "unable", "abort", "cancel", "winchester", "bingo", "rtb", "returning to base", "return to base"))
        {
            if (my == null) return new() { O($"{h}, copy{(Has(n, "winchester", "bingo", "rtb", "return") ? ", RTB" : "")}.") };
            var why = Has(n, "winchester") ? "winchester" : Has(n, "bingo") ? "bingo" : Has(n, "rtb", "return") ? "RTB" : "unable";
            Debrief.Add(L($"Auftrag {my.Label} abgebrochen ({why})", $"Tasking {my.Label} aborted ({why})"));
            OcsRelease();
            return new() { O(why == "unable" ? $"{h}, copy, task {my.Label} cancelled. Report ready for further tasking." : $"{h}, copy {why}, task {my.Label} remains open. RTB.") };
        }
        if (Has(n, "on station", "established", "in the area", "on task"))
        {
            ocsIn = true;
            if (my == null) { Reason = "OCS: on station ohne Auftrag"; return new() { O($"{h}, negative, you have no task. Request tasking.") }; }
            if (me.Tel is { } p && Dist(p.X, p.Z, my.X, my.Z) > my.R + 5 * NM && Where(me, my) is var wf) return new() { O($"{h}, negative, {char.ToLowerInvariant(wf[0])}{wf[1..]}") };
            if (!ocsOnSt) Debrief.Add(L($"Auftrag {my.Label}: on station{Clk(now)}", $"Tasking {my.Label}: on station{Clk(now)}"));
            ocsOnSt = ocsArea = true;
            return new() { O($"{h}, copy on station {my.Label}.{Intel(me, my)} Report task complete.") };
        }
        if (Has(n, "vector", "steer", "bearing", "where is", "say position"))
        {
            ocsIn = true;
            if (my == null) return new() { O($"{h}, negative, you have no task. Request tasking.") };
            return new() { O($"{h}, {my.Label}. {(Where(me, my) is { Length: > 0 } w ? w : "Position unknown.")}") };
        }
        if (Has(n, "say tasks", "say available", "available tasks", "tasks available", "task list", "list tasks", "list of tasks", "what tasks", "say tasking available", "tasking available"))
        {
            ocsIn = true;
            var all = TaskList(me);
            return new() { O(all == "" ? $"{h}, no tasking at this time." : $"{h}, tasks available: {all}.") };
        }
        bool fresh = Has(n, "new task", "next task", "further task", "different task", "another task", "new tasking", "further tasking", "next tasking");
        if (type != null || fresh || Has(n, "check in", "checking in", "request task", "requesting task", "tasking", "ready for task", "available for task", "task", "with you"))
        {
            ocsIn = true;
            if (my != null && type == null && !fresh) return new() { O(Brief(me, my, air)) };   // already tasked: the briefing again
            if (my != null && type != null && my.Type == type && !fresh) return new() { O(Brief(me, my, air)) };
            var t = Pick(me, type, fresh ? ocsTask : "");
            ocsKnown.Clear(); ocsKnown.UnionWith(Open(me).Select(x => x.Label));
            if (t != null) return Assign(me, t, air, now);
            var others = TaskList(me);
            var what = type != null ? $"no {type} tasking at this time" : my != null ? "no other tasking at this time" : "no tasking for you at this time";
            return new() { O($"{h}, {what}.{(others != "" && my == null ? $" Tasks available: {others}." : my != null ? $" Continue with {my.Label}." : "")}") };
        }
        Reason = $"OCS: nicht verstanden ({(my != null ? "Auftrag " + my.Label : "ohne Auftrag")}): {n}";   // F1 (#84)
        return new() { O($"{h}, say again. Request tasking, report on station, task complete, or checking out.") };
    }

    /// Calls by itself (lead only, after the check-in): entering the task area, targets gone, task cancelled by the mission (flag off) or completed by another pilot,
    /// new tasking when he has none. At most one call per tick. Landed and shut down away from the task area (or telemetry gone 2 min): check-in ends.
    List<Call> OcsTick(Me me, double now)
    {
        OcsSync();
        if (!ocsIn || !Program.On("ocs")) return new();
        var t = me.Tel;
        var my = MyTask;
        if (t == null) { if (telGone is { } g && now - g >= 120) { OcsRelease(); ocsIn = false; } return new(); }
        if (OnGround(t) && t.Ias < 5 && (my == null || Dist(t.X, t.Z, my.X, my.Z) > my.R + 2 * NM)) { OcsRelease(); ocsIn = false; return new(); }   // landed at home; a CSAR helicopter in the area stays
        var h = OcsHead(me);
        if (ocsTask != "" && (my == null || !my.On))
        {
            var lbl = ocsTask;
            Debrief.Add(L($"Auftrag {lbl} von der Mission aufgehoben", $"Tasking {lbl} cancelled by the mission"));
            OcsRelease();
            return new() { O($"{h}, task {lbl} cancelled. Report ready for further tasking.") };
        }
        if (my != null && taskDone.TryGetValue($"{me.Coalition}|{my.Label}", out var by) && by != me.Callsign)
        {
            OcsRelease();
            return new() { O($"{h}, task {my.Label} is complete, {SpokenCallsign(by)} reported it. Report ready for further tasking.") };
        }
        if (my != null)
        {
            bool inside = Dist(t.X, t.Z, my.X, my.Z) <= my.R;
            if (inside && !ocsArea) { ocsArea = true; if (!ocsOnSt) return new() { O($"{h}, entering task area {my.Label}, report on station.") }; }
            if (my.Type is "CAS" or "STRIKE" && ocsStart > 0 && !ocsClear && (ocsOnSt || inside) && my.Enemies(me.Coalition) == 0)
            {
                ocsClear = true;
                return new() { O($"{h}, no further enemy ground targets reported in task area {my.Label}. Report task complete.") };
            }
            return new();
        }
        var open = Open(me).Select(x => x.Label).ToList();
        var fresh = open.FirstOrDefault(l => !ocsKnown.Contains(l));
        ocsKnown.IntersectWith(open);
        if (fresh == null) return new();
        ocsKnown.Add(fresh);
        return new() { O($"{h}, new tasking available, {fresh}. Report ready for tasking.") };
    }

    /// Program (new mission): completed tasks and assignments of the old mission are gone.
    /// New task list from the mission (every O block). Skydogs PM 20.12.: a completed task that the mission switches off and on again (activation flag) is open again,
    /// so a game master can reuse one task zone during a mission (move it with DCSTC.setTaskPosition, new targets, flag on).
    internal static void SetTasks(List<OcsTask> next)
    {
        foreach (var t in next.Where(t => t.On && Tasks.Any(o => o.Label == t.Label && o.Side == t.Side && !o.On)))
            foreach (var k in taskDone.Keys.Where(k => k.EndsWith("|" + t.Label) && (t.Side == 0 || k.StartsWith(t.Side + "|"))).ToList()) taskDone.Remove(k);
        Tasks = next;
    }
    internal static void OcsNewMission() { taskDone.Clear(); ocsAll.Clear(); ocsEpoch++; }
}
