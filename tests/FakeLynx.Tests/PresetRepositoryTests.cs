using FakeLynx;

namespace FakeLynx.Tests;

public class PresetRepositoryTests
{
    [Fact]
    public void ValidatePreset_accepts_bundled_5_racer_configs()
    {
        var repoRoot = FindRepoRoot();
        var presetsDir = Path.Combine(repoRoot, "presets");
        Assert.True(Directory.Exists(presetsDir));

        foreach (var file in Directory.GetFiles(presetsDir, "*.json"))
        {
            var name = Path.GetFileNameWithoutExtension(file)!;
            var json = File.ReadAllText(file);
            var preset = System.Text.Json.JsonSerializer.Deserialize<RacePreset>(
                json,
                new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase })!;
            preset.Name = name;
            RaceConfigurationValidator.ValidatePreset(preset);
        }
    }

    private static string FindRepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir, "FakeLynx.sln")))
            {
                return dir;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException("Could not locate repository root");
    }
}