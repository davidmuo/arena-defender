using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Temporarily shortens the weapon's fire interval (faster shooting).</summary>
public sealed class RapidFirePowerUp : PowerUp
{
    public RapidFirePowerUp(Vector2 position, Player player) : base(position, player) { }

    public override PowerUpKind Kind => PowerUpKind.RapidFire;
    protected override Color IconColor => new(255, 210, 90);
    protected override string SpriteId => "pu_rapid";

    public override void Collect(Player player) => player.GrantRapidFire();
}
