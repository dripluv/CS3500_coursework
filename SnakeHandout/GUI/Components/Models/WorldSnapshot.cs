using System.Collections.ObjectModel;

namespace GUI.Components.Models;

/// <summary>
/// An independent, read-only view of the latest received world state.
/// Entity records have init-only properties; stored snake bodies are also read-only.
/// </summary>
public sealed class WorldSnapshot
{
    /// <summary>Wraps the independent dictionary copies created by World.</summary>
    internal WorldSnapshot(
        int playerId,
        int size,
        Dictionary<int, Snake> snakes,
        Dictionary<int, Wall> walls,
        Dictionary<int, Powerup> powerups)
    {
        PlayerId = playerId;
        Size = size;
        Snakes = new ReadOnlyDictionary<int, Snake>(snakes);
        Walls = new ReadOnlyDictionary<int, Wall>(walls);
        Powerups = new ReadOnlyDictionary<int, Powerup>(powerups);
    }

    /// <summary>Gets the local player ID from the handshake.</summary>
    public int PlayerId { get; }

    /// <summary>Gets the world side length from the handshake.</summary>
    public int Size { get; }

    /// <summary>Gets the retained players, including those waiting to respawn.</summary>
    public IReadOnlyDictionary<int, Snake> Snakes { get; }

    /// <summary>Gets the supplied walls.</summary>
    public IReadOnlyDictionary<int, Wall> Walls { get; }

    /// <summary>Gets the powerups that have not been removed.</summary>
    public IReadOnlyDictionary<int, Powerup> Powerups { get; }

    /// <summary>Gets the local snake, or null before its first record arrives.</summary>
    public Snake? Player => Snakes.GetValueOrDefault(PlayerId);
}
