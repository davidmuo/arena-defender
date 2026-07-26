using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.Enemies;
using ArenaDefender.Entities.PowerUps;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Systems;

/// <summary>
/// Gameplay events that deserve audiovisual feedback. Gameplay systems (collision,
/// world) report through this abstraction and stay ignorant of particles, shake
/// and sound — Dependency Inversion keeps the simulation clean of presentation.
/// </summary>
public interface IGameFeedback
{
    /// <summary>Reported once per volley the player fires.</summary>
    /// <param name="muzzlePosition">Where the shot left the weapon.</param>
    /// <param name="direction">Unit direction the volley was fired in.</param>
    void OnPlayerShot(Vector2 muzzlePosition, Vector2 direction);

    /// <summary>Reported when a player projectile damages an enemy.</summary>
    /// <param name="position">Impact point.</param>
    /// <param name="shotDirection">Direction the projectile was travelling.</param>
    /// <param name="damage">Damage dealt, shown as a floating number.</param>
    /// <param name="enemyColor">The struck enemy's signature colour, for spark tinting.</param>
    /// <param name="crit">True when the hit was a critical.</param>
    void OnEnemyHit(Vector2 position, Vector2 shotDirection, float damage, Color enemyColor, bool crit);

    /// <summary>Reported when an enemy is destroyed.</summary>
    /// <param name="enemy">The enemy that died, used for its size and colour.</param>
    void OnEnemyKilled(Enemy enemy);

    /// <summary>Reported when the player takes damage.</summary>
    /// <param name="damage">Damage taken, which scales the shake and flash.</param>
    void OnPlayerHurt(float damage);

    /// <summary>Reported when the player collects a power-up.</summary>
    /// <param name="powerUp">The power-up collected, for its accent colour.</param>
    /// <param name="position">Where it was collected.</param>
    void OnPowerUpCollected(PowerUp powerUp, Vector2 position);

    /// <summary>Reported when the player collects an XP gem.</summary>
    /// <param name="position">Where the gem was collected.</param>
    void OnXpCollected(Vector2 position);

    /// <summary>Reported when the player gains a level.</summary>
    /// <param name="playerPosition">The player's position, centre of the level-up burst.</param>
    void OnLevelUp(Vector2 playerPosition);

    /// <summary>Reported when a barrel detonates.</summary>
    /// <param name="position">Centre of the blast.</param>
    void OnBarrelExploded(Vector2 position);

    /// <summary>Reported when the player unleashes the charged ultimate.</summary>
    /// <param name="playerPosition">The player's position, centre of the burst.</param>
    void OnUltimateActivated(Vector2 playerPosition);
}

/// <summary>
/// Translates gameplay events into "game feel": particles, screen shake, sounds,
/// hit-stop requests and the red hurt-vignette pulse. Purely presentational —
/// removing it would not change the rules of the game at all.
/// </summary>
public sealed class JuiceDirector : IGameFeedback
{
    private readonly ParticleSystem _particles;
    private readonly ScreenShake _shake;
    private readonly ISoundPlayer? _sound;
    private float _pendingHitStop;

    /// <summary>0..1 strength of the red edge-flash after the player takes damage.</summary>
    public float HurtFlash { get; private set; }

    /// <summary>Creates the director over the effect systems it drives.</summary>
    /// <param name="particles">Particle system used for bursts, sparks and damage numbers.</param>
    /// <param name="shake">Screen-shake system fed with trauma on impacts.</param>
    /// <param name="sound">Optional sound player; when null the game runs silently.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="particles"/> or <paramref name="shake"/> is null.
    /// </exception>
    public JuiceDirector(ParticleSystem particles, ScreenShake shake, ISoundPlayer? sound = null)
    {
        ArgumentNullException.ThrowIfNull(particles);
        ArgumentNullException.ThrowIfNull(shake);
        _particles = particles;
        _shake = shake;
        _sound = sound;
    }

    /// <summary>Eases the hurt flash back toward zero (Lerp) once per frame.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Update(float deltaTime) =>
        HurtFlash = MathUtils.Lerp(HurtFlash, 0f, 1f - MathF.Pow(0.01f, deltaTime)); // eases out

    /// <summary>Returns and clears the accumulated freeze-frame time (drained each frame).</summary>
    public float DrainHitStop()
    {
        float value = _pendingHitStop;
        _pendingHitStop = 0f;
        return value;
    }

    /// <summary>Plays a UI interaction click (buttons, upgrade picks).</summary>
    public void UiClick() => _sound?.Play(SoundId.Click, 0.7f);

    /// <inheritdoc />
    public void OnPlayerShot(Vector2 muzzlePosition, Vector2 direction)
    {
        _particles.EmitMuzzleFlash(muzzlePosition, direction);
        _shake.Add(0.055f);                      // tiny kick per volley
        _sound?.Play(SoundId.Shoot, 0.4f, 0.12f);
    }

    /// <inheritdoc />
    public void OnEnemyHit(Vector2 position, Vector2 shotDirection, float damage, Color enemyColor, bool crit)
    {
        _particles.EmitHitSparks(position, shotDirection, enemyColor);
        if (crit)
        {
            _particles.EmitDamageNumber(position, damage, new Color(255, 220, 80), 1.45f);
            _shake.Add(0.07f);
            _sound?.Play(SoundId.Hit, 0.85f, 0.05f);
        }
        else
        {
            _particles.EmitDamageNumber(position, damage, Color.White);
            _shake.Add(0.03f);
            _sound?.Play(SoundId.Hit, 0.55f, 0.15f);
        }
    }

    /// <inheritdoc />
    public void OnEnemyKilled(Enemy enemy)
    {
        float scale = MathUtils.Clamp(enemy.Radius / 16f, 0.8f, 2.2f); // bigger enemy, bigger boom
        _particles.EmitDeathBurst(enemy.Position, enemy.AccentColor, scale);
        _shake.Add(0.12f * scale);
        _pendingHitStop += scale > 1.5f ? GameBalance.HitStopHeavy : GameBalance.HitStopKill;
        _sound?.Play(SoundId.Explosion, MathUtils.Clamp(0.45f * scale, 0.4f, 0.9f), 0.12f);
    }

    /// <inheritdoc />
    public void OnPlayerHurt(float damage)
    {
        HurtFlash = 1f;
        _shake.Add(MathUtils.Clamp(0.2f + damage * 0.012f, 0f, 0.55f));
        _sound?.Play(SoundId.PlayerHurt, 0.8f, 0.05f);
    }

    /// <inheritdoc />
    public void OnPowerUpCollected(PowerUp powerUp, Vector2 position)
    {
        _particles.EmitPickupBurst(position, powerUp.AccentColor);
        _shake.Add(0.05f);
        _sound?.Play(SoundId.Pickup, 0.7f, 0.05f);
    }

    /// <inheritdoc />
    public void OnXpCollected(Vector2 position)
    {
        _particles.EmitTrail(position, new Color(140, 235, 120));
        _sound?.Play(SoundId.Xp, 0.30f, 0.18f);   // quiet — this fires constantly
    }

    /// <inheritdoc />
    public void OnLevelUp(Vector2 playerPosition)
    {
        _particles.EmitPickupBurst(playerPosition, new Color(140, 235, 120));
        _particles.EmitDeathBurst(playerPosition, new Color(190, 250, 170), 1.4f);
        _shake.Add(0.12f);
        _sound?.Play(SoundId.LevelUp, 0.85f, 0.03f);
    }

    /// <inheritdoc />
    public void OnBarrelExploded(Vector2 position)
    {
        _particles.EmitDeathBurst(position, new Color(255, 150, 60), 2.4f);
        _particles.EmitDeathBurst(position, new Color(255, 220, 120), 1.5f);
        _shake.Add(0.5f);
        _pendingHitStop += GameBalance.HitStopHeavy;
        _sound?.Play(SoundId.BigBoom, 0.9f, 0.06f);
    }

    /// <inheritdoc />
    public void OnUltimateActivated(Vector2 playerPosition)
    {
        // A cold shockwave that reads differently from a kill or an explosion.
        _particles.EmitPickupBurst(playerPosition, new Color(150, 225, 255));
        _particles.EmitDeathBurst(playerPosition, new Color(190, 240, 255), 2.0f);
        _shake.Add(0.34f);
        _pendingHitStop += GameBalance.HitStopHeavy;
        _sound?.Play(SoundId.LevelUp, 0.9f, 0.02f);
    }
}
