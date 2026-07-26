using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Temporarily increases projectile damage.</summary>
public sealed class DamagePowerUp : PowerUp
{
    /// <summary>Creates the pickup at the given position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="player">Player used for the magnet pull and for applying the effect.</param>
    public DamagePowerUp(Vector2 position, Player player) : base(position, player) { }

    /// <inheritdoc />
    public override PowerUpKind Kind => PowerUpKind.Damage;
    /// <inheritdoc />
    protected override Color IconColor => new(255, 120, 120);
    /// <inheritdoc />
    protected override string SpriteId => "pu_damage";

    /// <inheritdoc />
    public override void Collect(Player player) => player.GrantDamageBoost();
}
