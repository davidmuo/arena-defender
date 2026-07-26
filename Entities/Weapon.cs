using System.Collections.Generic;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;

namespace ArenaDefender.Entities;

/// <summary>
/// Encapsulates a firing cadence and the creation of projectiles. Splitting this
/// out of <see cref="Player"/> keeps each class to a single responsibility: the
/// player decides <em>whether and where</em> to shoot, the weapon governs
/// <em>how often</em> and produces the shot.
/// </summary>
public sealed class Weapon
{
    private float _cooldown;

    /// <summary>True when the cooldown has elapsed and the weapon may fire again.</summary>
    public bool IsReady => _cooldown <= 0f;

    /// <summary>Cooldown fraction remaining in [0,1] — handy for a UI reload indicator.</summary>
    public float CooldownFraction(float interval) =>
        interval <= 0f ? 0f : MathUtils.Clamp(_cooldown / interval, 0f, 1f);

    /// <summary>Counts the reload cooldown down toward zero, never below it.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Tick(float deltaTime) =>
        _cooldown = MathF.Max(0f, _cooldown - deltaTime);

    private const float SpreadStepRadians = 0.12f;   // ~7° between multi-shot projectiles

    /// <summary>
    /// Fires a volley of <paramref name="multiShot"/> projectiles fanned around
    /// <paramref name="direction"/> and resets the cooldown. Each spread angle is
    /// a rotation of the base aim vector (direction and vectors in action).
    /// </summary>
    /// <param name="origin">Centre of the shooter; the muzzle is offset from here along the aim.</param>
    /// <param name="direction">Aim direction; normalised internally.</param>
    /// <param name="damage">Damage carried by each projectile in the volley.</param>
    /// <param name="interval">Seconds of cooldown applied before the next shot.</param>
    /// <param name="multiShot">Number of projectiles in the fan.</param>
    /// <param name="pierce">How many enemies each projectile may pass through.</param>
    /// <returns>The projectiles that make up the volley.</returns>
    public List<Projectile> FireVolley(Vector2 origin, Vector2 direction, float damage,
                                       float interval, int multiShot, int pierce)
    {
        _cooldown = interval;
        Vector2 aim = direction.Normalized();
        Vector2 muzzle = origin + aim * (GameBalance.PlayerRadius + 6f);

        var volley = new List<Projectile>(multiShot);
        for (int i = 0; i < multiShot; i++)
        {
            // Centre the fan: offsets -1.5, -0.5, +0.5, +1.5 steps for 4 shots, etc.
            float offset = (i - (multiShot - 1) / 2f) * SpreadStepRadians;
            Vector2 shotDir = aim.Rotate(offset);
            volley.Add(new Projectile(muzzle, shotDir * GameBalance.ProjectileSpeed,
                damage, Faction.Player, new Color(120, 230, 255), pierce));
        }
        return volley;
    }
}
