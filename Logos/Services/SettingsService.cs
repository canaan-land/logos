using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Logos;

public sealed class SettingsService(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter<AppTheme>() }
    };

    public static SettingsService CreateDefault()
    {
        const string file = "LOGOS.json";
        var portable = Path.Combine(AppContext.BaseDirectory, file);
        var local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Logos", file);
        if (File.Exists(portable)) return new(portable);
        // Prefer a per-user location for installations under Program Files.
        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
        {
            var root = Environment.GetFolderPath(folder);
            if (root.Length > 0 && portable.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return new(local);
        }
        return new(portable);
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(path)) return new();
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject json)
                throw new JsonException();

            if (json["theme"]?.ToString() is not ("Light" or "Dark" or "System"))
                json.Remove("theme");

            var settings = json.Deserialize<AppSettings>(Options)!;
            var defaults = new AppSettings();
            if (string.IsNullOrWhiteSpace(settings.Font)) settings.Font = defaults.Font;
            if (!Array.Exists(ColorHelper.GetList(), c => c == settings.FontColor)) settings.FontColor = defaults.FontColor;
            if (!Array.Exists(ColorHelper.GetList(), c => c == settings.OutlineColor)) settings.OutlineColor = defaults.OutlineColor;
            if (!Array.Exists(ColorHelper.GetList(), c => c == settings.PenColor)) settings.PenColor = defaults.PenColor;
            settings.PenWidth = Math.Clamp(settings.PenWidth, 2, 50);
            settings.OutlineWidth = Math.Clamp(settings.OutlineWidth, 1, 20);
            settings.Monitor ??= "";
            return settings;
        }
        catch (JsonException)
        {
            // Preserve the original file for recovery before writing defaults.
            try { File.Copy(path, path + ".invalid", true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return new();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public bool TrySave(AppSettings settings)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
