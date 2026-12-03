namespace GUI.Components.Controllers;

/// <summary>
/// A direction request sent to the server. None means no requested turn;
/// it does not stop the snake. The server decides whether to accept a request.
/// </summary>
public enum MovementDirection
{
    None,
    Up,
    Down,
    Left,
    Right,
}
