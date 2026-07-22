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

    public XpGem(Vector2 position, Player player, Random rng)
        : base(position, GameBalance.XpGemRadius)
    {
        _player = player;
        // Scatter: a random fling away from the death point, damped by drag.
        float angle = (float)rng.NextDouble() * MathF.Tau;
        Velocity = Vector2.FromAngle(angle) * MathUtils.Lerp(50f, 150f, (float)rng.NextDouble());
        _spin = (float)rng.NextDouble() * MathF.Tau;
    }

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

    public override void Draw(IRenderer renderer)
    {
        float alpha = _life < 2f ? MathUtils.Clamp(_life / 2f, 0f, 1f) : 1f;
        float pulse = 0.75f + 0.25f * MathF.Sin(_spin * 1.7f);

        renderer.DrawGlow(Position, Radius * 2.4f, ColorUtils.WithAlpha(GemColor, 0.35f * alpha * pulse));
        // The gem itself: a spinning diamond (rotated square) with a bright core.
        renderer.FillRotatedRect(Position, new Vector2(Radius * 1.25f, Radius * 1.25f),
            MathF.PI / 4f + _spin * 0.5f, ColorUtils.WithAlpha(GemColor, alpha));
        renderer.FillRotatedRect(Position, new Vector2(Radius * 0.55f, Radius * 0.55f),
            MathF.PI / 4f + _spin * 0.5f, ColorUtils.WithAlpha(Color.White, 0.9f * alpha));
    }
}
