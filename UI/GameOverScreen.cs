using ArenaDefender.Core;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// The end-of-run screen: final score, run statistics and best score on a framed
/// panel, with a button to play again. Returns true when the player restarts.
/// </summary>
public sealed class GameOverScreen
{
    private readonly Button _restartButton;
    private readonly int _width;
    private readonly Vector2 _panelPos;
    private readonly Vector2 _panelSize;

    public GameOverScreen(int screenWidth, int screenHeight)
    {
        _width = screenWidth;
        _panelSize = new Vector2(680, 460);
        _panelPos = new Vector2(screenWidth / 2f - _panelSize.X / 2f, screenHeight / 2f - _panelSize.Y / 2f);
        _restartButton = new Button("PLAY AGAIN", new Vector2(screenWidth / 2f, _panelPos.Y + 330), new Vector2(280, 66));
    }

    public bool Update(InputState input, float deltaTime) => _restartButton.Update(input, deltaTime);

    public void Draw(IRenderer renderer, ScoreTracker score, float survivalSeconds, int bestScore)
    {
        float cx = _width / 2f;
        float top = _panelPos.Y;

        renderer.DrawGlow(new Vector2(cx, top + 90), 300f, ColorUtils.WithAlpha(new Color(220, 90, 70), 0.22f));
        renderer.DrawPanel(_panelPos, _panelSize, Color.White);

        renderer.DrawTextCentered("GAME OVER", new Vector2(cx, top + 82), new Color(198, 66, 54), FontSize.Title);

        int seconds = (int)survivalSeconds;
        string time = $"{seconds / 60:00}:{seconds % 60:00}";

        renderer.DrawTextCentered($"Final Score   {score.Score}",
            new Vector2(cx, top + 168), new Color(56, 46, 40));
        renderer.DrawTextCentered($"Enemies Defeated  {score.EnemiesDefeated}      Survived  {time}",
            new Vector2(cx, top + 210), new Color(96, 82, 70));
        renderer.DrawTextCentered($"Best Score   {bestScore}",
            new Vector2(cx, top + 254), new Color(150, 100, 30));

        _restartButton.Draw(renderer);
        renderer.DrawTextCentered("Press ENTER or click PLAY AGAIN",
            new Vector2(cx, top + 402), new Color(110, 92, 78));
    }
}
