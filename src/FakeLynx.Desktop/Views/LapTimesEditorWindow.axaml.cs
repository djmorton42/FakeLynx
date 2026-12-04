using Avalonia.Controls;
using Avalonia.Interactivity;
using FakeLynx.Desktop.ViewModels;

namespace FakeLynx.Desktop.Views;

public partial class LapTimesEditorWindow : Window
{
    public LapTimesEditorWindow()
    {
        InitializeComponent();
    }

    public LapTimesEditorWindow(LapTimesEditorViewModel viewModel) : this()
    {
        DataContext = viewModel;
        Title = viewModel.WindowTitle;
    }

    private void OnOkClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LapTimesEditorViewModel vm)
        {
            vm.Apply();
        }

        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}