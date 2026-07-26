using System;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.Enemies;
using ArenaDefender.Entities.PowerUps;
using ArenaDefender.Game;

namespace ArenaDefender.Systems;

/// <summary>
/// Detects and resolves every interaction between game objects, turning overlaps
/// into gameplay outcomes: enemies damaging the player, projectiles (with pierce
/// and crits) destroying enemies, barrels detonating with distance-falloff area
/// damage, and the player collecting power-ups and XP gems. All tests are
/// circle-based distance checks via <see cref="Collision.Overlaps"/>, and every
/// outcome is reported to <see cref="IGameFeedback"/> so presentation can react
/// without the rules knowing anything about visuals or audio.
/// </summary>
public sealed class CollisionSystem
{
    private readonly ScoreTracker _score;
    private readonly IPowerUpFactory _powerUps;
    private readonly LevelSystem _levels;
    private readonly Random _rng;
    private readonly IGameFeedback _feedback;
    private readonly UltimateSystem? _ultimate;

    /// <summary>Creates the collision system over the systems it reports outcomes to.</summary>
    /// <param name="score">Score tracker credited for kills and pickups.</param>
    /// <param name="powerUps">Factory used to roll and create enemy drops.</param>
    /// <param name="levels">Level system credited with collected XP.</param>
    /// <param name="rng">Random source for drop rolls and critical hits.</param>
    /// <param name="feedback">Presentation hook notified of hits, kills and pickups.</param>
    /// <param name="ultimate">
    /// Optional ultimate meter charged by kills. When null, kills simply award no charge,
    /// which keeps the system constructible in tests that do not care about the ultimate.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
    public CollisionSystem(ScoreTracker score, IPowerUpFactory powerUps, LevelSystem levels,
                           Random rng, IGameFeedback feedback, UltimateSystem? ultimate = null)
    {
        ArgumentNullException.ThrowIfNull(score);
        ArgumentNullException.ThrowIfNull(powerUps);
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(feedback);
        _score = score;
        _powerUps = powerUps;
        _levels = levels;
        _rng = rng;
        _feedback = feedback;
        _ultimate = ultimate;
    }

    /// <summary>
    /// Resolves every collision pair for the frame: player against enemies, player
    /// projectiles against enemies and barrels, enemy projectiles against the player,
    /// and the player against power-ups and XP gems.
    /// </summary>
    /// <param name="world">The world whose entities are tested.</param>
    public void Resolve(World world)
    {
        ResolvePlayerVsEnemies(world);
        ResolveProjectilesVsBarrels(world);
        ResolveProjectilesVsEnemies(world);
        ResolveBladesVsEnemies(world);
        ResolveEnemyProjectilesVsPlayer(world);
        ResolvePlayerVsPowerUps(world);
        ResolvePlayerVsGems(world);
    }

    /// <summary>Enemy bodies touching the player deal contact damage (throttled by i-frames).</summary>
    private void ResolvePlayerVsEnemies(World world)
    {
        Player player = world.Player;
        foreach (Enemy enemy in world.Enemies)
        {
            if (!enemy.IsAlive) continue;
            if (Collision.Overlaps(player, enemy))
                HurtPlayer(player, enemy.ContactDamage);
        }
    }

    /// <summary>
    /// Player shots that hit an enemy deal damage — critically (2x) with the
    /// player's crit chance. Pierced projectiles continue to further enemies.
    /// A killing blow scores, drops loot and may drop a power-up.
    /// </summary>
    private void ResolveProjectilesVsEnemies(World world)
    {
        foreach (Projectile projectile in world.Projectiles)
        {
            if (projectile.Faction != Faction.Player || !projectile.IsAlive) continue;

            foreach (Enemy enemy in world.Enemies)
            {
                if (!enemy.IsAlive) continue;
                if (!Collision.Overlaps(projectile, enemy)) continue;
                if (!projectile.TryStrike(enemy)) continue;   // already pierced through this one

                // Crit roll: algebra on a uniform random against the crit stat.
                bool crit = _rng.NextDouble() < world.Player.Stats.CritChance;
                float damage = projectile.Damage * (crit ? GameBalance.CritMultiplier : 1f);

                bool destroyed = enemy.TakeDamage(damage);
                _feedback.OnEnemyHit(projectile.Position, projectile.Velocity.Normalized(),
                                     damage, enemy.AccentColor, crit);
                if (destroyed)
                    KillEnemy(world, enemy);

                if (!projectile.IsAlive) break;   // pierce charges exhausted
            }
        }
    }

    /// <summary>
    /// Blades orbiting the player during the ultimate slice any enemy they sweep
    /// through. Each blade holds a short per-enemy cooldown, so a sweep lands one hit
    /// instead of damaging every frame the two overlap.
    /// </summary>
    private void ResolveBladesVsEnemies(World world)
    {
        if (world.Blades.Count == 0) return;

        foreach (OrbitingBlade blade in world.Blades)
        {
            if (!blade.IsAlive) continue;

            foreach (Enemy enemy in world.Enemies)
            {
                if (!enemy.IsAlive) continue;
                if (!Collision.Overlaps(blade, enemy)) continue;
                if (!blade.TryStrike(enemy)) continue;      // still on cooldown for this enemy

                bool destroyed = enemy.TakeDamage(blade.Damage);
                Vector2 outward = (enemy.Position - world.Player.Position).Normalized();
                _feedback.OnEnemyHit(enemy.Position, outward, blade.Damage, enemy.AccentColor, false);
                if (destroyed)
                    KillEnemy(world, enemy);
            }
        }
    }

    /// <summary>Barrels stop any player shot that hits them; enough damage detonates them.</summary>
    private void ResolveProjectilesVsBarrels(World world)
    {
        foreach (Projectile projectile in world.Projectiles)
        {
            if (projectile.Faction != Faction.Player || !projectile.IsAlive) continue;

            foreach (Barrel barrel in world.Barrels)
            {
                if (!barrel.IsAlive) continue;
                if (!Collision.Overlaps(projectile, barrel)) continue;

                projectile.Kill();   // barrels absorb the shot regardless of pierce
                if (barrel.TakeDamage(projectile.Damage))
                    ExplodeBarrel(world, barrel);
                break;
            }
        }
    }

    /// <summary>
    /// Area blast with linear distance falloff: damage = max × (1 − distance/radius).
    /// Enemies caught in the blast can die (full kill rewards); a close player is hurt too.
    /// </summary>
    private void ExplodeBarrel(World world, Barrel barrel)
    {
        _feedback.OnBarrelExploded(barrel.Position);

        foreach (Enemy enemy in world.Enemies)
        {
            if (!enemy.IsAlive) continue;
            float distance = Vector2.Distance(enemy.Position, barrel.Position);
            if (distance > GameBalance.BarrelExplosionRadius) continue;

            float falloff = 1f - distance / GameBalance.BarrelExplosionRadius;
            if (enemy.TakeDamage(GameBalance.BarrelEnemyDamage * falloff))
                KillEnemy(world, enemy);
        }

        Player player = world.Player;
        float playerDistance = Vector2.Distance(player.Position, barrel.Position);
        if (playerDistance <= GameBalance.BarrelExplosionRadius)
        {
            float falloff = 1f - playerDistance / GameBalance.BarrelExplosionRadius;
            HurtPlayer(player, GameBalance.BarrelPlayerDamage * falloff);
        }
    }

    /// <summary>
    /// Shared kill pipeline: score, ultimate charge, feedback, XP gems and a power-up roll.
    /// </summary>
    private void KillEnemy(World world, Enemy enemy)
    {
        _score.RegisterKill(enemy.ScoreValue);
        _ultimate?.RegisterKill();
        _feedback.OnEnemyKilled(enemy);

        for (int i = 0; i < enemy.XpValue; i++)
            world.AddGem(new XpGem(enemy.Position, world.Player, _rng));

        if (_rng.NextDouble() < GameBalance.EnemyDropChance)
            world.AddPowerUp(_powerUps.Create(_powerUps.RandomKind(), enemy.Position));
    }

    /// <summary>Enemy shots that reach the player deal their damage and are consumed.</summary>
    private void ResolveEnemyProjectilesVsPlayer(World world)
    {
        Player player = world.Player;
        foreach (Projectile projectile in world.Projectiles)
        {
            if (projectile.Faction != Faction.Enemy || !projectile.IsAlive) continue;
            if (Collision.Overlaps(projectile, player))
            {
                HurtPlayer(player, projectile.Damage);
                projectile.Kill();
            }
        }
    }

    /// <summary>Applies damage and reports it, but only when the hit actually lands (no i-frames/shield).</summary>
    private void HurtPlayer(Player player, float damage)
    {
        if (player.IsInvulnerable || player.IsDead) return;
        player.TakeDamage(damage);
        _feedback.OnPlayerHurt(damage);
    }

    /// <summary>Power-ups within pickup range are collected: effect applied, points awarded.</summary>
    private void ResolvePlayerVsPowerUps(World world)
    {
        Player player = world.Player;
        foreach (PowerUp powerUp in world.PowerUps)
        {
            if (!powerUp.IsAlive) continue;
            if (Collision.Overlaps(player, powerUp))
            {
                powerUp.Collect(player);
                _score.RegisterPowerUp();
                _feedback.OnPowerUpCollected(powerUp, powerUp.Position);
                powerUp.Kill();
            }
        }
    }

    /// <summary>XP gems touching the player feed the level system.</summary>
    private void ResolvePlayerVsGems(World world)
    {
        Player player = world.Player;
        foreach (XpGem gem in world.Gems)
        {
            if (!gem.IsAlive) continue;
            if (Collision.Overlaps(player, gem))
            {
                _levels.AddXp(1);
                _feedback.OnXpCollected(gem.Position);
                gem.Kill();
            }
        }
    }
}
