using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace DcsTheatreControl;

/// Listens as an invisible SRS client to the controller frequencies: every radio call of a player (also teammates)
/// comes out as 16 kHz PCM with frequency and DCS unit ID. Protocol SRS 2.4 (TCP-JSON sync + UDP Opus).
sealed class SrsListener
{
    public record Transmission(short[] Pcm, double FreqMHz, uint UnitId, string Name);

    readonly IPEndPoint server;
    volatile double[] freqsMHz;   // SetFreqs changes them continuously
    /// One SRS client has 10 radios plus a second frequency each (secFreq, A22) = 20 frequencies. Discord (Jaeger 2026-12-17): NTTR/CWG need more ->
    /// up to Banks connections per side, each with the next 20 (bank 1 only while more than 20 are wanted, and so on).
    internal const int PerConn = 20, Banks = 5, Max = PerConn * Banks;
    volatile int resync;   // counter: every connection sends RADIO_UPDATE when it changes
    volatile bool security;   // K4: COALITION_AUDIO_SECURITY of the server (SYNC/SERVER_SETTINGS) - it forwards voice only within the coalition
    volatile bool noSpec;   // SPECTATORS_AUDIO_DISABLED: the server drops audio SENT by coalition-0 clients (we only listen, so no change for us); players in coalition 0 are not heard
    bool Split => security;
    readonly Dictionary<string, int> coal = new();   // guid -> Coalition of the other SRS clients (under lock clients)
    readonly HashSet<string> warned = new();
    internal Action<string>? Warned;   // self-test seam: client name per warning
    string serverSettings = "";
    readonly Action<Transmission> onTx;
    readonly Func<string, bool> ignoreName;   // do not monitor own controller voices (ExternalAudio)
    readonly string[] guids = Enumerable.Range(0, 2 * Banks).Select(_ => NewGuid()).ToArray();   // K4: even connections spectator (blue with security), odd red (only with security); connection / 2 = bank
    static string NewGuid() => Convert.ToBase64String(Guid.NewGuid().ToByteArray()).Replace('/', '_').Replace('+', '-')[..22];
    int Side(int conn) => conn % 2 == 1 ? 2 : Split ? 1 : 0;
    bool Needed(int conn) => (conn % 2 == 0 || Split) && freqsMHz.Length > conn / 2 * PerConn;   // red only with security, a bank only with frequencies for it
    readonly Dictionary<string, (string Name, uint UnitId, double[]? Freqs, Iff? Iff)> clients = new();
    readonly Dictionary<string, Rx> open = new();
    public bool Connected { get; private set; }
    static bool IsOwnName(string name) => name is "DCS Theatre Control" or "DCS-ATC";   // our kind of client: other players may still run the old version (named DCS-ATC)
    public bool HasPlayers { get { lock (clients) return clients.Values.Any(c => !IsOwnName(c.Name) && c.UnitId != 100000 && !ignoreName(c.Name)); } }   // Forum (Tony86): a real SRS client on this server (not we, not ExternalAudio)
    static readonly bool Debug = Environment.GetEnvironmentVariable("DCSTC_SRSDEBUG") == "1";

    sealed class Rx { public readonly SortedDictionary<ulong, byte[]> Frames = new(); public double Freq; public uint Unit; public string Name = ""; public DateTime Last; }

    public SrsListener(int port, IEnumerable<double> freqsMHz, Func<string, bool> ignoreName, Action<Transmission> onTx)
    {
        server = new IPEndPoint(IPAddress.Loopback, port);
        this.freqsMHz = freqsMHz.Distinct().Take(Max).ToArray();
        this.ignoreName = ignoreName;
        this.onTx = onTx;
    }

    /// Change monitored frequencies (e.g. airfields near the players); goes to the server on the next pass.
    public void SetFreqs(IEnumerable<double> f)
    {
        var a = f.Distinct().Take(Max).ToArray();
        if (a.SequenceEqual(freqsMHz)) return;
        Program.Trace("SRS", $"Abhören: {string.Join(", ", freqsMHz.Select(x => x.ToString("0.0##")))} -> {string.Join(", ", a.Select(x => x.ToString("0.0##")))}");
        freqsMHz = a;
        resync++;
        if (Connected) Console.WriteLine(L("      SRS-Abhören: ", "      SRS listening: ") + $"{string.Join(", ", a.Select(x => x.ToString("0.0##")))}");
    }

    /// Frequencies (MHz) tuned in SRS by the player with this DCS unit ID; null = unknown.
    public double[]? TunedFreqs(uint unit)
    {
        if (unit == 0) return null;
        lock (clients) return clients.Values.FirstOrDefault(c => c.UnitId == unit).Freqs;
    }

    /// FI1: transponder of the player with this DCS unit ID (first SRS client that reports one); null = unknown.
    public Iff? IffOf(uint unit)
    {
        if (unit == 0) return null;
        lock (clients) return clients.Values.FirstOrDefault(c => c.UnitId == unit && c.Iff != null).Iff;
    }

    /// FI1: "iff" of a SRS RadioInfo ({"control":0,"mode3":4521,"mode4":true,"status":1}); null = missing or unreadable.
    /// "control" is ignored: SRS 2.x sends 2 (default DISABLED) for every client, Transponder.Copy() does not copy it (#39).
    internal static Iff? IffFrom(JsonElement ri)
    {
        if (ri.ValueKind != JsonValueKind.Object || !ri.TryGetProperty("iff", out var x) || x.ValueKind != JsonValueKind.Object) return null;
        int? I(string k) => x.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;
        if (I("status") is not { } st || I("mode3") is not { } m3) return null;
        bool m4 = x.TryGetProperty("mode4", out var v4) && (v4.ValueKind == JsonValueKind.True || I("mode4") == 1);   // bool, older clients 0/1
        return new Iff(m3, st, m4);
    }

    public void Start() { for (int c = 0; c < 2 * Banks; c++) { int conn = c; new Thread(() => Run(conn)) { IsBackground = true }.Start(); } }

    void Run(int conn)
    {
        while (true)
        {
            try { if (Needed(conn)) Session(conn); }   // K4: red connection only with coalition security; banks above 0 only with more than 20 frequencies
            catch (Exception e) { if (Connected) { if (conn == 0) Console.WriteLine(L("      SRS-Abhören getrennt: ", "      SRS listening disconnected: ") + e.Message); Program.Trace("SRS", $"getrennt ({conn}): {e.GetType().Name}: {e.Message}"); } }
            if (conn == 0) Connected = false;
            Thread.Sleep(5000);   // SRS server not there yet / restarted
        }
    }

    void Session(int conn)
    {
        using var tcp = new TcpClient();
        tcp.Connect(server);
        var stream = tcp.GetStream();
        var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        int synced = resync;
        writer.WriteLine(Message(2, conn));   // SYNC
        writer.WriteLine(Message(3, conn));   // RADIO_UPDATE: server forwards only frequencies we have "tuned"
        using var udp = new UdpClient(0);
        udp.Connect(server);
        var ping = Encoding.ASCII.GetBytes(guids[conn]);
        udp.Send(ping);
        var fl = string.Join(", ", freqsMHz.Select(f => f.ToString("0.0#")));
        Program.Trace("SRS", $"verbunden mit {server} (Koalition {Side(conn)}), Abhören: {fl}");
        if (conn == 0)
        {
            Connected = true;
            Console.WriteLine(L($"      SRS-Abhören aktiv: {fl} – Spieler können direkt über SRS sprechen.", $"      SRS listening on: {fl} – players can talk directly over SRS."));
        }

        var reader = new Thread(() =>
        {
            try
            {
                using var r = new StreamReader(stream, Encoding.UTF8);
                for (string? line; (line = r.ReadLine()) != null;) OnServerMessage(line);
            }
            catch (Exception e) { Program.Trace("SRS", $"TCP-Lesen beendet: {e.GetType().Name}: {e.Message}"); }
            try { udp.Close(); } catch (Exception) { }
        }) { IsBackground = true };
        reader.Start();

        var nextPing = DateTime.Now.AddSeconds(1);
        bool pong = false;
        var noPongAt = (DateTime?)DateTime.Now.AddSeconds(10);   // Forum (Tony86): TCP up, UDP blocked (firewall) = no voice, no error
        var nextSync = DateTime.Now.AddSeconds(30);
        udp.Client.ReceiveTimeout = 100;
        while (reader.IsAlive && Needed(conn))
        {
            try { var any = new IPEndPoint(IPAddress.Any, 0); var b = udp.Receive(ref any); if (Debug) Console.WriteLine($"udp {b.Length}"); if (b.Length == 22) pong = true; else OnVoice(b); }   // K4: duplicate packets (global frequencies) land on the same packet ID
            catch (SocketException e) when (e.SocketErrorCode == SocketError.TimedOut) { }
            if (noPongAt != null && (pong || DateTime.Now >= noPongAt)) { Program.Trace("SRS", pong ? $"UDP-Antwort vom Server ({conn})" : $"keine UDP-Antwort vom Server nach 10 s ({conn}), Firewall?"); noPongAt = null; }
            if (DateTime.Now >= nextPing) { nextPing = DateTime.Now.AddSeconds(pong ? 15 : 1); udp.Send(ping); }   // every second until the first reply
            if (synced != resync) { synced = resync; writer.WriteLine(Message(3, conn)); }   // also K4: coalition changed
            if (DateTime.Now >= nextSync) { nextSync = DateTime.Now.AddSeconds(30); writer.WriteLine(Message(1, conn)); writer.WriteLine(Message(3, conn)); }   // PING + radios
            FlushFinished(DateTime.Now);
        }
        throw new IOException("Verbindung zum SRS-Server beendet");
    }


    internal string Message(int type, int conn = 0)   // internal: self-test A22, K4
    {
        var fq = freqsMHz.Skip(conn / 2 * PerConn).Take(PerConn).ToArray();   // this connection's bank
        var radios = Enumerable.Range(0, 11).Select(i => new Dictionary<string, object>
        {
            ["freq"] = i > 0 && i <= fq.Length ? fq[i - 1] * 1e6 : 1.0,
            ["modulation"] = i > 0 && i <= fq.Length ? (Program.ModFor(fq[i - 1]) == "FM" ? 1 : 0) : 3,   // FM in the FM-only bands (#65), otherwise AM; unused radios DISABLED
            ["enc"] = false, ["encKey"] = 0, ["secFreq"] = i > 0 && i + 9 < fq.Length ? fq[i + 9] * 1e6 : 1.0, ["retransmit"] = false,   // A22: SRS server also forwards on secFreq (like Guard, without modulation check)
        }).ToArray();
        var msg = new Dictionary<string, object>
        {
            ["MsgType"] = type,
            ["Version"] = "2.4.1.0",
        };
        msg["Client"] = new Dictionary<string, object>
            {
                ["ClientGuid"] = guids[conn], ["Name"] = "DCS Theatre Control", ["Coalition"] = Side(conn), ["AllowRecord"] = false, ["Seat"] = 0,
                ["LatLngPosition"] = new Dictionary<string, double> { ["lat"] = 0, ["lng"] = 0, ["alt"] = 0 },
                ["RadioInfo"] = new Dictionary<string, object> { ["radios"] = radios, ["unit"] = "DCS Theatre Control", ["unitId"] = 0 },
            };
        return JsonSerializer.Serialize(msg);
    }

    internal void OnServerMessage(string line)   // internal: self-test K2 (latched frequencies)
    {
        if (Debug) Console.WriteLine("tcp " + line[..Math.Min(300, line.Length)]);
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            void Add(JsonElement c)
            {
                if (!c.TryGetProperty("ClientGuid", out var g) || g.GetString() is not { } id) return;
                var name = c.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "";
                uint unit = c.TryGetProperty("RadioInfo", out var ri) && ri.ValueKind == JsonValueKind.Object &&
                            ri.TryGetProperty("unitId", out var u) && u.TryGetUInt32(out var v) ? v
                          : clients.TryGetValue(id, out var old) ? old.UnitId : 0;
                double[]? fq = c.TryGetProperty("RadioInfo", out var ri2) && ri2.ValueKind == JsonValueKind.Object &&
                               ri2.TryGetProperty("radios", out var rs) && rs.ValueKind == JsonValueKind.Array
                    ? rs.EnumerateArray().Select(x => x.TryGetProperty("freq", out var fr) && fr.TryGetDouble(out var hz) ? hz / 1e6 : 0).Where(m => m > 1).ToArray()
                    : clients.TryGetValue(id, out var o2) ? o2.Freqs : null;
                var iff = c.TryGetProperty("RadioInfo", out var ri3) && ri3.ValueKind == JsonValueKind.Object ? IffFrom(ri3) : clients.TryGetValue(id, out var o4) ? o4.Iff : null;
                lock (clients)
                {
                    var was = clients.TryGetValue(id, out var o3) ? o3 : default;
                    if (was.Name != name || was.UnitId != unit || was.Iff != iff || !(was.Freqs ?? Array.Empty<double>()).SequenceEqual(fq ?? Array.Empty<double>()))   // Debug log: tuned frequencies and transponder per player
                        Program.Trace("SRS", $"Client '{name}' unit {unit} Koalition {(c.TryGetProperty("Coalition", out var side) ? side.ToString() : "?")}: {Fl(was.Freqs)} -> {Fl(fq)}{(iff == null ? "" : $", IFF {iff.Mode3} Status {iff.Status}{(iff.Mode4 ? " M4" : "")}")}");
                    clients[id] = (name, unit, fq, iff);
                    if (c.TryGetProperty("Coalition", out var cv) && (cv.TryGetInt32(out var ci) || int.TryParse(cv.ToString(), out ci))) coal[id] = ci;
                }
            }
            static string Fl(double[]? f) => f == null ? "?" : string.Join("/", f.Select(x => x.ToString("0.0##")));
            int type = root.GetProperty("MsgType").GetInt32();
            if (root.TryGetProperty("ServerSettings", out var st) && st.ValueKind == JsonValueKind.Object)   // Forum (Tony86): settings that can silence a transmission (no passwords: they end up in logs posted in the forum)
            {
                var sv = string.Join(", ", new[] { "COALITION_AUDIO_SECURITY", "SPECTATORS_AUDIO_DISABLED", "LOS_ENABLED", "DISTANCE_ENABLED" }.Select(k => st.TryGetProperty(k, out var x) ? $"{k}={x}" : k + "=?"));
                if (sv != serverSettings) Program.Trace("SRS", "Server: " + (serverSettings = sv));
            }
            if (root.TryGetProperty("ServerSettings", out var ss) && ss.ValueKind == JsonValueKind.Object && ss.TryGetProperty("COALITION_AUDIO_SECURITY", out var cs)
                && (bool.TryParse(cs.ToString(), out var sec) && sec) != security)   // K4: "true"/"false" (SYNC, SERVER_SETTINGS)
            {
                security = !security;
                resync++;   // connection 0 becomes blue or spectator again
                Program.Trace("SRS", $"Coalition Security {(security ? "an: zweite Verbindung als Rot" : "aus")}");
            }
            if (root.TryGetProperty("ServerSettings", out var ss2) && ss2.ValueKind == JsonValueKind.Object && ss2.TryGetProperty("SPECTATORS_AUDIO_DISABLED", out var sd)
                && (bool.TryParse(sd.ToString(), out var nsp) && nsp) != noSpec)   // "True"/"false" both occur
            {
                noSpec = !noSpec;
                resync++;
                Program.Trace("SRS", $"Spectators audio disabled {(noSpec ? "an" : "aus")}");
            }
            if (root.TryGetProperty("Clients", out var list) && list.ValueKind == JsonValueKind.Array) foreach (var c in list.EnumerateArray()) Add(c);
            if (root.TryGetProperty("Client", out var one) && one.ValueKind == JsonValueKind.Object)
            {
                if (type == 5) lock (clients) { if (clients.Remove(one.GetProperty("ClientGuid").GetString() ?? "", out var gone)) Program.Trace("SRS", $"Client '{gone.Name}' unit {gone.UnitId} getrennt"); }   // CLIENT_DISCONNECT
                else Add(one);
            }
            if (noSpec) WarnSpectators();   // both orders: setting after the client, client after the setting
        }
        catch (Exception e) { Program.Trace("SRS", $"Nachricht nicht gelesen ({e.GetType().Name}: {e.Message}): {line[..Math.Min(200, line.Length)]}"); }   // ignore unknown messages
    }

    /// Server drops everything a coalition-0 client transmits (UDPVoiceRouter): once per client, a player in coalition 0 is not heard by anyone.
    void WarnSpectators()
    {
        List<string> names;
        lock (clients) names = clients.Where(kv => !IsOwnName(kv.Value.Name) && kv.Value.UnitId != 0 && !ignoreName(kv.Value.Name) && coal.GetValueOrDefault(kv.Key, -1) == 0 && warned.Add(kv.Key)).Select(kv => kv.Value.Name).ToList();
        foreach (var name in names)
        {
            Console.WriteLine(L($"      SRS: Der Server hat \"Spectators audio disabled\" an und dein SRS-Client '{name}' ist Zuschauer (Koalition 0): Der Server verwirft alles, was er sendet, niemand hört dich. Schalte die Einstellung im SRS-Server aus.",
                $"      SRS: the server has \"Spectators audio disabled\" on and your SRS client '{name}' is a spectator (coalition 0): the server drops everything it transmits, nobody hears you. Switch that setting off in the SRS server."));
            Program.Trace("SRS", $"Spectators audio disabled und Client '{name}' in Koalition 0: Server verwirft seine Sendungen");
            Warned?.Invoke(name);
        }
    }

    /// UDP packet: header (length, audio length, frequency length), Opus, 10 bytes per frequency, UnitId, PacketId, Hops, 2× GUID.
    internal void OnVoice(byte[] b)
    {
        if (b.Length <= 22 + 6) return;   // Ping reply
        int audio = BitConverter.ToUInt16(b, 2), freqLen = BitConverter.ToUInt16(b, 4);
        if (6 + audio + freqLen + 13 + 44 > b.Length || freqLen < 10) return;
        int fixedAt = 6 + audio + freqLen;
        if (b[b.Length - 45] > 0) return;   // forwarded copy
        // Simultaneous transmit on several radios: check all frequencies of the packet, the first monitored one counts (Annex 10 Vol II 5.2.2.1.1)
        int n = freqLen / 10;
        double freq = 0;
        bool hit = false;
        for (int i = 0; i < n && !hit; i++)
        {
            freq = BitConverter.ToDouble(b, 6 + audio + 10 * i) / 1e6;
            hit = freqsMHz.Any(f => Math.Abs(f - freq) < 0.001);
        }
        if (!hit) return;
        uint unit = BitConverter.ToUInt32(b, fixedAt);
        ulong packet = BitConverter.ToUInt64(b, fixedAt + 4);
        var sender = Encoding.ASCII.GetString(b, b.Length - 44, 22);
        string name;
        lock (clients) name = clients.TryGetValue(sender, out var c) ? c.Name : "";
        if (unit == 100000 || ignoreName(name)) return;   // ExternalAudio (own controllers)
        if (Debug && !open.ContainsKey(sender)) Console.WriteLine($"rx start {freq} ({n} Frequenzen im Paket) unit {unit} '{name}'");
        lock (open)
        {
            if (!open.TryGetValue(sender, out var rx))
            {
                open[sender] = rx = new Rx { Freq = freq, Unit = unit, Name = name };
                // Issue #7: the radio SRS really transmits on (selected radio first; in-cockpit modules choose it by the cockpit PTT, not the SRS selection)
                Program.Trace("SRS", $"Sendung unit {unit} '{name}' auf {string.Join("/", Enumerable.Range(0, n).Select(i => (BitConverter.ToDouble(b, 6 + audio + 10 * i) / 1e6).ToString("0.0##")))}, gehört {freq:0.0##}");
            }
            rx.Frames[packet] = b[6..(6 + audio)];
            rx.Last = DateTime.Now;
        }
    }

    internal double[] OpenFreqs() { lock (open) return open.Values.Select(r => r.Freq).ToArray(); }   // Self-test

    void FlushFinished(DateTime now)
    {
        List<(string Id, Rx Rx)> done;
        lock (open)
        {
            done = open.Where(kv => (now - kv.Value.Last).TotalMilliseconds > 500).Select(kv => (kv.Key, kv.Value)).ToList();
            foreach (var d in done) open.Remove(d.Id);
        }
        foreach (var (id, rx) in done)
        {
            var pcm = Decode(rx.Frames.Values);
            if (Debug) Console.WriteLine($"rx end {rx.Freq} {rx.Frames.Count} frames {pcm.Length} samples");
            if (pcm.Length < 16000 / 2) continue;   // under 0.5 s: clicks
            var tx = new Transmission(pcm, rx.Freq, rx.Unit, rx.Name);
            Task.Run(() => RunTx(onTx, tx));
        }
    }

    internal static void RunTx(Action<Transmission> onTx, Transmission tx)
        => Program.Guard("SRS", () => onTx(tx));

    // ------------------------------------------------------------ Opus (opus.dll from the SRS installation)
    [DllImport("opus", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr opus_decoder_create(int fs, int channels, out int error);
    [DllImport("opus", CallingConvention = CallingConvention.Cdecl)] static extern int opus_decode(IntPtr st, byte[] data, int len, short[] pcm, int frameSize, int fec);
    [DllImport("opus", CallingConvention = CallingConvention.Cdecl)] static extern void opus_decoder_destroy(IntPtr st);

    public static void UseOpusFrom(string srsPath)
    {
        NativeLibrary.SetDllImportResolver(typeof(SrsListener).Assembly, (name, _, _) =>
            name == "opus" && NativeLibrary.TryLoad(Program.SrsFile(srsPath, "Client", "opus.dll") ?? Path.Combine(srsPath, "Client", "opus.dll"), out var h) ? h : IntPtr.Zero);
    }

    static short[] Decode(IEnumerable<byte[]> frames)
    {
        var dec = opus_decoder_create(16000, 1, out int err);
        if (err != 0) return Array.Empty<short>();
        var all = new List<short>();
        var buf = new short[1920];   // max. 120 ms at 16 kHz
        try
        {
            foreach (var f in frames)
            {
                int n = opus_decode(dec, f, f.Length, buf, buf.Length, 0);
                if (n > 0) all.AddRange(buf.AsSpan(0, n).ToArray());
            }
        }
        finally { opus_decoder_destroy(dec); }
        return all.ToArray();
    }
}
