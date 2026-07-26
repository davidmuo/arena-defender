using ArenaDefender.Config;
using ArenaDefender.Core;

namespace ArenaDefender.Systems;

/// <summary>
/// Tracks the player's ultimate ("power") meter: a 0..1 charge that fills from
/// surviving and from defeating enemies, and which can be spent once full to unleash
/// the orbiting blades.
/// </summary>
/// <remarks>
/// Kept as pure logic with no framework or entity dependencies so the charge/spend
/// rules can be unit-tested directly — the controller owns what *happens* when the
/// ultimate fires, this class owns only whether it may.
/// </remarks>
public sealed class UltimateSystem
{
    /// <summary>Current charge in the range 0..1; the ultimate is ready at 1.</summary>
    public float Charge { get; private set; }

    /// <summary>True once the meter is full and the ultimate may be spent.</summary>
    public bool IsReady => Charge >= 1f;

    /// <summary>Seconds of blade time remaining, or zero when the ultimate is not active.</summary>
    public float ActiveRemaining { get; private set; }

    /// <summary>True while the blades are orbiting.</summary>
    public bool IsActive => ActiveRemaining > 0f;

    /// <summary>
    /// Accrues passive charge for time survived and counts down an active ultimate.
    /// </summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Update(float deltaTime)
    {
        AddCharge(GameBalance.UltimateChargePerSecond * deltaTime);
        if (ActiveRemaining > 0f)
            ActiveRemaining = MathF.Max(0f, ActiveRemaining - deltaTime);
    }

    /// <summary>Adds charge, clamped so the meter never exceeds full.</summary>
    /// <param name="amount">Charge to add, in the same 0..1 scale as <see cref="Charge"/>.</param>
    public void AddCharge(float amount)
    {
        if (amount <= 0f) return;
        Charge = MathUtils.Clamp(Charge + amount, 0f, 1f);
    }

    /// <summary>Adds the fixed charge awarded for defeating one enemy.</summary>
    public void RegisterKill() => AddCharge(GameBalance.UltimateChargePerKill);

    /// <summary>
    /// Spends a full meter to start the ultimate. Does nothing when the meter is not
    /// full or the ultimate is already running, so a mashed key cannot stack blades.
    /// </summary>
    /// <returns>True when the ultimate started this call.</returns>
    public bool TryActivate()
    {
        if (!IsReady || IsActive) return false;
        Charge = 0f;
        ActiveRemaining = GameBalance.UltimateDuration;
        return true;
    }

    /// <summary>Clears the meter and any active ultimate, for a new run.</summary>
    public void Reset()
    {
        Charge = 0f;
        ActiveRemaining = 0f;
    }
}
