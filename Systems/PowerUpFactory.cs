using System;
using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.PowerUps;

namespace ArenaDefender.Systems;

/// <summary>Creates power-ups of a requested kind, and can pick a random kind for drops.</summary>
public interface IPowerUpFactory
{
    PowerUp Create(PowerUpKind kind, Vector2 position);
    PowerUpKind RandomKind();
}

/// <summary>
/// Registry-based power-up factory, mirroring <see cref="EnemyFactory"/>. Adding a
/// power-up type is a subclass plus one registry entry (Open/Closed Principle).
/// </summary>
public sealed class PowerUpFactory : IPowerUpFactory
{
    private readonly Dictionary<PowerUpKind, Func<Vector2, PowerUp>> _creators;
    private readonly PowerUpKind[] _kinds;
    private readonly Random _rng;

    public PowerUpFactory(Player player, Random rng)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(rng);
        _rng = rng;
        _creators = new Dictionary<PowerUpKind, Func<Vector2, PowerUp>>
        {
            [PowerUpKind.Health]    = pos => new HealthPowerUp(pos, player),
            [PowerUpKind.Speed]     = pos => new SpeedPowerUp(pos, player),
            [PowerUpKind.RapidFire] = pos => new RapidFirePowerUp(pos, player),
            [PowerUpKind.Damage]    = pos => new DamagePowerUp(pos, player),
            [PowerUpKind.Shield]    = pos => new ShieldPowerUp(pos, player),
        };
        _kinds = new List<PowerUpKind>(_creators.Keys).ToArray();
    }

    public PowerUp Create(PowerUpKind kind, Vector2 position)
    {
        if (!_creators.TryGetValue(kind, out Func<Vector2, PowerUp>? creator))
            throw new ArgumentOutOfRangeException(nameof(kind), kind,
                "No creator is registered for this power-up kind.");
        return creator(position);
    }

    public PowerUpKind RandomKind() => _kinds[_rng.Next(_kinds.Length)];
}
