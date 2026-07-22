namespace ArenaDefender.Entities;

/// <summary>
/// The player's permanent run-modifiers, raised by level-up upgrades. Kept as a
/// separate object so upgrade effects are pure data mutations and the player's
/// effective-stat algebra ("base × multiplier") stays in one readable place.
/// </summary>
public sealed class PlayerStats
{
    /// <summary>Multiplies projectile damage (1 = base).</summary>
    public float DamageMultiplier { get; set; } = 1f;

    /// <summary>Divides the fire interval (1 = base cadence).</summary>
    public float FireRateMultiplier { get; set; } = 1f;

    /// <summary>Multiplies movement speed.</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    /// <summary>Multiplies the XP-gem magnet radius.</summary>
    public float MagnetMultiplier { get; set; } = 1f;

    /// <summary>Chance (0..1) for a shot to crit for double damage.</summary>
    public float CritChance { get; set; }

    /// <summary>Projectiles fired per volley, fanned in a spread.</summary>
    public int MultiShot { get; set; } = 1;

    /// <summary>How many enemies a single projectile can pass through.</summary>
    public int Pierce { get; set; } = 1;

    /// <summary>Flat bonus added to maximum health.</summary>
    public float MaxHealthBonus { get; set; }
}
