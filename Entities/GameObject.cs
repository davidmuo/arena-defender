using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities;

/// <summary>
/// Base class for every moving, drawable, collidable thing in the world:
/// the player, enemies, projectiles and power-ups. It captures the state and
/// behaviour common to all of them (position, velocity, radius, lifetime),
/// letting subclasses focus purely on their distinctive behaviour — an
/// application of the Open/Closed Principle: the game is extended by adding new
/// GameObject subclasses, not by editing existing systems.
/// </summary>
public abstract class GameObject : IUpdatable, IRenderable, ICollidable
{
    /// <summary>World-space centre position, in pixels.</summary>
    public Vector2 Position { get; protected set; }

    /// <summary>Current velocity in pixels per second.</summary>
    public Vector2 Velocity { get; protected set; }

    /// <summary>Collision radius in pixels (all collisions are circle-based).</summary>
    public float Radius { get; protected set; }

    /// <summary>When false the object is removed from the world at end of frame.</summary>
    public bool IsAlive { get; protected set; } = true;

    /// <summary>Initialises the shared position and collision radius.</summary>
    /// <param name="position">Starting world-space position.</param>
    /// <param name="radius">Collision radius in pixels.</param>
    protected GameObject(Vector2 position, float radius)
    {
        Position = position;
        Radius = radius;
    }

    /// <summary>Advances the object by <paramref name="deltaTime"/> seconds.</summary>
    public abstract void Update(float deltaTime);

    /// <summary>Draws the object through the renderer abstraction.</summary>
    public abstract void Draw(IRenderer renderer);

    /// <summary>Marks the object for removal from the world.</summary>
    public virtual void Kill() => IsAlive = false;

    /// <summary>
    /// Integrates velocity into position (basic Euler integration).
    /// Shared movement algebra used by most subclasses.
    /// </summary>
    protected void ApplyVelocity(float deltaTime) => Position += Velocity * deltaTime;
}
