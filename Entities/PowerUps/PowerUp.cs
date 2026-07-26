using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Identifies the concrete power-up kinds the spawner can drop.</summary>
public enum PowerUpKind
{
    /// <summary>Restores a fixed amount of health.</summary>
    Health,

    /// <summary>Temporarily increases movement speed.</summary>
    Speed,

    /// <summary>Temporarily shortens the interval between shots.</summary>
    RapidFire,

    /// <summary>Temporarily increases projectile damage.</summary>
    Damage,

    /// <summary>Temporarily blocks all incoming damage.</summary>
    Shield
}

/// <summary>
/// Base class for collectible power-ups. Shared behaviour lives here — a limited
/// lifetime, a pulsing draw, and a "magnet" that draws the pickup toward a nearby
/// player. Each concrete power-up overrides only <see cref="Collect"/> and its
/// visual identity, so new power-ups are added without touching existing code
/// (Open/Closed Principle).
/// </summary>
public abstract class PowerUp : GameObject
{
    private readonly Player _player;
    private float _life = GameBalance.PowerUpLifetime;
    private float _pulse;

    /// <summary>Initialises the shared pickup state.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="player">Player used for the magnet pull and for applying the effect.</param>
    protected PowerUp(Vector2 position, Player player)
        : base(position, GameBalance.PowerUpRadius)
    {
        _player = player;
    }

    /// <summary>Which kind of power-up this is, as produced by the factory.</summary>
    public abstract PowerUpKind Kind { get; }

    /// <summary>Colour of this power-up's halo, ring and pickup particles.</summary>
    protected abstract Color IconColor { get; }

    /// <summary>Name of the item sprite that represents this power-up.</summary>
    protected abstract string SpriteId { get; }

    /// <summary>Signature colour used for this power-up's pickup particles.</summary>
    public Color AccentColor => IconColor;

    /// <summary>Applies this power-up's effect to the player. Called on pickup.</summary>
    public abstract void Collect(Player player);

    /// <inheritdoc />
    public override void Update(float deltaTime)
    {
        _pulse += deltaTime * 4f;
        _life -= deltaTime;
        if (_life <= 0f) { Kill(); return; }

        // Magnet: within range, drift toward the player using distance + Lerp.
        float distance = Vector2.Distance(Position, _player.Position);
        if (distance < GameBalance.PowerUpMagnetRange)
        {
            float strength = 1f - distance / GameBalance.PowerUpMagnetRange; // closer => stronger
            Position = Vector2.Lerp(Position, _player.Position, strength * 6f * deltaTime);
        }
    }

    /// <inheritdoc />
    public override void Draw(IRenderer renderer)
    {
        // Fade out over the final second of the pickup's life.
        float alpha = _life < 1f ? MathUtils.Clamp(_life, 0f, 1f) : 1f;
        float pulse = 0.5f + 0.5f * MathF.Sin(_pulse);      // 0..1 breathing
        Vector2 drawPos = Position + new Vector2(0f, MathF.Sin(_pulse * 0.8f) * 3f); // gentle bob
        float ring = Radius + 4f + pulse * 3f;

        // Ground shadow, a coloured halo and a soft ring make the item pop, then
        // the pixel item sprite itself.
        renderer.FillEllipse(Position + new Vector2(0f, Radius * 0.8f),
            new Vector2(Radius * 0.9f, Radius * 0.35f), ColorUtils.WithAlpha(new Color(0, 0, 0), 0.3f * alpha));
        renderer.DrawGlow(drawPos, Radius * 3.0f, ColorUtils.WithAlpha(IconColor, (0.35f + 0.25f * pulse) * alpha));
        renderer.DrawCircleOutline(drawPos, ring, 2.5f, ColorUtils.WithAlpha(IconColor, 0.6f * alpha));
        renderer.DrawSprite(SpriteId, drawPos, 0f, Radius * 2.2f, ColorUtils.WithAlpha(Color.White, alpha));
    }
}
