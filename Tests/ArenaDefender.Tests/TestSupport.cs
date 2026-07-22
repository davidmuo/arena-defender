using System;
using ArenaDefender.Core;

namespace ArenaDefender.Tests;

/// <summary>Shared assertions and test doubles for the suite.</summary>
internal static class Approx
{
    public const float Eps = 1e-3f;

    public static void Equal(float expected, float actual, float eps = Eps) =>
        Assert.True(MathF.Abs(expected - actual) <= eps,
            $"Expected {expected} ± {eps}, but got {actual}.");

    public static void Equal(Vector2 expected, Vector2 actual, float eps = Eps)
    {
        Equal(expected.X, actual.X, eps);
        Equal(expected.Y, actual.Y, eps);
    }
}

/// <summary>A minimal <see cref="ICollidable"/> for exercising the collision helpers.</summary>
internal sealed class Body : ICollidable
{
    public Vector2 Position { get; }
    public float Radius { get; }
    public bool IsAlive { get; }

    public Body(Vector2 position, float radius, bool alive = true)
    {
        Position = position;
        Radius = radius;
        IsAlive = alive;
    }
}
