namespace ArenaDefender.Core;

/// <summary>
/// A snapshot of player intent for a single frame, produced by the host from the
/// raw keyboard/mouse and consumed by the game logic. Decoupling gameplay from
/// MonoGame's input classes keeps the simulation independent of the framework
/// (Dependency Inversion) and easy to reason about.
/// </summary>
public readonly struct InputState
{
    /// <summary>Desired movement direction (already normalised; zero when idle).</summary>
    public Vector2 MoveDirection { get; }

    /// <summary>World-space point the player is aiming at (mouse cursor).</summary>
    public Vector2 AimPosition { get; }

    /// <summary>
    /// True only on the frame the ultimate key (Space) transitions to down. The weapon
    /// fires automatically, so Space is free to trigger the charged ultimate instead.
    /// </summary>
    public bool UltimatePressed { get; }

    /// <summary>True only on the frame a confirm key (Enter/Space) transitions to down.</summary>
    public bool ConfirmPressed { get; }

    /// <summary>True only on the frame the left mouse button transitions to down (for buttons).</summary>
    public bool ClickPressed { get; }

    /// <summary>Creates an immutable snapshot of one frame's input.</summary>
    /// <param name="moveDirection">Normalised movement direction, or zero when idle.</param>
    /// <param name="aimPosition">World-space aim point (mouse cursor).</param>
    /// <param name="ultimatePressed">True only on the frame the ultimate key goes down.</param>
    /// <param name="confirmPressed">True only on the frame a confirm key goes down.</param>
    /// <param name="clickPressed">True only on the frame the left mouse button goes down.</param>
    public InputState(Vector2 moveDirection, Vector2 aimPosition, bool ultimatePressed,
                      bool confirmPressed, bool clickPressed)
    {
        MoveDirection = moveDirection;
        AimPosition = aimPosition;
        UltimatePressed = ultimatePressed;
        ConfirmPressed = confirmPressed;
        ClickPressed = clickPressed;
    }

    /// <summary>A neutral snapshot with no movement and no buttons held.</summary>
    public static InputState Empty => new(Vector2.Zero, Vector2.Zero, false, false, false);
}
