using System.Text.Json.Serialization;

namespace GUI.Components.Models;

/// <summary>
/// A stationary wall supplied during startup. The server determines its geometry;
/// the client does not create implicit boundary walls.
/// </summary>
public sealed record Wall
{
    /// <summary>Gets the wall's ID.</summary>
    [JsonPropertyName("wall")]
    public required int Id { get; init; }

    /// <summary>Gets the first endpoint.</summary>
    [JsonPropertyName("p1")]
    public required Vector2D P1 { get; init; }

    /// <summary>Gets the second endpoint.</summary>
    [JsonPropertyName("p2")]
    public required Vector2D P2 { get; init; }
}
