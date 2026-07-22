using ArenaDefender.Config;
using ArenaDefender.Systems;

namespace ArenaDefender.Tests.Systems;

/// <summary>Tests the experience/level progression and its growing XP requirement.</summary>
public class LevelSystemTests
{
    [Fact]
    public void NewSystem_StartsAtLevelOne()
    {
        var levels = new LevelSystem();
        Assert.Equal(1, levels.Level);
        Assert.Equal(0, levels.Xp);
        Assert.Equal(GameBalance.XpBaseToLevel, levels.XpToNext);
    }

    [Fact]
    public void AddXp_ReachingThreshold_LevelsUpAndQueuesChoice()
    {
        var levels = new LevelSystem();
        levels.AddXp(GameBalance.XpBaseToLevel);

        Assert.Equal(2, levels.Level);
        Assert.Equal(1, levels.PendingLevelUps);
        Assert.Equal(0, levels.Xp);
    }

    [Fact]
    public void XpToNext_GrowsWithLevel()
    {
        var levels = new LevelSystem();
        levels.AddXp(GameBalance.XpBaseToLevel);   // now level 2
        Assert.Equal(GameBalance.XpBaseToLevel + GameBalance.XpLevelGrowth, levels.XpToNext);
    }

    [Fact]
    public void AddXp_LargeAmount_RollsThroughMultipleLevels()
    {
        var levels = new LevelSystem();
        levels.AddXp(100);

        // L1->2 (6), 2->3 (10), 3->4 (14), 4->5 (18), 5->6 (22), 6->7 (26) = 96 consumed.
        Assert.Equal(7, levels.Level);
        Assert.Equal(6, levels.PendingLevelUps);
        Assert.Equal(4, levels.Xp);
    }

    [Fact]
    public void ConsumeLevelUp_DecrementsQueueAndNeverGoesNegative()
    {
        var levels = new LevelSystem();
        levels.AddXp(GameBalance.XpBaseToLevel);
        levels.ConsumeLevelUp();
        Assert.Equal(0, levels.PendingLevelUps);
        levels.ConsumeLevelUp();                   // extra consume is a no-op
        Assert.Equal(0, levels.PendingLevelUps);
    }

    [Fact]
    public void Fraction_ReflectsProgressTowardNextLevel()
    {
        var levels = new LevelSystem();
        levels.AddXp(3);                           // 3 of 6
        Approx.Equal(0.5f, levels.Fraction);
    }
}
