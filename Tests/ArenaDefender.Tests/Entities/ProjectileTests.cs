using ArenaDefender.Core;
using ArenaDefender.Entities;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Tests.Entities;

/// <summary>Tests projectile pierce accounting via <see cref="Projectile.TryStrike"/>.</summary>
public class ProjectileTests
{
    private static Projectile NewShot(int pierce) =>
        new(Vector2.Zero, new Vector2(100, 0), damage: 10f, Faction.Player, Color.White, pierce);

    private static Barrel Target() => new(new Vector2(50, 0));

    [Fact]
    public void TryStrike_SinglePierce_DiesAfterOneHit()
    {
        var shot = NewShot(pierce: 1);
        Assert.True(shot.TryStrike(Target()));
        Assert.False(shot.IsAlive);
    }

    [Fact]
    public void TryStrike_DoublePierce_SurvivesFirstHitDiesOnSecond()
    {
        var shot = NewShot(pierce: 2);
        Assert.True(shot.TryStrike(Target()));
        Assert.True(shot.IsAlive);
        Assert.True(shot.TryStrike(Target()));
        Assert.False(shot.IsAlive);
    }

    [Fact]
    public void TryStrike_SameTargetTwice_DoesNotDoubleCount()
    {
        var shot = NewShot(pierce: 2);
        var target = Target();

        Assert.True(shot.TryStrike(target));    // counts
        Assert.False(shot.TryStrike(target));   // same target, ignored
        Assert.True(shot.IsAlive);              // second pierce charge intact
    }
}
