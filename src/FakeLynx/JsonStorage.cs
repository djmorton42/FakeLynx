using System.Text.Json;
using System.Text.Json.Serialization;

namespace FakeLynx;

public static class AppPaths
{
    public static string AppDataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FakeLynx");

    public static string PresetsDirectory => Path.Combine(AppDataRoot, "Presets");

    public static string SettingsFile => Path.Combine(AppDataRoot, "settings.json");
}

public class PresetRepository
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(AppPaths.PresetsDirectory);
    }

    /// <summary>
    /// Copies bundled preset JSON files into app data when a preset with that name does not exist yet.
    /// </summary>
    public void SeedBundledPresets(string bundledPresetsDirectory)
    {
        EnsureDirectories();
        if (!Directory.Exists(bundledPresetsDirectory))
        {
            return;
        }

        foreach (var sourceFile in Directory.GetFiles(bundledPresetsDirectory, "*.json"))
        {
            var name = Path.GetFileNameWithoutExtension(sourceFile);
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            var destination = GetPresetPath(name);
            if (File.Exists(destination))
            {
                continue;
            }

            var json = File.ReadAllText(sourceFile);
            var preset = JsonSerializer.Deserialize<RacePreset>(json, JsonOptions)
                           ?? throw new InvalidOperationException($"Invalid bundled preset: {sourceFile}");
            preset.Name = name;
            RaceConfigurationValidator.ValidatePreset(preset);
            File.WriteAllText(destination, json);
        }
    }

    public IReadOnlyList<string> ListPresetNames()
    {
        EnsureDirectories();
        return Directory.GetFiles(AppPaths.PresetsDirectory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => !string.IsNullOrEmpty(n))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .ToList();
    }

    public RacePreset Load(string presetName)
    {
        var path = GetPresetPath(presetName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Preset not found: {presetName}");
        }

        var json = File.ReadAllText(path);
        var preset = JsonSerializer.Deserialize<RacePreset>(json, JsonOptions)
                       ?? throw new InvalidOperationException("Preset file is empty or invalid");
        preset.Name = presetName;
        RaceConfigurationValidator.ValidatePreset(preset);
        return preset;
    }

    public void Save(RacePreset preset)
    {
        RaceConfigurationValidator.ValidatePreset(preset);
        EnsureDirectories();
        var path = GetPresetPath(preset.Name);
        var json = JsonSerializer.Serialize(preset, JsonOptions);
        File.WriteAllText(path, json);
    }

    public void Delete(string presetName)
    {
        var path = GetPresetPath(presetName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static string GetPresetPath(string presetName) =>
        Path.Combine(AppPaths.PresetsDirectory, $"{SanitizeFileName(presetName)}.json");

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return name.Trim();
    }

    private static JsonSerializerOptions CreateJsonOptions() => new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}

public class AppSettingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public AppSettings Load()
    {
        Directory.CreateDirectory(AppPaths.AppDataRoot);
        if (!File.Exists(AppPaths.SettingsFile))
        {
            return new AppSettings();
        }

        var json = File.ReadAllText(AppPaths.SettingsFile);
        return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppPaths.AppDataRoot);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(AppPaths.SettingsFile, json);
    }
}
