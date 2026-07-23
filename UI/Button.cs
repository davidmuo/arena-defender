using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// A clickable UI button rendered on a nine-slice wooden panel. Hover state (and a
/// small "pop" scale plus a selection arrow) is animated with Lerp — a UI use of
/// linear interpolation.
/// </summary>
public sealed class Button
{
    private readonly string _label;
    private readonly Vector2 _center;
    private readonly Vector2 _size;
    private float _hover;   // 0..1 smoothed hover amount

    public Button(string label, Vector2 center, Vector2 size)
    {
        _label = label;
        _center = center;
        _size = size;
    }

    private Vector2 TopLeft => _center - _size * 0.5f;

    public bool Contains(Vector2 point) =>
        point.X >= TopLeft.X && point.X <= TopLeft.X + _size.X &&
        point.Y >= TopLeft.Y && point.Y <= TopLeft.Y + _size.Y;

    /// <summary>Updates the hover animation and returns true if activated this frame.</summary>
    public bool Update(InputState input, float deltaTime)
    {
        bool hovered = Contains(input.AimPosition);
        _hover = MathUtils.SmoothTowards(_hover, hovered ? 1f : 0f, 0.4f, deltaTime);
        return input.ConfirmPressed || (hovered && input.ClickPressed);
    }

    public void Draw(IRenderer renderer)
    {
        float pop = 1f + 0.05f * _hover;
        Vector2 size = _size * pop;
        Vector2 topLeft = _center - size * 0.5f;

        // Panel brightens slightly on hover; dark text reads on the cream frame.
        Color panelTint = ColorUtils.Lerp(new Color(214, 208, 196), Color.White, _hover);
        renderer.DrawPanel(topLeft, size, panelTint);

        Color textColor = ColorUtils.Lerp(new Color(70, 58, 48), new Color(150, 96, 28), _hover);
        renderer.DrawTextCentered(_label, _center + new Vector2(0, -1), textColor);

        // A selection arrow slides in from the left edge when hovered.
        if (_hover > 0.05f)
        {
            float slide = MathUtils.Lerp(18f, 6f, _hover);
            Vector2 arrowPos = new(topLeft.X - slide, _center.Y);
            renderer.DrawSprite("arrow", arrowPos, 0f, 26f, ColorUtils.WithAlpha(new Color(120, 230, 255), _hover));
        }
    }
}
