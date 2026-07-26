using System.Collections.Generic;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities;

/// <summary>Distinguishes who fired a projectile so it only harms the other side.</summary>
public enum Faction
{
    /// <summary>Fired by the player; harms enemies and barrels.</summary>
    Player,

    /// <summary>Fired by an enemy turret; harms only the player.</summary>
    Enemy
}

/// <summary>
/// A travelling shot. Its motion is pure vector algebra: a constant velocity
/// (direction * speed) integrated each frame. Fired by both the player's weapon
/// and by turret enemies, differentiated by <see cref="Faction"/>.
/// </summary>
public sealed class Projectile : GameObject
{
    private float _life;
    private float _spin;
    private readonly Color _color;
    private int _pierceRemaining;
    private HashSet<GameObject>? _struck;   // targets already hit (pierce passes through)

    private string SpriteId => Faction == Faction.Player ? "shuriken" : "energyball";

    /// <summary>Damage this projectile deals on impact, before critical multipliers.</summary>
    public float Damage { get; }

    /// <summary>Who fired this projectile, which decides what it is allowed to hit.</summary>
    public Faction Faction { get; }

    /// <summary>Creates a projectile travelling at a constant velocity.</summary>
    /// <param name="position">Muzzle position where the shot starts.</param>
    /// <param name="velocity">Constant velocity vector (direction × speed).</param>
    /// <param name="damage">Damage dealt on impact.</param>
    /// <param name="faction">Who fired the shot.</param>
    /// <param name="color">Tint used for its glow and trail.</param>
    /// <param name="pierce">How many targets it may hit before expiring; at least 1.</param>
    public Projectile(Vector2 position, Vector2 velocity, float damage, Faction faction, Color color,
                      int pierce = 1)
        : base(position, faction == Faction.Player ? GameBalance.ProjectileRadius : GameBalance.ProjectileRadius + 1.5f)
    {
        Velocity = velocity;
        Damage = damage;
        Faction = faction;
        _color = color;
        _life = GameBalance.ProjectileLifetime;
        _pierceRemaining = System.Math.Max(1, pierce);
    }

    /// <summary>
    /// Registers a hit on <paramref name="target"/>. Returns false if this
    /// projectile already struck that target (it is passing through). Consumes
    /// one pierce charge and kills the projectile when none remain.
    /// </summary>
    public bool TryStrike(GameObject target)
    {
        _struck ??= new HashSet<GameObject>();
        if (!_struck.Add(target)) return false;

        _pierceRemaining--;
        if (_pierceRemaining <= 0) Kill();
        return true;
    }

    /// <inheritdoc />
    public override void Update(float deltaTime)
    {
        // Direction & vectors: position advances along the velocity vector.
        ApplyVelocity(deltaTime);
        _spin += deltaTime * 16f;

        _life -= deltaTime;
        bool offScreen = Position.X < -20 || Position.X > GameBalance.WorldWidth + 20 ||
                         Position.Y < -20 || Position.Y > GameBalance.WorldHeight + 20;
        if (_life <= 0f || offScreen)
            Kill();
    }

    /// <inheritdoc />
    public override void Draw(IRenderer renderer)
    {
        // Faint halo keeps shots readable against the grass.
        renderer.DrawGlow(Position, Radius * 3.4f, _color * 0.35f);

        // Player shuriken spins; enemy energy ball points along its velocity.
        float rotation = Faction == Faction.Player ? _spin : Velocity.Angle;
        renderer.DrawSprite(SpriteId, Position, rotation, Radius * 5.2f, Color.White);
    }
}
