namespace ArenaDefender.Config;

/// <summary>
/// Single source of truth for the game's tunable numbers. Centralising the
/// "magic numbers" here keeps the gameplay classes readable and makes balancing
/// a one-file job (Single Responsibility for configuration).
/// </summary>
public static class GameBalance
{
    // ---- World -------------------------------------------------------------
    public const int WorldWidth = 1280;
    public const int WorldHeight = 720;

    // ---- Player ------------------------------------------------------------
    public const float PlayerRadius = 18f;
    public const float PlayerMaxHealth = 100f;
    public const float PlayerBaseSpeed = 265f;      // pixels / second
    public const int PlayerStartLives = 3;
    public const float PlayerTurnSpeed = 13f;       // radians / second
    public const float PlayerInvulnSeconds = 0.8f;  // i-frames after a hit

    // ---- Player weapon -----------------------------------------------------
    public const float BaseFireInterval = 0.26f;    // seconds between shots
    public const float BaseProjectileDamage = 26f;
    public const float ProjectileSpeed = 640f;
    public const float ProjectileRadius = 5f;
    public const float ProjectileLifetime = 1.4f;   // seconds before it fades

    // ---- Power-up effects --------------------------------------------------
    public const float PowerUpRadius = 14f;
    public const float PowerUpLifetime = 12f;       // seconds before it disappears
    public const float PowerUpMagnetRange = 130f;   // drifts toward player within this
    public const float HealAmount = 35f;
    public const float SpeedBoostMultiplier = 1.6f;
    public const float SpeedBoostDuration = 6f;
    public const float RapidFireMultiplier = 2.3f;
    public const float RapidFireDuration = 6f;
    public const float DamageBoostMultiplier = 2.2f;
    public const float DamageBoostDuration = 7f;
    public const float ShieldDuration = 6f;
    public const float EnemyDropChance = 0.16f;     // probability an enemy drops a power-up

    // ---- Scoring -----------------------------------------------------------
    public const int SurvivalPointsPerSecond = 5;
    public const int PowerUpPickupPoints = 25;

    // ---- Difficulty scaling ------------------------------------------------
    public const float SpawnIntervalStart = 1.35f;  // seconds between spawns at t=0
    public const float SpawnIntervalMin = 0.32f;    // fastest spawn cadence
    public const float DifficultyRampSeconds = 150f; // time to reach peak difficulty
    public const float EnemyHealthGrowthPerMinute = 0.55f; // +55% max HP per minute

    // ---- XP & levelling ----------------------------------------------------
    public const float XpGemRadius = 7f;
    public const float XpGemLifetime = 20f;
    public const float XpMagnetRange = 150f;        // base pull radius (× magnet stat)
    public const int XpBaseToLevel = 6;             // gems needed for level 2
    public const int XpLevelGrowth = 4;             // extra gems needed per level

    // ---- Upgrade magnitudes ------------------------------------------------
    public const float UpgradeDamageBonus = 0.25f;
    public const float UpgradeFireRateBonus = 0.20f;
    public const float UpgradeSpeedBonus = 0.12f;
    public const float UpgradeMaxHealthBonus = 20f;
    public const float UpgradeCritBonus = 0.10f;
    public const float UpgradeMagnetBonus = 0.40f;
    public const int MaxMultiShot = 4;
    public const int MaxPierce = 4;
    public const float CritMultiplier = 2f;
    public const float MaxCritChance = 0.5f;

    // ---- Game feel ---------------------------------------------------------
    public const float HitStopKill = 0.045f;        // seconds frozen on a kill
    public const float HitStopHeavy = 0.08f;        // seconds frozen on a big kill

    // ---- Exploding barrels -------------------------------------------------
    public const float BarrelRadius = 14f;
    public const float BarrelHealth = 30f;
    public const float BarrelSpawnInterval = 13f;
    public const int BarrelMaxAlive = 2;
    public const float BarrelExplosionRadius = 140f;
    public const float BarrelEnemyDamage = 95f;     // at the centre, falls off linearly
    public const float BarrelPlayerDamage = 22f;    // careless players get clipped too
}
