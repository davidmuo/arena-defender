using System.Collections.Generic;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities;

/// <summary>
/// A shuriken that orbits the player while the ultimate is active, damaging any enemy
/// it sweeps through. Several blades share one orbit at evenly spaced angles.
/// </summary>
/// <remarks>
/// Its position is pure trigonometry — the orbit angle advances at a constant angular
/// speed and the blade sits at <c>player + FromAngle(angle) × radius</c>. Because a
/// blade lingers on top of an enemy for several frames, each blade keeps a per-target
/// cooldown so one sweep deals one hit rather than damage every frame.
/// </remarks>
public sealed class OrbitingBlade : GameObject
{
    private readonly Player _player;
    private readonly Dictionary<GameObject, float> _hitCooldowns = new();
    private float _angle;
    private float _spin;
    private float _life;
    private float _fadeIn;

    /// <summary>Damage this blade deals on each hit.</summary>
    public float Damage { get; }

    /// <summary>Seconds of orbit remaining before the blade disappears.</summary>
    public float Remaining => _life;

    /// <summary>Creates one blade on the shared orbit.</summary>
    /// <param name="player">Player the blade orbits.</param>
    /// <param name="startAngle">This blade's starting angle on the orbit, in radians.</param>
    /// <param name="damage">Damage dealt per hit.</param>
    /// <param name="duration">Seconds the blade should orbit for.</param>
    public OrbitingBlade(Player player, float startAngle, float damage, float duration)
        : base(player.Position, GameBalance.UltimateBladeRadius)
    {
        _player = player;
        _angle = startAngle;
        _life = duration;
        Damage = damage;
        Position = OrbitPosition(0f);
    }

    /// <summary>Position on the orbit for the current angle, scaled by the spawn fade.</summary>
    private Vector2 OrbitPosition(float radiusScale) =>
        _player.Position + Vector2.FromAngle(_angle) * (GameBalance.UltimateOrbitRadius * radiusScale);

    /// <inheritdoc />
    public override void Update(float deltaTime)
    {
        _life -= deltaTime;
        if (_life <= 0f)
        {
            Kill();
            return;
        }

        // Lerp: blades sweep outward from the player as they appear, then hold the orbit.
        _fadeIn = MathUtils.Clamp(_fadeIn + deltaTime * 4f, 0f, 1f);
        _angle += GameBalance.UltimateOrbitSpeed * deltaTime;
        _spin += deltaTime * 14f;                      // the shuriken's own rotation
        Position = OrbitPosition(MathUtils.Lerp(0.15f, 1f, _fadeIn));

        // Age the per-target cooldowns so a lingering blade can strike again later.
        if (_hitCooldowns.Count == 0) return;
        foreach (GameObject target in new List<GameObject>(_hitCooldowns.Keys))
        {
            float remaining = _hitCooldowns[target] - deltaTime;
            if (remaining <= 0f) _hitCooldowns.Remove(target);
            else _hitCooldowns[target] = remaining;
        }
    }

    /// <summary>
    /// Registers a strike on <paramref name="target"/>. Returns false while this blade
    /// is still on cooldown against that target, so a single sweep cannot deal damage
    /// every frame it overlaps.
    /// </summary>
    /// <param name="target">The enemy being swept through.</param>
    /// <returns>True when the hit should be applied.</returns>
    public bool TryStrike(GameObject target)
    {
        if (_hitCooldowns.ContainsKey(target)) return false;
        _hitCooldowns[target] = GameBalance.UltimateBladeHitInterval;
        return true;
    }

    /// <inheritdoc />
    public override void Draw(IRenderer renderer)
    {
        // Fades out over the final second so the ultimate ending is readable.
        float alpha = MathUtils.Clamp(_life, 0f, 1f) * _fadeIn;

        renderer.DrawGlow(Position, Radius * 2.6f,
            ColorUtils.WithAlpha(new Color(140, 220, 255), 0.42f * alpha));
        renderer.DrawSprite("shuriken", Position, _spin, Radius * 2.6f,
            ColorUtils.WithAlpha(Color.White, alpha));
    }
}
