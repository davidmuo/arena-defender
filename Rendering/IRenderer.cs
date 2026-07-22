using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using XnaVector2 = Microsoft.Xna.Framework.Vector2;

namespace ArenaDefender.Rendering;

/// <summary>Logical font sizes exposed by the renderer.</summary>
public enum FontSize
{
    Normal,
    Title
}

/// <summary>
/// Drawing abstraction that hides the MonoGame <c>SpriteBatch</c> behind a small
/// set of primitive operations. Entities and UI depend on this interface, not on
/// MonoGame's rendering classes — an application of the Dependency Inversion and
/// Interface Segregation principles that also keeps the game logic testable.
/// </summary>
public interface IRenderer
{
    int ScreenWidth { get; }
    int ScreenHeight { get; }

    void FillCircle(Vector2 center, float radius, Color color);
    void DrawCircleOutline(Vector2 center, float radius, float thickness, Color color);
    void FillEllipse(Vector2 center, Vector2 radii, Color color);
    void FillRectangle(Vector2 topLeft, Vector2 size, Color color);
    void DrawRectangleOutline(Vector2 topLeft, Vector2 size, float thickness, Color color);
    void DrawLine(Vector2 from, Vector2 to, float thickness, Color color);

    /// <summary>
    /// Draws a named sprite (loaded from the Sprites folder) centred at
    /// <paramref name="center"/>, rotated by <paramref name="rotation"/> radians and
    /// scaled so its height equals <paramref name="targetSize"/> pixels. Unknown
    /// sprite ids fall back to a filled circle so a missing file never crashes.
    /// </summary>
    void DrawSprite(string spriteId, Vector2 center, float rotation, float targetSize, Color tint);

    /// <summary>
    /// Like <see cref="DrawSprite"/>, but with an extra scale factor applied
    /// laterally (across the sprite's facing axis). Values oscillating around 1
    /// produce the walk-cycle squash-and-stretch animation.
    /// </summary>
    void DrawSpriteStretched(string spriteId, Vector2 center, float rotation, float targetSize,
                             float lateralStretch, Color tint);

    /// <summary>Draws a filled rectangle rotated about its centre (XP gems, hazard stripes).</summary>
    void FillRotatedRect(Vector2 center, Vector2 size, float rotation, Color color);

    /// <summary>Draws a soft radial glow — used for projectiles, explosions and pickups.</summary>
    void DrawGlow(Vector2 center, float radius, Color color);

    /// <summary>
    /// Draws a nine-slice UI panel (the framed "panel" sprite) stretched to
    /// <paramref name="size"/> without distorting its rounded corners. Falls back to
    /// a filled rectangle if the panel sprite is missing.
    /// </summary>
    void DrawPanel(Vector2 topLeft, Vector2 size, Color tint);

    /// <summary>Draws a full-screen vignette (radial darkening) tinted with <paramref name="color"/>.</summary>
    void DrawVignette(Color color);

    void DrawText(string text, Vector2 position, Color color, FontSize size = FontSize.Normal, float scale = 1f);
    void DrawTextCentered(string text, Vector2 center, Color color, FontSize size = FontSize.Normal, float scale = 1f);
    Vector2 MeasureText(string text, FontSize size = FontSize.Normal);
}

/// <summary>Small helpers for converting between the game's and MonoGame's vector types.</summary>
public static class VectorConversions
{
    public static XnaVector2 ToXna(this Vector2 v) => new(v.X, v.Y);
    public static Vector2 ToGame(this XnaVector2 v) => new(v.X, v.Y);
}
