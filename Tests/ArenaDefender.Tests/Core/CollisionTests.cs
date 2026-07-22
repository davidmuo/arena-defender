using ArenaDefender.Core;

namespace ArenaDefender.Tests.Core;

/// <summary>Tests the circle-based collision helpers used across every gameplay interaction.</summary>
public class CollisionTests
{
    [Fact]
    public void Overlaps_TrueWhenCirclesIntersect()
    {
        var a = new Body(new Vector2(0, 0), 10f);
        var b = new Body(new Vector2(15, 0), 10f);   // centres 15 apart, radii sum 20
        Assert.True(Collision.Overlaps(a, b));
    }

    [Fact]
    public void Overlaps_FalseWhenCirclesAreApart()
    {
        var a = new Body(new Vector2(0, 0), 10f);
        var b = new Body(new Vector2(30, 0), 10f);   // 30 apart, radii sum 20
        Assert.False(Collision.Overlaps(a, b));
    }

    [Fact]
    public void Overlaps_TouchingEdgesCountsAsOverlap()
    {
        var a = new Body(new Vector2(0, 0), 10f);
        var b = new Body(new Vector2(20, 0), 10f);   // exactly touching
        Assert.True(Collision.Overlaps(a, b));
    }

    [Theory]
    [InlineData(40, 0, 50, true)]
    [InlineData(60, 0, 50, false)]
    public void WithinRange_TestsPointDistance(float px, float py, float range, bool expected) =>
        Assert.Equal(expected, Collision.WithinRange(new Vector2(px, py), Vector2.Zero, range));
}
