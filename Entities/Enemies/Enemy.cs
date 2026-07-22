using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.Enemies;

/// <summary>Identifies the concrete enemy kinds the factory can create.</summary>
public enum EnemyType
{
    Chaser,
    Dasher,
    Brute,
    Turret
}

/// <summary>
/// Abstract base for all enemies. It owns the state and behaviour shared by every
/// enemy (health, contact damage, score value, spawn-in animation, damage flash,
/// sprite + shadow rendering) and defines the extension points each subtype
/// overrides to express its own movement/attack style and look. New enemy types
/// are added by subclassing — existing systems stay untouched (Open/Closed).
/// </summary>
public abstract class Enemy : GameObject
{
    protected readonly Player Target;
    protected Color BodyColor;

    private readonly float _fullRadius;
    private float _spawnProgress;   // 0..1, drives the Lerp scale-in
    private float _hitFlash;        // 0..1, drives the damage-flash tint Lerp
    private float _movementAngle;   // last heading, so sprites face their motion
    private float _walkPhase;       // advances with distance travelled → step animation

    public float Health { get; private set; }
    public float MaxHealth { get; }
    public float ContactDamage { get; }
    public int ScoreValue { get; }
    public int XpValue { get; }
    public EnemyType Type { get; }

    /// <summary>Signature colour used for this enemy's particles and effects.</summary>
    public Color AccentColor => BodyColor;

    protected Enemy(EnemyType type, Vector2 position, float radius, Player target,
                    float maxHealth, float contactDamage, int scoreValue, int xpValue, Color color)
        : base(position, radius)
    {
        Type = type;
        Target = target;
        MaxHealth = maxHealth;
        Health = maxHealth;
        ContactDamage = contactDamage;
        ScoreValue = scoreValue;
        XpValue = xpValue;
        BodyColor = color;
        _fullRadius = radius;
        Radius = 0.01f; // grows in via Lerp
    }

    /// <summary>Unit vector pointing from this enemy toward the player.</summary>
    protected Vector2 DirectionToTarget()
    {
        Vector2 d = Target.Position - Position;
        return d.LengthSquared < 1e-4f ? Vector2.Zero : d.Normalized();
    }

    /// <summary>Distance to the player (the "distance" mathematic used by enemy AI).</summary>
    protected float DistanceToTarget() => Vector2.Distance(Position, Target.Position);

    public sealed override void Update(float deltaTime)
    {
        // Lerp: enemies scale up smoothly from a point as they spawn in.
        _spawnProgress = MathUtils.Clamp(_spawnProgress + deltaTime * 4f, 0f, 1f);
        Radius = MathUtils.Lerp(0.01f, _fullRadius, _spawnProgress);

        _hitFlash = MathUtils.Lerp(_hitFlash, 0f, 1f - MathF.Pow(0.002f, deltaTime));

        UpdateBehaviour(deltaTime);
        ApplyVelocity(deltaTime);

        if (Velocity.LengthSquared > 1f)
            _movementAngle = Velocity.Angle;

        // Step frequency scales with speed, so dashers scuttle and brutes lumber.
        _walkPhase += Velocity.Length * deltaTime * 0.05f;
    }

    /// <summary>Subtype-specific steering and attacking. The heart of each enemy's identity.</summary>
    protected abstract void UpdateBehaviour(float deltaTime);

    /// <summary>
    /// Applies damage and reports whether this hit destroyed the enemy so the
    /// caller can award score and roll for a power-up drop.
    /// </summary>
    public bool TakeDamage(float amount)
    {
        Health -= amount;
        _hitFlash = 1f;
        if (Health <= 0f)
        {
            Kill();
            return true;
        }
        return false;
    }

    /// <summary>Ranged enemies queue shots here; the world drains them each frame. Empty by default.</summary>
    public virtual IEnumerable<Projectile> DrainPendingShots() => System.Array.Empty<Projectile>();

    /// <summary>Fraction of health remaining in [0,1], for the health ring.</summary>
    protected float HealthFraction => MathUtils.Clamp(Health / MaxHealth, 0f, 1f);

    // ---- Appearance extension points ----------------------------------------

    /// <summary>Name of the sprite (in the Sprites folder) that draws this enemy.</summary>
    protected abstract string SpriteId { get; }

    /// <summary>Multiplicative tint applied to the sprite (White = natural colours).</summary>
    protected virtual Color SpriteTint => Color.White;

    /// <summary>Sprite height as a multiple of the collision radius.</summary>
    protected virtual float SpriteSizeFactor => 2.8f;

    /// <summary>Angle the sprite should face. Default: direction of travel.</summary>
    protected virtual float VisualAngle => _movementAngle;

    /// <summary>
    /// Shared rendering: drop shadow, the rotated sprite (with a red hit-flash
    /// tint and a small scale pop while flashing), and a health ring once hurt.
    /// </summary>
    public override void Draw(IRenderer renderer)
    {
        // Soft shadow anchors the sprite to the ground.
        renderer.FillEllipse(Position + new Vector2(0f, Radius * 0.55f),
            new Vector2(Radius * 1.05f, Radius * 0.45f), new Color(0, 0, 0, 80));

        DrawUnder(renderer);

        // Lerp: flash tint slides back from red to the natural tint after a hit.
        Color tint = ColorUtils.Lerp(SpriteTint, new Color(255, 70, 70), _hitFlash);
        float size = Radius * SpriteSizeFactor * (1f + 0.25f * _hitFlash);   // hit "pop"

        // Walk animation: rotation wobble + lateral squash driven by the step phase.
        float moving = MathUtils.Clamp(Velocity.Length / 60f, 0f, 1f);
        float wobble = MathF.Sin(_walkPhase) * 0.08f * moving;
        float stretch = 1f + MathF.Sin(_walkPhase * 2f) * 0.07f * moving;
        renderer.DrawSpriteStretched(SpriteId, Position, VisualAngle + wobble, size, stretch, tint);

        DrawDetail(renderer);

        // Thin health ring shown only once the enemy has been damaged.
        if (HealthFraction < 0.999f)
            renderer.DrawCircleOutline(Position, Radius + 6f, 2f,
                ColorUtils.Lerp(new Color(220, 70, 60), new Color(90, 220, 90), HealthFraction));
    }

    /// <summary>Optional decoration drawn beneath the sprite (glows, telegraphs).</summary>
    protected virtual void DrawUnder(IRenderer renderer) { }

    /// <summary>Optional decoration drawn over the sprite.</summary>
    protected virtual void DrawDetail(IRenderer renderer) { }
}
