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

    public BruteEnemy(Vector2 position, Player target, float healthScale)
        : base(EnemyType.Brute, position, radius: 30f, target,
               maxHealth: 230f * healthScale, contactDamage: 26f, scoreValue: 220, xpValue: 3,
               color: new Color(215, 130, 95))   // bruiser-brown particles
    {
    }

    protected override string SpriteId => "brute";

    protected override Color SpriteTint => new(255, 175, 155);   // reddish menace

    protected override void UpdateBehaviour(float deltaTime)
    {
        Velocity = DirectionToTarget() * MoveSpeed;
    }
}
