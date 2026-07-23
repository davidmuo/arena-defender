using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Grants a temporary movement-speed boost.</summary>
public sealed class SpeedPowerUp : PowerUp
{
    public SpeedPowerUp(Vector2 position, Player player) : base(position, player) { }

    public override PowerUpKind Kind => PowerUpKind.Speed;
    protected override Color IconColor => new(120, 210, 255);
    protected override string SpriteId => "pu_speed";

    public override void Collect(Player player) => player.GrantSpeedBoost();
}
