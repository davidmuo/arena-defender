using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using GameTime = Microsoft.Xna.Framework.GameTime;
using GraphicsDeviceManager = Microsoft.Xna.Framework.GraphicsDeviceManager;
using ArenaDefender.Core;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;

namespace ArenaDefender.Game;

/// <summary>
/// The MonoGame application host. Its responsibilities are strictly the framework
/// concerns — creating the window and graphics device, running the fixed-timestep
/// loop, and translating raw keyboard/mouse into the game's <see cref="InputState"/>.
/// All gameplay is delegated to <see cref="GameController"/>, keeping engine glue
/// separate from game logic.
/// </summary>
public sealed class ArenaDefenderHost : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatchRenderer _renderer = null!;
    private GameController _controller = null!;
    private Microsoft.Xna.Framework.Audio.SoundEffectInstance? _music;

    private KeyboardState _prevKeyboard;
    private MouseState _prevMouse;

    /// <summary>Configures the graphics device, window and content root for the game.</summary>
    public ArenaDefenderHost()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameBalance.WorldWidth,
            PreferredBackBufferHeight = GameBalance.WorldHeight,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = false;   // the game draws its own crosshair
        Window.Title = "Arena Defender";
        Window.AllowUserResizing = false;
    }

    /// <inheritdoc />
    protected override void LoadContent()
    {
        try
        {
            SpriteFont font = Content.Load<SpriteFont>("GameFont");
            SpriteFont titleFont = Content.Load<SpriteFont>("TitleFont");
            _renderer = new SpriteBatchRenderer(GraphicsDevice, font, titleFont,
                GameBalance.WorldWidth, GameBalance.WorldHeight);

            var sound = new SoundManager(Content);
            _controller = new GameController(GameBalance.WorldWidth, GameBalance.WorldHeight, sound);
        }
        catch (Exception ex)
        {
            // Turn a low-level content error into a clear, actionable message.
            throw new Core.GameException(
                "Failed to load game content. Ensure the 'Content' folder was built and " +
                "copied next to the executable (run 'dotnet build').", ex);
        }

        // The looping soundtrack is synthesized from sine waves at start-up. A music
        // failure must not stop the game from running, so it is isolated.
        try
        {
            _music = MusicSynthesizer.CreateLoopInstance();
            _music.Play();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Music unavailable, continuing without it: {ex.Message}");
        }
    }

    /// <inheritdoc />
    protected override void UnloadContent()
    {
        _music?.Stop();
        _music?.Dispose();
        base.UnloadContent();
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();

        if (keyboard.IsKeyDown(Keys.Escape))
            Exit();

        InputState input = BuildInput(keyboard, mouse);
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _controller.Update(input, dt);

        _prevKeyboard = keyboard;
        _prevMouse = mouse;
        base.Update(gameTime);
    }

    /// <summary>Converts raw device state into a frame of player intent.</summary>
    private InputState BuildInput(KeyboardState keyboard, MouseState mouse)
    {
        // Movement: WASD or arrow keys combined into a single direction vector.
        float x = 0f, y = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) x -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) x += 1f;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up)) y -= 1f;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down)) y += 1f;
        Vector2 move = new Vector2(x, y).Normalized(); // unit direction, so diagonals aren't faster

        Vector2 aim = new(mouse.X, mouse.Y);

        // Edge detection so a single key press isn't read as many. The weapon fires by
        // itself, so Space triggers the charged ultimate during play (and still confirms
        // on the menus, where no ultimate exists).
        bool spacePressed = keyboard.IsKeyDown(Keys.Space) && _prevKeyboard.IsKeyUp(Keys.Space);
        bool confirmPressed =
            (keyboard.IsKeyDown(Keys.Enter) && _prevKeyboard.IsKeyUp(Keys.Enter)) || spacePressed;
        bool clickPressed =
            mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

        return new InputState(move, aim, spacePressed, confirmPressed, clickPressed);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(16, 18, 26));

        // World pass: offset by screen shake. UI pass: always steady.
        _renderer.Begin(_controller.CameraOffset);
        _controller.DrawWorld(_renderer);
        _renderer.End();

        _renderer.Begin();
        _controller.DrawUI(_renderer);
        _renderer.End();

        base.Draw(gameTime);
    }
}
