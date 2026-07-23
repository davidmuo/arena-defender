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
    private const float CardHeight = 224f;
    private const float CardSpacing = 326f;

    private readonly UpgradeDefinition[] _choices;
    private readonly float[] _hover;
    private readonly int _width;
    private readonly int _height;
    private float _appear;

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

        Color tint = ColorUtils.Lerp(new Color(214, 208, 196), Color.White, hover);
        renderer.DrawPanel(topLeft, size, ColorUtils.WithAlpha(tint, _appear));

        // A divider under the title keeps name and description from crowding.
        renderer.DrawTextCentered(upgrade.Name, center - new Vector2(0f, 74f),
            ColorUtils.WithAlpha(new Color(150, 96, 28), _appear));
        renderer.FillRectangle(new Vector2(center.X - CardWidth * 0.36f, center.Y - 46f),
            new Vector2(CardWidth * 0.72f, 2f), ColorUtils.WithAlpha(new Color(150, 120, 80), 0.6f * _appear));
        DrawWrapped(renderer, upgrade.Description, center + new Vector2(0, 2f), CardWidth - 52f,
            ColorUtils.WithAlpha(new Color(60, 50, 42), _appear));
        renderer.DrawTextCentered("CLICK TO SELECT", center + new Vector2(0f, 82f),
            ColorUtils.WithAlpha(new Color(120, 104, 92), _appear * (0.5f + 0.5f * hover)), FontSize.Normal, 0.85f);

        if (hover > 0.05f)
            renderer.DrawSprite("arrow", new Vector2(topLeft.X - MathUtils.Lerp(16f, 6f, hover), center.Y - 74f),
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
