using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using XnaVector2 = Microsoft.Xna.Framework.Vector2;

namespace ArenaDefender.Rendering;

/// <summary>Logical font sizes exposed by the renderer.</summary>
public enum FontSize
{
    /// <summary>Body text: HUD readouts, button labels and card descriptions.</summary>
    Normal,

    /// <summary>Large display text: the game title and screen headings.</summary>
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
    /// <summary>Width of the drawing surface in pixels.</summary>
    int ScreenWidth { get; }

    /// <summary>Height of the drawing surface in pixels.</summary>
    int ScreenHeight { get; }

    /// <summary>Draws a filled circle.</summary>
    /// <param name="center">Centre point.</param>
    /// <param name="radius">Radius in pixels.</param>
    /// <param name="color">Fill colour.</param>
    void FillCircle(Vector2 center, float radius, Color color);

    /// <summary>Draws a circle outline of the given stroke thickness.</summary>
    /// <param name="center">Centre point.</param>
    /// <param name="radius">Radius in pixels.</param>
    /// <param name="thickness">Stroke thickness in pixels.</param>
    /// <param name="color">Stroke colour.</param>
    void DrawCircleOutline(Vector2 center, float radius, float thickness, Color color);

    /// <summary>Draws a filled ellipse — used for the soft shadows under entities.</summary>
    /// <param name="center">Centre point.</param>
    /// <param name="radii">Horizontal and vertical radii.</param>
    /// <param name="color">Fill colour.</param>
    void FillEllipse(Vector2 center, Vector2 radii, Color color);

    /// <summary>Draws an axis-aligned filled rectangle.</summary>
    /// <param name="topLeft">Top-left corner.</param>
    /// <param name="size">Width and height in pixels.</param>
    /// <param name="color">Fill colour.</param>
    void FillRectangle(Vector2 topLeft, Vector2 size, Color color);

    /// <summary>Draws an axis-aligned rectangle outline.</summary>
    /// <param name="topLeft">Top-left corner.</param>
    /// <param name="size">Width and height in pixels.</param>
    /// <param name="thickness">Stroke thickness in pixels.</param>
    /// <param name="color">Stroke colour.</param>
    void DrawRectangleOutline(Vector2 topLeft, Vector2 size, float thickness, Color color);

    /// <summary>Draws a straight line segment.</summary>
    /// <param name="from">Start point.</param>
    /// <param name="to">End point.</param>
    /// <param name="thickness">Line thickness in pixels.</param>
    /// <param name="color">Line colour.</param>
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

    /// <summary>Draws text with its top-left corner at <paramref name="position"/>.</summary>
    /// <param name="text">Text to draw.</param>
    /// <param name="position">Top-left corner of the text block.</param>
    /// <param name="color">Text colour.</param>
    /// <param name="size">Logical font size.</param>
    /// <param name="scale">Extra scale factor applied to the font.</param>
    void DrawText(string text, Vector2 position, Color color, FontSize size = FontSize.Normal, float scale = 1f);

    /// <summary>Draws text centred horizontally and vertically on <paramref name="center"/>.</summary>
    /// <param name="text">Text to draw.</param>
    /// <param name="center">Point the text is centred on.</param>
    /// <param name="color">Text colour.</param>
    /// <param name="size">Logical font size.</param>
    /// <param name="scale">Extra scale factor applied to the font.</param>
    void DrawTextCentered(string text, Vector2 center, Color color, FontSize size = FontSize.Normal, float scale = 1f);

    /// <summary>Measures the pixel width and height the given text would occupy.</summary>
    /// <param name="text">Text to measure.</param>
    /// <param name="size">Logical font size.</param>
    /// <returns>Width and height in pixels.</returns>
    Vector2 MeasureText(string text, FontSize size = FontSize.Normal);
}

/// <summary>Small helpers for converting between the game's and MonoGame's vector types.</summary>
public static class VectorConversions
{
    /// <summary>Converts a game vector to MonoGame's vector type.</summary>
    /// <param name="v">Game-space vector.</param>
    public static XnaVector2 ToXna(this Vector2 v) => new(v.X, v.Y);

    /// <summary>Converts a MonoGame vector to the game's own vector type.</summary>
    /// <param name="v">MonoGame vector.</param>
    public static Vector2 ToGame(this XnaVector2 v) => new(v.X, v.Y);
}
