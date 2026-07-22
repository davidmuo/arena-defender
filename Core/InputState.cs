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

    /// <summary>True while a fire input (mouse button or space) is held.</summary>
    public bool FireHeld { get; }

    /// <summary>True only on the frame a confirm key (Enter/Space) transitions to down.</summary>
    public bool ConfirmPressed { get; }

    /// <summary>True only on the frame the left mouse button transitions to down (for buttons).</summary>
    public bool ClickPressed { get; }

    public InputState(Vector2 moveDirection, Vector2 aimPosition, bool fireHeld,
                      bool confirmPressed, bool clickPressed)
    {
        MoveDirection = moveDirection;
        AimPosition = aimPosition;
        FireHeld = fireHeld;
        ConfirmPressed = confirmPressed;
        ClickPressed = clickPressed;
    }

    public static InputState Empty => new(Vector2.Zero, Vector2.Zero, false, false, false);
}
