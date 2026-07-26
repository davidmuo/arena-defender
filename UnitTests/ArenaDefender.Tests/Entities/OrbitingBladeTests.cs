using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;

namespace ArenaDefender.Tests.Entities;

/// <summary>
/// Verifies the ultimate's orbiting blades: the orbit geometry, the per-target hit
/// cooldown that stops one sweep dealing damage every frame, and their expiry.
/// </summary>
public class OrbitingBladeTests
{
    private static Player NewPlayer() => new(new Vector2(400, 300));

    private static OrbitingBlade NewBlade(Player player, float angle = 0f) =>
        new(player, angle, damage: 30f, duration: GameBalance.UltimateDuration);

    [Fact]
    public void Blade_SettlesOntoTheOrbitRadiusAroundThePlayer()
    {
        var player = NewPlayer();
        var blade = NewBlade(player);

        // The blade sweeps out from the player, so run it past the fade-in.
        for (int i = 0; i < 60; i++) blade.Update(1f / 60f);

        float distance = Vector2.Distance(blade.Position, player.Position);
        Approx.Equal(GameBalance.UltimateOrbitRadius, distance, 1f);
    }

    [Fact]
    public void Blades_AtDifferentStartAngles_SitAtDifferentPointsOnTheOrbit()
    {
        var player = NewPlayer();
        var first = NewBlade(player, 0f);
        var second = NewBlade(player, MathF.PI);      // opposite side of the ring

        for (int i = 0; i < 60; i++)
        {
            first.Update(1f / 60f);
            second.Update(1f / 60f);
        }

        // Opposite blades stay a full diameter apart as the ring turns.
        Approx.Equal(GameBalance.UltimateOrbitRadius * 2f,
            Vector2.Distance(first.Position, second.Position), 2f);
    }

    [Fact]
    public void TryStrike_SameTargetTwiceImmediately_OnlyCountsOnce()
    {
        var player = NewPlayer();
        var blade = NewBlade(player);
        var target = new Barrel(new Vector2(500, 300));

        Assert.True(blade.TryStrike(target));
        Assert.False(blade.TryStrike(target));   // still on cooldown for this target
    }

    [Fact]
    public void TryStrike_AfterCooldownElapses_CanHitTheSameTargetAgain()
    {
        var player = NewPlayer();
        var blade = NewBlade(player);
        var target = new Barrel(new Vector2(500, 300));

        Assert.True(blade.TryStrike(target));
        blade.Update(GameBalance.UltimateBladeHitInterval + 0.01f);
        Assert.True(blade.TryStrike(target));
    }

    [Fact]
    public void TryStrike_DifferentTargets_AreTrackedIndependently()
    {
        var player = NewPlayer();
        var blade = NewBlade(player);
        var first = new Barrel(new Vector2(500, 300));
        var second = new Barrel(new Vector2(520, 300));

        Assert.True(blade.TryStrike(first));
        Assert.True(blade.TryStrike(second));    // a separate target is not on cooldown
    }

    [Fact]
    public void Blade_DiesWhenItsDurationRunsOut()
    {
        var player = NewPlayer();
        var blade = new OrbitingBlade(player, 0f, damage: 30f, duration: 0.5f);

        blade.Update(0.3f);
        Assert.True(blade.IsAlive);

        blade.Update(0.3f);
        Assert.False(blade.IsAlive);
    }
}
