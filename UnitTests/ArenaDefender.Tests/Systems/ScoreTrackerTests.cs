using ArenaDefender.Config;
using ArenaDefender.Systems;

namespace ArenaDefender.Tests.Systems;

/// <summary>Tests the three scoring sources: kills, power-ups and survival time.</summary>
public class ScoreTrackerTests
{
    [Fact]
    public void RegisterKill_AddsScoreAndCountsKill()
    {
        var score = new ScoreTracker();
        score.RegisterKill(100);
        score.RegisterKill(220);

        Assert.Equal(320, score.Score);
        Assert.Equal(2, score.EnemiesDefeated);
    }

    [Fact]
    public void RegisterPowerUp_AwardsPickupPoints()
    {
        var score = new ScoreTracker();
        score.RegisterPowerUp();
        Assert.Equal(GameBalance.PowerUpPickupPoints, score.Score);
    }

    [Fact]
    public void AddSurvivalTime_AwardsPointsPerWholeSecond()
    {
        var score = new ScoreTracker();
        score.AddSurvivalTime(0.5f);
        Assert.Equal(0, score.Score);          // less than a second so far
        score.AddSurvivalTime(0.5f);           // now a full second has elapsed
        Assert.Equal(GameBalance.SurvivalPointsPerSecond, score.Score);
    }

    [Fact]
    public void Reset_ClearsEverything()
    {
        var score = new ScoreTracker();
        score.RegisterKill(500);
        score.AddSurvivalTime(3f);
        score.Reset();

        Assert.Equal(0, score.Score);
        Assert.Equal(0, score.EnemiesDefeated);
    }
}
