using System.Collections.Generic;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;
using ArenaDefender.Rendering;

namespace ArenaDefender.Entities;

/// <summary>Temporary buffs a power-up can grant to the player.</summary>
public enum PlayerEffect
{
    SpeedBoost,
    RapidFire,
    DamageBoost,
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

    public float Health { get; private set; } = GameBalance.PlayerMaxHealth;
    public float MaxHealth => GameBalance.PlayerMaxHealth + Stats.MaxHealthBonus;
    public int Lives { get; private set; } = GameBalance.PlayerStartLives;
    public float FacingAngle { get; private set; }
    public bool IsDead { get; private set; }

    public Player(Vector2 position) : base(position, GameBalance.PlayerRadius) { }

    // ---- Effective stats: algebra combining base value, upgrades and power-ups ----
    public float EffectiveSpeed =>
        GameBalance.PlayerBaseSpeed * Stats.SpeedMultiplier *
        (IsEffectActive(PlayerEffect.SpeedBoost) ? GameBalance.SpeedBoostMultiplier : 1f);

    public float EffectiveFireInterval =>
        GameBalance.BaseFireInterval / Stats.FireRateMultiplier /
        (IsEffectActive(PlayerEffect.RapidFire) ? GameBalance.RapidFireMultiplier : 1f);

    public float EffectiveDamage =>
        GameBalance.BaseProjectileDamage * Stats.DamageMultiplier *
        (IsEffectActive(PlayerEffect.DamageBoost) ? GameBalance.DamageBoostMultiplier : 1f);

    /// <summary>Raises max health by <paramref name="amount"/> and heals the same amount.</summary>
    public void IncreaseMaxHealth(float amount)
    {
        Stats.MaxHealthBonus += amount;
        Health = MathUtils.Clamp(Health + amount, 0f, MaxHealth);
    }

    public bool IsShielded => IsEffectActive(PlayerEffect.Shield);
    public bool IsInvulnerable => _invuln > 0f || IsShielded;

    public bool IsEffectActive(PlayerEffect effect) =>
        _effectTimers.TryGetValue(effect, out float t) && t > 0f;

    public float EffectRemaining(PlayerEffect effect) =>
        _effectTimers.TryGetValue(effect, out float t) ? MathF.Max(0f, t) : 0f;

    public IReadOnlyDictionary<PlayerEffect, float> ActiveEffects => _effectTimers;

    /// <summary>Stores the frame's input; applied during <see cref="Update"/>.</summary>
    public void SetInput(InputState input) => _input = input;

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

    /// <summary>Attempts to fire; returns the volley when input is held and the weapon is ready.</summary>
    public List<Projectile>? TryShoot()
    {
        if (!_input.FireHeld || !_weapon.IsReady) return null;
        return _weapon.FireVolley(Position, AimDirection, EffectiveDamage, EffectiveFireInterval,
                                  Stats.MultiShot, Stats.Pierce);
    }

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
    public void Heal(float amount) => Health = MathUtils.Clamp(Health + amount, 0f, MaxHealth);
    public void GrantSpeedBoost() => GrantEffect(PlayerEffect.SpeedBoost, GameBalance.SpeedBoostDuration);
    public void GrantRapidFire() => GrantEffect(PlayerEffect.RapidFire, GameBalance.RapidFireDuration);
    public void GrantDamageBoost() => GrantEffect(PlayerEffect.DamageBoost, GameBalance.DamageBoostDuration);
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
