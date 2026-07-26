namespace ArenaDefender.Config;

/// <summary>
/// Single source of truth for the game's tunable numbers. Centralising the
/// "magic numbers" here keeps the gameplay classes readable and makes balancing
/// a one-file job (Single Responsibility for configuration).
/// </summary>
public static class GameBalance
{
    // ---- World -------------------------------------------------------------

    /// <summary>Arena width in pixels; also the window's back-buffer width.</summary>
    public const int WorldWidth = 1280;

    /// <summary>Arena height in pixels; also the window's back-buffer height.</summary>
    public const int WorldHeight = 720;

    // ---- Player ------------------------------------------------------------

    /// <summary>Collision radius of the player in pixels.</summary>
    public const float PlayerRadius = 18f;

    /// <summary>Health the player starts each life with, before upgrade bonuses.</summary>
    public const float PlayerMaxHealth = 100f;

    /// <summary>Base movement speed in pixels per second, before upgrades and boosts.</summary>
    public const float PlayerBaseSpeed = 265f;      // pixels / second

    /// <summary>Number of lives a run begins with.</summary>
    public const int PlayerStartLives = 3;

    /// <summary>How fast the player sprite rotates toward the aim direction, in radians per second.</summary>
    public const float PlayerTurnSpeed = 13f;       // radians / second

    /// <summary>Length of the invulnerability window ("i-frames") granted after taking a hit.</summary>
    public const float PlayerInvulnSeconds = 0.8f;  // i-frames after a hit

    // ---- Player weapon -----------------------------------------------------

    /// <summary>Base seconds between shots, before fire-rate upgrades and rapid fire.</summary>
    public const float BaseFireInterval = 0.26f;    // seconds between shots

    /// <summary>Base damage of one player projectile, before damage upgrades and boosts.</summary>
    public const float BaseProjectileDamage = 26f;

    /// <summary>Travel speed of a player projectile in pixels per second.</summary>
    public const float ProjectileSpeed = 640f;

    /// <summary>Collision radius of a projectile in pixels.</summary>
    public const float ProjectileRadius = 5f;

    /// <summary>Seconds a projectile lives before expiring, which bounds its range.</summary>
    public const float ProjectileLifetime = 1.4f;   // seconds before it fades

    // ---- Power-up effects --------------------------------------------------

    /// <summary>Pickup radius of a dropped power-up in pixels.</summary>
    public const float PowerUpRadius = 14f;

    /// <summary>Seconds an uncollected power-up remains in the arena.</summary>
    public const float PowerUpLifetime = 12f;       // seconds before it disappears

    /// <summary>Distance within which a power-up drifts toward the player.</summary>
    public const float PowerUpMagnetRange = 130f;   // drifts toward player within this

    /// <summary>Health restored by the heal power-up.</summary>
    public const float HealAmount = 35f;

    /// <summary>Movement-speed multiplier applied while the speed boost is active.</summary>
    public const float SpeedBoostMultiplier = 1.6f;

    /// <summary>Seconds the speed boost lasts.</summary>
    public const float SpeedBoostDuration = 6f;

    /// <summary>Fire-rate multiplier applied while rapid fire is active.</summary>
    public const float RapidFireMultiplier = 2.3f;

    /// <summary>Seconds rapid fire lasts.</summary>
    public const float RapidFireDuration = 6f;

    /// <summary>Damage multiplier applied while the damage boost is active.</summary>
    public const float DamageBoostMultiplier = 2.2f;

    /// <summary>Seconds the damage boost lasts.</summary>
    public const float DamageBoostDuration = 7f;

    /// <summary>Seconds the shield blocks all incoming damage.</summary>
    public const float ShieldDuration = 6f;

    /// <summary>Probability in the range 0..1 that a defeated enemy drops a power-up.</summary>
    public const float EnemyDropChance = 0.16f;     // probability an enemy drops a power-up

    // ---- Scoring -----------------------------------------------------------

    /// <summary>Points awarded for each full second survived.</summary>
    public const int SurvivalPointsPerSecond = 5;

    /// <summary>Points awarded for collecting a power-up.</summary>
    public const int PowerUpPickupPoints = 25;

    // ---- Difficulty scaling ------------------------------------------------

    /// <summary>Seconds between enemy spawns at the start of a run.</summary>
    public const float SpawnIntervalStart = 1.35f;  // seconds between spawns at t=0

    /// <summary>Shortest spawn interval the difficulty ramp interpolates down to.</summary>
    public const float SpawnIntervalMin = 0.32f;    // fastest spawn cadence

    /// <summary>Survival time in seconds at which difficulty reaches its peak.</summary>
    public const float DifficultyRampSeconds = 150f; // time to reach peak difficulty

    /// <summary>Fractional increase in enemy max health per minute survived (0.55 = +55%).</summary>
    public const float EnemyHealthGrowthPerMinute = 0.55f; // +55% max HP per minute

    // ---- XP &amp; levelling ----------------------------------------------------

    /// <summary>Collision radius of an XP gem in pixels.</summary>
    public const float XpGemRadius = 7f;

    /// <summary>Seconds an uncollected XP gem remains in the arena.</summary>
    public const float XpGemLifetime = 20f;

    /// <summary>Base radius within which gems home toward the player, scaled by the magnet stat.</summary>
    public const float XpMagnetRange = 150f;        // base pull radius (× magnet stat)

    /// <summary>XP required to reach level 2.</summary>
    public const int XpBaseToLevel = 6;             // gems needed for level 2

    /// <summary>Extra XP added to the requirement for each subsequent level (linear curve).</summary>
    public const int XpLevelGrowth = 4;             // extra gems needed per level

    // ---- Upgrade magnitudes ------------------------------------------------

    /// <summary>Damage multiplier added per damage upgrade (0.25 = +25%).</summary>
    public const float UpgradeDamageBonus = 0.25f;

    /// <summary>Fire-rate multiplier added per fire-rate upgrade.</summary>
    public const float UpgradeFireRateBonus = 0.20f;

    /// <summary>Movement-speed multiplier added per swiftness upgrade.</summary>
    public const float UpgradeSpeedBonus = 0.12f;

    /// <summary>Maximum health added per vitality upgrade.</summary>
    public const float UpgradeMaxHealthBonus = 20f;

    /// <summary>Critical-hit chance added per critical upgrade.</summary>
    public const float UpgradeCritBonus = 0.10f;

    /// <summary>Pickup-radius multiplier added per magnetism upgrade.</summary>
    public const float UpgradeMagnetBonus = 0.40f;

    /// <summary>Maximum number of projectiles a single shot can fire.</summary>
    public const int MaxMultiShot = 4;

    /// <summary>Maximum number of extra enemies one projectile can pierce through.</summary>
    public const int MaxPierce = 4;

    /// <summary>Damage multiplier applied on a critical hit.</summary>
    public const float CritMultiplier = 2f;

    /// <summary>Upper bound on critical-hit chance, so crits never become guaranteed.</summary>
    public const float MaxCritChance = 0.5f;

    // ---- Ultimate: orbiting blades -----------------------------------------

    /// <summary>Charge (0..1) gained passively per second of survival.</summary>
    public const float UltimateChargePerSecond = 0.035f;

    /// <summary>Charge (0..1) gained for each enemy defeated.</summary>
    public const float UltimateChargePerKill = 0.05f;

    /// <summary>Seconds the blades orbit the player once the ultimate is unleashed.</summary>
    public const float UltimateDuration = 7f;

    /// <summary>Number of blades that orbit the player.</summary>
    public const int UltimateBladeCount = 6;

    /// <summary>Distance from the player the blades orbit at, in pixels.</summary>
    public const float UltimateOrbitRadius = 96f;

    /// <summary>Orbit angular speed in radians per second.</summary>
    public const float UltimateOrbitSpeed = 3.6f;

    /// <summary>Collision radius of a single blade.</summary>
    public const float UltimateBladeRadius = 14f;

    /// <summary>Damage one blade deals per hit, before the player's damage multiplier.</summary>
    public const float UltimateBladeDamage = 34f;

    /// <summary>Seconds before the same blade may strike the same enemy again.</summary>
    public const float UltimateBladeHitInterval = 0.35f;

    // ---- Game feel ---------------------------------------------------------

    /// <summary>Seconds the simulation freezes ("hit stop") when an enemy dies.</summary>
    public const float HitStopKill = 0.045f;        // seconds frozen on a kill

    /// <summary>Seconds the simulation freezes on a heavy kill such as a brute or an explosion.</summary>
    public const float HitStopHeavy = 0.08f;        // seconds frozen on a big kill

    // ---- Exploding barrels -------------------------------------------------

    /// <summary>Collision radius of a barrel in pixels.</summary>
    public const float BarrelRadius = 14f;

    /// <summary>Damage a barrel absorbs before detonating.</summary>
    public const float BarrelHealth = 30f;

    /// <summary>Seconds between barrel spawn attempts.</summary>
    public const float BarrelSpawnInterval = 13f;

    /// <summary>Maximum number of barrels present in the arena at once.</summary>
    public const int BarrelMaxAlive = 2;

    /// <summary>Radius of a barrel's blast in pixels; damage falls off linearly to its edge.</summary>
    public const float BarrelExplosionRadius = 140f;

    /// <summary>Damage dealt to an enemy at the exact centre of a barrel blast.</summary>
    public const float BarrelEnemyDamage = 95f;     // at the centre, falls off linearly

    /// <summary>Damage dealt to the player at the exact centre of a barrel blast.</summary>
    public const float BarrelPlayerDamage = 22f;    // careless players get clipped too
}
