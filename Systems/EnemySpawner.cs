using System;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities.Enemies;
using ArenaDefender.Game;

namespace ArenaDefender.Systems;

/// <summary>
/// Continuously spawns enemies just outside the screen edges. It depends only on
/// the <see cref="IEnemyFactory"/> and <see cref="DifficultyDirector"/> abstractions
/// (Dependency Inversion); the difficulty curve — not the spawner — decides how
/// often and which type to spawn.
/// </summary>
public sealed class EnemySpawner
{
    private readonly IEnemyFactory _factory;
    private readonly DifficultyDirector _difficulty;
    private readonly Random _rng;
    private float _timer;

    public EnemySpawner(IEnemyFactory factory, DifficultyDirector difficulty, Random rng)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(difficulty);
        ArgumentNullException.ThrowIfNull(rng);
        _factory = factory;
        _difficulty = difficulty;
        _rng = rng;
        _timer = GameBalance.SpawnIntervalStart;
    }

    public void Reset() => _timer = GameBalance.SpawnIntervalStart;

    public void Update(float deltaTime, World world)
    {
        _timer -= deltaTime;
        if (_timer > 0f) return;

        _timer = _difficulty.SpawnInterval;

        EnemyType type = _difficulty.NextEnemyType(_rng);
        Vector2 position = RandomEdgePosition();
        world.AddEnemy(_factory.Create(type, position, _difficulty.EnemyHealthScale));
    }

    /// <summary>Chooses a random point just beyond one of the four screen edges.</summary>
    private Vector2 RandomEdgePosition()
    {
        const float margin = 40f;
        float w = GameBalance.WorldWidth;
        float h = GameBalance.WorldHeight;

        return _rng.Next(4) switch
        {
            0 => new Vector2((float)_rng.NextDouble() * w, -margin),          // top
            1 => new Vector2((float)_rng.NextDouble() * w, h + margin),       // bottom
            2 => new Vector2(-margin, (float)_rng.NextDouble() * h),          // left
            _ => new Vector2(w + margin, (float)_rng.NextDouble() * h),       // right
        };
    }
}
