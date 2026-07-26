using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities;

/// <summary>
/// An explosive barrel that spawns around the arena. Shooting it detonates an
/// area blast that damages everything nearby — enemies take heavy damage with
/// linear distance falloff, and a careless player standing close gets clipped
/// too. Drawn procedurally (no sprite needed).
/// </summary>
public sealed class Barrel : GameObject
{
    private float _pulse;

    /// <summary>Damage the barrel can still absorb before it detonates.</summary>
    public float Health { get; private set; } = GameBalance.BarrelHealth;

    /// <summary>Creates an intact barrel at the given position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    public Barrel(Vector2 position) : base(position, GameBalance.BarrelRadius) { }

    /// <summary>Applies damage; returns true when this hit detonates the barrel.</summary>
    public bool TakeDamage(float amount)
    {
        Health -= amount;
        if (Health <= 0f)
        {
            Kill();
            return true;
        }
        return false;
    }

    /// <summary>Advances the warning-glow pulse; barrels do not move.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public override void Update(float deltaTime) => _pulse += deltaTime * 3f;

    /// <summary>
    /// Draws the barrel procedurally: shadow, pulsing warning glow, body, rim,
    /// hazard stripe and cap, plus a flickering rim once it has been damaged.
    /// </summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    public override void Draw(IRenderer renderer)
    {
        float pulse = 0.5f + 0.5f * MathF.Sin(_pulse);

        // Shadow, warning glow, body, rim, hazard stripe, cap.
        renderer.FillEllipse(Position + new Vector2(0f, Radius * 0.6f),
            new Vector2(Radius * 1.05f, Radius * 0.4f), new Color(0, 0, 0, 80));
        renderer.DrawGlow(Position, Radius * 2f, ColorUtils.WithAlpha(new Color(255, 120, 50), 0.14f + 0.10f * pulse));
        renderer.FillCircle(Position, Radius, new Color(155, 60, 45));
        renderer.DrawCircleOutline(Position, Radius, 2.5f, new Color(80, 30, 22));
        renderer.FillRotatedRect(Position, new Vector2(Radius * 2f, Radius * 0.42f), 0.65f,
            new Color(240, 170, 60));
        renderer.FillCircle(Position, Radius * 0.32f, new Color(80, 30, 22));

        // Damage state: rim flickers once the barrel has been hit.
        if (Health < GameBalance.BarrelHealth)
            renderer.DrawCircleOutline(Position, Radius + 4f, 1.5f,
                ColorUtils.WithAlpha(new Color(255, 200, 90), 0.4f + 0.6f * pulse));
    }
}
