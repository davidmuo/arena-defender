using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Restores a chunk of the player's health on pickup.</summary>
public sealed class HealthPowerUp : PowerUp
{
    public HealthPowerUp(Vector2 position, Player player) : base(position, player) { }

    public override PowerUpKind Kind => PowerUpKind.Health;
    protected override Color IconColor => new(90, 220, 110);
    protected override string SpriteId => "pu_heal";

    public override void Collect(Player player) => player.Heal(Config.GameBalance.HealAmount);
}
