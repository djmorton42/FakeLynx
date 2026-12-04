using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FakeLynx.Desktop.ViewModels;

public partial class LapTimesEditorViewModel : ViewModelBase
{
    private readonly RacerRowViewModel _racer;

    public LapTimesEditorViewModel(RacerRowViewModel racer, string raceDescription)
    {
        _racer = racer;
        WindowTitle = $"Lane {racer.Lane} — lap times";
        HeaderText = $"Enter split times in seconds for {raceDescription}.";
        Splits = new ObservableCollection<SplitTimeRowViewModel>(
            racer.ExplicitSplits.Select(s => new SplitTimeRowViewModel
            {
                Label = s.Label,
                Seconds = s.Seconds,
            }));
    }

    public string WindowTitle { get; }

    [ObservableProperty]
    private string _headerText = string.Empty;

    public ObservableCollection<SplitTimeRowViewModel> Splits { get; }

    public void Apply()
    {
        _racer.ExplicitSplits.Clear();
        foreach (var split in Splits)
        {
            _racer.ExplicitSplits.Add(new SplitTimeRowViewModel
            {
                Label = split.Label,
                Seconds = split.Seconds,
            });
        }

        _racer.NotifyExplicitSummaryChanged();
    }
}