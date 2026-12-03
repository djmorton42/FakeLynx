namespace FakeLynx;

/// <summary>
/// Race-only preset (connection settings are stored separately).
/// </summary>
public class RacePreset
{
    public string Name { get; set; } = "Untitled";

    public double Laps { get; set; } = 9;

    public DualTransponderSettings DualTransponder { get; set; } = new();

    public List<RacerConfiguration> Racers { get; set; } = new();

    public RaceConfiguration ToRaceConfiguration(TcpSettings tcp) => new()
    {
        Race = new RaceSettings
        {
            Laps = Laps,
            Tcp = tcp,
            DualTransponder = DualTransponder,
        },
        Racers = Racers.Select(r => new RacerConfiguration
        {
            Lane = r.Lane,
            AverageSplitTime = r.AverageSplitTime,
            Times = r.Times?.ToList(),
        }).ToList(),
    };

    public static RacePreset FromRaceConfiguration(string name, RaceConfiguration config) => new()
    {
        Name = name,
        Laps = config.Race.Laps,
        DualTransponder = new DualTransponderSettings
        {
            Enabled = config.Race.DualTransponder.Enabled,
            DelayMilliseconds = config.Race.DualTransponder.DelayMilliseconds,
        },
        Racers = config.Racers.Select(r => new RacerConfiguration
        {
            Lane = r.Lane,
            AverageSplitTime = r.AverageSplitTime,
            Times = r.Times?.ToList(),
        }).ToList(),
    };

    public static RacePreset CreateDefault(string name) => new()
    {
        Name = name,
        Laps = 9,
        DualTransponder = new DualTransponderSettings(),
        Racers =
        [
            new RacerConfiguration { Lane = 1, AverageSplitTime = 12.2 },
            new RacerConfiguration { Lane = 2, AverageSplitTime = 11.8 },
        ],
    };
}

public class AppSettings
{
    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 2002;

    public string? LastPresetName { get; set; }
}
