using ArenaDefender.Core;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// The level-up interruption: play pauses and three upgrade cards are offered on
/// framed wooden panels. Hover highlight, a "pop" scale and a selection arrow all
/// animate with Lerp; clicking a card returns the chosen upgrade.
/// </summary>
public sealed class UpgradeScreen
{
    private const float CardWidth = 300f;
    private const float CardHeight = 250f;
    private const float CardSpacing = 328f;

    private readonly UpgradeDefinition[] _choices;
    private readonly float[] _hover;
    private readonly int _width;
    private readonly int _height;
    private float _appear;

    /// <summary>Lays out one card per offered upgrade, centred in the window.</summary>
    /// <param name="choices">The upgrades offered this level-up, normally three.</param>
    /// <param name="width">Window width in pixels.</param>
    /// <param name="height">Window height in pixels.</param>
    public UpgradeScreen(UpgradeDefinition[] choices, int width, int height)
    {
        _choices = choices;
        _hover = new float[choices.Length];
        _width = width;
        _height = height;
    }

    private Vector2 CardCenter(int index)
    {
        float startX = _width / 2f - CardSpacing * (_choices.Length - 1) / 2f;
        return new Vector2(startX + index * CardSpacing, _height * 0.54f);
    }

    private bool CardContains(int index, Vector2 point)
    {
        Vector2 c = CardCenter(index);
        return MathF.Abs(point.X - c.X) <= CardWidth / 2f &&
               MathF.Abs(point.Y - c.Y) <= CardHeight / 2f;
    }

    /// <summary>Animates the cards and returns the upgrade the player clicked, if any.</summary>
    /// <param name="input">This frame's input snapshot.</param>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    /// <returns>The chosen upgrade, or null while the player is still deciding.</returns>
    public UpgradeDefinition? Update(InputState input, float deltaTime)
    {
        _appear = MathUtils.SmoothTowards(_appear, 1f, 0.3f, deltaTime);
        for (int i = 0; i < _choices.Length; i++)
        {
            bool hovered = CardContains(i, input.AimPosition);
            _hover[i] = MathUtils.SmoothTowards(_hover[i], hovered ? 1f : 0f, 0.4f, deltaTime);
            if (hovered && input.ClickPressed)
                return _choices[i];
        }
        return null;
    }

    /// <summary>Draws the dimmed backdrop, heading and the upgrade cards, animated with Lerp.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    public void Draw(IRenderer renderer)
    {
        renderer.FillRectangle(Vector2.Zero, new Vector2(_width, _height),
            ColorUtils.WithAlpha(Color.Black, 0.76f * _appear));

        float cx = _width / 2f;
        renderer.DrawGlow(new Vector2(cx, _height * 0.24f), 300f,
            ColorUtils.WithAlpha(new Color(120, 235, 120), 0.25f * _appear));
        renderer.DrawTextCentered("LEVEL UP!", new Vector2(cx, _height * 0.22f),
            ColorUtils.WithAlpha(new Color(150, 240, 130), _appear), FontSize.Title);
        renderer.DrawTextCentered("Choose an upgrade",
            new Vector2(cx, _height * 0.31f), ColorUtils.WithAlpha(new Color(210, 222, 232), _appear));

        for (int i = 0; i < _choices.Length; i++)
            DrawCard(renderer, i);
    }

    private void DrawCard(IRenderer renderer, int index)
    {
        UpgradeDefinition upgrade = _choices[index];
        float hover = _hover[index];

        Vector2 center = CardCenter(index) + new Vector2(0f, MathUtils.Lerp(40f, 0f, _appear));
        var size = new Vector2(CardWidth, CardHeight) * (1f + 0.05f * hover);
        Vector2 topLeft = center - size * 0.5f;

        // Hovered cards lift slightly and cast a stronger shadow, so the choice under
        // the cursor reads as raised off the backdrop.
        float lift = 4f + 6f * hover;
        renderer.FillRectangle(topLeft + new Vector2(0f, lift), size,
            ColorUtils.WithAlpha(Color.Black, (0.18f + 0.14f * hover) * _appear));
        if (hover > 0.05f)
            renderer.DrawGlow(center, CardWidth * 0.62f,
                ColorUtils.WithAlpha(new Color(255, 214, 140), 0.20f * hover * _appear));

        Color tint = ColorUtils.Lerp(new Color(214, 208, 196), Color.White, hover);
        renderer.DrawPanel(topLeft, size, ColorUtils.WithAlpha(tint, _appear));

        // Everything below is placed inside the card's real content area, so no row can
        // slide under the frame at any card size.
        Vector2 content = PanelMetrics.ContentOrigin(topLeft, size);
        Vector2 contentSize = PanelMetrics.ContentSize(size);
        float cx = content.X + contentSize.X * 0.5f;

        TextLayout.DrawFitted(renderer, upgrade.Name, new Vector2(cx, content.Y + 14f),
            ColorUtils.WithAlpha(new Color(150, 96, 28), _appear), contentSize.X);

        // A divider under the title keeps name and description from crowding.
        float ruleWidth = contentSize.X * 0.86f;
        renderer.FillRectangle(new Vector2(cx - ruleWidth * 0.5f, content.Y + 38f), new Vector2(ruleWidth, 2f),
            ColorUtils.WithAlpha(new Color(150, 120, 80), 0.6f * _appear));

        DrawWrapped(renderer, upgrade.Description, new Vector2(cx, content.Y + contentSize.Y * 0.5f + 6f),
            contentSize.X, ColorUtils.WithAlpha(new Color(60, 50, 42), _appear));

        TextLayout.DrawFitted(renderer, "CLICK TO SELECT",
            new Vector2(cx, content.Y + contentSize.Y - 10f),
            ColorUtils.WithAlpha(new Color(120, 104, 92), _appear * (0.5f + 0.5f * hover)),
            contentSize.X, FontSize.Normal, 0.85f);

        if (hover > 0.05f)
            renderer.DrawSprite("arrow",
                new Vector2(topLeft.X - MathUtils.Lerp(16f, 6f, hover), content.Y + 14f),
                0f, 26f, ColorUtils.WithAlpha(new Color(150, 96, 28), hover));
    }

    /// <summary>Word-wraps a description to fit the card width, centred, across up to a few lines.</summary>
    private static void DrawWrapped(IRenderer renderer, string text, Vector2 center, float maxWidth, Color color)
    {
        string[] words = text.Split(' ');
        var lines = new System.Collections.Generic.List<string>();
        string current = "";
        foreach (string word in words)
        {
            string candidate = current.Length == 0 ? word : current + " " + word;
            if (renderer.MeasureText(candidate).X > maxWidth && current.Length > 0)
            {
                lines.Add(current);
                current = word;
            }
            else current = candidate;
        }
        if (current.Length > 0) lines.Add(current);

        float lineHeight = renderer.MeasureText("A").Y + 4f;
        float startY = center.Y - (lines.Count - 1) * lineHeight / 2f;
        for (int i = 0; i < lines.Count; i++)
            renderer.DrawTextCentered(lines[i], new Vector2(center.X, startY + i * lineHeight), color);
    }
}
