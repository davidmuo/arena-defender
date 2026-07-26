using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Restores a chunk of the player's health on pickup.</summary>
public sealed class HealthPowerUp : PowerUp
{
    /// <summary>Creates the pickup at the given position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="player">Player used for the magnet pull and for applying the effect.</param>
    public HealthPowerUp(Vector2 position, Player player) : base(position, player) { }

    /// <inheritdoc />
    public override PowerUpKind Kind => PowerUpKind.Health;
    /// <inheritdoc />
    protected override Color IconColor => new(90, 220, 110);
    /// <inheritdoc />
    protected override string SpriteId => "pu_heal";

    /// <inheritdoc />
    public override void Collect(Player player) => player.Heal(Config.GameBalance.HealAmount);
}
