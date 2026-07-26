using System;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities.Enemies;

namespace ArenaDefender.Systems;

/// <summary>
/// Owns the difficulty curve. As survival time grows it (a) shortens the spawn
/// interval, (b) scales enemy health, and (c) shifts the mix of enemy types from
/// easy chasers toward the full roster. All three are simple algebra over the
/// elapsed time, with Lerp used for the smooth spawn-rate ramp.
/// </summary>
public sealed class DifficultyDirector
{
    /// <summary>Seconds survived in the current run; the input to every difficulty curve.</summary>
    public float Elapsed { get; private set; }

    /// <summary>Advances the survival clock.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Update(float deltaTime) => Elapsed += deltaTime;

    /// <summary>Resets the survival clock for a new run.</summary>
    public void Reset() => Elapsed = 0f;

    /// <summary>Seconds between spawns, Lerped from the starting cadence down to the minimum.</summary>
    public float SpawnInterval
    {
        get
        {
            float t = MathUtils.Clamp(Elapsed / GameBalance.DifficultyRampSeconds, 0f, 1f);
            return MathUtils.Lerp(GameBalance.SpawnIntervalStart, GameBalance.SpawnIntervalMin, t);
        }
    }

    /// <summary>Multiplier applied to every enemy's base health: grows linearly with time.</summary>
    public float EnemyHealthScale => 1f + (Elapsed / 60f) * GameBalance.EnemyHealthGrowthPerMinute;

    /// <summary>A 0..1 measure of how far into the difficulty ramp we are (for UI tinting).</summary>
    public float Intensity => MathUtils.Clamp(Elapsed / GameBalance.DifficultyRampSeconds, 0f, 1f);

    /// <summary>
    /// Picks the next enemy type using time-varying weights: chasers dominate early,
    /// dashers/turrets/brutes fade in as the run progresses (weighted random choice).
    /// </summary>
    public EnemyType NextEnemyType(Random rng)
    {
        float t = Elapsed;
        float chaser = 1.0f;
        float dasher = Ramp(t, from: 12f, over: 20f) * 0.9f;
        float turret = Ramp(t, from: 32f, over: 30f) * 0.7f;
        float brute  = Ramp(t, from: 52f, over: 35f) * 0.6f;

        float total = chaser + dasher + turret + brute;
        float roll = (float)rng.NextDouble() * total;

        if ((roll -= chaser) < 0f) return EnemyType.Chaser;
        if ((roll -= dasher) < 0f) return EnemyType.Dasher;
        if ((roll -= turret) < 0f) return EnemyType.Turret;
        return EnemyType.Brute;
    }

    /// <summary>Ramps 0→1 starting at <paramref name="from"/> seconds over <paramref name="over"/> seconds.</summary>
    private static float Ramp(float time, float from, float over) =>
        MathUtils.Clamp((time - from) / over, 0f, 1f);
}
