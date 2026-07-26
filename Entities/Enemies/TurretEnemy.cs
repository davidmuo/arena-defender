using System.Collections.Generic;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using MathHelper = Microsoft.Xna.Framework.MathHelper;
using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities.Enemies;

/// <summary>
/// A ranged "shooter" enemy that keeps its distance and fires projectiles. It is
/// the showcase for two of the module's required mechanics:
/// <list type="bullet">
///   <item><b>Cross product</b> steers its rotation: the sign of
///   <c>Cross(facing, toPlayer)</c> tells the turret whether to rotate left or
///   right to bring its barrel to bear.</item>
///   <item><b>Dot product</b> defines its field of view: it only fires when the
///   player lies inside a forward cone, tested with
///   <c>Dot(facing, toPlayer) &gt;= cos(halfFov)</c>.</item>
/// </list>
/// </summary>
public sealed class TurretEnemy : Enemy
{
    private const float MoveSpeed = 92f;
    private const float PreferredRange = 300f;  // tries to hover at this distance
    private const float FireRange = 440f;
    private const float TurnRate = 2.6f;        // radians / second
    private const float FireInterval = 1.35f;
    private const float EnemyShotSpeed = 305f;
    private const float EnemyShotDamage = 14f;
    private static readonly float HalfFov = MathHelper.ToRadians(32f);

    private float _facingAngle;
    private float _fireCooldown;
    private float _strafeSign = 1f;
    private readonly List<Projectile> _pendingShots = new();

    /// <summary>Creates a turret at the given spawn position.</summary>
    /// <param name="position">Spawn position in world space.</param>
    /// <param name="target">The player this enemy pursues.</param>
    /// <param name="healthScale">Difficulty multiplier applied to its base health.</param>
    public TurretEnemy(Vector2 position, Player target, float healthScale)
        : base(EnemyType.Turret, position, radius: 18f, target,
               maxHealth: 80f * healthScale, contactDamage: 10f, scoreValue: 180, xpValue: 2,
               color: new Color(255, 150, 60))   // robot-orange particles
    {
        _facingAngle = DirectionToTarget().Angle;
    }

    /// <inheritdoc />
    protected override string SpriteId => "turret";

    /// <inheritdoc />
    protected override float VisualAngle => _facingAngle;   // faces its aim, not its motion

    /// <summary>
    /// Holds a preferred stand-off distance, rotates toward the player using the sign
    /// of the cross product, and fires only when the dot product places the player
    /// inside its field-of-view cone.
    /// </summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    protected override void UpdateBehaviour(float deltaTime)
    {
        _fireCooldown = MathF.Max(0f, _fireCooldown - deltaTime);

        Vector2 toPlayer = Target.Position - Position;
        float distance = toPlayer.Length;                 // distance mathematic
        Vector2 dir = distance < 1e-4f ? Vector2.Zero : toPlayer / distance;

        // --- Movement: hold a preferred distance, otherwise strafe sideways. ---
        if (distance < PreferredRange - 40f)
            Velocity = -dir * MoveSpeed;                  // too close: back off
        else if (distance > PreferredRange + 60f)
            Velocity = dir * MoveSpeed;                   // too far: close in
        else
        {
            Vector2 perpendicular = new(-dir.Y, dir.X);   // 90° to the player
            Velocity = perpendicular * (_strafeSign * MoveSpeed * 0.6f);
        }

        // --- Rotation via CROSS PRODUCT: sign picks the shorter turn direction. ---
        Vector2 facing = Vector2.FromAngle(_facingAngle);
        float cross = Vector2.Cross(facing, dir);         // >0 => player is to the left
        float dot = MathUtils.Clamp(Vector2.Dot(facing, dir), -1f, 1f);
        float angleTo = MathF.Acos(dot);
        _facingAngle += MathF.Sign(cross) * MathF.Min(TurnRate * deltaTime, angleTo);

        // --- Firing via DOT PRODUCT: only shoot when the player is in the FOV cone. ---
        bool inFieldOfView = dot >= MathF.Cos(HalfFov);
        if (inFieldOfView && distance <= FireRange && _fireCooldown <= 0f)
        {
            _fireCooldown = FireInterval;
            Vector2 shotDir = Vector2.FromAngle(_facingAngle);
            Vector2 muzzle = Position + shotDir * (Radius + 6f);
            _pendingShots.Add(new Projectile(muzzle, shotDir * EnemyShotSpeed,
                EnemyShotDamage, Faction.Enemy, new Color(255, 120, 90)));
        }
    }

    /// <inheritdoc />
    public override IEnumerable<Projectile> DrainPendingShots()
    {
        if (_pendingShots.Count == 0) return System.Array.Empty<Projectile>();
        var shots = _pendingShots.ToArray();
        _pendingShots.Clear();
        return shots;
    }

    /// <inheritdoc />
    protected override void DrawUnder(IRenderer renderer)
    {
        Vector2 facing = Vector2.FromAngle(_facingAngle);

        // Visualise the field-of-view cone so the dot-product mechanic is legible
        // (drawn beneath the sprite so it reads as a targeting laser fan).
        Vector2 leftEdge = facing.Rotate(HalfFov);
        Vector2 rightEdge = facing.Rotate(-HalfFov);
        Color coneColor = ColorUtils.WithAlpha(new Color(255, 120, 90), 0.13f);
        renderer.DrawLine(Position, Position + leftEdge * FireRange, 1.5f, coneColor);
        renderer.DrawLine(Position, Position + rightEdge * FireRange, 1.5f, coneColor);
    }
}
