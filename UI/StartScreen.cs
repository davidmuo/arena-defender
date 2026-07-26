using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// The title screen: the game name and a short roster on a framed wooden panel, with
/// a Start button. Returns true from <see cref="Update"/> when the player begins.
/// </summary>
/// <remarks>
/// The panel's rows are stacked down from the top of its real content area (see
/// <see cref="PanelMetrics"/>) rather than placed at fixed offsets, and the tagline is
/// shrunk to fit the available width, so nothing can slide under the frame.
/// </remarks>
public sealed class StartScreen
{
    private const string Tagline = "Survive the endless waves. Defeat enemies. Grab power-ups.";

    private readonly Button _startButton;
    private readonly int _width;
    private readonly Vector2 _panelPos;
    private readonly Vector2 _panelSize;
    private readonly Vector2 _content;       // top-left of the usable area inside the frame
    private readonly Vector2 _contentSize;
    private float _pulse;

    /// <summary>Lays the title screen out for the given window size.</summary>
    /// <param name="screenWidth">Window width in pixels.</param>
    /// <param name="screenHeight">Window height in pixels.</param>
    public StartScreen(int screenWidth, int screenHeight)
    {
        _width = screenWidth;
        _panelSize = new Vector2(860, 604);
        _panelPos = new Vector2(screenWidth / 2f - _panelSize.X / 2f, screenHeight / 2f - _panelSize.Y / 2f);
        _content = PanelMetrics.ContentOrigin(_panelPos, _panelSize);
        _contentSize = PanelMetrics.ContentSize(_panelSize);

        _startButton = new Button("START", new Vector2(screenWidth / 2f, _content.Y + 322f),
                                  new Vector2(248, 68));
    }

    /// <summary>Updates the START button and reports whether the run should begin.</summary>
    /// <param name="input">This frame's input snapshot.</param>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    /// <returns>True on the frame the player starts the game.</returns>
    public bool Update(InputState input, float deltaTime)
    {
        _pulse += deltaTime;
        return _startButton.Update(input, deltaTime);
    }

    /// <summary>Draws the title, tagline, enemy roster, controls and the START button.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    public void Draw(IRenderer renderer)
    {
        float cx = _width / 2f;
        float top = _content.Y;

        renderer.DrawGlow(new Vector2(cx, top + 96f), 340f, ColorUtils.WithAlpha(new Color(120, 200, 90), 0.25f));
        renderer.FillRectangle(_panelPos + new Vector2(0f, 6f), _panelSize,
            ColorUtils.WithAlpha(Color.Black, 0.18f));
        renderer.DrawPanel(_panelPos, _panelSize, Color.White);

        // Title: two lines, each shrunk to the content width so they always clear the frame.
        TextLayout.DrawFitted(renderer, "ARENA", new Vector2(cx, top + 44f),
            new Color(74, 128, 58), _contentSize.X, FontSize.Title);
        TextLayout.DrawFitted(renderer, "DEFENDER", new Vector2(cx, top + 116f),
            new Color(60, 52, 74), _contentSize.X, FontSize.Title);

        // A rule under the title separates the heading from the body copy.
        float ruleWidth = _contentSize.X * 0.6f;
        renderer.FillRectangle(new Vector2(cx - ruleWidth * 0.5f, top + 168f), new Vector2(ruleWidth, 2f),
            ColorUtils.WithAlpha(new Color(150, 120, 80), 0.55f));

        TextLayout.DrawFitted(renderer, Tagline, new Vector2(cx, top + 204f),
            new Color(96, 82, 70), _contentSize.X * 0.94f);

        _startButton.Draw(renderer);

        float alpha = 0.55f + 0.45f * (0.5f + 0.5f * MathF.Sin(_pulse * 3f));
        TextLayout.DrawFitted(renderer, "Press ENTER or click START", new Vector2(cx, top + 388f),
            ColorUtils.WithAlpha(new Color(110, 92, 78), alpha), _contentSize.X * 0.8f);

        DrawRoster(renderer, cx, top + 458f);
    }

    /// <summary>A gallery of the actual enemy sprites with their names, evenly spaced.</summary>
    private void DrawRoster(IRenderer renderer, float cx, float rowY)
    {
        (string sprite, string name, float size)[] roster =
        {
            ("chaser", "CHASER", 46f),
            ("dasher", "DASHER", 42f),
            ("turret", "TURRET", 48f),
            ("brute", "BRUTE", 62f),
        };

        // Spacing is derived from the content width so the row always fits inside the
        // frame, whatever the panel size.
        float spacing = _contentSize.X / roster.Length;
        float startX = cx - spacing * (roster.Length - 1) / 2f;
        const float labelOffset = 52f;

        for (int i = 0; i < roster.Length; i++)
        {
            float bob = MathF.Sin(_pulse * 2.4f + i * 0.7f) * 4f;   // gentle idle hop, offset per slot
            var slot = new Vector2(startX + i * spacing, rowY + bob);

            renderer.FillEllipse(new Vector2(slot.X, rowY + 24f), new Vector2(22f, 7f), new Color(0, 0, 0, 70));
            renderer.DrawSprite(roster[i].sprite, slot, 0f, roster[i].size, Color.White);
            TextLayout.DrawFitted(renderer, roster[i].name, new Vector2(slot.X, rowY + labelOffset),
                new Color(96, 82, 70), spacing - 12f);
        }
    }
}
