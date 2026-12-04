using System.Collections.ObjectModel;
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

    public ObservableCollection<SplitTimeRowViewModel> ExplicitSplits { get; } = new();

    public string ExplicitTimesSummary
    {
        get
        {
            if (!UseExplicitTimes || ExplicitSplits.Count == 0)
            {
                return "Not configured";
            }

            if (ExplicitSplits.Count == 1)
            {
                return $"{ExplicitSplits[0].Label}: {ExplicitSplits[0].Seconds:0.0##}s";
            }

            return $"{ExplicitSplits.Count} splits · {ExplicitSplits[0].Seconds:0.0##}s – {ExplicitSplits[^1].Seconds:0.0##}s";
        }
    }

    public Action<RacerRowViewModel>? ExplicitTimesEnabled { get; set; }

    partial void OnUseExplicitTimesChanged(bool value)
    {
        if (value)
        {
            ExplicitTimesEnabled?.Invoke(this);
        }

        OnPropertyChanged(nameof(ExplicitTimesSummary));
    }

    public void NotifyExplicitSummaryChanged() => OnPropertyChanged(nameof(ExplicitTimesSummary));

    public static RacerRowViewModel FromConfiguration(RacerConfiguration config)
    {
        var vm = new RacerRowViewModel
        {
            Lane = config.Lane,
            UseExplicitTimes = config.Times is { Count: > 0 },
            AverageSplitTime = config.AverageSplitTime > 0 ? config.AverageSplitTime : 12.0,
        };

        if (config.Times != null)
        {
            foreach (var time in config.Times)
            {
                vm.ExplicitSplits.Add(new SplitTimeRowViewModel { Seconds = time });
            }
        }

        return vm;
    }

    public RacerConfiguration ToConfiguration()
    {
        if (UseExplicitTimes)
        {
            if (ExplicitSplits.Count == 0)
            {
                throw new InvalidOperationException($"Lane {Lane} requires explicit lap times.");
            }

            foreach (var split in ExplicitSplits)
            {
                if (split.Seconds <= 0)
                {
                    throw new InvalidOperationException($"Lane {Lane} has an invalid lap time.");
                }
            }

            return new RacerConfiguration
            {
                Lane = Lane,
                Times = ExplicitSplits.Select(s => s.Seconds).ToList(),
            };
        }

        return new RacerConfiguration { Lane = Lane, AverageSplitTime = AverageSplitTime };
    }

    public void SyncExplicitSplits(IReadOnlyList<RaceSplitDefinition> schedule, double fillSeconds)
    {
        while (ExplicitSplits.Count > schedule.Count)
        {
            ExplicitSplits.RemoveAt(ExplicitSplits.Count - 1);
        }

        while (ExplicitSplits.Count < schedule.Count)
        {
            var index = ExplicitSplits.Count;
            var seconds = ExplicitSplits.Count > 0 ? ExplicitSplits[^1].Seconds : fillSeconds;
            ExplicitSplits.Add(new SplitTimeRowViewModel { Seconds = seconds });
        }

        for (var i = 0; i < schedule.Count; i++)
        {
            ExplicitSplits[i].Label = schedule[i].Label;
        }

        NotifyExplicitSummaryChanged();
    }
}