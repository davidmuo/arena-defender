using ArenaDefender.Config;

namespace ArenaDefender.Systems;

/// <summary>
/// Accumulates the player's score for a run. Points come from three sources
/// (defeating enemies, collecting power-ups, and surviving over time), keeping
/// scoring logic in one place rather than scattered through the entities.
/// </summary>
public sealed class ScoreTracker
{
    private float _survivalAccumulator;

    public int Score { get; private set; }
    public int EnemiesDefeated { get; private set; }

    /// <summary>Awards an enemy's point value and counts the kill.</summary>
    public void RegisterKill(int scoreValue)
    {
        Score += scoreValue;
        EnemiesDefeated++;
    }

    public void RegisterPowerUp() => Score += GameBalance.PowerUpPickupPoints;

    /// <summary>
    /// Converts survival time into points: every whole second adds a fixed amount.
    /// The accumulator carries the fractional remainder between frames.
    /// </summary>
    public void AddSurvivalTime(float deltaTime)
    {
        _survivalAccumulator += deltaTime;
        while (_survivalAccumulator >= 1f)
        {
            _survivalAccumulator -= 1f;
            Score += GameBalance.SurvivalPointsPerSecond;
        }
    }

    public void Reset()
    {
        Score = 0;
        EnemiesDefeated = 0;
        _survivalAccumulator = 0f;
    }
}
