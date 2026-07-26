using System.Collections.Generic;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities;

/// <summary>Temporary buffs a power-up can grant to the player.</summary>
public enum PlayerEffect
{
    /// <summary>Temporarily multiplies movement speed.</summary>
    SpeedBoost,

    /// <summary>Temporarily shortens the interval between shots.</summary>
    RapidFire,

    /// <summary>Temporarily multiplies projectile damage.</summary>
    DamageBoost,

    /// <summary>Temporarily blocks all incoming damage.</summary>
    Shield
}

/// <summary>
/// The player-controlled character. Responsible for movement, health/lives,
/// temporary power-up effects and orientation. Firing cadence is delegated to a
/// <see cref="Weapon"/> (composition), keeping this class focused on player state.
/// </summary>
public sealed class Player : GameObject
{
    private readonly Weapon _weapon = new();
    private readonly Dictionary<PlayerEffect, float> _effectTimers = new();

    private InputState _input = InputState.Empty;
    private float _invuln;       // remaining invulnerability seconds
    private float _hitFlash;     // 0..1, drives the damage flash colour Lerp
    private float _blinkTimer;
    private float _walkPhase;    // advances with distance travelled → step animation

    /// <summary>Permanent run-upgrades chosen on level-up.</summary>
    public PlayerStats Stats { get; } = new();

    /// <summary>Current health of the active life, clamped to 0..<see cref="MaxHealth"/>.</summary>
    public float Health { get; private set; } = GameBalance.PlayerMaxHealth;

    /// <summary>Maximum health: the base value plus any vitality upgrades taken this run.</summary>
    public float MaxHealth => GameBalance.PlayerMaxHealth + Stats.MaxHealthBonus;

    /// <summary>Lives remaining. Reaching zero health consumes one; at zero lives the run ends.</summary>
    public int Lives { get; private set; } = GameBalance.PlayerStartLives;

    /// <summary>Current facing angle in radians, eased toward the aim direction each frame.</summary>
    public float FacingAngle { get; private set; }

    /// <summary>True once every life has been spent, which ends the run.</summary>
    public bool IsDead { get; private set; }

    /// <summary>Creates the player at <paramref name="position"/> with full health and lives.</summary>
    /// <param name="position">Starting position, normally the centre of the arena.</param>
    public Player(Vector2 position) : base(position, GameBalance.PlayerRadius) { }

    // ---- Effective stats: algebra combining base value, upgrades and power-ups ----

    /// <summary>Movement speed after upgrade multipliers and any active speed boost.</summary>
    public float EffectiveSpeed =>
        GameBalance.PlayerBaseSpeed * Stats.SpeedMultiplier *
        (IsEffectActive(PlayerEffect.SpeedBoost) ? GameBalance.SpeedBoostMultiplier : 1f);

    /// <summary>Seconds between shots after fire-rate upgrades and any active rapid fire.</summary>
    public float EffectiveFireInterval =>
        GameBalance.BaseFireInterval / Stats.FireRateMultiplier /
        (IsEffectActive(PlayerEffect.RapidFire) ? GameBalance.RapidFireMultiplier : 1f);

    /// <summary>Damage per projectile after damage upgrades and any active damage boost.</summary>
    public float EffectiveDamage =>
        GameBalance.BaseProjectileDamage * Stats.DamageMultiplier *
        (IsEffectActive(PlayerEffect.DamageBoost) ? GameBalance.DamageBoostMultiplier : 1f);

    /// <summary>Raises max health by <paramref name="amount"/> and heals the same amount.</summary>
    public void IncreaseMaxHealth(float amount)
    {
        Stats.MaxHealthBonus += amount;
        Health = MathUtils.Clamp(Health + amount, 0f, MaxHealth);
    }

    /// <summary>True while the shield power-up is active, which blocks all damage.</summary>
    public bool IsShielded => IsEffectActive(PlayerEffect.Shield);

    /// <summary>True while damage cannot land, either from post-hit i-frames or a shield.</summary>
    public bool IsInvulnerable => _invuln > 0f || IsShielded;

    /// <summary>Returns true when the given timed effect still has time remaining.</summary>
    /// <param name="effect">The effect to query.</param>
    public bool IsEffectActive(PlayerEffect effect) =>
        _effectTimers.TryGetValue(effect, out float t) && t > 0f;

    /// <summary>Seconds left on the given effect, or zero when it is not active.</summary>
    /// <param name="effect">The effect to query.</param>
    public float EffectRemaining(PlayerEffect effect) =>
        _effectTimers.TryGetValue(effect, out float t) ? MathF.Max(0f, t) : 0f;

    /// <summary>Read-only view of every active effect and its remaining seconds, for the HUD.</summary>
    public IReadOnlyDictionary<PlayerEffect, float> ActiveEffects => _effectTimers;

    /// <summary>Stores the frame's input; applied during <see cref="Update"/>.</summary>
    public void SetInput(InputState input) => _input = input;

    /// <summary>
    /// Advances the player by one frame: ticks power-up timers and i-frames, converts
    /// the stored input into velocity, moves and clamps to the arena, advances the walk
    /// cycle, eases the facing angle toward the aim and fades the damage flash.
    /// </summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public override void Update(float deltaTime)
    {
        TickEffects(deltaTime);
        _weapon.Tick(deltaTime);
        if (_invuln > 0f) _invuln -= deltaTime;
        _blinkTimer += deltaTime;

        // Direction & vectors + algebra: velocity = unit input direction * speed.
        Velocity = _input.MoveDirection * EffectiveSpeed;
        ApplyVelocity(deltaTime);
        ClampToWorld();

        // Walk cycle: phase advances with distance covered, so faster movement
        // means faster steps (angular frequency proportional to speed).
        _walkPhase += Velocity.Length * deltaTime * 0.055f;

        UpdateOrientation(deltaTime);

        // Lerp #1: the damage flash fades back to zero over time.
        _hitFlash = MathUtils.Lerp(_hitFlash, 0f, 1f - MathF.Pow(0.001f, deltaTime));
    }

    /// <summary>
    /// Smoothly rotates the player to face the aim point. The turn <em>direction</em>
    /// comes from the sign of the 2D cross product (character orientation) and the
    /// turn <em>magnitude</em> from the dot product (angle between facing and target).
    /// </summary>
    private void UpdateOrientation(float deltaTime)
    {
        Vector2 toAim = _input.AimPosition - Position;
        if (toAim.LengthSquared < 1f) return;

        Vector2 desired = toAim.Normalized();
        Vector2 facing = Vector2.FromAngle(FacingAngle);

        float cross = Vector2.Cross(facing, desired);           // sign => turn left/right
        float dot = MathUtils.Clamp(Vector2.Dot(facing, desired), -1f, 1f);
        float angleBetween = MathF.Acos(dot);                   // shortest angle to target
        float step = MathF.Min(angleBetween, GameBalance.PlayerTurnSpeed * deltaTime);
        FacingAngle += step * MathF.Sign(cross);
    }

    /// <summary>Aim direction from the player toward the current aim point.</summary>
    public Vector2 AimDirection
    {
        get
        {
            Vector2 d = _input.AimPosition - Position;
            return d.LengthSquared < 1f ? Vector2.FromAngle(FacingAngle) : d.Normalized();
        }
    }

    /// <summary>
    /// Fires automatically whenever the weapon is off cooldown — the player aims, the
    /// weapon keeps up a continuous stream by itself. Returns the volley, or null while
    /// the weapon is still recharging.
    /// </summary>
    public List<Projectile>? TryShoot()
    {
        if (!_weapon.IsReady) return null;
        return _weapon.FireVolley(Position, AimDirection, EffectiveDamage, EffectiveFireInterval,
                                  Stats.MultiShot, Stats.Pierce);
    }

    /// <summary>Weapon recharge progress in the range 0..1, used by the HUD cooldown pip.</summary>
    public float WeaponCooldownFraction => _weapon.CooldownFraction(EffectiveFireInterval);

    // ---- Damage & lives ----------------------------------------------------

    /// <summary>
    /// Applies damage unless shielded or within invulnerability frames. Health is
    /// clamped to zero; when it empties the player loses a life and either respawns
    /// or dies (algebra on health and lives).
    /// </summary>
    public void TakeDamage(float amount)
    {
        if (IsInvulnerable || IsDead) return;

        Health = MathUtils.Clamp(Health - amount, 0f, MaxHealth);
        _hitFlash = 1f;
        _invuln = GameBalance.PlayerInvulnSeconds;

        if (Health <= 0f)
            LoseLife();
    }

    private void LoseLife()
    {
        Lives--;
        if (Lives > 0)
        {
            Health = MaxHealth;                       // respawn with full health
            _invuln = GameBalance.PlayerInvulnSeconds * 2f;
        }
        else
        {
            Lives = 0;
            IsDead = true;
            Kill();
        }
    }

    // ---- Power-up grant API (called polymorphically by PowerUp subtypes) -----

    /// <summary>Restores health, never exceeding <see cref="MaxHealth"/>.</summary>
    /// <param name="amount">Health to restore.</param>
    public void Heal(float amount) => Health = MathUtils.Clamp(Health + amount, 0f, MaxHealth);

    /// <summary>Starts (or refreshes) the temporary movement-speed boost.</summary>
    public void GrantSpeedBoost() => GrantEffect(PlayerEffect.SpeedBoost, GameBalance.SpeedBoostDuration);

    /// <summary>Starts (or refreshes) the temporary rapid-fire effect.</summary>
    public void GrantRapidFire() => GrantEffect(PlayerEffect.RapidFire, GameBalance.RapidFireDuration);

    /// <summary>Starts (or refreshes) the temporary damage boost.</summary>
    public void GrantDamageBoost() => GrantEffect(PlayerEffect.DamageBoost, GameBalance.DamageBoostDuration);

    /// <summary>Starts (or refreshes) the temporary shield that blocks all damage.</summary>
    public void GrantShield() => GrantEffect(PlayerEffect.Shield, GameBalance.ShieldDuration);

    private void GrantEffect(PlayerEffect effect, float duration)
    {
        float existing = EffectRemaining(effect);
        _effectTimers[effect] = MathF.Max(existing, duration); // refresh, don't stack unfairly
    }

    private void TickEffects(float deltaTime)
    {
        if (_effectTimers.Count == 0) return;
        foreach (PlayerEffect key in new List<PlayerEffect>(_effectTimers.Keys))
        {
            float remaining = _effectTimers[key] - deltaTime;
            if (remaining <= 0f) _effectTimers.Remove(key);
            else _effectTimers[key] = remaining;
        }
    }

    private void ClampToWorld()
    {
        float x = MathUtils.Clamp(Position.X, Radius, GameBalance.WorldWidth - Radius);
        float y = MathUtils.Clamp(Position.Y, Radius, GameBalance.WorldHeight - Radius);
        Position = new Vector2(x, y);
    }

    /// <summary>
    /// Draws the player: a ground shadow, the directional sprite frame with a
    /// walk-cycle squash, a red damage-flash tint that fades via Lerp, an i-frame
    /// blink, and the pulsing bubble while shielded.
    /// </summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    public override void Draw(IRenderer renderer)
    {
        // Skip a frame occasionally while invulnerable to produce a blink.
        bool blinkOff = _invuln > 0f && !IsShielded && ((int)(_blinkTimer * 12f) % 2 == 0);
        if (blinkOff) return;

        // Soft shadow anchors the sprite to the ground.
        renderer.FillEllipse(Position + new Vector2(0f, Radius * 0.55f),
            new Vector2(Radius * 1.05f, Radius * 0.45f), new Color(0, 0, 0, 90));

        // Lerp: the sprite tint flashes red after taking damage, then fades back.
        Color tint = ColorUtils.Lerp(Color.White, new Color(255, 80, 80), _hitFlash);

        // Pixel characters are never rotated; instead pick one of four facing
        // frames from the aim angle, and animate a vertical bob while moving.
        float moving = MathUtils.Clamp(Velocity.Length / 80f, 0f, 1f);
        float stretch = 1f + MathF.Sin(_walkPhase * 2f) * 0.07f * moving;
        renderer.DrawSpriteStretched(FacingSprite(FacingAngle), Position, 0f, Radius * 3.1f, stretch, tint);

        if (IsShielded)
        {
            float pulse = 0.6f + 0.4f * MathF.Sin(_blinkTimer * 6f); // pulsing bubble
            renderer.DrawGlow(Position, Radius * 2.4f, ColorUtils.WithAlpha(new Color(90, 180, 255), 0.35f * pulse));
            renderer.DrawCircleOutline(Position, Radius + 11f, 3f, ColorUtils.WithAlpha(new Color(120, 200, 255), pulse));
        }
    }

    /// <summary>Chooses the facing sprite (down/up/left/right) from an aim angle.</summary>
    private static string FacingSprite(float angle)
    {
        float cos = MathF.Cos(angle), sin = MathF.Sin(angle); // +Y points down on screen
        if (MathF.Abs(cos) >= MathF.Abs(sin))
            return cos >= 0f ? "player_right" : "player_left";
        return sin >= 0f ? "player_down" : "player_up";
    }
}
