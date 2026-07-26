using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// Text-placement helpers shared by the menus and the HUD.
/// </summary>
/// <remarks>
/// The pixel font is wide, so a label that fits one panel can overflow another. These
/// helpers measure first and either shrink the text to the space available or align it
/// from a measured edge, which keeps every screen correct without hand-tuned offsets.
/// </remarks>
public static class TextLayout
{
    /// <summary>
    /// Scale factor that makes <paramref name="text"/> fit within
    /// <paramref name="maxWidth"/>, never enlarging beyond <paramref name="maxScale"/>.
    /// </summary>
    /// <param name="renderer">Renderer used to measure the text.</param>
    /// <param name="text">Text to measure.</param>
    /// <param name="maxWidth">Width available, in pixels.</param>
    /// <param name="size">Logical font size the text will be drawn at.</param>
    /// <param name="maxScale">Upper bound on the returned scale.</param>
    /// <returns>A scale in (0, <paramref name="maxScale"/>].</returns>
    public static float FitScale(IRenderer renderer, string text, float maxWidth,
                                 FontSize size = FontSize.Normal, float maxScale = 1f)
    {
        float width = renderer.MeasureText(text, size).X;
        if (width <= 0f) return maxScale;
        return MathF.Min(maxScale, maxWidth / width);
    }

    /// <summary>
    /// Draws text centred on <paramref name="center"/>, shrunk if necessary so it fits
    /// within <paramref name="maxWidth"/>.
    /// </summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="center">Point the text is centred on.</param>
    /// <param name="color">Text colour.</param>
    /// <param name="maxWidth">Width available, in pixels.</param>
    /// <param name="size">Logical font size.</param>
    /// <param name="maxScale">Scale used when the text already fits.</param>
    public static void DrawFitted(IRenderer renderer, string text, Vector2 center, Color color,
                                  float maxWidth, FontSize size = FontSize.Normal, float maxScale = 1f)
    {
        float scale = FitScale(renderer, text, maxWidth, size, maxScale);
        renderer.DrawTextCentered(text, center, color, size, scale);
    }

    /// <summary>Draws text left-aligned at x and vertically centred on centerY.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="x">Left edge of the text.</param>
    /// <param name="centerY">Vertical centre line.</param>
    /// <param name="color">Text colour.</param>
    public static void DrawLeft(IRenderer renderer, string text, float x, float centerY, Color color)
    {
        Vector2 m = renderer.MeasureText(text);
        renderer.DrawText(text, new Vector2(x, centerY - m.Y * 0.5f), color);
    }

    /// <summary>Draws text ending at rightX and vertically centred on centerY.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="rightX">Right edge the text ends at.</param>
    /// <param name="centerY">Vertical centre line.</param>
    /// <param name="color">Text colour.</param>
    public static void DrawRight(IRenderer renderer, string text, float rightX, float centerY, Color color)
    {
        Vector2 m = renderer.MeasureText(text);
        renderer.DrawText(text, new Vector2(rightX - m.X, centerY - m.Y * 0.5f), color);
    }
}
