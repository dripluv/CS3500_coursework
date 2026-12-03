namespace GUI.Components.Controllers;

/// <summary>The state of the client's connection to the Snake server.</summary>
public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Disconnecting,
    Faulted,
}
