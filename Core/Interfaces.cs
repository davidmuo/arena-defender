using ArenaDefender.Rendering;

namespace ArenaDefender.Core;

/// <summary>
/// Anything that advances its state over time. Keeping this tiny honours the
/// Interface Segregation Principle: objects implement only what they need.
/// </summary>
public interface IUpdatable
{
    /// <summary>Advances this object's state by one frame.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    void Update(float deltaTime);
}

/// <summary>Anything that can draw itself through the renderer abstraction.</summary>
public interface IRenderable
{
    /// <summary>Draws this object.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    void Draw(IRenderer renderer);
}

/// <summary>
/// Anything that participates in circle-based collision. The collision system
/// depends on this abstraction (Dependency Inversion) rather than on concrete
/// entity classes, so new collidable types need no changes to the system.
/// </summary>
public interface ICollidable
{
    /// <summary>Centre of the collision circle in world space.</summary>
    Vector2 Position { get; }

    /// <summary>Radius of the collision circle in pixels.</summary>
    float Radius { get; }

    /// <summary>False once the object is dead and should be ignored and removed.</summary>
    bool IsAlive { get; }
}

/// <summary>
/// Convenience distance/overlap helpers built on <see cref="Vector2"/> so every
/// system tests collisions the same way.
/// </summary>
public static class Collision
{
    /// <summary>
    /// Circle-vs-circle overlap test using squared distance (no square root) —
    /// the core "distance" mathematic used throughout the game.
    /// </summary>
    public static bool Overlaps(ICollidable a, ICollidable b)
    {
        float radii = a.Radius + b.Radius;
        return Vector2.DistanceSquared(a.Position, b.Position) <= radii * radii;
    }

    /// <summary>True when <paramref name="point"/> lies within <paramref name="range"/> of the circle.</summary>
    public static bool WithinRange(Vector2 point, Vector2 center, float range) =>
        Vector2.DistanceSquared(point, center) <= range * range;
}
