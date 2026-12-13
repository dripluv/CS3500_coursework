using System.Globalization;
using System.Net.Sockets;
using System.Text.Json;
using GUI.Components.Models;
using Networking;

namespace GUI.Components.Controllers;

/// <summary>
/// Owns one client's server connection and translates complete protocol lines
/// into Model updates. Create one instance per game view, and dispose it when
/// leaving that view. No Blazor UI operations or game rules belong here.
/// </summary>
public sealed class GameController : IAsyncDisposable
{
    private const int MaximumNotifications = 256;
    private readonly GameScoreRecorder scoreRecorder = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private readonly object sync = new();
    private readonly SemaphoreSlim lifecycle = new(1, 1);
    private readonly TimeSpan connectionTimeout;
    private Session? session;
    private ConnectionState state = ConnectionState.Disconnected;
    private string? errorMessage;
    private bool disposed;

    /// <summary>Creates a controller with a connection-and-handshake timeout.</summary>
    /// <param name="connectionTimeout">Defaults to five seconds.</param>
    public GameController(TimeSpan? connectionTimeout = null)
    {
        this.connectionTimeout = connectionTimeout ?? TimeSpan.FromSeconds(5);
        if (this.connectionTimeout <= TimeSpan.Zero ||
            this.connectionTimeout.TotalMilliseconds > uint.MaxValue - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(connectionTimeout));
        }
    }

    /// <summary>Gets the latest connection state.</summary>
    public ConnectionState State
    {
        get { lock (sync) { return state; } }
    }

    /// <summary>Gets the latest connection/protocol failure, or null.</summary>
    public string? ErrorMessage
    {
        get { lock (sync) { return errorMessage; } }
    }

    /// <summary>
    /// Connects, sends a single player-name line, and reads the player ID and
    /// world size. Returns after those two integers; walls/entities continue
    /// arriving in the background. Reconnecting first stops the old session.
    /// </summary>
    /// <param name="host">A hostname or IP address, without a URL scheme.</param>
    /// <param name="playerName">A nonempty name containing no newline characters.</param>
    /// <param name="port">The server port, normally 11000.</param>
    /// <param name="cancellationToken">Cancels startup, not a completed connection.</param>
    /// <exception cref="TimeoutException">Connection or handshake timed out.</exception>
    public async Task ConnectAsync(
        string host,
        string playerName,
        int port = 11000,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(playerName);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
        if (playerName.Contains('\r') || playerName.Contains('\n'))
        {
            throw new ArgumentException("The player name must fit on one line.", nameof(playerName));
        }

        Session next;
        await lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            await StopSessionAsync().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            next = new Session();
            lock (sync)
            {
                session = next;
                state = ConnectionState.Connecting;
                errorMessage = null;
            }

            // PS8's ReadLine is synchronous. Keep both handshake reads and the
            // receive loop off Blazor's UI thread, including synchronous completions.
            next.Worker = Task.Run(() => RunSessionAsync(next, host.Trim(), playerName.Trim(), port, cancellationToken));
        }
        finally
        {
            lifecycle.Release();
        }

        await next.Ready.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// Sends one direction request, without predicting a turn or changing Model.
    /// Returns false if unavailable or the send fails; failures update State/ErrorMessage.
    /// </summary>
    public Task<bool> SendDirectionAsync(MovementDirection direction)
    {
        string moving = direction switch
        {
            MovementDirection.None => "none",
            MovementDirection.Up => "up",
            MovementDirection.Down => "down",
            MovementDirection.Left => "left",
            MovementDirection.Right => "right",
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };

        Session? active;
        lock (sync)
        {
            active = state == ConnectionState.Connected ? session : null;
        }

        if (active is null)
        {
            return Task.FromResult(false);
        }

        string command = JsonSerializer.Serialize(new { moving });
        return Task.Run(() =>
        {
            try
            {
                // Serialize writes: the reused StreamWriter is not thread-safe.
                lock (active.SendLock)
                {
                    if (active.StopToken.IsCancellationRequested || active.Connection is null)
                    {
                        return false;
                    }

                    active.Connection.Send(command);
                    return true;
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or InvalidOperationException)
            {
                lock (sync)
                {
                    if (session == active && !active.DisconnectRequested)
                    {
                        active.Failure ??= ex;
                        state = ConnectionState.Faulted;
                        errorMessage = "Could not send to the server: " + ex.Message;
                    }
                }

                active.Stop();
                return false;
            }
        });
    }

    /// <summary>
    /// Gets the latest independent Model snapshot, or null before the handshake.
    /// After a failure, the final snapshot is retained until disconnect/reconnect.
    /// </summary>
    public WorldSnapshot? GetSnapshot()
    {
        World? world;
        lock (sync) { world = session?.World; }
        return world?.GetSnapshot();
    }

    /// <summary>
    /// Removes pending join/death/disconnect notifications for the view to present.
    /// The queue retains at most the most recent 256 notifications per session.
    /// </summary>
    public IReadOnlyList<SnakeNotification> DrainNotifications()
    {
        lock (sync)
        {
            if (session is null) return Array.Empty<SnakeNotification>();
            SnakeNotification[] notifications = session.Notifications.ToArray();
            session.Notifications.Clear();
            return notifications;
        }
    }

    /// <summary>Stops startup/receiving and clears the current session.</summary>
    public async Task DisconnectAsync()
    {
        await lifecycle.WaitAsync().ConfigureAwait(false);
        try { await StopSessionAsync().ConfigureAwait(false); }
        finally { lifecycle.Release(); }
    }

    /// <summary>Disconnects and prevents subsequent connections.</summary>
    public async ValueTask DisposeAsync()
    {
        await lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            disposed = true;
            await StopSessionAsync().ConfigureAwait(false);
        }
        finally { lifecycle.Release(); }
    }

    private async Task RunSessionAsync(Session active, string host, string name, int port, CancellationToken callerToken)
    {
        Exception? failure = null;
        using var stopSocket = active.StopToken.Register(active.Client.Dispose);
        try
        {
            World world;
            DateTime startTime;
            using (var startup = CancellationTokenSource.CreateLinkedTokenSource(active.StopToken, callerToken))
            {
                startup.CancelAfter(connectionTimeout);
                using var cancelStartupSocket = startup.Token.Register(active.Client.Dispose);
                try
                {
                    await active.Client.ConnectAsync(host, port, startup.Token).ConfigureAwait(false);
                    startTime = DateTime.Now;
                    active.GameId = scoreRecorder.StartGame(startTime);
                    active.Client.NoDelay = true;
                    active.Client.SendTimeout = 2000;
                    active.Connection = new NetworkConnection(active.Client);
                    active.Connection.Send(name);
                    int id = ReadInteger(active.Connection, "player ID", minimum: 0);
                    int size = ReadInteger(active.Connection, "world size", minimum: 1);
                    startup.Token.ThrowIfCancellationRequested();
                    world = new World(id, size);
                }
                catch (Exception ex) when (startup.IsCancellationRequested)
                {
                    active.StopToken.ThrowIfCancellationRequested();
                    callerToken.ThrowIfCancellationRequested();
                    throw new TimeoutException("The server did not complete the connection and handshake in time.", ex);
                }
            }
            
            active.StopToken.ThrowIfCancellationRequested();
            
            lock (sync)
            {
                active.StopToken.ThrowIfCancellationRequested();
                active.World = world;
                state = ConnectionState.Connected;
            }

            active.Ready.TrySetResult();
            while (!active.StopToken.IsCancellationRequested)
            {
                ApplyLine(active, world, active.Connection.ReadLine());
            }
        }
        catch (Exception ex)
        {
            // This is the background task boundary. Report a failure to the view
            // rather than leave a faulted receive task unobserved.
            failure = ex;
        }
        finally
        {
            // Closing the socket first releases a blocked PS8 ReadLine/Send.
            active.Client.Dispose();
            lock (active.SendLock)
            {
                try { active.Connection?.Dispose(); }
                catch (Exception ex) when (ex is IOException or SocketException or InvalidOperationException) { }
            }
            if (active.GameId.HasValue)
            {
                int gameId = active.GameId.Value;
                try
                {
                    scoreRecorder.EndGame(gameId);
                }
                catch (Exception ex)
                {
                    lock (sync)
                    {
                        active.Failure ??= ex;
                    }
                }
            }
            lock (sync)
            {
                bool canceled = active.DisconnectRequested ||
                    (failure is OperationCanceledException && callerToken.IsCancellationRequested);
                failure = active.Failure ?? (canceled ? null : failure);
                if (session == active)
                {
                    state = failure is null ? ConnectionState.Disconnected : ConnectionState.Faulted;
                    errorMessage = failure?.Message;
                }

                if (failure is not null) active.Ready.TrySetException(failure);
                else active.Ready.TrySetCanceled();
            }

            active.DisposeCancellation();
        }
    }

    private void ApplyLine(Session active, World world, string line)
    {
        using JsonDocument document = JsonDocument.Parse(line);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Expected a JSON world entity after the handshake.");
        }

        bool isSnake = root.TryGetProperty("snake", out _);
        bool isWall = root.TryGetProperty("wall", out _);
        bool isPower = root.TryGetProperty("power", out _);
        if ((isSnake ? 1 : 0) + (isWall ? 1 : 0) + (isPower ? 1 : 0) != 1)
        {
            throw new InvalidDataException("Expected exactly one entity key: snake, wall, or power.");
        }

        
        if (isSnake)
        {
            Snake snake = root.Deserialize<Snake>(JsonOptions)!;
            if (active.GameId.HasValue)
            {
                int gameId = active.GameId.Value;
                if (!active.MaxScores.TryGetValue(snake.Id, out int maxScore))
                {
                    scoreRecorder.AddPlayer(
                        gameId, snake.Id, snake.Name, snake.Score);
                    maxScore = snake.Score;
                    active.MaxScores.Add(snake.Id, maxScore);
                }
                else if (snake.Score > maxScore)
                {
                    scoreRecorder.UpdateMaxScore(gameId, snake.Id, snake.Score);
                    maxScore = snake.Score;
                    active.MaxScores[snake.Id] = maxScore;
                }
                if (snake.Disconnected)
                {
                    scoreRecorder.SetLeaveTime(gameId, snake.Id);
                }
                snake.MaxScore = maxScore;
            }
            world.Update(snake);
            if (snake.Died || snake.Joined || snake.Disconnected)
            {
                var notification = new SnakeNotification(
                    snake with { Body = Array.AsReadOnly(snake.Body.ToArray()) },
                    DateTimeOffset.UtcNow);
                lock (sync)
                {
                    if (active.Notifications.Count == MaximumNotifications) active.Notifications.Dequeue();

                    active.Notifications.Enqueue(notification);
                }
            }
        }

        else if (isWall)
        {
            world.Update(root.Deserialize<Wall>(JsonOptions)!);
        }
        else
        {
            world.Update(root.Deserialize<Powerup>(JsonOptions)!);
        }
    }

    private static int ReadInteger(NetworkConnection connection, string field, int minimum)
    {
        string line = connection.ReadLine();
        if (!int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value < minimum)
        {
            throw new InvalidDataException($"The server sent an invalid {field} during the handshake.");
        }

        return value;
    }

    // Called only while lifecycle is held. Await the old worker before replacing
    // its session, so late records cannot leak into a newly connected world.
    private async Task StopSessionAsync()
    {
        Session? previous;
        lock (sync)
        {
            previous = session;
            if (previous is not null)
            {
                previous.DisconnectRequested = true;
                state = ConnectionState.Disconnecting;
            }
        }

        if (previous is not null)
        {
            previous.Stop();
            await previous.Worker.ConfigureAwait(false);
        }

        lock (sync)
        {
            session = null;
            state = ConnectionState.Disconnected;
            errorMessage = null;
        }
    }

    private sealed class Session
    {
        private readonly CancellationTokenSource stop = new();

        public Session() { StopToken = stop.Token; }

        public TcpClient Client { get; } = new();
        public object SendLock { get; } = new();
        public CancellationToken StopToken { get; }
        public TaskCompletionSource Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Worker { get; set; } = Task.CompletedTask;
        public NetworkConnection? Connection { get; set; }
        public World? World { get; set; }
        public int? GameId { get; set; }
        public Dictionary<int, int> MaxScores { get; } = new();
        public bool DisconnectRequested { get; set; }
        public Exception? Failure { get; set; }
        public Queue<SnakeNotification> Notifications { get; } = new();

        public void Stop()
        {
            try { stop.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        public void DisposeCancellation() => stop.Dispose();
    }
}
