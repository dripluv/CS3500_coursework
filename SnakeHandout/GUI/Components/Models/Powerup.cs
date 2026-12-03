using System.Text.Json.Serialization;

namespace GUI.Components.Models;

/// <summary>A food/powerup record. Died marks removal of this item.</summary>
public sealed record Powerup
{
    /// <summary>Gets the powerup's ID.</summary>
    [JsonPropertyName("power")]
    public required int Id { get; init; }

    /// <summary>Gets the position supplied by the server.</summary>
    [JsonPropertyName("loc")]
    public required Vector2D Location { get; init; }

    /// <summary>Gets whether the item should be removed from the world.</summary>
    [JsonPropertyName("died")]
    public required bool Died { get; init; }
}
