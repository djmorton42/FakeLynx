namespace FakeLynx;

public static class RaceConfigurationValidator
{
    public static void Validate(RaceConfiguration config)
    {
        if (config.Race == null)
        {
            throw new InvalidOperationException("Race configuration is missing");
        }

        if (!IsValidLapCount(config.Race.Laps))
        {
            throw new InvalidOperationException(
                $"Invalid lap count: {config.Race.Laps}. Must either be a whole number or end with .5 (4, 4.5, 9, 13.5, etc.)");
        }

        if (config.Racers == null || config.Racers.Count == 0)
        {
            throw new InvalidOperationException("No racers configured");
        }

        if (config.Racers.Count > 10)
        {
            throw new InvalidOperationException($"Too many racers: {config.Racers.Count}. Maximum is 10");
        }

        foreach (var racer in config.Racers)
        {
            if (racer.Lane < 1 || racer.Lane > 10)
            {
                throw new InvalidOperationException($"Invalid lane number: {racer.Lane}. Must be between 1 and 10");
            }

            var hasAverageTime = racer.AverageSplitTime > 0;
            var hasExplicitTimes = racer.Times != null && racer.Times.Count > 0;

            if (!hasAverageTime && !hasExplicitTimes)
            {
                throw new InvalidOperationException(
                    $"Racer in lane {racer.Lane} must have either average split time or explicit lap times");
            }

            if (hasAverageTime && hasExplicitTimes)
            {
                throw new InvalidOperationException(
                    $"Racer in lane {racer.Lane} cannot have both average split time and explicit times");
            }

            if (hasAverageTime && racer.AverageSplitTime <= 0)
            {
                throw new InvalidOperationException(
                    $"Invalid average split time for lane {racer.Lane}: {racer.AverageSplitTime}");
            }

            if (hasExplicitTimes)
            {
                foreach (var time in racer.Times!)
                {
                    if (time <= 0)
                    {
                        throw new InvalidOperationException(
                            $"Invalid explicit time for lane {racer.Lane}: {time}. All times must be positive.");
                    }
                }
            }
        }
    }

    public static void ValidatePreset(RacePreset preset)
    {
        if (string.IsNullOrWhiteSpace(preset.Name))
        {
            throw new InvalidOperationException("Preset name is required");
        }

        var config = preset.ToRaceConfiguration(new TcpSettings());
        RaceConfigurationValidator.Validate(config);
    }

    public static bool IsValidLapCount(double laps)
    {
        return laps > 0 && (laps % 1 == 0 || Math.Abs(laps % 1 - 0.5) < 0.001);
    }
}
