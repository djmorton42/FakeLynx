namespace FakeLynx;

public enum RaceRunState
{
    Idle,
    Running,
    Completed,
}

public class RaceLogEventArgs : EventArgs
{
    public required string Message { get; init; }
}

public class RaceProgressEventArgs : EventArgs
{
    public int FinishedRacers { get; init; }
    public int TotalRacers { get; init; }
}

/// <summary>
/// Runs a single race loop: timer events, packets, and logging.
/// </summary>
public class RaceRunner
{
    private readonly RaceEngine _raceEngine = new();
    private readonly FinishLynxClient _client;

    private RaceTimer? _raceTimer;
    private Race? _currentRace;
    private RaceConfiguration? _config;
    private CancellationTokenSource? _runCts;

    public RaceRunState State { get; private set; } = RaceRunState.Idle;

    public event EventHandler<RaceLogEventArgs>? Log;
    public event EventHandler<RaceProgressEventArgs>? ProgressChanged;
    public event EventHandler? RaceStarted;
    public event EventHandler? RaceStopped;
    public event EventHandler? RaceCompleted;

    public RaceRunner(FinishLynxClient client)
    {
        _client = client;
    }

    public bool CanStart => State == RaceRunState.Idle && _client.IsConnected;

    public async Task StartAsync(RaceConfiguration config, CancellationToken cancellationToken = default)
    {
        if (State == RaceRunState.Running)
        {
            throw new InvalidOperationException("A race is already running");
        }

        if (!_client.IsConnected)
        {
            throw new InvalidOperationException("Connect to FinishLynx before starting a race");
        }

        RaceConfigurationValidator.Validate(config);

        _config = config;
        _raceTimer = new RaceTimer(_raceEngine);
        _raceTimer.LapCompleted += OnLapCompleted;
        _currentRace = _raceEngine.CreateRace(config);
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        State = RaceRunState.Running;
        RaceStarted?.Invoke(this, EventArgs.Empty);

        LogMessage("Race started — Internal Sync mode");
        _raceTimer.StartRace(_currentRace);

        if (_currentRace.HasWholeLaps)
        {
            LogMessage("Sending start line crossing packets…");
            await SendStartLineCrossingsAsync(_runCts.Token);
        }

        try
        {
            await RunLoopAsync(_runCts.Token);
        }
        catch (OperationCanceledException) when (_runCts.IsCancellationRequested)
        {
            LogMessage("Race stopped.");
            ClearRunningState();
            RaceStopped?.Invoke(this, EventArgs.Empty);
            return;
        }
        finally
        {
            if (_raceTimer != null)
            {
                _raceTimer.LapCompleted -= OnLapCompleted;
            }
        }

        if (State == RaceRunState.Running)
        {
            _currentRace.EndTime = DateTime.Now;
            _currentRace.IsFinished = true;
            State = RaceRunState.Completed;
            LogMessage("=== Race finished ===");
            RaceCompleted?.Invoke(this, EventArgs.Empty);
            State = RaceRunState.Idle;
        }
    }

    public void Stop()
    {
        if (State != RaceRunState.Running)
        {
            return;
        }

        _runCts?.Cancel();
    }

    private void ClearRunningState()
    {
        _raceTimer?.StopAndReset();
        _currentRace = null;
        _config = null;
        _raceTimer = null;
        State = RaceRunState.Idle;
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var currentTime = DateTime.Now;
            _raceTimer!.ProcessEvents(currentTime);
            RaiseProgress();

            if (_currentRace!.Racers.All(r => r.IsFinished))
            {
                break;
            }

            await Task.Delay(50, cancellationToken);
        }
    }

    private void OnLapCompleted(object? sender, LapCompletedEventArgs e)
    {
        if (_currentRace == null || _config == null)
        {
            return;
        }

        var lapTime = e.LapTime;
        var racer = e.Racer;
        var elapsedSeconds = (lapTime.Timestamp - _currentRace.StartTime).TotalSeconds;
        var totalElapsedTime = racer.LapTimes.Sum(l => l.TimeInSeconds);
        var lapType = lapTime.IsHalfLap ? "Half-lap" : $"Lap {lapTime.LapNumber}";

        LogMessage(
            $"[+{elapsedSeconds:F1}s] Lane {racer.Lane} — {lapType}: {lapTime.TimeInSeconds:F4}s (Total: {totalElapsedTime:F4}s)");

        _ = SendLapPacketsAsync(lapTime);

        if (_raceEngine.IsRacerFinished(racer, _currentRace))
        {
            racer.IsFinished = true;
            racer.FinishTime = DateTime.Now;
            var finishElapsed = racer.FinishTime.Value - _currentRace.StartTime;
            LogMessage($"[+{finishElapsed.TotalSeconds:F1}s] Lane {racer.Lane} — FINISHED");
            RaiseProgress();
        }
    }

    private async Task SendLapPacketsAsync(LapTime lapTime)
    {
        if (_config == null)
        {
            return;
        }

        try
        {
            await _client.SendSplitTimeAsync(
                lapTime,
                _config.Race.DualTransponder,
                packet => LogMessage($"  → Packet: {packet}"));
        }
        catch (Exception ex)
        {
            LogMessage($"  → Packet error: {ex.Message}");
        }
    }

    private async Task SendStartLineCrossingsAsync(CancellationToken cancellationToken)
    {
        if (_currentRace == null || _config == null)
        {
            return;
        }

        var startTime = _currentRace.StartTime;

        foreach (var racer in _currentRace.Racers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var startLapTime = new LapTime(racer.Lane, 0, 0.0, startTime, false);
            try
            {
                LogMessage($"  → Start crossing — Lane {racer.Lane}");
                await _client.SendSplitTimeAsync(
                    startLapTime,
                    _config.Race.DualTransponder,
                    packet => LogMessage($"  → Packet: {packet}"),
                    cancellationToken);
            }
            catch (Exception ex)
            {
                LogMessage($"  → Start crossing error (Lane {racer.Lane}): {ex.Message}");
            }
        }
    }

    private void RaiseProgress()
    {
        if (_currentRace == null)
        {
            return;
        }

        ProgressChanged?.Invoke(this, new RaceProgressEventArgs
        {
            FinishedRacers = _currentRace.Racers.Count(r => r.IsFinished),
            TotalRacers = _currentRace.Racers.Count,
        });
    }

    private void LogMessage(string message) =>
        Log?.Invoke(this, new RaceLogEventArgs { Message = message });
}
