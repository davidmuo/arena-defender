using System;
using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.PowerUps;

namespace ArenaDefender.Systems;

/// <summary>Creates power-ups of a requested kind, and can pick a random kind for drops.</summary>
public interface IPowerUpFactory
{
    /// <summary>Creates a power-up of the requested kind.</summary>
    /// <param name="kind">Which power-up to create.</param>
    /// <param name="position">Spawn position in world space.</param>
    /// <returns>The new power-up.</returns>
    PowerUp Create(PowerUpKind kind, Vector2 position);
    /// <summary>Picks a power-up kind at random, used when an enemy rolls a drop.</summary>
    /// <returns>A randomly chosen kind.</returns>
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

    /// <summary>Builds the registry mapping each power-up kind to its creation delegate.</summary>
    /// <param name="player">Player passed to each power-up for its magnet and effect.</param>
    /// <param name="rng">Random source backing <see cref="RandomKind"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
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

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="kind"/> has no registered creator.
    /// </exception>
    public PowerUp Create(PowerUpKind kind, Vector2 position)
    {
        if (!_creators.TryGetValue(kind, out Func<Vector2, PowerUp>? creator))
            throw new ArgumentOutOfRangeException(nameof(kind), kind,
                "No creator is registered for this power-up kind.");
        return creator(position);
    }

    /// <inheritdoc />
    public PowerUpKind RandomKind() => _kinds[_rng.Next(_kinds.Length)];
}
