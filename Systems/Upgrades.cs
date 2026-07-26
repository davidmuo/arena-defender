using System;
using System.Collections.Generic;
using ArenaDefender.Config;
using ArenaDefender.Entities;

namespace ArenaDefender.Systems;

/// <summary>
/// One purchasable level-up upgrade: display info, an availability rule (so
/// capped upgrades stop being offered) and the effect it applies to the player.
/// </summary>
public sealed class UpgradeDefinition
{
    /// <summary>Short display name shown on the upgrade card.</summary>
    public string Name { get; }
    /// <summary>One-line explanation of the effect, shown under the name.</summary>
    public string Description { get; }
    /// <summary>Predicate deciding whether this upgrade may still be offered (false once capped).</summary>
    public Func<Player, bool> IsAvailable { get; }
    /// <summary>Action that applies this upgrade's effect to the player.</summary>
    public Action<Player> Apply { get; }

    /// <summary>Creates an upgrade definition.</summary>
    /// <param name="name">Display name.</param>
    /// <param name="description">One-line description of the effect.</param>
    /// <param name="isAvailable">Predicate returning false once the upgrade is capped.</param>
    /// <param name="apply">Action applying the effect to the player.</param>
    public UpgradeDefinition(string name, string description,
                             Func<Player, bool> isAvailable, Action<Player> apply)
    {
        Name = name;
        Description = description;
        IsAvailable = isAvailable;
        Apply = apply;
    }
}

/// <summary>
/// The pool of upgrades offered on level-up. Adding a new upgrade is one entry
/// here — nothing else changes (Open/Closed, mirroring the entity factories).
/// </summary>
public sealed class UpgradePool
{
    private readonly List<UpgradeDefinition> _all = new()
    {
        new UpgradeDefinition("DAMAGE", $"Projectile damage +{GameBalance.UpgradeDamageBonus:P0}",
            _ => true,
            p => p.Stats.DamageMultiplier += GameBalance.UpgradeDamageBonus),

        new UpgradeDefinition("FIRE RATE", $"Shoot {GameBalance.UpgradeFireRateBonus:P0} faster",
            _ => true,
            p => p.Stats.FireRateMultiplier += GameBalance.UpgradeFireRateBonus),

        new UpgradeDefinition("MULTI-SHOT", "+1 projectile per shot",
            p => p.Stats.MultiShot < GameBalance.MaxMultiShot,
            p => p.Stats.MultiShot++),

        new UpgradeDefinition("PIERCE", "Shots pierce +1 enemy",
            p => p.Stats.Pierce < GameBalance.MaxPierce,
            p => p.Stats.Pierce++),

        new UpgradeDefinition("VITALITY", $"+{GameBalance.UpgradeMaxHealthBonus:0} max HP, healed",
            _ => true,
            p => p.IncreaseMaxHealth(GameBalance.UpgradeMaxHealthBonus)),

        new UpgradeDefinition("SWIFTNESS", $"Move {GameBalance.UpgradeSpeedBonus:P0} faster",
            _ => true,
            p => p.Stats.SpeedMultiplier += GameBalance.UpgradeSpeedBonus),

        new UpgradeDefinition("CRITICAL", $"+{GameBalance.UpgradeCritBonus:P0} crit chance",
            p => p.Stats.CritChance < GameBalance.MaxCritChance,
            p => p.Stats.CritChance += GameBalance.UpgradeCritBonus),

        new UpgradeDefinition("MAGNETISM", $"+{GameBalance.UpgradeMagnetBonus:P0} XP pickup range",
            _ => true,
            p => p.Stats.MagnetMultiplier += GameBalance.UpgradeMagnetBonus),
    };

    /// <summary>Picks three distinct upgrades the player is still eligible for.</summary>
    public UpgradeDefinition[] PickThree(Random rng, Player player)
    {
        var eligible = _all.FindAll(u => u.IsAvailable(player));
        // Fisher–Yates partial shuffle, then take the first three.
        for (int i = eligible.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (eligible[i], eligible[j]) = (eligible[j], eligible[i]);
        }
        int count = Math.Min(3, eligible.Count);
        return eligible.GetRange(0, count).ToArray();
    }
}
