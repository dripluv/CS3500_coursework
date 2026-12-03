namespace GUI.Components.Models;

/// <summary>
/// Retains the latest server state for one connection. Updates are applied one
/// entity at a time because the protocol has no complete-frame delimiter.
/// </summary>
public sealed class World
{
    private readonly object sync = new();
    private readonly Dictionary<int, Snake> snakes = new();
    private readonly Dictionary<int, Wall> walls = new();
    private readonly Dictionary<int, Powerup> powerups = new();

    /// <summary>
    /// Creates an empty world after the controller has read the two handshake lines.
    /// A reconnect should create a new World rather than reuse the previous session.
    /// </summary>
    /// <param name="playerId">The local player ID from the server.</param>
    /// <param name="size">The positive world side length from the server.</param>
    public World(int playerId, int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(playerId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        PlayerId = playerId;
        Size = size;
    }

    /// <summary>Gets the local player ID obtained during the handshake.</summary>
    public int PlayerId { get; }

    /// <summary>Gets the server's world side length, centered at (0, 0).</summary>
    public int Size { get; }

    /// <summary>
    /// Replaces a snake's state, or removes it on disconnection. Ordinary deaths
    /// are retained while the player waits for the server to report a respawn.
    /// </summary>
    /// <param name="snake">A deserialized server record.</param>
    public void Update(Snake snake)
    {
        ArgumentNullException.ThrowIfNull(snake);
        ArgumentNullException.ThrowIfNull(snake.Body);
        ArgumentNullException.ThrowIfNull(snake.Name);

        lock (sync)
        {
            if (snake.Disconnected)
            {
                snakes.Remove(snake.Id);
            }
            else
            {
                // Detach from a caller-owned mutable list. Snapshots can then
                // safely share this record while later updates replace it.
                snakes[snake.Id] = snake with
                {
                    Body = Array.AsReadOnly(snake.Body.ToArray()),
                };
            }
        }
    }

    /// <summary>Adds or replaces a wall, indexed by its server ID.</summary>
    /// <param name="wall">A deserialized startup record.</param>
    public void Update(Wall wall)
    {
        ArgumentNullException.ThrowIfNull(wall);

        lock (sync)
        {
            walls[wall.Id] = wall;
        }
    }

    /// <summary>Adds/replaces a powerup, or removes it when Died is true.</summary>
    /// <param name="powerup">A deserialized server record.</param>
    public void Update(Powerup powerup)
    {
        ArgumentNullException.ThrowIfNull(powerup);

        lock (sync)
        {
            if (powerup.Died)
            {
                powerups.Remove(powerup.Id);
            }
            else
            {
                powerups[powerup.Id] = powerup;
            }
        }
    }

    /// <summary>
    /// Copies the current collections for safe reading by the view. This is a
    /// consistent local snapshot, not a claim that the server sent a whole frame.
    /// </summary>
    /// <returns>A read-only snapshot unaffected by later updates.</returns>
    public WorldSnapshot GetSnapshot()
    {
        lock (sync)
        {
            return new WorldSnapshot(
                PlayerId,
                Size,
                new Dictionary<int, Snake>(snakes),
                new Dictionary<int, Wall>(walls),
                new Dictionary<int, Powerup>(powerups));
        }
    }
}
