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

    /// <summary>Total points earned in the current run.</summary>
    public int Score { get; private set; }
    /// <summary>Number of enemies destroyed in the current run, shown on the HUD and game-over screen.</summary>
    public int EnemiesDefeated { get; private set; }

    /// <summary>Awards an enemy's point value and counts the kill.</summary>
    public void RegisterKill(int scoreValue)
    {
        Score += scoreValue;
        EnemiesDefeated++;
    }

    /// <summary>Awards the fixed bonus for collecting a power-up.</summary>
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

    /// <summary>Clears the score, kill count and fractional survival time for a new run.</summary>
    public void Reset()
    {
        Score = 0;
        EnemiesDefeated = 0;
        _survivalAccumulator = 0f;
    }
}
