using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Temporarily shortens the weapon's fire interval (faster shooting).</summary>
public sealed class RapidFirePowerUp : PowerUp
{
    /// <summary>Creates the pickup at the given position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="player">Player used for the magnet pull and for applying the effect.</param>
    public RapidFirePowerUp(Vector2 position, Player player) : base(position, player) { }

    /// <inheritdoc />
    public override PowerUpKind Kind => PowerUpKind.RapidFire;
    /// <inheritdoc />
    protected override Color IconColor => new(255, 210, 90);
    /// <inheritdoc />
    protected override string SpriteId => "pu_rapid";

    /// <inheritdoc />
    public override void Collect(Player player) => player.GrantRapidFire();
}
