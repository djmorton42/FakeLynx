using FakeLynx;

namespace FakeLynx.Tests;

public class RaceConfigurationValidatorTests
{
    [Fact]
    public void ValidatePreset_accepts_default_shape()
    {
        var preset = RacePreset.CreateDefault("test");
        RaceConfigurationValidator.ValidatePreset(preset);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(4.5)]
    public void IsValidLapCount_accepts_whole_and_half_laps(double laps)
    {
        Assert.True(RaceConfigurationValidator.IsValidLapCount(laps));
    }

    [Fact]
    public void Validate_rejects_racer_with_no_timing_mode()
    {
        var config = RacePreset.CreateDefault("x").ToRaceConfiguration(new TcpSettings());
        config.Racers[0].AverageSplitTime = 0;
        config.Racers[0].Times = null;

        Assert.Throws<InvalidOperationException>(() => RaceConfigurationValidator.Validate(config));
    }
}
