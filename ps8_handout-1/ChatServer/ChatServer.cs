// <copyright file="ChatServer.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

// Editted by Zhifang Xiao & Qiaozheng Wang
// Date: 2026.11.13

using Networking;

// ReSharper disable once CheckNamespace
namespace Chatting;

/// <summary>
///   A simple ChatServer that handles clients separately and replies with a static message.
/// </summary>
public abstract class ChatServer
{

    /// <summary>
    /// Store all the connections to the server.
    /// </summary>
    private static readonly List<NetworkConnection> Connections = new();
    
    /// <summary>
    ///   The main program.
    /// </summary>
    private static void Main( string[] _ )
    {
        Server.StartServer( HandleConnect, 11_000 );
        Console.Read(); // don't stop the program.
    }

    /// <summary>
    ///   <pre>
    ///     When a new connection is established, enter a loop that receives from and
    ///     replies to a client.
    ///   </pre>
    /// </summary>
    ///
    private static void HandleConnect( NetworkConnection connection )
    {
        // handle all messages until disconnect.
        try
        {
            lock (Connections)
            {
                Connections.Add(connection);
            }
            string name = connection.ReadLine();
            
            while ( true )
            {
                string message = $"{name}: {connection.ReadLine()}";

                lock (Connections)
                {
                    foreach(NetworkConnection client in Connections)
                    {
                        client.Send(message);
                    }
                }
            }
        }
        catch ( Exception ex)
        {
            Console.WriteLine($"Client disconnected: {ex.Message}");
        }
    }
}