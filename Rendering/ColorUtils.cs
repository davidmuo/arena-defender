using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Rendering;

/// <summary>
/// Colour helpers built on scalar linear interpolation. Used for the health-bar
/// colour gradient, hit flashes, screen fades and difficulty tinting — several
/// of the game's required Lerp applications.
/// </summary>
public static class ColorUtils
{
    /// <summary>
    /// Linearly interpolates each colour channel independently. t = 0 returns a,
    /// t = 1 returns b. This is Lerp applied to colour transitions.
    /// </summary>
    public static Color Lerp(Color a, Color b, float t)
    {
        t = MathUtils.Clamp(t, 0f, 1f);
        return new Color(
            (int)MathUtils.Lerp(a.R, b.R, t),
            (int)MathUtils.Lerp(a.G, b.G, t),
            (int)MathUtils.Lerp(a.B, b.B, t),
            (int)MathUtils.Lerp(a.A, b.A, t));
    }

    /// <summary>Returns the colour with its alpha scaled to <paramref name="alpha"/> in [0,1].</summary>
    public static Color WithAlpha(Color color, float alpha) =>
        color * MathUtils.Clamp(alpha, 0f, 1f);
}
