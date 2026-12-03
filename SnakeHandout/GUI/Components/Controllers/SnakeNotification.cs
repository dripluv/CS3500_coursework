using GUI.Components.Models;

namespace GUI.Components.Controllers;

/// <summary>
/// Retains a transient snake notification for the view, even when newer records
/// have already cleared its Died, Joined, or Disconnected flags.
/// </summary>
/// <param name="Snake">The reported state, with an independent read-only body.</param>
/// <param name="ReceivedAt">The local UTC receipt time, for presentation only.</param>
public sealed record SnakeNotification(Snake Snake, DateTimeOffset ReceivedAt);
