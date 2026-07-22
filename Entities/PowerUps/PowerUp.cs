using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Identifies the concrete power-up kinds the spawner can drop.</summary>
public enum PowerUpKind
{
    Health,
    Speed,
    RapidFire,
    Damage,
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

    protected PowerUp(Vector2 position, Player player)
        : base(position, GameBalance.PowerUpRadius)
    {
        _player = player;
    }

    public abstract PowerUpKind Kind { get; }
    protected abstract Color IconColor { get; }
    protected abstract string Glyph { get; }

    /// <summary>Signature colour used for this power-up's pickup particles.</summary>
    public Color AccentColor => IconColor;

    /// <summary>Applies this power-up's effect to the player. Called on pickup.</summary>
    public abstract void Collect(Player player);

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

    public override void Draw(IRenderer renderer)
    {
        // Fade out over the final second of the pickup's life.
        float alpha = _life < 1f ? MathUtils.Clamp(_life, 0f, 1f) : 1f;
        float pulse = 0.5f + 0.5f * MathF.Sin(_pulse);      // 0..1 breathing
        Vector2 drawPos = Position + new Vector2(0f, MathF.Sin(_pulse * 0.8f) * 3f); // gentle bob
        float ring = Radius + 4f + pulse * 3f;

        // Ground shadow + coloured halo make pickups pop against the floor.
        renderer.FillEllipse(Position + new Vector2(0f, Radius * 0.8f),
            new Vector2(Radius * 0.9f, Radius * 0.35f), ColorUtils.WithAlpha(new Color(0, 0, 0), 0.3f * alpha));
        renderer.DrawGlow(drawPos, Radius * 2.8f, ColorUtils.WithAlpha(IconColor, (0.3f + 0.25f * pulse) * alpha));

        renderer.DrawCircleOutline(drawPos, ring, 2.5f, ColorUtils.WithAlpha(IconColor, 0.7f * alpha));
        renderer.FillCircle(drawPos, Radius, ColorUtils.WithAlpha(new Color(20, 25, 35), alpha));
        renderer.FillCircle(drawPos, Radius - 4f, ColorUtils.WithAlpha(IconColor, alpha));
        renderer.DrawTextCentered(Glyph, drawPos - new Vector2(0, 1), ColorUtils.WithAlpha(Color.Black, alpha));
    }
}
