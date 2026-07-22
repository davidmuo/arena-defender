using System.Collections.Generic;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Entities.Enemies;
using ArenaDefender.Entities.PowerUps;
using ArenaDefender.Rendering;

namespace ArenaDefender.Game;

/// <summary>
/// The mutable state of a single play session: the player and the live lists of
/// enemies, projectiles, power-ups, XP gems and barrels. It knows how to advance
/// and draw its contents and how to remove "dead" objects, but it deliberately
/// holds no rules about scoring, spawning or collisions — those belong to
/// dedicated systems (Single Responsibility Principle).
/// </summary>
public sealed class World
{
    public Player Player { get; }
    public List<Enemy> Enemies { get; } = new();
    public List<Projectile> Projectiles { get; } = new();
    public List<PowerUp> PowerUps { get; } = new();
    public List<XpGem> Gems { get; } = new();
    public List<Barrel> Barrels { get; } = new();

    public World(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        Player = player;
    }

    public void AddEnemy(Enemy enemy) => Enemies.Add(enemy);
    public void AddProjectile(Projectile projectile) => Projectiles.Add(projectile);
    public void AddPowerUp(PowerUp powerUp) => PowerUps.Add(powerUp);
    public void AddGem(XpGem gem) => Gems.Add(gem);
    public void AddBarrel(Barrel barrel) => Barrels.Add(barrel);

    /// <summary>Advances every entity, spawns their emitted projectiles, and fires the player's weapon.</summary>
    public void UpdateEntities(float deltaTime, Systems.IGameFeedback? feedback = null)
    {
        Player.Update(deltaTime);

        // Player weapon: one volley per frame at most, gated by the weapon cooldown.
        List<Projectile>? volley = Player.TryShoot();
        if (volley is not null)
        {
            Projectiles.AddRange(volley);
            // One muzzle flash / shot report per volley, at the first projectile.
            feedback?.OnPlayerShot(volley[0].Position, volley[0].Velocity.Normalized());
        }

        // Snapshot count so newly spawned enemy shots aren't updated twice this frame.
        int enemyCount = Enemies.Count;
        for (int i = 0; i < enemyCount; i++)
        {
            Enemy enemy = Enemies[i];
            enemy.Update(deltaTime);
            foreach (Projectile shot in enemy.DrainPendingShots())
                Projectiles.Add(shot);
        }

        foreach (Projectile projectile in Projectiles) projectile.Update(deltaTime);
        foreach (PowerUp powerUp in PowerUps) powerUp.Update(deltaTime);
        foreach (XpGem gem in Gems) gem.Update(deltaTime);
        foreach (Barrel barrel in Barrels) barrel.Update(deltaTime);
    }

    /// <summary>Removes every object flagged as no-longer-alive. Called once per frame.</summary>
    public void RemoveDead()
    {
        Enemies.RemoveAll(e => !e.IsAlive);
        Projectiles.RemoveAll(p => !p.IsAlive);
        PowerUps.RemoveAll(p => !p.IsAlive);
        Gems.RemoveAll(g => !g.IsAlive);
        Barrels.RemoveAll(b => !b.IsAlive);
    }

    /// <summary>Draws the world back-to-front: ground objects first, the player last.</summary>
    public void Draw(IRenderer renderer)
    {
        foreach (Barrel barrel in Barrels) barrel.Draw(renderer);
        foreach (PowerUp powerUp in PowerUps) powerUp.Draw(renderer);
        foreach (XpGem gem in Gems) gem.Draw(renderer);
        foreach (Enemy enemy in Enemies) enemy.Draw(renderer);
        foreach (Projectile projectile in Projectiles) projectile.Draw(renderer);
        Player.Draw(renderer);
    }
}
