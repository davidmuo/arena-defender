using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Entities.Enemies;

/// <summary>
/// The standard enemy: balanced health and speed that simply homes in on the
/// player. Movement is a textbook direction vector: unit(target - self) * speed.
/// </summary>
public sealed class ChaserEnemy : Enemy
{
    private const float MoveSpeed = 138f;

    public ChaserEnemy(Vector2 position, Player target, float healthScale)
        : base(EnemyType.Chaser, position, radius: 16f, target,
               maxHealth: 50f * healthScale, contactDamage: 12f, scoreValue: 100, xpValue: 1,
               color: new Color(120, 215, 90))   // zombie-green particles
    {
    }

    protected override string SpriteId => "chaser";

    protected override void UpdateBehaviour(float deltaTime)
    {
        Velocity = DirectionToTarget() * MoveSpeed;
    }
}
