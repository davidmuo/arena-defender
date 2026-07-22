using System;

namespace ArenaDefender.Core;

/// <summary>
/// An immutable 2D vector used for every position, velocity and direction in
/// the game. All of the module's core mathematics live here so that the
/// gameplay code can read as clean, intention-revealing expressions.
/// </summary>
public readonly struct Vector2 : IEquatable<Vector2>
{
    public float X { get; }
    public float Y { get; }

    public Vector2(float x, float y)
    {
        X = x;
        Y = y;
    }

    public static Vector2 Zero => new(0f, 0f);

    // ---- Algebra: vector arithmetic operators --------------------------------
    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector2 operator -(Vector2 a) => new(-a.X, -a.Y);
    public static Vector2 operator *(Vector2 a, float s) => new(a.X * s, a.Y * s);
    public static Vector2 operator *(float s, Vector2 a) => new(a.X * s, a.Y * s);
    public static Vector2 operator /(Vector2 a, float s) => new(a.X / s, a.Y / s);

    /// <summary>Euclidean length of the vector: sqrt(x^2 + y^2).</summary>
    public float Length => MathF.Sqrt(X * X + Y * Y);

    /// <summary>Squared length. Cheaper than <see cref="Length"/> for comparisons.</summary>
    public float LengthSquared => X * X + Y * Y;

    /// <summary>
    /// Returns a unit-length vector pointing in the same direction.
    /// A zero vector stays zero to avoid division by zero.
    /// </summary>
    public Vector2 Normalized()
    {
        float len = Length;
        return len > 1e-6f ? new Vector2(X / len, Y / len) : Zero;
    }

    // ---- Distance ------------------------------------------------------------

    /// <summary>Straight-line distance between two points.</summary>
    public static float Distance(Vector2 a, Vector2 b) => (a - b).Length;

    /// <summary>
    /// Squared distance between two points. Used for radius checks
    /// (pickup range, detection radius) without a square-root cost.
    /// </summary>
    public static float DistanceSquared(Vector2 a, Vector2 b) => (a - b).LengthSquared;

    // ---- Dot product ---------------------------------------------------------

    /// <summary>
    /// Dot product: a.X*b.X + a.Y*b.Y. For unit vectors this equals the cosine
    /// of the angle between them, which the game uses for field-of-view cones
    /// and "is the target in front of me?" facing checks.
    /// </summary>
    public static float Dot(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;

    // ---- Cross product (2D scalar form) --------------------------------------

    /// <summary>
    /// 2D cross product: a.X*b.Y - a.Y*b.X. The sign tells us whether b lies to
    /// the left (positive) or right (negative) of a, which drives rotational
    /// steering (which way a turret enemy should rotate to aim at the player).
    /// </summary>
    public static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    // ---- Linear interpolation ------------------------------------------------

    /// <summary>
    /// Linearly interpolates between two vectors. t = 0 returns a, t = 1 returns
    /// b. Used for smooth movement and easing.
    /// </summary>
    public static Vector2 Lerp(Vector2 a, Vector2 b, float t) =>
        new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    // ---- Rotation / angles ---------------------------------------------------

    /// <summary>Angle of the vector in radians, measured from the +X axis.</summary>
    public float Angle => MathF.Atan2(Y, X);

    /// <summary>Builds a unit vector from an angle in radians.</summary>
    public static Vector2 FromAngle(float radians) =>
        new(MathF.Cos(radians), MathF.Sin(radians));

    /// <summary>Rotates the vector by the given angle in radians.</summary>
    public Vector2 Rotate(float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);
        return new Vector2(X * cos - Y * sin, X * sin + Y * cos);
    }

    public bool Equals(Vector2 other) => X.Equals(other.X) && Y.Equals(other.Y);
    public override bool Equals(object? obj) => obj is Vector2 v && Equals(v);
    public override int GetHashCode() => HashCode.Combine(X, Y);
    public override string ToString() => $"({X:0.##}, {Y:0.##})";
}
