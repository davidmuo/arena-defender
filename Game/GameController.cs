using System;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;
using ArenaDefender.UI;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.Game;

/// <summary>
/// The heart of the game: a small state machine (Start → Playing ⇄ ChoosingUpgrade
/// → Game Over) that wires the world to its systems and drives update and draw.
/// It owns the systems but delegates each concern — spawning, collisions, scoring,
/// difficulty, levelling, game-feel and HUD each live in their own class — so this
/// class stays a thin coordinator. Drawing is split into a world pass (screen-
/// shaken by the host) and a UI pass (always steady).
/// </summary>
public sealed class GameController
{
    private const int FloorTileSize = 64;

    private readonly int _width;
    private readonly int _height;
    private readonly Random _rng = new();

    private readonly ScoreTracker _score = new();
    private readonly Hud _hud = new();
    private readonly StartScreen _startScreen;
    private readonly GameOverScreen _gameOverScreen;

    // Presentation-only systems (persist across runs; cleared on restart).
    private readonly ParticleSystem _particles = new();
    private readonly ScreenShake _shake = new();
    private readonly JuiceDirector _juice;

    // Recreated on each new run:
    private World _world = null!;
    private DifficultyDirector _difficulty = new();
    private EnemySpawner _spawner = null!;
    private CollisionSystem _collision = null!;
    private LevelSystem _levels = new();
    private readonly UltimateSystem _ultimate = new();
    private readonly UpgradePool _upgradePool = new();
    private UpgradeScreen? _upgradeScreen;

    private GameState _state = GameState.Start;
    private int _bestScore;
    private float _introFade;    // 1 → 0 fade-in when a run starts (a UI fade via Lerp)
    private float _hitStop;      // remaining freeze-frame seconds
    private float _barrelTimer = GameBalance.BarrelSpawnInterval;
    private InputState _lastInput = InputState.Empty;

    /// <summary>Creates the controller in the Start state for a window of the given size.</summary>
    /// <param name="width">Arena and window width in pixels.</param>
    /// <param name="height">Arena and window height in pixels.</param>
    /// <param name="sound">Optional sound player; when null the game runs silently.</param>
    public GameController(int width, int height, ISoundPlayer? sound = null)
    {
        _width = width;
        _height = height;
        _startScreen = new StartScreen(width, height);
        _gameOverScreen = new GameOverScreen(width, height);
        _juice = new JuiceDirector(_particles, _shake, sound);
    }

    /// <summary>Camera offset the host applies to the world pass (screen shake).</summary>
    public Vector2 CameraOffset =>
        _state is GameState.Playing or GameState.ChoosingUpgrade ? _shake.Offset : Vector2.Zero;

    /// <summary>Builds a fresh world and its systems, then enters the Playing state.</summary>
    private void StartNewRun()
    {
        var player = new Player(new Vector2(_width / 2f, _height / 2f));
        _world = new World(player);

        var enemyFactory = new EnemyFactory(player);
        var powerUpFactory = new PowerUpFactory(player, _rng);

        _difficulty = new DifficultyDirector();
        _spawner = new EnemySpawner(enemyFactory, _difficulty, _rng);
        _levels = new LevelSystem();
        _collision = new CollisionSystem(_score, powerUpFactory, _levels, _rng, _juice, _ultimate);

        _particles.Clear();
        _shake.Reset();
        _score.Reset();
        _ultimate.Reset();
        _hud.Reset(player);
        _upgradeScreen = null;
        _introFade = 1f;
        _hitStop = 0f;
        _barrelTimer = GameBalance.BarrelSpawnInterval * 0.5f;   // first barrel arrives sooner
        _state = GameState.Playing;
    }

    /// <summary>
    /// Advances the game by one frame, dispatching on the current state: title screen,
    /// the play simulation, the upgrade choice, or the game-over screen.
    /// </summary>
    /// <param name="input">This frame's input snapshot.</param>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    public void Update(InputState input, float deltaTime)
    {
        _lastInput = input;

        switch (_state)
        {
            case GameState.Start:
                if (_startScreen.Update(input, deltaTime))
                {
                    _juice.UiClick();
                    StartNewRun();
                }
                break;

            case GameState.Playing:
                UpdatePlaying(input, deltaTime);
                break;

            case GameState.ChoosingUpgrade:
                UpdateChoosingUpgrade(input, deltaTime);
                break;

            case GameState.GameOver:
                _particles.Update(deltaTime);   // let death effects finish behind the panel
                if (_gameOverScreen.Update(input, deltaTime))
                {
                    _juice.UiClick();
                    StartNewRun();
                }
                break;
        }
    }

    private void UpdatePlaying(InputState input, float deltaTime)
    {
        // Hit-stop: the world freezes for a few hundredths of a second on big
        // moments. Shake keeps decaying so the freeze still feels alive.
        if (_hitStop > 0f)
        {
            _hitStop -= deltaTime;
            _shake.Update(deltaTime);
            return;
        }

        _introFade = MathUtils.SmoothTowards(_introFade, 0f, 0.25f, deltaTime);

        _difficulty.Update(deltaTime);
        _ultimate.Update(deltaTime);

        // Space unleashes the ultimate once the meter is full: a ring of blades that
        // orbit the player and shred anything they sweep through.
        if (input.UltimatePressed && _ultimate.TryActivate())
            UnleashUltimate();

        _world.Player.SetInput(input);
        _world.UpdateEntities(deltaTime, _juice);
        _spawner.Update(deltaTime, _world);
        UpdateBarrelSpawning(deltaTime);
        _collision.Resolve(_world);
        _score.AddSurvivalTime(deltaTime);
        _world.RemoveDead();
        _hud.Update(deltaTime, _world, _score);

        // Presentation systems.
        _particles.Update(deltaTime);
        _shake.Update(deltaTime);
        _juice.Update(deltaTime);
        _hitStop += _juice.DrainHitStop();
        EmitSpeedTrail();

        if (_world.Player.IsDead)
        {
            _bestScore = Math.Max(_bestScore, _score.Score);
            _state = GameState.GameOver;
            return;
        }

        // A queued level-up interrupts play with an upgrade choice.
        if (_levels.PendingLevelUps > 0)
        {
            _levels.ConsumeLevelUp();
            _juice.OnLevelUp(_world.Player.Position);
            _upgradeScreen = new UpgradeScreen(_upgradePool.PickThree(_rng, _world.Player), _width, _height);
            _state = GameState.ChoosingUpgrade;
        }
    }

    private void UpdateChoosingUpgrade(InputState input, float deltaTime)
    {
        // The battlefield is frozen; only effects keep breathing.
        _particles.Update(deltaTime);
        _shake.Update(deltaTime);
        _juice.Update(deltaTime);

        UpgradeDefinition? picked = _upgradeScreen?.Update(input, deltaTime);
        if (picked is null) return;

        picked.Apply(_world.Player);
        _juice.UiClick();
        _upgradeScreen = null;
        _state = GameState.Playing;   // any further queued level-ups re-trigger next frame
    }

    /// <summary>
    /// Spawns the ring of orbiting blades. They are spaced evenly around the circle
    /// (a full turn divided by the blade count) and inherit the player's damage
    /// multiplier, so the ultimate scales with the upgrades taken this run.
    /// </summary>
    private void UnleashUltimate()
    {
        Player player = _world.Player;
        float damage = GameBalance.UltimateBladeDamage * player.Stats.DamageMultiplier;

        for (int i = 0; i < GameBalance.UltimateBladeCount; i++)
        {
            float angle = MathF.Tau * i / GameBalance.UltimateBladeCount;
            _world.AddBlade(new OrbitingBlade(player, angle, damage, GameBalance.UltimateDuration));
        }

        _juice.OnUltimateActivated(player.Position);
    }

    /// <summary>Keeps a couple of explosive barrels in play, away from the player.</summary>
    private void UpdateBarrelSpawning(float deltaTime)
    {
        if (_world.Barrels.Count >= GameBalance.BarrelMaxAlive) return;

        _barrelTimer -= deltaTime;
        if (_barrelTimer > 0f) return;
        _barrelTimer = GameBalance.BarrelSpawnInterval;

        // Rejection-sample a spot comfortably inside the arena and off the player.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            var candidate = new Vector2(
                MathUtils.Lerp(120f, _width - 120f, (float)_rng.NextDouble()),
                MathUtils.Lerp(120f, _height - 120f, (float)_rng.NextDouble()));
            if (Vector2.Distance(candidate, _world.Player.Position) < 200f) continue;

            _world.AddBarrel(new Barrel(candidate));
            return;
        }
    }

    /// <summary>A faint blue trail behind the player while the speed boost is active.</summary>
    private void EmitSpeedTrail()
    {
        Player player = _world.Player;
        if (!player.IsEffectActive(PlayerEffect.SpeedBoost)) return;
        if (player.Velocity.LengthSquared < 100f) return;

        Vector2 behind = player.Position - player.Velocity.Normalized() * player.Radius;
        _particles.EmitTrail(behind, new Color(120, 210, 255));
    }

    // ---- Drawing -------------------------------------------------------------

    /// <summary>World pass — everything here is offset by the screen shake.</summary>
    public void DrawWorld(IRenderer renderer)
    {
        bool inRun = _state is GameState.Playing or GameState.ChoosingUpgrade or GameState.GameOver;
        float intensity = inRun && _state != GameState.GameOver ? _difficulty.Intensity : 0f;
        DrawArena(renderer, intensity);

        if (inRun)
        {
            _world.Draw(renderer);
            _particles.Draw(renderer);
        }
    }

    /// <summary>UI pass — vignette, HUD, menus and the crosshair; never shaken.</summary>
    public void DrawUI(IRenderer renderer)
    {
        switch (_state)
        {
            case GameState.Start:
                renderer.DrawVignette(new Color(0, 0, 0, 150));
                _startScreen.Draw(renderer);
                break;

            case GameState.Playing:
                renderer.DrawVignette(new Color(0, 0, 0, 60));   // light — keep the grass bright
                if (_juice.HurtFlash > 0.02f)   // red edge pulse when hurt
                    renderer.DrawVignette(ColorUtils.WithAlpha(new Color(200, 30, 30), 0.55f * _juice.HurtFlash));

                _hud.Draw(renderer, _world, _score, _difficulty, _levels, _ultimate);

                if (_introFade > 0.01f)         // black fade-in overlay
                    renderer.FillRectangle(Vector2.Zero, new Vector2(_width, _height),
                        ColorUtils.WithAlpha(Color.Black, _introFade));
                break;

            case GameState.ChoosingUpgrade:
                renderer.DrawVignette(new Color(0, 0, 0, 130));
                _upgradeScreen?.Draw(renderer);
                break;

            case GameState.GameOver:
                renderer.DrawVignette(new Color(0, 0, 0, 150));
                renderer.FillRectangle(Vector2.Zero, new Vector2(_width, _height),
                    ColorUtils.WithAlpha(Color.Black, 0.62f)); // dim the frozen scene
                _gameOverScreen.Draw(renderer, _score, _difficulty.Elapsed, _bestScore);
                break;
        }

        // Drawn in every state: the OS cursor is hidden, so without this the player
        // would have nothing to aim the menus with either.
        DrawCrosshair(renderer);
    }

    /// <summary>
    /// Custom crosshair drawn at the mouse position in every state, since the OS cursor
    /// is hidden. On the menus it is drawn lighter, and over a pale halo so it stays
    /// visible against the cream panels as well as the dark arena.
    /// </summary>
    private void DrawCrosshair(IRenderer renderer)
    {
        Vector2 aim = _lastInput.AimPosition;
        bool onMenu = _state != GameState.Playing;
        var color = ColorUtils.WithAlpha(new Color(40, 40, 50), onMenu ? 0.95f : 0.9f);

        // A soft light halo keeps the dark crosshair readable on dark backgrounds.
        renderer.DrawGlow(aim, 22f, ColorUtils.WithAlpha(new Color(255, 245, 220), onMenu ? 0.30f : 0.18f));

        renderer.DrawCircleOutline(aim, 10f, 2f, color);
        renderer.FillCircle(aim, 2f, color);
        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = Vector2.FromAngle(i * MathF.PI / 2f);
            renderer.DrawLine(aim + dir * 6f, aim + dir * 15f, 2f, color);
        }
    }

    /// <summary>
    /// Draws the arena floor: sprite tiles whose tint Lerps from a muted green
    /// toward an ominous red-brown as difficulty rises, framed by a dark border.
    /// </summary>
    private void DrawArena(IRenderer renderer, float intensity)
    {
        // Multiplicative tint: natural grass by default, warming toward a dry,
        // reddened field as difficulty (intensity) rises.
        Color calm = new(255, 255, 255);
        Color danger = new(255, 196, 168);
        Color tint = ColorUtils.Lerp(calm, danger, intensity);

        // A very subtle per-tile checker gives the field a mown-lawn variation.
        for (int y = 0; y < _height; y += FloorTileSize)
            for (int x = 0; x < _width; x += FloorTileSize)
            {
                bool lighter = ((x / FloorTileSize) + (y / FloorTileSize)) % 2 == 0;
                Color cell = lighter ? tint : ColorUtils.Lerp(tint, new Color(120, 120, 120), 0.10f);
                renderer.DrawSprite("floor",
                    new Vector2(x + FloorTileSize / 2f, y + FloorTileSize / 2f),
                    0f, FloorTileSize, cell);
            }

        // Arena border walls (dark wood).
        var wall = new Color(58, 42, 30);
        const float border = 8f;
        renderer.FillRectangle(Vector2.Zero, new Vector2(_width, border), wall);
        renderer.FillRectangle(new Vector2(0, _height - border), new Vector2(_width, border), wall);
        renderer.FillRectangle(Vector2.Zero, new Vector2(border, _height), wall);
        renderer.FillRectangle(new Vector2(_width - border, 0), new Vector2(border, _height), wall);
    }
}
