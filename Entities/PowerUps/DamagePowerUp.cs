using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.PowerUps;

/// <summary>Temporarily increases projectile damage.</summary>
public sealed class DamagePowerUp : PowerUp
{
    public DamagePowerUp(Vector2 position, Player player) : base(position, player) { }

    public override PowerUpKind Kind => PowerUpKind.Damage;
    protected override Color IconColor => new(255, 120, 120);
    protected override string Glyph => "D";

    public override void Collect(Player player) => player.GrantDamageBoost();
}
