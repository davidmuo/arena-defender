using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Grants a temporary shield that absorbs all incoming damage.</summary>
public sealed class ShieldPowerUp : PowerUp
{
    public ShieldPowerUp(Vector2 position, Player player) : base(position, player) { }

    public override PowerUpKind Kind => PowerUpKind.Shield;
    protected override Color IconColor => new(150, 170, 255);
    protected override string SpriteId => "pu_shield";

    public override void Collect(Player player) => player.GrantShield();
}
