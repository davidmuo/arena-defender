using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Rendering;

namespace ArenaDefender.UI;

/// <summary>
/// The title screen: game name, a short "how to play" panel and a Start button.
/// Returns true from <see cref="Update"/> on the frame the player chooses to begin.
/// </summary>
public sealed class StartScreen
{
    private readonly Button _startButton;
    private float _pulse;

    public StartScreen(int screenWidth, int screenHeight)
    {
        _startButton = new Button("START",
            new Vector2(screenWidth / 2f, screenHeight * 0.62f),
            new Vector2(220, 60));
    }

    public bool Update(InputState input, float deltaTime)
    {
        _pulse += deltaTime;
        return _startButton.Update(input, deltaTime);
    }

    public void Draw(IRenderer renderer)
    {
        float cx = renderer.ScreenWidth / 2f;

        // Soft glow halo behind the title.
        renderer.DrawGlow(new Vector2(cx, renderer.ScreenHeight * 0.29f), 260f,
            ColorUtils.WithAlpha(new Color(90, 170, 255), 0.25f));

        renderer.DrawTextCentered("ARENA", new Vector2(cx, renderer.ScreenHeight * 0.24f),
            new Color(120, 220, 255), FontSize.Title);
        renderer.DrawTextCentered("DEFENDER", new Vector2(cx, renderer.ScreenHeight * 0.34f),
            Color.White, FontSize.Title);
        renderer.DrawTextCentered("Survive the endless waves. Defeat enemies. Grab power-ups.",
            new Vector2(cx, renderer.ScreenHeight * 0.44f), new Color(180, 190, 205));

        _startButton.Draw(renderer);

        // Gently pulsing prompt beneath the button (alpha driven by a sine wave).
        float alpha = 0.55f + 0.45f * (0.5f + 0.5f * MathF.Sin(_pulse * 3f));
        renderer.DrawTextCentered("Press ENTER or click START",
            new Vector2(cx, renderer.ScreenHeight * 0.72f),
            ColorUtils.WithAlpha(new Color(200, 210, 220), alpha));

        DrawLegend(renderer, cx);
    }

    /// <summary>A rogues' gallery: the actual enemy sprites with their names.</summary>
    private void DrawLegend(IRenderer renderer, float cx)
    {
        float y = renderer.ScreenHeight * 0.85f;
        var labels = new Color(170, 180, 195);

        (string sprite, string name, float size)[] roster =
        {
            ("chaser", "CHASER", 44f),
            ("dasher", "DASHER", 40f),
            ("turret", "TURRET", 46f),
            ("brute", "BRUTE", 62f),
        };

        float spacing = 150f;
        float startX = cx - spacing * (roster.Length - 1) / 2f;
        float wobble = MathF.Sin(_pulse * 2f) * 0.08f;   // sprites idle-sway gently

        for (int i = 0; i < roster.Length; i++)
        {
            var slot = new Vector2(startX + i * spacing, y);
            renderer.FillEllipse(slot + new Vector2(0, 18f), new Vector2(22f, 7f), new Color(0, 0, 0, 70));
            renderer.DrawSprite(roster[i].sprite, slot, -MathF.PI / 2f + wobble, roster[i].size, Color.White);
            renderer.DrawTextCentered(roster[i].name, slot + new Vector2(0, 40f), labels);
        }

        renderer.DrawTextCentered("Power-ups:  + Heal    S Speed    R Rapid    D Damage    O Shield",
            new Vector2(cx, y + 68f), labels);
    }
}
