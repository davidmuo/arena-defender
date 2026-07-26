using ArenaDefender.Core;

namespace ArenaDefender.Rendering;

/// <summary>
/// Geometry of the nine-slice UI panel, shared by the renderer that draws the frame
/// and the UI code that lays content out inside it.
/// </summary>
/// <remarks>
/// The panel's border is drawn from fixed corner art whose on-screen thickness scales
/// with the panel's shorter side. Because that thickness is not constant, any layout
/// that insets content by a hard-coded number will slide under the frame on some panel
/// sizes and float away from it on others. Both sides therefore derive their numbers
/// from <see cref="BorderThickness"/> here, so a panel's usable area is always correct
/// by construction.
/// </remarks>
public static class PanelMetrics
{
    /// <summary>Corner size in the source panel texture, in texels.</summary>
    public const int SourceCorner = 52;

    /// <summary>Clear space left between the inside of the frame and the content.</summary>
    public const float ContentPadding = 10f;

    /// <summary>
    /// On-screen thickness of the panel's drawn border for a panel of this size.
    /// </summary>
    /// <param name="size">Overall panel size in pixels.</param>
    /// <returns>Border thickness in pixels.</returns>
    public static float BorderThickness(Vector2 size) =>
        MathUtils.Clamp(MathF.Min(size.X, size.Y) * 0.28f, 10f, 26f);

    /// <summary>
    /// Distance from a panel edge to the first pixel content may safely occupy — the
    /// border thickness plus a little breathing room.
    /// </summary>
    /// <param name="size">Overall panel size in pixels.</param>
    /// <returns>Inset in pixels, applied to all four edges.</returns>
    public static float Inset(Vector2 size) => BorderThickness(size) + ContentPadding;

    /// <summary>Top-left corner of the area inside a panel that content may occupy.</summary>
    /// <param name="topLeft">Panel's top-left corner.</param>
    /// <param name="size">Overall panel size in pixels.</param>
    /// <returns>Top-left of the usable content area.</returns>
    public static Vector2 ContentOrigin(Vector2 topLeft, Vector2 size)
    {
        float inset = Inset(size);
        return topLeft + new Vector2(inset, inset);
    }

    /// <summary>Size of the area inside a panel that content may occupy.</summary>
    /// <param name="size">Overall panel size in pixels.</param>
    /// <returns>Usable width and height.</returns>
    public static Vector2 ContentSize(Vector2 size)
    {
        float inset = Inset(size);
        return new Vector2(MathF.Max(0f, size.X - inset * 2f), MathF.Max(0f, size.Y - inset * 2f));
    }

    /// <summary>
    /// Overall panel size needed to give <paramref name="content"/> room inside the frame.
    /// Use when the content dimensions are known and the panel should fit them.
    /// </summary>
    /// <param name="content">Required content width and height.</param>
    /// <returns>Panel size to pass to <c>DrawPanel</c>.</returns>
    public static Vector2 PanelSizeFor(Vector2 content)
    {
        // The inset depends on the panel size, which depends on the inset. Two passes
        // converge because the thickness is clamped and changes slowly with size.
        Vector2 size = content;
        for (int i = 0; i < 2; i++)
        {
            float inset = Inset(size);
            size = content + new Vector2(inset * 2f, inset * 2f);
        }
        return size;
    }
}
