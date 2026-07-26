using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using Matrix = Microsoft.Xna.Framework.Matrix;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using MathHelper = Microsoft.Xna.Framework.MathHelper;
using XnaVector2 = Microsoft.Xna.Framework.Vector2;

namespace ArenaDefender.Rendering;

/// <summary>
/// Concrete <see cref="IRenderer"/> backed by a MonoGame <see cref="SpriteBatch"/>.
/// Loads every PNG in the <c>Sprites</c> folder at start-up (Kenney CC0 art) and
/// procedurally builds the primitive textures it needs (pixel, anti-aliased disc,
/// radial glow, vignette). Supports a camera offset on <see cref="Begin(Vector2)"/>
/// so the whole world can be screen-shaken while the UI stays still. This is the
/// only class that touches MonoGame's rendering API — everything else talks to
/// <see cref="IRenderer"/>.
/// </summary>
public sealed class SpriteBatchRenderer : IRenderer
{
    private const int CircleTexSize = 256;
    private const int GlowTexSize = 256;

    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly Texture2D _circle;
    private readonly Texture2D _glow;
    private readonly Texture2D _vignette;
    private readonly SpriteFont _font;
    private readonly SpriteFont _titleFont;
    private readonly Dictionary<string, Texture2D> _sprites = new();

    /// <inheritdoc />
    public int ScreenWidth { get; }

    /// <inheritdoc />
    public int ScreenHeight { get; }

    /// <summary>
    /// Builds the renderer, generating the primitive textures (pixel, anti-aliased
    /// disc, radial glow and vignette) procedurally and loading every PNG in the
    /// <c>Sprites</c> folder. Unreadable sprite files are skipped rather than fatal.
    /// </summary>
    /// <param name="device">Graphics device used to create textures and the sprite batch.</param>
    /// <param name="font">Font used for <see cref="FontSize.Normal"/> text.</param>
    /// <param name="titleFont">Font used for <see cref="FontSize.Title"/> text.</param>
    /// <param name="screenWidth">Back-buffer width in pixels.</param>
    /// <param name="screenHeight">Back-buffer height in pixels.</param>
    public SpriteBatchRenderer(GraphicsDevice device, SpriteFont font, SpriteFont titleFont,
                               int screenWidth, int screenHeight)
    {
        _spriteBatch = new SpriteBatch(device);
        _font = font;
        _titleFont = titleFont;
        ScreenWidth = screenWidth;
        ScreenHeight = screenHeight;

        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _circle = BuildCircleTexture(device);
        _glow = BuildGlowTexture(device);
        _vignette = BuildVignetteTexture(device, screenWidth, screenHeight);
        LoadSprites(device);
    }

    /// <summary>Loads every PNG under <c>Sprites/</c> next to the executable.</summary>
    private void LoadSprites(GraphicsDevice device)
    {
        string dir = Path.Combine(System.AppContext.BaseDirectory, "Sprites");
        if (!Directory.Exists(dir)) return;

        foreach (string file in Directory.GetFiles(dir, "*.png"))
        {
            try
            {
                string id = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                _sprites[id] = Texture2D.FromFile(device, file);
            }
            catch (Exception ex)
            {
                // A single unreadable sprite shouldn't stop the game — DrawSprite
                // falls back to a placeholder circle for any id that failed to load.
                Console.Error.WriteLine($"Could not load sprite '{file}': {ex.Message}");
            }
        }
    }

    /// <summary>Creates a white disc with a one-pixel anti-aliased edge.</summary>
    private static Texture2D BuildCircleTexture(GraphicsDevice device)
    {
        var texture = new Texture2D(device, CircleTexSize, CircleTexSize);
        var data = new Color[CircleTexSize * CircleTexSize];
        float radius = CircleTexSize / 2f;

        for (int y = 0; y < CircleTexSize; y++)
        {
            for (int x = 0; x < CircleTexSize; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                float coverage = MathUtils.Clamp(radius - distance, 0f, 1f); // soft edge
                data[y * CircleTexSize + x] = new Color(1f, 1f, 1f, coverage);
            }
        }
        texture.SetData(data);
        return texture;
    }

    /// <summary>Creates a soft radial glow: alpha falls off with the square of distance.</summary>
    private static Texture2D BuildGlowTexture(GraphicsDevice device)
    {
        var texture = new Texture2D(device, GlowTexSize, GlowTexSize);
        var data = new Color[GlowTexSize * GlowTexSize];
        float radius = GlowTexSize / 2f;

        for (int y = 0; y < GlowTexSize; y++)
        {
            for (int x = 0; x < GlowTexSize; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float t = MathUtils.Clamp(MathF.Sqrt(dx * dx + dy * dy) / radius, 0f, 1f);
                float alpha = (1f - t) * (1f - t);   // quadratic falloff = soft halo
                data[y * GlowTexSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetData(data);
        return texture;
    }

    /// <summary>Creates a screen-sized radial vignette (transparent centre, opaque corners).</summary>
    private static Texture2D BuildVignetteTexture(GraphicsDevice device, int width, int height)
    {
        // Quarter resolution is plenty for a smooth gradient; it gets stretched.
        int w = width / 4, h = height / 4;
        var texture = new Texture2D(device, w, h);
        var data = new Color[w * h];
        float cx = w / 2f, cy = h / 2f;
        float maxDist = MathF.Sqrt(cx * cx + cy * cy);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / cx, dy = (y - cy) / cy;
                float t = MathUtils.Clamp(MathF.Sqrt(dx * dx + dy * dy) - 0.55f, 0f, 1f) / 0.45f;
                float alpha = MathUtils.Clamp(t * t, 0f, 1f);
                data[y * w + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetData(data);
        return texture;
    }

    /// <summary>Begins a batch with the given camera offset (used for screen shake).</summary>
    public void Begin(Vector2 cameraOffset)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied,
                           SamplerState.LinearClamp, null, null, null,
                           Matrix.CreateTranslation(cameraOffset.X, cameraOffset.Y, 0f));
    }

    /// <summary>Begins an unshaken batch (UI pass).</summary>
    public void Begin() => Begin(Vector2.Zero);

    /// <summary>Ends the current batch and flushes it to the graphics device.</summary>
    public void End() => _spriteBatch.End();

    /// <inheritdoc />
    public void FillCircle(Vector2 center, float radius, Color color)
    {
        float scale = radius * 2f / CircleTexSize;
        _spriteBatch.Draw(_circle, new XnaVector2(center.X, center.Y), null, color, 0f,
                          new XnaVector2(CircleTexSize / 2f), scale, SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void FillEllipse(Vector2 center, Vector2 radii, Color color)
    {
        var scale = new XnaVector2(radii.X * 2f / CircleTexSize, radii.Y * 2f / CircleTexSize);
        _spriteBatch.Draw(_circle, new XnaVector2(center.X, center.Y), null, color, 0f,
                          new XnaVector2(CircleTexSize / 2f), scale, SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void DrawGlow(Vector2 center, float radius, Color color)
    {
        float scale = radius * 2f / GlowTexSize;
        _spriteBatch.Draw(_glow, new XnaVector2(center.X, center.Y), null, color, 0f,
                          new XnaVector2(GlowTexSize / 2f), scale, SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void DrawPanel(Vector2 topLeft, Vector2 size, Color tint)
    {
        if (!_sprites.TryGetValue("panel", out Texture2D? tex))
        {
            FillRectangle(topLeft, size, tint);
            return;
        }

        // Nine-slice: fixed corner in the source art, drawn at a slim screen corner
        // so the rounded border keeps its shape at any panel size. The thickness comes
        // from PanelMetrics so UI layout can inset content by exactly the same amount.
        const int src = PanelMetrics.SourceCorner;
        int dst = (int)PanelMetrics.BorderThickness(size);

        int x0 = (int)topLeft.X, y0 = (int)topLeft.Y;
        int w = (int)size.X, h = (int)size.Y;
        int tw = tex.Width, th = tex.Height;
        int smx = tw - 2 * src, smy = th - 2 * src;         // source middle spans
        int dmx = w - 2 * dst, dmy = h - 2 * dst;           // dest middle spans

        void Slice(int dx, int dy, int dw, int dh, int sx, int sy, int sw, int sh) =>
            _spriteBatch.Draw(tex, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), tint);

        // Corners
        Slice(x0, y0, dst, dst, 0, 0, src, src);
        Slice(x0 + w - dst, y0, dst, dst, tw - src, 0, src, src);
        Slice(x0, y0 + h - dst, dst, dst, 0, th - src, src, src);
        Slice(x0 + w - dst, y0 + h - dst, dst, dst, tw - src, th - src, src, src);
        // Edges
        Slice(x0 + dst, y0, dmx, dst, src, 0, smx, src);                     // top
        Slice(x0 + dst, y0 + h - dst, dmx, dst, src, th - src, smx, src);    // bottom
        Slice(x0, y0 + dst, dst, dmy, 0, src, src, smy);                     // left
        Slice(x0 + w - dst, y0 + dst, dst, dmy, tw - src, src, src, smy);    // right
        // Centre
        Slice(x0 + dst, y0 + dst, dmx, dmy, src, src, smx, smy);
    }

    /// <inheritdoc />
    public void DrawVignette(Color color) =>
        _spriteBatch.Draw(_vignette, new Rectangle(0, 0, ScreenWidth, ScreenHeight), color);

    /// <inheritdoc />
    public void DrawSprite(string spriteId, Vector2 center, float rotation, float targetSize, Color tint) =>
        DrawSpriteStretched(spriteId, center, rotation, targetSize, 1f, tint);

    /// <inheritdoc />
    public void DrawSpriteStretched(string spriteId, Vector2 center, float rotation, float targetSize,
                                    float lateralStretch, Color tint)
    {
        if (!_sprites.TryGetValue(spriteId, out Texture2D? texture))
        {
            FillCircle(center, targetSize * 0.5f, tint);   // safe fallback
            return;
        }

        float scale = targetSize / texture.Height;
        // Scale is applied in the sprite's local space before rotation, so Y is
        // always "across the facing direction" — perfect for squash & stretch.
        var scaleVec = new XnaVector2(scale, scale * lateralStretch);
        _spriteBatch.Draw(texture, new XnaVector2(center.X, center.Y), null, tint, rotation,
                          new XnaVector2(texture.Width / 2f, texture.Height / 2f),
                          scaleVec, SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void FillRotatedRect(Vector2 center, Vector2 size, float rotation, Color color)
    {
        _spriteBatch.Draw(_pixel, new XnaVector2(center.X, center.Y), null, color, rotation,
                          new XnaVector2(0.5f, 0.5f), new XnaVector2(size.X, size.Y),
                          SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void DrawCircleOutline(Vector2 center, float radius, float thickness, Color color)
    {
        // Approximate the ring with straight segments — enough for our small radii.
        int segments = System.Math.Max(16, (int)(radius * 0.7f));
        float step = MathHelper.TwoPi / segments;
        Vector2 prev = center + Vector2.FromAngle(0f) * radius;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = center + Vector2.FromAngle(step * i) * radius;
            DrawLine(prev, next, thickness, color);
            prev = next;
        }
    }

    /// <inheritdoc />
    public void FillRectangle(Vector2 topLeft, Vector2 size, Color color)
    {
        _spriteBatch.Draw(_pixel, new Rectangle((int)topLeft.X, (int)topLeft.Y, (int)size.X, (int)size.Y), color);
    }

    /// <inheritdoc />
    public void DrawRectangleOutline(Vector2 topLeft, Vector2 size, float thickness, Color color)
    {
        Vector2 tr = topLeft + new Vector2(size.X, 0);
        Vector2 bl = topLeft + new Vector2(0, size.Y);
        Vector2 br = topLeft + size;
        DrawLine(topLeft, tr, thickness, color);
        DrawLine(tr, br, thickness, color);
        DrawLine(br, bl, thickness, color);
        DrawLine(bl, topLeft, thickness, color);
    }

    /// <inheritdoc />
    public void DrawLine(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Vector2 edge = to - from;
        float length = edge.Length;
        if (length < 1e-4f) return;
        float angle = MathF.Atan2(edge.Y, edge.X);
        _spriteBatch.Draw(_pixel, new XnaVector2(from.X, from.Y), null, color, angle,
                          new XnaVector2(0f, 0.5f), new XnaVector2(length, thickness),
                          SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void DrawText(string text, Vector2 position, Color color, FontSize size = FontSize.Normal, float scale = 1f)
    {
        SpriteFont font = size == FontSize.Title ? _titleFont : _font;
        _spriteBatch.DrawString(font, text, new XnaVector2(position.X, position.Y), color, 0f,
                                XnaVector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public void DrawTextCentered(string text, Vector2 center, Color color, FontSize size = FontSize.Normal, float scale = 1f)
    {
        SpriteFont font = size == FontSize.Title ? _titleFont : _font;
        XnaVector2 measured = font.MeasureString(text) * scale;
        var pos = new XnaVector2(center.X - measured.X / 2f, center.Y - measured.Y / 2f);
        _spriteBatch.DrawString(font, text, pos, color, 0f, XnaVector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <inheritdoc />
    public Vector2 MeasureText(string text, FontSize size = FontSize.Normal)
    {
        SpriteFont font = size == FontSize.Title ? _titleFont : _font;
        XnaVector2 m = font.MeasureString(text);
        return new Vector2(m.X, m.Y);
    }
}
