using System;
using System.Linq;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Systems;

namespace ArenaDefender.Tests.Systems;

/// <summary>Tests the level-up upgrade pool: distinct offers and respect for caps.</summary>
public class UpgradePoolTests
{
    private static Player NewPlayer() => new(Vector2.Zero);

    [Fact]
    public void PickThree_ReturnsThreeDistinctUpgrades()
    {
        var pool = new UpgradePool();
        var choices = pool.PickThree(new Random(7), NewPlayer());

        Assert.Equal(3, choices.Length);
        Assert.All(choices, c => Assert.False(string.IsNullOrWhiteSpace(c.Name)));
        Assert.Equal(3, choices.Select(c => c.Name).Distinct().Count());
    }

    [Fact]
    public void PickThree_DoesNotOfferMaxedUpgrades()
    {
        var pool = new UpgradePool();
        var player = NewPlayer();
        player.Stats.MultiShot = GameBalance.MaxMultiShot;   // fully upgraded

        var rng = new Random(3);
        for (int i = 0; i < 60; i++)
        {
            var choices = pool.PickThree(rng, player);
            Assert.DoesNotContain(choices, c => c.Name == "MULTI-SHOT");
        }
    }

    [Fact]
    public void AppliedUpgrade_MutatesPlayerStats()
    {
        var pool = new UpgradePool();
        var player = NewPlayer();
        float before = player.EffectiveDamage;

        // Apply every offered upgrade until damage changes or options exhaust.
        foreach (var choice in pool.PickThree(new Random(1), player))
            choice.Apply(player);

        // At least one stat-affecting change should have occurred.
        bool changed = player.EffectiveDamage != before
                       || player.Stats.MultiShot > 1
                       || player.Stats.Pierce > 1
                       || player.MaxHealth > GameBalance.PlayerMaxHealth
                       || player.Stats.CritChance > 0f
                       || player.Stats.SpeedMultiplier > 1f
                       || player.Stats.MagnetMultiplier > 1f;
        Assert.True(changed, "Applying upgrades should modify the player.");
    }
}
