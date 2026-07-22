using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Rendering;

namespace ArenaDefender.UI;

/// <summary>
/// A clickable UI button that hit-tests against the mouse and animates its hover
/// highlight with Lerp (a UI-animation use of linear interpolation).
/// </summary>
public sealed class Button
{
    private readonly string _label;
    private readonly Vector2 _center;
    private readonly Vector2 _size;
    private float _hover; // 0..1 smoothed hover amount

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

    /// <summary>
    /// Updates the hover animation and returns true if the button was clicked
    /// this frame (mouse released over it, or a confirm key was pressed).
    /// </summary>
    public bool Update(InputState input, float deltaTime)
    {
        bool hovered = Contains(input.AimPosition);
        _hover = MathUtils.SmoothTowards(_hover, hovered ? 1f : 0f, 0.4f, deltaTime);
        return input.ConfirmPressed || (hovered && input.ClickPressed);
    }

    public void Draw(IRenderer renderer)
    {
        Color idle = new(40, 54, 78);
        Color hot = new(70, 130, 200);
        Color fill = ColorUtils.Lerp(idle, hot, _hover);        // hover colour Lerp
        Color border = ColorUtils.Lerp(new Color(90, 110, 150), Color.White, _hover);

        renderer.FillRectangle(TopLeft, _size, fill);
        renderer.DrawRectangleOutline(TopLeft, _size, 2.5f, border);
        renderer.DrawTextCentered(_label, _center, Color.White);
    }
}
