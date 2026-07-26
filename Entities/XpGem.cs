using System;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities;

/// <summary>
/// An experience gem dropped by defeated enemies. It scatters outward on spawn,
/// then homes toward the player once inside the magnet radius — pull strength is
/// interpolated from the distance, so nearer gems accelerate harder. Collecting
/// gems feeds the level system.
/// </summary>
public sealed class XpGem : GameObject
{
    private static readonly Color GemColor = new(140, 235, 120);

    private readonly Player _player;
    private float _life = GameBalance.XpGemLifetime;
    private float _spin;

    /// <summary>Creates a gem that scatters from the drop point before homing to the player.</summary>
    /// <param name="position">Where the enemy died.</param>
    /// <param name="player">Player the gem homes toward inside the magnet radius.</param>
    /// <param name="rng">Random source for the scatter angle, speed and spin.</param>
    public XpGem(Vector2 position, Player player, Random rng)
        : base(position, GameBalance.XpGemRadius)
    {
        _player = player;
        // Scatter: a random fling away from the death point, damped by drag.
        float angle = (float)rng.NextDouble() * MathF.Tau;
        Velocity = Vector2.FromAngle(angle) * MathUtils.Lerp(50f, 150f, (float)rng.NextDouble());
        _spin = (float)rng.NextDouble() * MathF.Tau;
    }

    /// <inheritdoc />
    public override void Update(float deltaTime)
    {
        _spin += deltaTime * 4f;
        _life -= deltaTime;
        if (_life <= 0f) { Kill(); return; }

        float magnetRange = GameBalance.XpMagnetRange * _player.Stats.MagnetMultiplier;
        float distance = Vector2.Distance(Position, _player.Position);

        if (distance < magnetRange)
        {
            // Distance-driven homing: Lerp pull speed from gentle at the edge
            // of the magnet radius to fierce right next to the player.
            float closeness = 1f - distance / magnetRange;
            float pullSpeed = MathUtils.Lerp(70f, 520f, closeness * closeness);
            Vector2 toPlayer = (_player.Position - Position).Normalized();
            Velocity = toPlayer * pullSpeed;
        }
        else
        {
            Velocity *= MathF.Max(0f, 1f - 4f * deltaTime);   // scatter drag
        }

        ApplyVelocity(deltaTime);
    }

    /// <inheritdoc />
    public override void Draw(IRenderer renderer)
    {
        float alpha = _life < 2f ? MathUtils.Clamp(_life / 2f, 0f, 1f) : 1f;
        float pulse = 0.75f + 0.25f * MathF.Sin(_spin * 1.7f);

        // Glow beneath a gently bobbing pixel gem.
        renderer.DrawGlow(Position, Radius * 2.6f, ColorUtils.WithAlpha(GemColor, 0.4f * alpha * pulse));
        float bob = MathF.Sin(_spin * 1.3f) * 2f;
        renderer.DrawSprite("gem", Position + new Vector2(0, bob), 0f, Radius * 2.6f,
            ColorUtils.WithAlpha(Color.White, alpha));
    }
}
