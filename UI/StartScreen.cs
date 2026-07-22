using ArenaDefender.Core;
using ArenaDefender.Rendering;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// The title screen: the game name and a short roster on a framed neon panel, with
/// a Start button. Returns true from <see cref="Update"/> when the player begins.
/// </summary>
public sealed class StartScreen
{
    private readonly Button _startButton;
    private readonly int _width;
    private readonly int _height;
    private readonly Vector2 _panelPos;
    private readonly Vector2 _panelSize;
    private float _pulse;

    public StartScreen(int screenWidth, int screenHeight)
    {
        _width = screenWidth;
        _height = screenHeight;
        _panelSize = new Vector2(840, 580);
        _panelPos = new Vector2(screenWidth / 2f - _panelSize.X / 2f, screenHeight / 2f - _panelSize.Y / 2f);
        _startButton = new Button("START", new Vector2(screenWidth / 2f, _panelPos.Y + 360), new Vector2(240, 66));
    }

    public bool Update(InputState input, float deltaTime)
    {
        _pulse += deltaTime;
        return _startButton.Update(input, deltaTime);
    }

    public void Draw(IRenderer renderer)
    {
        float cx = _width / 2f;
        float top = _panelPos.Y;

        renderer.DrawGlow(new Vector2(cx, top + 130), 320f, ColorUtils.WithAlpha(new Color(80, 170, 255), 0.22f));
        renderer.DrawPanel(_panelPos, _panelSize, Color.White);

        renderer.DrawTextCentered("ARENA", new Vector2(cx, top + 78), new Color(120, 224, 240), FontSize.Title);
        renderer.DrawTextCentered("DEFENDER", new Vector2(cx, top + 150), Color.White, FontSize.Title);
        renderer.DrawTextCentered("Survive the endless waves. Defeat enemies. Grab power-ups.",
            new Vector2(cx, top + 232), new Color(190, 205, 220));

        _startButton.Draw(renderer);

        float alpha = 0.5f + 0.5f * (0.5f + 0.5f * MathF.Sin(_pulse * 3f));
        renderer.DrawTextCentered("Press ENTER or click START",
            new Vector2(cx, top + 428), ColorUtils.WithAlpha(new Color(200, 214, 226), alpha));

        DrawRoster(renderer, cx, top + 500);
    }

    /// <summary>A gallery of the actual enemy sprites with their names.</summary>
    private void DrawRoster(IRenderer renderer, float cx, float y)
    {
        (string sprite, string name, float size)[] roster =
        {
            ("chaser", "CHASER", 46f),
            ("dasher", "DASHER", 42f),
            ("turret", "TURRET", 48f),
            ("brute", "BRUTE", 64f),
        };

        const float spacing = 168f;
        float startX = cx - spacing * (roster.Length - 1) / 2f;
        float wobble = MathF.Sin(_pulse * 2f) * 0.08f;

        for (int i = 0; i < roster.Length; i++)
        {
            var slot = new Vector2(startX + i * spacing, y);
            renderer.FillEllipse(slot + new Vector2(0, 20f), new Vector2(22f, 7f), new Color(0, 0, 0, 70));
            renderer.DrawSprite(roster[i].sprite, slot, -MathF.PI / 2f + wobble, roster[i].size, Color.White);
            renderer.DrawTextCentered(roster[i].name, slot + new Vector2(0, 44f), new Color(180, 195, 210));
        }
    }
}
