using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities.Enemies;

/// <summary>
/// Fast but fragile. It cruises toward the player, then periodically dashes: the
/// speed scalar spikes for a short burst before returning to normal. Low health
/// and low contact damage make it a swarming nuisance rather than a bruiser.
/// </summary>
public sealed class DasherEnemy : Enemy
{
    private const float CruiseSpeed = 172f;
    private const float DashSpeed = 445f;
    private const float DashInterval = 2.1f;   // seconds between dashes
    private const float DashDuration = 0.32f;  // seconds a dash lasts

    private float _timer;
    private bool _dashing;

    /// <summary>Creates a dasher at the given spawn position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="target">The player this enemy pursues.</param>
    /// <param name="healthScale">Difficulty multiplier applied to its base health.</param>
    public DasherEnemy(Vector2 position, Player target, float healthScale)
        : base(EnemyType.Dasher, position, radius: 12f, target,
               maxHealth: 26f * healthScale, contactDamage: 8f, scoreValue: 130, xpValue: 1,
               color: new Color(245, 215, 70))
    {
    }

    /// <inheritdoc />
    protected override string SpriteId => "dasher";

    /// <inheritdoc />
    protected override Color SpriteTint => new(255, 230, 130);   // warm yellow = "fast"

    /// <summary>Cycles between a slow approach and a timed burst of speed toward the player.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    protected override void UpdateBehaviour(float deltaTime)
    {
        _timer += deltaTime;
        if (!_dashing && _timer >= DashInterval)
        {
            _dashing = true;
            _timer = 0f;
        }
        else if (_dashing && _timer >= DashDuration)
        {
            _dashing = false;
            _timer = 0f;
        }

        float speed = _dashing ? DashSpeed : CruiseSpeed;
        Velocity = DirectionToTarget() * speed;
    }

    /// <inheritdoc />
    protected override void DrawUnder(IRenderer renderer)
    {
        // A yellow glow flares beneath the sprite to telegraph an active dash.
        if (_dashing)
            renderer.DrawGlow(Position, Radius * 2.6f, ColorUtils.WithAlpha(new Color(255, 220, 90), 0.55f));
    }
}
