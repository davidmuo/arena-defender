using ArenaDefender.Core;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// The level-up interruption: play pauses and three upgrade cards are offered.
/// Hover highlights ease in and out with Lerp; clicking a card returns the chosen
/// upgrade to the controller, which applies it and resumes play.
/// </summary>
public sealed class UpgradeScreen
{
    private const float CardWidth = 270f;
    private const float CardHeight = 170f;
    private const float CardSpacing = 300f;

    private readonly UpgradeDefinition[] _choices;
    private readonly float[] _hover;
    private readonly int _width;
    private readonly int _height;
    private float _appear;   // 0 → 1 entrance animation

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
        return new Vector2(startX + index * CardSpacing, _height * 0.5f);
    }

    private bool CardContains(int index, Vector2 point)
    {
        Vector2 c = CardCenter(index);
        return MathF.Abs(point.X - c.X) <= CardWidth / 2f &&
               MathF.Abs(point.Y - c.Y) <= CardHeight / 2f;
    }

    /// <summary>Animates the cards and returns the picked upgrade, or null while deciding.</summary>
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
        // Dim the frozen battlefield beneath.
        renderer.FillRectangle(Vector2.Zero, new Vector2(_width, _height),
            ColorUtils.WithAlpha(Color.Black, 0.55f * _appear));

        float cx = _width / 2f;
        renderer.DrawTextCentered("LEVEL UP!", new Vector2(cx, _height * 0.30f),
            ColorUtils.WithAlpha(new Color(140, 235, 120), _appear), FontSize.Title);
        renderer.DrawTextCentered("Choose an upgrade",
            new Vector2(cx, _height * 0.38f), ColorUtils.WithAlpha(new Color(200, 210, 220), _appear));

        for (int i = 0; i < _choices.Length; i++)
            DrawCard(renderer, i);
    }

    private void DrawCard(IRenderer renderer, int index)
    {
        UpgradeDefinition upgrade = _choices[index];
        float hover = _hover[index];

        // Entrance: cards slide up into place (Lerp on the appear animation).
        Vector2 center = CardCenter(index) + new Vector2(0f, MathUtils.Lerp(40f, 0f, _appear));
        // Hover: the card grows slightly.
        var size = new Vector2(CardWidth, CardHeight) * (1f + 0.06f * hover);
        Vector2 topLeft = center - size * 0.5f;

        Color fill = ColorUtils.Lerp(new Color(32, 42, 60), new Color(52, 84, 128), hover);
        Color border = ColorUtils.Lerp(new Color(90, 110, 150), new Color(150, 220, 255), hover);

        renderer.FillRectangle(topLeft, size, ColorUtils.WithAlpha(fill, _appear));
        renderer.DrawRectangleOutline(topLeft, size, 2.5f, ColorUtils.WithAlpha(border, _appear));

        renderer.DrawTextCentered(upgrade.Name, center - new Vector2(0f, 34f),
            ColorUtils.WithAlpha(new Color(255, 220, 120), _appear));
        renderer.DrawTextCentered(upgrade.Description, center + new Vector2(0f, 6f),
            ColorUtils.WithAlpha(Color.White, _appear), FontSize.Normal, 0.85f);
        renderer.DrawTextCentered("CLICK TO SELECT", center + new Vector2(0f, 52f),
            ColorUtils.WithAlpha(new Color(150, 165, 185), _appear * (0.4f + 0.6f * hover)), FontSize.Normal, 0.8f);
    }
}
