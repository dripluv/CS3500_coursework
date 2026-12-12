using System.Text.Json.Serialization;

namespace GUI.Components.Models;

/// <summary>
/// One complete snake record from the server. New records replace earlier
/// records with the same ID; movement and lifecycle decisions belong to the server.
/// </summary>
public sealed record Snake
{
    /// <summary>Gets the stable player/snake ID.</summary>
    [JsonPropertyName("snake")]
    public required int Id { get; init; }

    /// <summary>
    /// Gets the body points in tail-to-head order. Boundary jumps and repeated
    /// points are preserved so the view can render wrapped bodies correctly.
    /// </summary>
    [JsonPropertyName("body")]
    public required IReadOnlyList<Vector2D> Body { get; init; }

    /// <summary>Gets the direction actually reported by the server.</summary>
    [JsonPropertyName("dir")]
    public required Vector2D Direction { get; init; }

    /// <summary>Gets the player's name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Gets the score reported by the server.</summary>
    [JsonPropertyName("score")]
    public required int Score { get; init; }
    
    [JsonIgnore]
    public int MaxScore { get; set; }

    /// <summary>Gets the transient death notification, not the ongoing dead state.</summary>
    [JsonPropertyName("died")]
    public required bool Died { get; init; }

    /// <summary>Gets whether the snake is currently active.</summary>
    [JsonPropertyName("alive")]
    public required bool Alive { get; init; }

    /// <summary>Gets whether this player has disconnected and should be removed.</summary>
    [JsonPropertyName("dc")]
    public required bool Disconnected { get; init; }

    /// <summary>Gets the transient new-player notification.</summary>
    [JsonPropertyName("join")]
    public required bool Joined { get; init; }

    /// <summary>Gets the last body point, or null if no body points are available.</summary>
    [JsonIgnore]
    public Vector2D? Head => Body.Count == 0 ? null : Body[^1];
}
