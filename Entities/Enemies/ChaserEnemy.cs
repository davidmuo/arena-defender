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

    /// <summary>Creates a chaser at the given spawn position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="target">The player this enemy pursues.</param>
    /// <param name="healthScale">Difficulty multiplier applied to its base health.</param>
    public ChaserEnemy(Vector2 position, Player target, float healthScale)
        : base(EnemyType.Chaser, position, radius: 16f, target,
               maxHealth: 50f * healthScale, contactDamage: 12f, scoreValue: 100, xpValue: 1,
               color: new Color(120, 215, 90))   // zombie-green particles
    {
    }

    /// <inheritdoc />
    protected override string SpriteId => "chaser";

    /// <summary>Steers straight at the player at a constant speed (direction vector × speed).</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    protected override void UpdateBehaviour(float deltaTime)
    {
        Velocity = DirectionToTarget() * MoveSpeed;
    }
}
