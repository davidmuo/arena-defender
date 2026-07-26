using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Grants a temporary shield that absorbs all incoming damage.</summary>
public sealed class ShieldPowerUp : PowerUp
{
    /// <summary>Creates the pickup at the given position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="player">Player used for the magnet pull and for applying the effect.</param>
    public ShieldPowerUp(Vector2 position, Player player) : base(position, player) { }

    /// <inheritdoc />
    public override PowerUpKind Kind => PowerUpKind.Shield;
    /// <inheritdoc />
    protected override Color IconColor => new(150, 170, 255);
    /// <inheritdoc />
    protected override string SpriteId => "pu_shield";

    /// <inheritdoc />
    public override void Collect(Player player) => player.GrantShield();
}
