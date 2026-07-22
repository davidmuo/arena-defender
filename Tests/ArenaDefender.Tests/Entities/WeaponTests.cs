using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;

namespace ArenaDefender.Tests.Entities;

/// <summary>Tests the weapon's volley firing: projectile count, speed and faction.</summary>
public class WeaponTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void FireVolley_ProducesOneProjectilePerMultiShot(int multiShot)
    {
        var weapon = new Weapon();
        var volley = weapon.FireVolley(Vector2.Zero, new Vector2(1, 0),
            damage: 26f, interval: 0.26f, multiShot: multiShot, pierce: 1);
        Assert.Equal(multiShot, volley.Count);
    }

    [Fact]
    public void FireVolley_ProjectilesTravelAtConfiguredSpeed()
    {
        var weapon = new Weapon();
        var volley = weapon.FireVolley(Vector2.Zero, new Vector2(1, 0),
            damage: 26f, interval: 0.26f, multiShot: 1, pierce: 1);
        Approx.Equal(GameBalance.ProjectileSpeed, volley[0].Velocity.Length, 0.5f);
    }

    [Fact]
    public void FireVolley_SingleShot_FliesAlongAimDirection()
    {
        var weapon = new Weapon();
        var volley = weapon.FireVolley(Vector2.Zero, new Vector2(1, 0),
            damage: 26f, interval: 0.26f, multiShot: 1, pierce: 1);
        Vector2 dir = volley[0].Velocity.Normalized();
        Approx.Equal(1f, dir.X, 0.001f);
        Approx.Equal(0f, dir.Y, 0.001f);
    }

    [Fact]
    public void FireVolley_ProducesPlayerFactionProjectiles()
    {
        var weapon = new Weapon();
        var volley = weapon.FireVolley(Vector2.Zero, new Vector2(0, 1),
            damage: 26f, interval: 0.26f, multiShot: 2, pierce: 1);
        Assert.All(volley, p => Assert.Equal(Faction.Player, p.Faction));
    }
}
