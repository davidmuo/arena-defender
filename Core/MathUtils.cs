using System;

namespace ArenaDefender.Core;

/// <summary>
/// Scalar mathematics helpers shared across the game: clamping, and the scalar
/// linear-interpolation routines that animate the HUD, colours and fades.
/// </summary>
public static class MathUtils
{
    /// <summary>Clamps <paramref name="value"/> to the inclusive [min, max] range.</summary>
    public static float Clamp(float value, float min, float max) =>
        value < min ? min : (value > max ? max : value);

    /// <summary>
    /// Scalar linear interpolation. Returns a when t = 0 and b when t = 1.
    /// The backbone of every smooth transition in the UI.
    /// </summary>
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>
    /// Frame-rate independent easing towards a target. <paramref name="smoothing"/>
    /// is roughly "fraction of the remaining gap closed per second". Internally
    /// this is repeated Lerp, made stable for any delta time.
    /// </summary>
    public static float SmoothTowards(float current, float target, float smoothing, float dt)
    {
        float t = 1f - MathF.Pow(1f - Clamp(smoothing, 0f, 1f), dt * 60f);
        return Lerp(current, target, t);
    }

    /// <summary>Maps a value from one range to another (used for difficulty curves).</summary>
    public static float Remap(float value, float inMin, float inMax, float outMin, float outMax)
    {
        float t = (value - inMin) / (inMax - inMin);
        return Lerp(outMin, outMax, Clamp(t, 0f, 1f));
    }
}
