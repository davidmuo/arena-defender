using ArenaDefender.Config;

namespace ArenaDefender.Systems;

/// <summary>
/// Tracks experience and levels for a run. The XP requirement grows linearly with
/// level (algebra: need = base + (level−1) × growth), and level-ups are queued so
/// the controller can interrupt play with an upgrade choice for each one.
/// </summary>
public sealed class LevelSystem
{
    /// <summary>Current level, starting at 1.</summary>
    public int Level { get; private set; } = 1;
    /// <summary>XP accumulated toward the next level.</summary>
    public int Xp { get; private set; }
    /// <summary>Level-ups earned but not yet spent on an upgrade choice.</summary>
    public int PendingLevelUps { get; private set; }

    /// <summary>Gems required to reach the next level.</summary>
    public int XpToNext => GameBalance.XpBaseToLevel + (Level - 1) * GameBalance.XpLevelGrowth;

    /// <summary>Progress toward the next level in [0,1] for the HUD bar.</summary>
    public float Fraction => (float)Xp / XpToNext;

    /// <summary>Adds XP, rolling over thresholds and queueing a level-up per threshold.</summary>
    public void AddXp(int amount)
    {
        Xp += amount;
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            PendingLevelUps++;
        }
    }

    /// <summary>Consumes one queued level-up (called when the upgrade screen opens).</summary>
    public void ConsumeLevelUp()
    {
        if (PendingLevelUps > 0) PendingLevelUps--;
    }
}
