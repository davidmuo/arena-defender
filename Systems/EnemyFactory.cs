using System;
using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.Enemies;

namespace ArenaDefender.Systems;

/// <summary>Creates enemies of a requested type. Abstraction depended upon by the spawner (DIP).</summary>
public interface IEnemyFactory
{
    Enemy Create(EnemyType type, Vector2 position, float healthScale);
}

/// <summary>
/// Registry-based enemy factory. Each enemy type maps to a creation delegate, so
/// supporting a new enemy is a matter of adding a subclass and one registry entry —
/// no existing code changes (Open/Closed Principle).
/// </summary>
public sealed class EnemyFactory : IEnemyFactory
{
    private readonly Dictionary<EnemyType, Func<Vector2, float, Enemy>> _creators;

    public EnemyFactory(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _creators = new Dictionary<EnemyType, Func<Vector2, float, Enemy>>
        {
            [EnemyType.Chaser] = (pos, hp) => new ChaserEnemy(pos, player, hp),
            [EnemyType.Dasher] = (pos, hp) => new DasherEnemy(pos, player, hp),
            [EnemyType.Brute]  = (pos, hp) => new BruteEnemy(pos, player, hp),
            [EnemyType.Turret] = (pos, hp) => new TurretEnemy(pos, player, hp),
        };
    }

    public Enemy Create(EnemyType type, Vector2 position, float healthScale)
    {
        if (!_creators.TryGetValue(type, out Func<Vector2, float, Enemy>? creator))
            throw new ArgumentOutOfRangeException(nameof(type), type,
                "No creator is registered for this enemy type.");
        if (healthScale <= 0f)
            throw new ArgumentOutOfRangeException(nameof(healthScale), healthScale,
                "Health scale must be positive.");
        return creator(position, healthScale);
    }
}
