using ArenaDefender.Entities;

namespace ArenaDefender.Tests.Entities;

/// <summary>Tests the default (un-upgraded) run modifiers.</summary>
public class PlayerStatsTests
{
    [Fact]
    public void Defaults_AreNeutral()
    {
        var stats = new PlayerStats();
        Approx.Equal(1f, stats.DamageMultiplier);
        Approx.Equal(1f, stats.FireRateMultiplier);
        Approx.Equal(1f, stats.SpeedMultiplier);
        Approx.Equal(1f, stats.MagnetMultiplier);
        Approx.Equal(0f, stats.CritChance);
        Assert.Equal(1, stats.MultiShot);
        Assert.Equal(1, stats.Pierce);
        Approx.Equal(0f, stats.MaxHealthBonus);
    }
}
