using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.Enemies;

/// <summary>Identifies the concrete enemy kinds the factory can create.</summary>
public enum EnemyType
{
    /// <summary>Standard enemy: balanced speed and health, homes straight at the player.</summary>
    Chaser,

    /// <summary>Fast but weak: winds up and dashes at the player in bursts.</summary>
    Dasher,

    /// <summary>Slow but strong: large, high health and heavy contact damage.</summary>
    Brute,

    /// <summary>Ranged: keeps its distance and fires when the player enters its field-of-view cone.</summary>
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
    /// <summary>The player this enemy steers toward and attacks.</summary>
    protected readonly Player Target;

    /// <summary>Signature colour of this enemy, used for tints, particles and effects.</summary>
    protected Color BodyColor;

    private readonly float _fullRadius;
    private float _spawnProgress;   // 0..1, drives the Lerp scale-in
    private float _hitFlash;        // 0..1, drives the damage-flash tint Lerp
    private float _movementAngle;   // last heading, so sprites face their motion
    private float _walkPhase;       // advances with distance travelled → step animation
    private float _chipFraction = 1f;   // health bar's pale trail, drains behind the real value

    /// <summary>Remaining health; the enemy dies when this reaches zero.</summary>
    public float Health { get; private set; }

    /// <summary>Health this enemy spawned with, after difficulty scaling. Used for its health bar.</summary>
    public float MaxHealth { get; }

    /// <summary>Damage dealt to the player on contact.</summary>
    public float ContactDamage { get; }

    /// <summary>Points awarded to the player for defeating this enemy.</summary>
    public int ScoreValue { get; }

    /// <summary>Number of XP gems dropped when this enemy is defeated.</summary>
    public int XpValue { get; }

    /// <summary>Which concrete kind of enemy this is, as produced by the factory.</summary>
    public EnemyType Type { get; }

    /// <summary>Signature colour used for this enemy's particles and effects.</summary>
    public Color AccentColor => BodyColor;

    /// <summary>
    /// Initialises the shared enemy state. The collision radius starts near zero and
    /// grows to <paramref name="radius"/> through the spawn-in Lerp.
    /// </summary>
    /// <param name="type">Which concrete kind this enemy is.</param>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="radius">Full collision radius once spawned in.</param>
    /// <param name="target">The player to pursue.</param>
    /// <param name="maxHealth">Starting health, already scaled by difficulty.</param>
    /// <param name="contactDamage">Damage dealt to the player on contact.</param>
    /// <param name="scoreValue">Points awarded when defeated.</param>
    /// <param name="xpValue">XP gems dropped when defeated.</param>
    /// <param name="color">Signature colour for tints and particles.</param>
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

    /// <summary>
    /// Advances the enemy by one frame. This template method is sealed so every enemy
    /// shares the same spawn-in Lerp, damage-flash decay, movement integration and walk
    /// cycle; subtypes vary only through <see cref="UpdateBehaviour"/>.
    /// </summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public sealed override void Update(float deltaTime)
    {
        // Lerp: enemies scale up smoothly from a point as they spawn in.
        _spawnProgress = MathUtils.Clamp(_spawnProgress + deltaTime * 4f, 0f, 1f);
        Radius = MathUtils.Lerp(0.01f, _fullRadius, _spawnProgress);

        _hitFlash = MathUtils.Lerp(_hitFlash, 0f, 1f - MathF.Pow(0.002f, deltaTime));

        // Lerp: the health bar's chip trail eases down to the real value after a hit,
        // so a big hit reads as a visible chunk of health being taken off.
        _chipFraction = MathUtils.Lerp(_chipFraction, HealthFraction, 1f - MathF.Pow(0.02f, deltaTime));
        if (_chipFraction < HealthFraction) _chipFraction = HealthFraction;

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
    protected virtual float SpriteSizeFactor => 3.2f;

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

        // Pixel monsters stay upright (never rotated); a vertical squash driven by
        // the step phase gives a lively hop as they move.
        float moving = MathUtils.Clamp(Velocity.Length / 60f, 0f, 1f);
        float stretch = 1f + MathF.Sin(_walkPhase * 2f) * 0.09f * moving;
        renderer.DrawSpriteStretched(SpriteId, Position, 0f, size, stretch, tint);

        DrawDetail(renderer);
        DrawHealthBar(renderer);
    }

    /// <summary>
    /// Draws a small health bar floating above the enemy: a dark well, a pale chip
    /// trail showing damage just taken, and a fill whose colour Lerps green → red as
    /// health drops. Undamaged enemies show a faded bar so a crowd stays readable,
    /// and it fades in with the spawn animation.
    /// </summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    private void DrawHealthBar(IRenderer renderer)
    {
        if (_spawnProgress < 0.4f) return;   // hidden until the enemy has scaled in

        float fraction = HealthFraction;
        bool damaged = fraction < 0.999f;

        // Undamaged bars sit back a little so a screen full of fresh enemies stays calm;
        // the moment one is hit, its bar comes fully forward.
        float alpha = (damaged ? 1f : 0.8f) * MathUtils.Clamp((_spawnProgress - 0.4f) / 0.6f, 0f, 1f);

        float width = MathF.Max(24f, _fullRadius * 1.8f);
        const float height = 5f;
        // Sprites are drawn 3.2 radii tall, so their top edge is 1.6 radii up; the bar
        // sits just above that and therefore reads as attached to the enemy.
        var topLeft = new Vector2(Position.X - width * 0.5f, Position.Y - _fullRadius * 1.6f - height - 5f);
        var size = new Vector2(width, height);

        renderer.FillRectangle(topLeft - new Vector2(1.5f, 1.5f), size + new Vector2(3f, 3f),
            ColorUtils.WithAlpha(new Color(12, 10, 16), 0.85f * alpha));
        renderer.FillRectangle(topLeft, size, ColorUtils.WithAlpha(new Color(52, 46, 58), alpha));

        // Chip trail: the slice between the eased value and the true value.
        if (_chipFraction > fraction)
            renderer.FillRectangle(
                new Vector2(topLeft.X + width * fraction, topLeft.Y),
                new Vector2(width * (_chipFraction - fraction), height),
                ColorUtils.WithAlpha(new Color(250, 210, 140), alpha));

        Color fill = ColorUtils.Lerp(new Color(226, 62, 52), new Color(96, 214, 110), fraction);
        renderer.FillRectangle(topLeft, new Vector2(width * fraction, height),
            ColorUtils.WithAlpha(fill, alpha));

        // Highlight along the top edge of the fill for a little depth.
        if (fraction > 0.02f)
            renderer.FillRectangle(topLeft, new Vector2(width * fraction, height * 0.4f),
                ColorUtils.WithAlpha(Color.White, 0.22f * alpha));
    }

    /// <summary>Optional decoration drawn beneath the sprite (glows, telegraphs).</summary>
    protected virtual void DrawUnder(IRenderer renderer) { }

    /// <summary>Optional decoration drawn over the sprite.</summary>
    protected virtual void DrawDetail(IRenderer renderer) { }
}
