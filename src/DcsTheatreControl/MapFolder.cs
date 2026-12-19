using System.Text.Json;

namespace DcsTheatreControl;

/// #95 (LtJaeger, 2026-12-16): one folder per map next to config.jsonc, "maps\<map>\", with the map's own files:
///   charts*.jsonc, frequencies.jsonc, pronunciation.jsonc, flightplans.jsonc (with "points"), points.jsonc, preplanned.jsonc ("callsigns" only).
/// The map is named as DCS names it (Nevada, Caucasus, Syria, SinaiMap) or as its folder in Mods\terrains (Sinai). Every file is optional; the shared
/// files next to config.jsonc keep working, and an entry in the map folder wins over the shared entry of the same name.
static class MapFolder
{
    static (string Root, string Map, string? Dir, DateTime MapsAt) cache = ("", "", null, DateTime.MinValue);

    /// Folder of the running map, null = none (no map yet, or no folder for it).
    internal static string? Dir() => Dir(Program.Root, Airfield.Theatre);

    internal static string? Dir(string root, string map)
    {
        if (map == "") return null;
        var maps = Path.Combine(root, "maps");
        var mapsAt = Directory.Exists(maps) ? Directory.GetLastWriteTimeUtc(maps) : DateTime.MinValue;   // a folder added or renamed while running
        if (cache.Root == root && cache.Map == map && cache.MapsAt == mapsAt && (cache.Dir == null || Directory.Exists(cache.Dir))) return cache.Dir;
        string? dir = null;
        if (Directory.Exists(maps))
        {
            var names = new List<string> { map };
            try { if (Program.DcsDir() is { Length: > 0 } dcs) names.Add(Path.GetFileName(Airfield.TerrainDir(dcs, map))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
            dir = Directory.GetDirectories(maps).FirstOrDefault(d => names.Contains(Path.GetFileName(d), StringComparer.OrdinalIgnoreCase));
        }
        cache = (root, map, dir, mapsAt);
        return dir;
    }

    /// File of the running map's folder, null = no folder (the file itself need not exist).
    internal static string? File(string name) => Dir() is { } d ? Path.Combine(d, name) : null;

    /// Last write time of a map-folder file, MinValue = none (for the live reload next to the shared file).
    internal static DateTime Stamp(string name) => File(name) is { } f && System.IO.File.Exists(f) ? System.IO.File.GetLastWriteTimeUtc(f) : DateTime.MinValue;

    // ------------------------------------------------------------ pronunciation.jsonc: { "Ramstein": "Rahm-shtine" } for this map, over config "Pronunciation"
    static (string? Path, DateTime At) pronAt = (null, DateTime.MinValue);
    static Dictionary<string, string> pron = new(StringComparer.OrdinalIgnoreCase);

    /// Respellings of the running map (re-read when the file changes); empty without a file. A faulty file: message once, no entries.
    internal static Dictionary<string, string> Pronunciation()
    {
        var f = File("pronunciation.jsonc");
        if (f != null && !System.IO.File.Exists(f) && File("pronounciation.jsonc") is { } typo && System.IO.File.Exists(typo)) f = typo;   // LtJaeger diagnostics 18.12.: common misspelling, read it as well
        var at = f != null && System.IO.File.Exists(f) ? System.IO.File.GetLastWriteTimeUtc(f) : DateTime.MinValue;
        if (f == pronAt.Path && at == pronAt.At) return pron;
        pronAt = (f, at);
        pron = new(StringComparer.OrdinalIgnoreCase);
        if (at == DateTime.MinValue) return pron;
        try
        {
            using var d = JsonDocument.Parse(System.IO.File.ReadAllText(f!), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var root = d.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Pronunciation", out var inner) && inner.ValueKind == JsonValueKind.Object) root = inner;   // also the config's own form
            if (root.ValueKind != JsonValueKind.Object) throw new JsonException("not { \"word\": \"respelling\" }");
            foreach (var p in root.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.String && p.Name.Trim() != "") pron[p.Name.Trim()] = p.Value.GetString()!;
                else Program.Log($"[ATC] {Rel(f!)}: \"{p.Name}\" is not \"word\": \"respelling\", ignored");
            Program.Log($"[ATC] {Rel(f!)}: {pron.Count} respelling(s)");
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            pron = new(StringComparer.OrdinalIgnoreCase);
            Program.Log($"[ATC] {Rel(f!)}: {e.Message.Split('.')[0]}, not used");
        }
        return pron;
    }

    /// "maps\Nevada\frequencies.jsonc" for messages.
    internal static string Rel(string path) => Path.GetRelativePath(Program.Root, path);
}
