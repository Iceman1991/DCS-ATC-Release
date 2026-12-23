using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DcsTheatreControl;

/// Update from the GitHub releases: check at start (Config.UpdateCheck), download and silent setup only on the button in the settings window.
static class Update
{
    static readonly string[] Repos = { "Iceman1991/DCS-Theatre-Control-Release", "Iceman1991/DCS-ATC-Release" };   // the repo is renamed some time after the release: new name first, old name on 404
    static readonly string[] Assets = Repos.Select(r => $"https://github.com/{r}/releases/download/").ToArray();   // the zip is only taken from the release repo
    const string Zip = "DCS-Theatre-Control.zip", SmallZip = "DCS-Theatre-Control-Update.zip", Manifest = "manifest.json";   // each zip holds its setup: DCS-Theatre-Control.zip -> DCS-Theatre-Control-Setup.exe
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10), DefaultRequestHeaders = { { "User-Agent", "DCS-Theatre-Control" } } };   // GitHub rejects requests without a user agent

    /// Sha256: lowercase hex from the release ("" = GitHub gave none, then only the size is checked).
    public record Release(string Version, string Url, long Size, string Sha256);

    public static string Own => System.Windows.Forms.Application.ProductVersion.Split('+')[0];   // "0.22.0-alpha+commit" -> "0.22.0-alpha"

    static Version? Num(string s) => Version.TryParse(Regex.Match(s, @"\d+\.\d+\.\d+").Value, out var version) ? version : null;
    /// "v0.22.1-alpha" is newer than "0.22.0-alpha": the three numbers decide, anything unreadable is not newer.
    internal static bool Newer(string tag, string own) => Num(tag) is { } a && Num(own) is { } b && a > b;

    /// Answer of releases/latest -> version (tag without "v"), asset (default: the full zip), size, checksum; null = no such asset from the release repo in it.
    internal static Release? Parse(string json, string asset = Zip)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (!r.TryGetProperty("tag_name", out var tag) || !r.TryGetProperty("assets", out var assets)) return null;
        foreach (var want in new[] { asset, asset.Replace("DCS-Theatre-Control", "DCS-ATC") })   // new asset name first, a release made before the rename has the old one
            foreach (var a in assets.EnumerateArray())
            {
                string name = a.GetProperty("name").GetString() ?? "", url = a.GetProperty("browser_download_url").GetString() ?? "";
                if (name != want || !Assets.Any(p => url.StartsWith(p, StringComparison.Ordinal))) continue;
                var sha = a.TryGetProperty("digest", out var d) && d.GetString() is { } ds && ds.StartsWith("sha256:") ? ds[7..].ToLowerInvariant() : "";
                return new((tag.GetString() ?? "").TrimStart('v'), url, a.GetProperty("size").GetInt64(), sha);
            }
        return null;
    }

    /// manifest.json of a release -> the big files the small setup leaves out (path below the app folder, size, SHA-256); null = other version, empty or unreadable.
    internal static (string Path, long Size, string Sha256)[]? Big(string json, string version)
    {
        try
        {
            using var doc = JsonDocument.Parse(json.TrimStart('﻿'));
            var r = doc.RootElement;
            if (r.GetProperty("version").GetString() != version) return null;
            var big = r.GetProperty("files").EnumerateArray().Select(f => (f.GetProperty("path").GetString() ?? "", f.GetProperty("size").GetInt64(), (f.GetProperty("sha256").GetString() ?? "").ToLowerInvariant())).ToArray();
            return big.Length > 0 ? big : null;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    /// All big files are in the app folder exactly as the release has them: the small setup is enough.
    internal static bool Has(string root, IEnumerable<(string Path, long Size, string Sha256)> big) => big.All(f =>
    {
        try
        {
            var p = Path.Combine(root, f.Path);
            return File.Exists(p) && new FileInfo(p).Length == f.Size && FileSha(p) == f.Sha256;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    });

    /// F7 (review no. 15): SHA-256 of a big file, cached by full path, size and change time (file in %TEMP%), so a pending update does not hash
    /// every model at each start. Hashed counts real hash runs (test).
    internal static int Hashed;
    static readonly string HashCacheFile = Path.Combine(Path.GetTempPath(), "DcsTheatreControl-Hashes.txt");
    static Dictionary<string, string>? hashCache;
    static readonly object hashLock = new();
    static string FileSha(string path)
    {
        var fi = new FileInfo(path);
        var key = $"{fi.FullName}|{fi.Length}|{fi.LastWriteTimeUtc.Ticks}";
        lock (hashLock)
        {
            if (hashCache == null)
            {
                hashCache = new();
                try { foreach (var l in File.ReadLines(HashCacheFile)) if (l.Split('\t') is [var k, var v]) hashCache[k] = v; }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            if (hashCache.TryGetValue(key, out var known)) return known;
        }
        string sha;
        using (var s = File.OpenRead(path)) sha = Hex(SHA256.HashData(s));
        lock (hashLock)
        {
            Hashed++;
            foreach (var old in hashCache!.Keys.Where(k => k.StartsWith(fi.FullName + "|")).ToList()) hashCache.Remove(old);
            hashCache[key] = sha;
            try { File.WriteAllLines(HashCacheFile, hashCache.Select(kv => kv.Key + "\t" + kv.Value)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return sha;
    }

    /// F7 (review no. 15): Has hashed every big file (models, hundreds of MB) at each start while an update was pending.
    internal static void HashCacheTest()
    {
        var d = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "dcstc-f7-hash-" + Environment.ProcessId)).FullName;
        try
        {
            var f = Path.Combine(d, "m.onnx");
            File.WriteAllBytes(f, new byte[] { 1, 2, 3 });
            var big = new[] { ("m.onnx", 3L, Hex(SHA256.HashData(new byte[] { 1, 2, 3 }))) };
            var h0 = Hashed;
            bool a = Has(d, big), b = Has(d, big);
            var once = Hashed - h0;
            File.WriteAllBytes(f, new byte[] { 9, 9, 9 }); File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(1));   // same size, changed: hashed again, not the old result
            bool c = Has(d, big);
            if (!a || !b || once != 1 || c || Hashed - h0 != 2)
                throw new Exception($"Update-Hash-Cache: {a} {b} {c}, {once} Mal gehasht, gesamt {Hashed - h0}");
        }
        finally { Directory.Delete(d, true); }
        Console.WriteLine("OK   F7 Update: große Dateien nur einmal gehasht (Cache nach Größe und Änderungszeit), geänderte Datei neu");
    }

    /// What to download: the small zip (app without models and tools) if the release has it with a manifest and every big file is already here, else the full zip.
    /// load fetches the manifest. A current or older release returns null. No usable manifest or small zip: full zip.
    internal static Release? Pick(string json, string root, Func<string, byte[]> load, string? newerThan = null)
    {
        var full = Parse(json);
        if (full == null || Num(full.Version) == null) throw new InvalidDataException("Release is missing its version or full setup.");
        if (newerThan != null && !Newer(full.Version, newerThan)) return null;
        if (Parse(json, SmallZip) is not { } small || Parse(json, Manifest) is not { } m) return full;
        try
        {
            var b = load(m.Url);
            bool ok = b.Length == m.Size && (m.Sha256 == "" || Hex(SHA256.HashData(b)) == m.Sha256);
            return ok && Big(System.Text.Encoding.UTF8.GetString(b), full.Version) is { } big && Has(root, big) ? small : full;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return full; }
    }

    static string LatestJson()
    {
        string Get(string repo) => Http.GetStringAsync($"https://api.github.com/repos/{repo}/releases/latest").GetAwaiter().GetResult();
        try { return Get(Repos[0]); }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound) { return Get(Repos[1]); }
    }

    static Release? Latest(string? newerThan = null) => Pick(LatestJson(), Path.GetDirectoryName(Environment.ProcessPath) ?? "", u => Http.GetByteArrayAsync(u).GetAwaiter().GetResult(), newerThan);

    public static (bool Success, Release? Available) Check() => Check(() => Latest(Own));

    static (bool Success, Release? Available) Check(Func<Release?> latest)
    {
        try { return (true, latest()); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or InvalidDataException or FormatException) { return (false, null); }
    }

    static string Dir => Path.Combine(Path.GetTempPath(), "DcsTheatreControl-Update");
    /// Remove the setup of the last update (up to 850 MB). At the next start of the app, right after the setup the file is still locked for some seconds.
    public static void Clean()
    {
        try { if (Directory.Exists(Dir)) Directory.Delete(Dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// Load the zip into %TEMP%\DcsTheatreControl-Update (progress 0–1), check size and SHA-256, unpack the setup; returns its path.
    public static string Download(Release r, Action<double> progress)
    {
        var dir = Dir;
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        string name = Path.GetFileName(new Uri(r.Url).LocalPath), exe = Path.GetFileNameWithoutExtension(name) + "-Setup.exe";
        string zip = Path.Combine(dir, name), setup = Path.Combine(dir, exe);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long got = 0;
        using (var resp = Http.GetAsync(r.Url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult())   // timeout counts up to the headers only, the body may take minutes
        {
            resp.EnsureSuccessStatusCode();
            using var src = resp.Content.ReadAsStream();
            using var dst = File.Create(zip);
            var buf = new byte[1 << 20];
            for (int n; (n = src.Read(buf, 0, buf.Length)) > 0;)
            {
                dst.Write(buf, 0, n); sha.AppendData(buf, 0, n);
                got += n;
                progress(r.Size > 0 ? Math.Min(1, (double)got / r.Size) : 0);
            }
        }
        if (got != r.Size) throw new IOException($"size {got} instead of {r.Size}");
        if (r.Sha256 != "" && Hex(sha.GetHashAndReset()) != r.Sha256) throw new IOException("checksum does not match");
        using (var z = ZipFile.OpenRead(zip)) (z.GetEntry(exe) ?? throw new IOException(exe + " not in the zip")).ExtractToFile(setup, true);
        File.Delete(zip);
        return setup;
    }

    /// The setup leaves a copy of the exe under the old name (DcsAtc.exe) for a while: a process running from it restarts as the new exe when that exists.
    internal static string RestartExe(string processPath, Func<string, bool> exists)
    {
        var dir = Path.GetDirectoryName(processPath) ?? "";
        var renamed = Path.Combine(dir, "DcsTheatreControl.exe");
        return Path.GetFileName(processPath).Equals("DcsAtc.exe", StringComparison.OrdinalIgnoreCase) && exists(renamed) ? renamed : processPath;
    }

    /// Close the running app, run the setup (progress window, no questions), then the settings window again. The caller exits right after (its exe is replaced).
    public static void Install(string setup)
    {
        foreach (var p in new[] { "DcsTheatreControl", "DcsAtc" }.SelectMany(Process.GetProcessesByName).Where(p => p.Id != Environment.ProcessId))
            try { p.Kill(); p.WaitForExit(5000); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"start \"\" /wait \"{setup}\" /SILENT /SUPPRESSMSGBOXES /NORESTART /LOG & start \"\" \"{RestartExe(Environment.ProcessPath!, File.Exists)}\" --settings\"") { CreateNoWindow = true, UseShellExecute = false }); // /LOG: setup log in %TEMP% shows selected tasks and created icons (issue #35, LtJaeger: desktop icon gone after update, not reproduced)
    }

    /// --updatetest: the real thing against GitHub without installing (latest release, whatever its version: small or full zip, download, size, checksum, unpack).
    public static int NetTest()
    {
        var r = Latest() ?? throw new Exception("no zip in the latest release");
        Console.WriteLine($"{r.Version} {Path.GetFileName(r.Url)} {r.Size} sha256 {r.Sha256}, newer than {Own}: {Newer(r.Version, Own)}");
        int last = -1;
        var setup = Download(r, p => { if ((int)(p * 10) is var d && d != last) Console.WriteLine($"{(last = d) * 10} %"); });
        Console.WriteLine($"OK   {setup} {new FileInfo(setup).Length}");
        return 0;
    }

    public static void Test()
    {
        const string json = """
            {"tag_name":"v0.22.1-alpha","assets":[
              {"name":"DCS-Theatre-Control.zip","size":5,"browser_download_url":"https://example.com/DCS-Theatre-Control.zip"},
              {"name":"DCS-Theatre-Control.zip","size":853048292,"digest":"sha256:00AB","browser_download_url":"https://github.com/Iceman1991/DCS-ATC-Release/releases/download/v0.22.1-alpha/DCS-Theatre-Control.zip"}]}
            """;
        var r = Parse(json);
        bool ok = r == new Release("0.22.1-alpha", "https://github.com/Iceman1991/DCS-ATC-Release/releases/download/v0.22.1-alpha/DCS-Theatre-Control.zip", 853048292, "00ab")
                  && Parse("""{"tag_name":"v9.0.0","assets":[{"name":"DCS-Theatre-Control.zip","size":5,"browser_download_url":"https://example.com/DCS-Theatre-Control.zip"}]}""") == null
                  && Newer("v0.22.1-alpha", "0.22.0-alpha") && Newer("0.23.0", "0.22.9-alpha") && Newer("v1.0.0", "0.99.99")
                  && Newer("v1.0.0", "0.99.8-beta") && Newer("v1.0.1", "1.0.0") && Newer("v1.10.0", "1.9.3") && !Newer("v1.0.0", "1.0.0") && !Newer("v0.99.8-beta", "1.0.0")   // beta -> full release, no suffix any more
                  && !Newer("v0.22.0-alpha", "0.22.0-alpha") && !Newer("v0.21.3-alpha", "0.22.0-alpha") && !Newer("latest", "0.22.0-alpha") && Num(Own) != null;
        if (!ok) throw new Exception($"Update: {r} eigene Version {Own}");

        // Renamed product: assets and repo under either name, the new name first
        const string oldRepo = "https://github.com/Iceman1991/DCS-ATC-Release/releases/download/v1.0.0/", newRepo = "https://github.com/Iceman1991/DCS-Theatre-Control-Release/releases/download/v1.0.0/";
        string One(string url, params string[] names) => """{"tag_name":"v1.0.0","assets":[""" + string.Join(",", names.Select(n => $$"""{"name":"{{n}}","size":{{n.Length}},"browser_download_url":"{{url}}{{n}}"}""")) + "]}";
        if (Parse(One(newRepo, "DCS-Theatre-Control.zip"))?.Url != newRepo + "DCS-Theatre-Control.zip"                    // new repo accepted
            || Parse(One(oldRepo, "DCS-ATC.zip"))?.Url != oldRepo + "DCS-ATC.zip"                                           // old repo, old asset name only
            || Parse(One(oldRepo, "DCS-ATC.zip", "DCS-Theatre-Control.zip"))?.Url != oldRepo + "DCS-Theatre-Control.zip"      // both: the new name wins whatever the order
            || Parse(One(newRepo, "DCS-Theatre-Control-Update.zip", "DCS-ATC-Update.zip"), SmallZip)?.Url != newRepo + "DCS-Theatre-Control-Update.zip"
            || Parse(One(newRepo, "DCS-ATC-Update.zip"), SmallZip)?.Url != newRepo + "DCS-ATC-Update.zip"
            || Parse(One("https://example.com/Iceman1991/DCS-ATC-Release/releases/download/v1.0.0/", "DCS-ATC.zip")) != null || Parse(One("https://github.com/Other/DCS-Theatre-Control-Release/releases/download/v1.0.0/", "DCS-Theatre-Control.zip")) != null)
            throw new Exception("Update: Release-Repo und Asset-Namen alt/neu");
        if (RestartExe(@"C:\a\DcsAtc.exe", _ => true) != @"C:\a\DcsTheatreControl.exe" || RestartExe(@"C:\a\DcsAtc.exe", _ => false) != @"C:\a\DcsAtc.exe"
            || RestartExe(@"C:\a\DcsTheatreControl.exe", _ => true) != @"C:\a\DcsTheatreControl.exe")
            throw new Exception("Update: Neustart-Pfad");

        // small or full: a temp folder plays the app folder, the manifest lists one big file
        const string rel = "https://github.com/Iceman1991/DCS-ATC-Release/releases/download/v0.23.0-alpha/";
        var root = Path.Combine(Path.GetTempPath(), "DcsTheatreControl-UpdateTest");
        Directory.CreateDirectory(Path.Combine(root, "models"));
        try
        {
            File.WriteAllText(Path.Combine(root, "models", "a.bin"), "abc");
            const string abc = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";   // SHA-256 of "abc"
            byte[] Man(string version, string sha) => System.Text.Encoding.UTF8.GetBytes($$"""{"version":"{{version}}","files":[{"path":"models/a.bin","size":3,"sha256":"{{sha}}"}]}""");
            string Rel(byte[] man, bool small = true) => $$"""{"tag_name":"v0.23.0-alpha","assets":[{"name":"DCS-Theatre-Control.zip","size":800,"browser_download_url":"{{rel}}DCS-Theatre-Control.zip"},{"name":"manifest.json","size":{{man.Length}},"digest":"sha256:{{Hex(SHA256.HashData(man))}}","browser_download_url":"{{rel}}manifest.json"}"""
                + (small ? $$""",{"name":"DCS-Theatre-Control-Update.zip","size":70,"browser_download_url":"{{rel}}DCS-Theatre-Control-Update.zip"}""" : "") + "]}";
            byte[] good = Man("0.23.0-alpha", abc.ToUpperInvariant());
            byte[] UnexpectedLoad(string url) => throw new Exception("Manifest requested without a newer release: " + url);
            if (Check(() => Pick(Rel(good), root, UnexpectedLoad, "0.23.0-alpha")) is not (true, null) ||
                Check(() => Pick(Rel(good), root, UnexpectedLoad, "0.24.0-alpha")) is not (true, null) ||
                Check(() => Pick(Rel(good), root, _ => good, "0.22.0-alpha")) is not (true, { Size: 70 }) ||
                Check(() => throw new HttpRequestException()) is not (false, null) ||
                Check(() => Pick("{}", root, UnexpectedLoad, "0.23.0-alpha")) is not (false, null))
                throw new Exception("Update: Status und Versionsprüfung vor der Manifestprüfung");
            long Size(byte[] man, bool small = true, byte[]? got = null) => Pick(Rel(man, small), root, _ => got ?? man)!.Size;
            bool pick = Size(good) == 70                                               // all there: small
                        && Size(good, small: false) == 800                             // release without the small zip
                        && Size(Man("0.23.0-alpha", new string('0', 64))) == 800       // file differs
                        && Size(Man("0.22.0-alpha", abc)) == 800                       // manifest of another version
                        && Size(good, got: Man("0.23.0-alpha", abc)) == 800            // not the manifest of the release (checksum)
                        && Pick(Rel(good), root, _ => throw new HttpRequestException()) is { Size: 800 }
                        && Pick(Rel(good), Path.Combine(root, "x"), _ => good) is { Size: 800 }   // file missing
                        && Big("﻿{\"version\":\"1\",\"files\":[]}", "1") == null && Big("{}", "1") == null;
            if (!pick) throw new Exception("Update: Auswahl kleines/volles Zip");
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine("OK   Update: neuere Version erkannt, Zip nur aus dem Release-Repo, Prüfsumme gelesen, kleines Zip nur mit Manifest und vorhandenen Modellen");
    }
}
