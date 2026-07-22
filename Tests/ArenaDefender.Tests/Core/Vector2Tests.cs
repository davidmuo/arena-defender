using System;
using ArenaDefender.Core;

namespace ArenaDefender.Tests.Core;

/// <summary>
/// Tests the core vector mathematics that underpin all movement, aiming and
/// collision in the game: distance, dot product, cross product, interpolation,
/// normalisation and rotation.
/// </summary>
public class Vector2Tests
{
    [Fact]
    public void Distance_UsesPythagoras()
    {
        Approx.Equal(5f, Vector2.Distance(new Vector2(0, 0), new Vector2(3, 4)));
        Approx.Equal(25f, Vector2.DistanceSquared(new Vector2(0, 0), new Vector2(3, 4)));
    }

    [Theory]
    [InlineData(1, 0, 0, 1, 0)]     // perpendicular -> 0
    [InlineData(1, 0, 1, 0, 1)]     // parallel unit -> 1
    [InlineData(1, 2, 3, 4, 11)]    // 1*3 + 2*4
    public void Dot_ComputesInnerProduct(float ax, float ay, float bx, float by, float expected) =>
        Approx.Equal(expected, Vector2.Dot(new Vector2(ax, ay), new Vector2(bx, by)));

    [Theory]
    [InlineData(1, 0, 0, 1, 1)]     // b is to the left  -> positive
    [InlineData(0, 1, 1, 0, -1)]    // b is to the right -> negative
    public void Cross_SignEncodesTurnDirection(float ax, float ay, float bx, float by, float expected) =>
        Approx.Equal(expected, Vector2.Cross(new Vector2(ax, ay), new Vector2(bx, by)));

    [Fact]
    public void Lerp_InterpolatesLinearly()
    {
        Approx.Equal(new Vector2(0, 0), Vector2.Lerp(new Vector2(0, 0), new Vector2(10, 10), 0f));
        Approx.Equal(new Vector2(5, 5), Vector2.Lerp(new Vector2(0, 0), new Vector2(10, 10), 0.5f));
        Approx.Equal(new Vector2(10, 10), Vector2.Lerp(new Vector2(0, 0), new Vector2(10, 10), 1f));
    }

    [Fact]
    public void Normalized_ProducesUnitLength()
    {
        Vector2 n = new Vector2(3, 4).Normalized();
        Approx.Equal(1f, n.Length);
        Approx.Equal(0.6f, n.X);
        Approx.Equal(0.8f, n.Y);
    }

    [Fact]
    public void Normalized_ZeroVector_StaysZeroAndDoesNotDivideByZero() =>
        Approx.Equal(Vector2.Zero, Vector2.Zero.Normalized());

    [Fact]
    public void FromAngle_And_Angle_AreInverse()
    {
        Approx.Equal(new Vector2(1, 0), Vector2.FromAngle(0f));
        Approx.Equal(new Vector2(0, 1), Vector2.FromAngle(MathF.PI / 2f));
        Approx.Equal(MathF.PI / 2f, new Vector2(0, 1).Angle);
    }

    [Fact]
    public void Rotate_TurnsVectorByAngle() =>
        Approx.Equal(new Vector2(0, 1), new Vector2(1, 0).Rotate(MathF.PI / 2f));

    [Fact]
    public void Operators_AddSubtractScaleDivide()
    {
        Approx.Equal(new Vector2(4, 6), new Vector2(1, 2) + new Vector2(3, 4));
        Approx.Equal(new Vector2(3, 4), new Vector2(5, 5) - new Vector2(2, 1));
        Approx.Equal(new Vector2(4, 6), new Vector2(2, 3) * 2f);
        Approx.Equal(new Vector2(4, 6), 2f * new Vector2(2, 3));
        Approx.Equal(new Vector2(2, 3), new Vector2(4, 6) / 2f);
    }
}
