using CommunityToolkit.Mvvm.ComponentModel;

namespace FakeLynx.Desktop.ViewModels;

public partial class SplitTimeRowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _label = "Lap 1";

    [ObservableProperty]
    private double _seconds = 10.0;
}