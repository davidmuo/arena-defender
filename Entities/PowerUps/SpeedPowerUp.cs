using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Grants a temporary movement-speed boost.</summary>
public sealed class SpeedPowerUp : PowerUp
{
    /// <summary>Creates the pickup at the given position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="player">Player used for the magnet pull and for applying the effect.</param>
    public SpeedPowerUp(Vector2 position, Player player) : base(position, player) { }

    /// <inheritdoc />
    public override PowerUpKind Kind => PowerUpKind.Speed;
    /// <inheritdoc />
    protected override Color IconColor => new(120, 210, 255);
    /// <inheritdoc />
    protected override string SpriteId => "pu_speed";

    /// <inheritdoc />
    public override void Collect(Player player) => player.GrantSpeedBoost();
}
