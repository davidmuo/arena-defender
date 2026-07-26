using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities.Enemies;

/// <summary>
/// Slow but strong: a large, high-health tank that deals heavy contact damage.
/// It grinds straight toward the player and soaks up many shots, forcing the
/// player to keep moving and prioritise targets.
/// </summary>
public sealed class BruteEnemy : Enemy
{
    private const float MoveSpeed = 66f;

    /// <summary>Creates a brute at the given spawn position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="target">The player this enemy pursues.</param>
    /// <param name="healthScale">Difficulty multiplier applied to its base health.</param>
    public BruteEnemy(Vector2 position, Player target, float healthScale)
        : base(EnemyType.Brute, position, radius: 30f, target,
               maxHealth: 230f * healthScale, contactDamage: 26f, scoreValue: 220, xpValue: 3,
               color: new Color(215, 130, 95))   // bruiser-brown particles
    {
    }

    /// <inheritdoc />
    protected override string SpriteId => "brute";

    /// <inheritdoc />
    protected override Color SpriteTint => new(255, 175, 155);   // reddish menace

    /// <summary>Grinds directly toward the player at a slow, constant speed.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    protected override void UpdateBehaviour(float deltaTime)
    {
        Velocity = DirectionToTarget() * MoveSpeed;
    }
}
