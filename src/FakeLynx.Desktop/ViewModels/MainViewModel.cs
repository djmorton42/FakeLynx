using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FakeLynx;

namespace FakeLynx.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly FinishLynxClient _client = new();
    private readonly RaceRunner _raceRunner;
    private readonly PresetRepository _presetRepository = new();
    private readonly AppSettingsRepository _settingsRepository = new();
    private AppSettings _settings = new();
    private CancellationTokenSource? _raceCts;

    [ObservableProperty]
    private string _host = "localhost";

    [ObservableProperty]
    private int _port = 2002;

    [ObservableProperty]
    private string _connectionStatus = "Disconnected";

    [ObservableProperty]
    private double _laps = 9;

    [ObservableProperty]
    private bool _dualTransponderEnabled = true;

    [ObservableProperty]
    private double _dualTransponderDelayMs = 50;

    [ObservableProperty]
    private string _selectedPresetName = string.Empty;

    [ObservableProperty]
    private string _newPresetName = string.Empty;

    [ObservableProperty]
    private string _raceProgress = "0/0 finished";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private bool _isConnecting;

    [ObservableProperty]
    private bool _isRaceRunning;

    public ObservableCollection<string> PresetNames { get; } = new();
    public ObservableCollection<RacerRowViewModel> Racers { get; } = new();
    public ObservableCollection<string> LogLines { get; } = new();

    public bool CanEditConnection => !IsConnected && !IsConnecting && !IsRaceRunning;
    public bool CanEditRaceSetup => !IsRaceRunning;
    public bool CanConnect => CanEditConnection;
    public bool CanDisconnect => IsConnected && !IsRaceRunning;
    public bool CanStartRace => IsConnected && !IsRaceRunning && !IsConnecting;
    public bool CanStopRace => IsRaceRunning;

    public MainViewModel()
    {
        _raceRunner = new RaceRunner(_client);
        _raceRunner.Log += (_, e) => PostLog(e.Message);
        _raceRunner.ProgressChanged += (_, e) =>
            PostUi(() => RaceProgress = $"{e.FinishedRacers}/{e.TotalRacers} finished");
        _raceRunner.RaceStarted += (_, _) => PostUi(() =>
        {
            IsRaceRunning = true;
            RefreshCommandStates();
        });
        _raceRunner.RaceStopped += (_, _) => PostUi(() =>
        {
            IsRaceRunning = false;
            RefreshCommandStates();
        });
        _raceRunner.RaceCompleted += (_, _) => PostUi(() =>
        {
            IsRaceRunning = false;
            RefreshCommandStates();
        });

        InitializeStorage();
    }

    partial void OnIsConnectedChanged(bool value) => RefreshCommandStates();
    partial void OnIsConnectingChanged(bool value) => RefreshCommandStates();
    partial void OnIsRaceRunningChanged(bool value) => RefreshCommandStates();

    private void InitializeStorage()
    {
        _presetRepository.EnsureDirectories();
        _settings = _settingsRepository.Load();
        Host = _settings.Host;
        Port = _settings.Port;

        RefreshPresetList();

        if (_presetRepository.ListPresetNames().Count == 0)
        {
            var defaultPreset = RacePreset.CreateDefault("default-9-laps");
            _presetRepository.Save(defaultPreset);
            RefreshPresetList();
        }

        var toLoad = _settings.LastPresetName;
        if (string.IsNullOrEmpty(toLoad) || !PresetNames.Contains(toLoad))
        {
            toLoad = PresetNames.FirstOrDefault() ?? string.Empty;
        }

        if (!string.IsNullOrEmpty(toLoad))
        {
            LoadPresetByName(toLoad);
        }

        UpdateConnectionStatusFromClient();
    }

    private void RefreshPresetList()
    {
        PresetNames.Clear();
        foreach (var name in _presetRepository.ListPresetNames())
        {
            PresetNames.Add(name);
        }
    }

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private async Task ConnectAsync()
    {
        IsConnecting = true;
        ConnectionStatus = "Connecting…";
        RefreshCommandStates();

        try
        {
            await _client.ConnectAsync(Host, Port);
            IsConnected = true;
            ConnectionStatus = "Connected";
            PersistConnectionSettings();
            AppendLog($"Connected to {Host}:{Port}");
        }
        catch (Exception ex)
        {
            IsConnected = false;
            ConnectionStatus = "Error";
            StatusMessage = ex.Message;
            AppendLog($"Connection failed: {ex.Message}");
        }
        finally
        {
            IsConnecting = false;
            RefreshCommandStates();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private void Disconnect()
    {
        _client.Disconnect();
        IsConnected = false;
        ConnectionStatus = "Disconnected";
        AppendLog("Disconnected.");
        RefreshCommandStates();
    }

    [RelayCommand(CanExecute = nameof(CanStartRace))]
    private async Task StartRaceAsync()
    {
        try
        {
            var config = BuildRaceConfiguration();
            LogLines.Clear();
            RaceProgress = $"0/{Racers.Count} finished";
            _raceCts = new CancellationTokenSource();
            StatusMessage = string.Empty;
            await _raceRunner.StartAsync(config, _raceCts.Token);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            AppendLog($"Cannot start race: {ex.Message}");
            IsRaceRunning = false;
            RefreshCommandStates();
        }
    }

    [RelayCommand(CanExecute = nameof(CanStopRace))]
    private void StopRace()
    {
        _raceRunner.Stop();
        _raceCts?.Cancel();
    }

    [RelayCommand]
    private void LoadPreset()
    {
        if (string.IsNullOrWhiteSpace(SelectedPresetName))
        {
            return;
        }

        try
        {
            LoadPresetByName(SelectedPresetName);
            StatusMessage = string.Empty;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void SavePreset()
    {
        var name = string.IsNullOrWhiteSpace(NewPresetName) ? SelectedPresetName : NewPresetName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            StatusMessage = "Enter a preset name to save.";
            return;
        }

        try
        {
            var preset = BuildPreset(name);
            _presetRepository.Save(preset);
            RefreshPresetList();
            SelectedPresetName = name;
            NewPresetName = string.Empty;
            _settings.LastPresetName = name;
            _settingsRepository.Save(_settings);
            StatusMessage = $"Saved preset \"{name}\".";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void DeletePreset()
    {
        if (string.IsNullOrWhiteSpace(SelectedPresetName))
        {
            return;
        }

        try
        {
            _presetRepository.Delete(SelectedPresetName);
            RefreshPresetList();
            SelectedPresetName = PresetNames.FirstOrDefault() ?? string.Empty;
            if (!string.IsNullOrEmpty(SelectedPresetName))
            {
                LoadPresetByName(SelectedPresetName);
            }

            StatusMessage = "Preset deleted.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void AddRacer()
    {
        if (Racers.Count >= 10)
        {
            StatusMessage = "Maximum 10 racers.";
            return;
        }

        var nextLane = Racers.Count == 0 ? 1 : Racers.Max(r => r.Lane) + 1;
        if (nextLane > 10)
        {
            nextLane = Enumerable.Range(1, 10).First(l => Racers.All(r => r.Lane != l));
        }

        Racers.Add(new RacerRowViewModel { Lane = nextLane, AverageSplitTime = 12.0 });
    }

    [RelayCommand]
    private void RemoveRacer(RacerRowViewModel? racer)
    {
        if (racer != null && Racers.Count > 1)
        {
            Racers.Remove(racer);
        }
    }

    [RelayCommand]
    private void ClearLog() => LogLines.Clear();

    private void LoadPresetByName(string name)
    {
        var preset = _presetRepository.Load(name);
        SelectedPresetName = name;
        Laps = preset.Laps;
        DualTransponderEnabled = preset.DualTransponder.Enabled;
        DualTransponderDelayMs = preset.DualTransponder.DelayMilliseconds;

        Racers.Clear();
        foreach (var racer in preset.Racers.OrderBy(r => r.Lane))
        {
            Racers.Add(RacerRowViewModel.FromConfiguration(racer));
        }

        _settings.LastPresetName = name;
        _settingsRepository.Save(_settings);
    }

    private RacePreset BuildPreset(string name) => new()
    {
        Name = name,
        Laps = Laps,
        DualTransponder = new DualTransponderSettings
        {
            Enabled = DualTransponderEnabled,
            DelayMilliseconds = DualTransponderDelayMs,
        },
        Racers = Racers.Select(r => r.ToConfiguration()).OrderBy(r => r.Lane).ToList(),
    };

    private RaceConfiguration BuildRaceConfiguration()
    {
        var preset = BuildPreset(SelectedPresetName.Length > 0 ? SelectedPresetName : "unsaved");
        var tcp = new TcpSettings { Host = Host, Port = Port };
        var config = preset.ToRaceConfiguration(tcp);
        RaceConfigurationValidator.Validate(config);
        return config;
    }

    private void PersistConnectionSettings()
    {
        _settings.Host = Host;
        _settings.Port = Port;
        _settingsRepository.Save(_settings);
    }

    private void UpdateConnectionStatusFromClient()
    {
        ConnectionStatus = _client.State switch
        {
            ConnectionState.Connected => "Connected",
            ConnectionState.Connecting => "Connecting…",
            ConnectionState.Error => "Error",
            _ => "Disconnected",
        };
        IsConnected = _client.IsConnected;
    }

    private void RefreshCommandStates()
    {
        OnPropertyChanged(nameof(CanEditConnection));
        OnPropertyChanged(nameof(CanEditRaceSetup));
        OnPropertyChanged(nameof(CanConnect));
        OnPropertyChanged(nameof(CanDisconnect));
        OnPropertyChanged(nameof(CanStartRace));
        OnPropertyChanged(nameof(CanStopRace));
        ConnectCommand.NotifyCanExecuteChanged();
        DisconnectCommand.NotifyCanExecuteChanged();
        StartRaceCommand.NotifyCanExecuteChanged();
        StopRaceCommand.NotifyCanExecuteChanged();
    }

    private void AppendLog(string message)
    {
        PostUi(() =>
        {
            LogLines.Add(message);
        });
    }

    private void PostLog(string message) => AppendLog(message);

    private static void PostUi(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            action();
        }
        else
        {
            Dispatcher.UIThread.Post(action);
        }
    }
}
