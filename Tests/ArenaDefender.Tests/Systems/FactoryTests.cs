using System;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.Enemies;
using ArenaDefender.Entities.PowerUps;
using ArenaDefender.Systems;

namespace ArenaDefender.Tests.Systems;

/// <summary>
/// Tests the enemy and power-up factories, including their input validation
/// (part of the game's defensive error handling).
/// </summary>
public class FactoryTests
{
    private static Player NewPlayer() => new(Vector2.Zero);

    [Fact]
    public void EnemyFactory_NullPlayer_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new EnemyFactory(null!));

    [Theory]
    [InlineData(EnemyType.Chaser)]
    [InlineData(EnemyType.Dasher)]
    [InlineData(EnemyType.Brute)]
    [InlineData(EnemyType.Turret)]
    public void EnemyFactory_CreatesRequestedType(EnemyType type)
    {
        var factory = new EnemyFactory(NewPlayer());
        Enemy enemy = factory.Create(type, Vector2.Zero, 1f);
        Assert.Equal(type, enemy.Type);
    }

    [Fact]
    public void EnemyFactory_ScalesHealthByMultiplier()
    {
        var factory = new EnemyFactory(NewPlayer());
        Enemy single = factory.Create(EnemyType.Chaser, Vector2.Zero, 1f);
        Enemy doubled = factory.Create(EnemyType.Chaser, Vector2.Zero, 2f);
        Approx.Equal(single.MaxHealth * 2f, doubled.MaxHealth);
    }

    [Fact]
    public void EnemyFactory_UnknownType_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new EnemyFactory(NewPlayer()).Create((EnemyType)999, Vector2.Zero, 1f));

    [Fact]
    public void EnemyFactory_NonPositiveHealthScale_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new EnemyFactory(NewPlayer()).Create(EnemyType.Chaser, Vector2.Zero, 0f));

    [Fact]
    public void PowerUpFactory_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new PowerUpFactory(null!, new Random()));
        Assert.Throws<ArgumentNullException>(() => new PowerUpFactory(NewPlayer(), null!));
    }

    [Theory]
    [InlineData(PowerUpKind.Health)]
    [InlineData(PowerUpKind.Shield)]
    [InlineData(PowerUpKind.Damage)]
    public void PowerUpFactory_CreatesRequestedKind(PowerUpKind kind)
    {
        var factory = new PowerUpFactory(NewPlayer(), new Random());
        PowerUp powerUp = factory.Create(kind, Vector2.Zero);
        Assert.Equal(kind, powerUp.Kind);
    }

    [Fact]
    public void PowerUpFactory_UnknownKind_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new PowerUpFactory(NewPlayer(), new Random()).Create((PowerUpKind)999, Vector2.Zero));
}
