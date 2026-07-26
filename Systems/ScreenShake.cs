using System;
using ArenaDefender.Core;

namespace ArenaDefender.Systems;

/// <summary>
/// Trauma-based screen shake. Gameplay events add "trauma"; the camera offset is
/// proportional to trauma <em>squared</em> (algebra: quadratic response makes small
/// hits subtle and big hits violent), decaying linearly over time.
/// </summary>
public sealed class ScreenShake
{
    private const float MaxOffset = 13f;   // pixels at full trauma
    private const float DecayPerSecond = 1.6f;

    private readonly Random _rng = new();
    private float _trauma;

    /// <summary>Current camera offset to apply to the world this frame.</summary>
    public Vector2 Offset { get; private set; }

    /// <summary>Adds shake energy; clamped so stacked hits can't exceed full shake.</summary>
    public void Add(float amount) => _trauma = MathUtils.Clamp(_trauma + amount, 0f, 1f);

    /// <summary>Decays trauma linearly and recomputes the current camera offset.</summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Update(float deltaTime)
    {
        _trauma = MathUtils.Clamp(_trauma - DecayPerSecond * deltaTime, 0f, 1f);
        float magnitude = _trauma * _trauma * MaxOffset;
        Offset = magnitude < 0.1f
            ? Vector2.Zero
            : new Vector2(
                ((float)_rng.NextDouble() * 2f - 1f) * magnitude,
                ((float)_rng.NextDouble() * 2f - 1f) * magnitude);
    }

    /// <summary>Clears all trauma and the current offset, for a new run.</summary>
    public void Reset()
    {
        _trauma = 0f;
        Offset = Vector2.Zero;
    }
}
