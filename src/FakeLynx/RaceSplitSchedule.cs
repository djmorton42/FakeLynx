namespace FakeLynx;

public readonly record struct RaceSplitDefinition(int Index, string Label, bool IsHalfLap);

public static class RaceSplitSchedule
{
    public static int GetSplitCount(double laps)
    {
        if (laps <= 0)
        {
            return 0;
        }

        var hasHalfLap = laps % 1 != 0;
        return hasHalfLap ? (int)(laps + 0.5) : (int)laps;
    }

    public static IReadOnlyList<RaceSplitDefinition> GetSplits(double laps)
    {
        var count = GetSplitCount(laps);
        if (count == 0)
        {
            return [];
        }

        var hasHalfLap = laps % 1 != 0;
        var splits = new List<RaceSplitDefinition>(count);

        for (var i = 0; i < count; i++)
        {
            var isHalfLap = hasHalfLap && i == 0;
            var label = isHalfLap
                ? "Half lap"
                : hasHalfLap
                    ? $"Lap {i}"
                    : $"Lap {i + 1}";

            splits.Add(new RaceSplitDefinition(i, label, isHalfLap));
        }

        return splits;
    }
}