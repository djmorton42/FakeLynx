using CommunityToolkit.Mvvm.ComponentModel;
using FakeLynx;

namespace FakeLynx.Desktop.ViewModels;

public partial class RacerRowViewModel : ViewModelBase
{
    [ObservableProperty]
    private int _lane = 1;

    [ObservableProperty]
    private bool _useExplicitTimes;

    [ObservableProperty]
    private double _averageSplitTime = 12.0;

    [ObservableProperty]
    private string _explicitTimesText = string.Empty;

    public static RacerRowViewModel FromConfiguration(RacerConfiguration config) => new()
    {
        Lane = config.Lane,
        UseExplicitTimes = config.Times is { Count: > 0 },
        AverageSplitTime = config.AverageSplitTime > 0 ? config.AverageSplitTime : 12.0,
        ExplicitTimesText = config.Times != null ? string.Join(", ", config.Times) : string.Empty,
    };

    public RacerConfiguration ToConfiguration()
    {
        if (UseExplicitTimes)
        {
            var times = ParseExplicitTimes(ExplicitTimesText);
            return new RacerConfiguration { Lane = Lane, Times = times };
        }

        return new RacerConfiguration { Lane = Lane, AverageSplitTime = AverageSplitTime };
    }

    private static List<double> ParseExplicitTimes(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException($"Lane requires at least one explicit lap time.");
        }

        var parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var times = new List<double>();
        foreach (var part in parts)
        {
            if (!double.TryParse(part, out var value) || value <= 0)
            {
                throw new InvalidOperationException($"Invalid lap time \"{part}\".");
            }

            times.Add(value);
        }

        return times;
    }
}
