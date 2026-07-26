using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;

namespace ArenaDefender.Tests.Entities;

/// <summary>Tests player health, lives, invulnerability, buffed stats and firing.</summary>
public class PlayerTests
{
    private static Player NewPlayer() => new(new Vector2(640, 360));

    /// <summary>Advances enough time to clear the post-hit invulnerability window.</summary>
    private static void ClearInvulnerability(Player player) => player.Update(2f);

    [Fact]
    public void NewPlayer_HasFullHealthAndLives()
    {
        var player = NewPlayer();
        Approx.Equal(GameBalance.PlayerMaxHealth, player.Health);
        Assert.Equal(GameBalance.PlayerStartLives, player.Lives);
        Assert.False(player.IsDead);
    }

    [Fact]
    public void TakeDamage_ReducesHealth()
    {
        var player = NewPlayer();
        player.TakeDamage(30f);
        Approx.Equal(GameBalance.PlayerMaxHealth - 30f, player.Health);
    }

    [Fact]
    public void TakeDamage_DuringInvulnerability_IsIgnored()
    {
        var player = NewPlayer();
        player.TakeDamage(10f);                 // grants i-frames
        player.TakeDamage(10f);                 // should be blocked
        Approx.Equal(GameBalance.PlayerMaxHealth - 10f, player.Health);
    }

    [Fact]
    public void Shield_MakesPlayerInvulnerable()
    {
        var player = NewPlayer();
        player.GrantShield();
        Assert.True(player.IsShielded);
        Assert.True(player.IsInvulnerable);

        player.TakeDamage(50f);
        Approx.Equal(GameBalance.PlayerMaxHealth, player.Health);
    }

    [Fact]
    public void LethalDamage_ConsumesLivesThenDies()
    {
        var player = NewPlayer();

        player.TakeDamage(1000f);               // life 3 -> 2, respawns full
        Assert.Equal(2, player.Lives);
        Assert.False(player.IsDead);

        ClearInvulnerability(player);
        player.TakeDamage(1000f);               // life 2 -> 1
        Assert.Equal(1, player.Lives);

        ClearInvulnerability(player);
        player.TakeDamage(1000f);               // life 1 -> 0, dead
        Assert.Equal(0, player.Lives);
        Assert.True(player.IsDead);
    }

    [Fact]
    public void Heal_IsClampedToMaxHealth()
    {
        var player = NewPlayer();
        player.TakeDamage(40f);
        player.Heal(1000f);
        Approx.Equal(GameBalance.PlayerMaxHealth, player.Health);
    }

    [Fact]
    public void IncreaseMaxHealth_RaisesCeilingAndHeals()
    {
        var player = NewPlayer();
        float newMax = GameBalance.PlayerMaxHealth + 20f;
        player.IncreaseMaxHealth(20f);
        Approx.Equal(newMax, player.MaxHealth);
        Approx.Equal(newMax, player.Health);
    }

    [Fact]
    public void EffectiveDamage_CombinesUpgradeAndPowerUp()
    {
        var player = NewPlayer();
        Approx.Equal(GameBalance.BaseProjectileDamage, player.EffectiveDamage);

        player.Stats.DamageMultiplier = 2f;
        Approx.Equal(GameBalance.BaseProjectileDamage * 2f, player.EffectiveDamage);

        player.GrantDamageBoost();
        Approx.Equal(GameBalance.BaseProjectileDamage * 2f * GameBalance.DamageBoostMultiplier,
            player.EffectiveDamage);
    }

    [Fact]
    public void EffectiveSpeed_ScalesWithSpeedUpgrade()
    {
        var player = NewPlayer();
        player.Stats.SpeedMultiplier = 1.5f;
        Approx.Equal(GameBalance.PlayerBaseSpeed * 1.5f, player.EffectiveSpeed);
    }

    [Fact]
    public void TryShoot_FiresAutomatically_ThenRespectsCooldown()
    {
        var player = NewPlayer();
        player.SetInput(new InputState(Vector2.Zero, new Vector2(800, 360),
            ultimatePressed: false, confirmPressed: false, clickPressed: false));

        var first = player.TryShoot();
        Assert.NotNull(first);
        Assert.Equal(player.Stats.MultiShot, first!.Count);

        var second = player.TryShoot();     // cooldown not elapsed
        Assert.Null(second);
    }

    [Fact]
    public void TryShoot_FiresWithoutAnyInputHeld()
    {
        // The weapon is fully automatic: no fire input exists, so a fresh player with a
        // neutral input snapshot must still produce a volley.
        var player = NewPlayer();
        player.SetInput(InputState.Empty);
        Assert.NotNull(player.TryShoot());
    }

    [Fact]
    public void TryShoot_ResumesAfterCooldownElapses()
    {
        var player = NewPlayer();
        player.SetInput(InputState.Empty);
        Assert.NotNull(player.TryShoot());

        // Ticking past the fire interval must re-arm the weapon on its own.
        player.Update(GameBalance.BaseFireInterval + 0.01f);
        Assert.NotNull(player.TryShoot());
    }
}
