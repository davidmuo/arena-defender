using System;
using ArenaDefender.Config;
using ArenaDefender.Entities.Enemies;
using ArenaDefender.Systems;

namespace ArenaDefender.Tests.Systems;

/// <summary>Tests that difficulty scales up over time and that the enemy mix shifts correctly.</summary>
public class DifficultyDirectorTests
{
    [Fact]
    public void Update_AccumulatesElapsedTime()
    {
        var difficulty = new DifficultyDirector();
        difficulty.Update(10f);
        Approx.Equal(10f, difficulty.Elapsed);
    }

    [Fact]
    public void SpawnInterval_StartsHighAndShrinksOverTime()
    {
        var difficulty = new DifficultyDirector();
        float atStart = difficulty.SpawnInterval;
        difficulty.Update(75f);
        float later = difficulty.SpawnInterval;

        Approx.Equal(GameBalance.SpawnIntervalStart, atStart);
        Assert.True(later < atStart, "Spawn interval should shrink as difficulty rises.");
    }

    [Fact]
    public void SpawnInterval_NeverDropsBelowMinimum()
    {
        var difficulty = new DifficultyDirector();
        difficulty.Update(100_000f);
        Assert.True(difficulty.SpawnInterval >= GameBalance.SpawnIntervalMin - Approx.Eps);
    }

    [Fact]
    public void EnemyHealthScale_GrowsLinearly()
    {
        var difficulty = new DifficultyDirector();
        Approx.Equal(1f, difficulty.EnemyHealthScale);
        difficulty.Update(60f);   // one minute
        Approx.Equal(1f + GameBalance.EnemyHealthGrowthPerMinute, difficulty.EnemyHealthScale);
    }

    [Fact]
    public void Intensity_IsClampedToOne()
    {
        var difficulty = new DifficultyDirector();
        difficulty.Update(100_000f);
        Approx.Equal(1f, difficulty.Intensity);
    }

    [Fact]
    public void NextEnemyType_EarlyGame_OnlySpawnsChasers()
    {
        var difficulty = new DifficultyDirector();
        var rng = new Random(1234);
        for (int i = 0; i < 50; i++)
            Assert.Equal(EnemyType.Chaser, difficulty.NextEnemyType(rng));
    }

    [Fact]
    public void Reset_ReturnsToStart()
    {
        var difficulty = new DifficultyDirector();
        difficulty.Update(120f);
        difficulty.Reset();
        Approx.Equal(0f, difficulty.Elapsed);
    }
}
