using System.Text.Json.Serialization;

namespace GUI.Components.Models;

/// <summary>
/// An integer coordinate or direction received from the server.
/// Positive X points right, and positive Y points down.
/// </summary>
/// <param name="X">The horizontal coordinate or direction component.</param>
/// <param name="Y">The vertical coordinate or direction component.</param>
// Explicit constructor binding lets required-parameter JSON checks reject a
// missing component instead of silently substituting zero for a record struct.
[method: JsonConstructor]
public readonly record struct Vector2D(
    [property: JsonPropertyName("X")] int X,
    [property: JsonPropertyName("Y")] int Y);
