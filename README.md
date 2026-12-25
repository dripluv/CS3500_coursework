# CS 3500 — Software Practice

Course projects for **CS 3500: Software Practice** at the **University of Utah**, developed in C# and .NET. This repository follows the progression from a spreadsheet engine and web interface to TCP networking, a multiplayer Snake client, and database-backed game history.

## Projects

| Project | Highlights | Location |
| --- | --- | --- |
| Spreadsheet | Formula evaluation, dependency tracking, automatic recalculation, JSON persistence, and a Blazor interface | [Spreadsheet](Spreadsheet/) |
| TCP Chat | Reusable networking classes, a multi-client chat server, and a browser-based chat client | [Chat](ps8_handout-1/) |
| Snake & Score Server | Multiplayer game client, canvas rendering, MySQL score recording, and an HTTP server for game history | [Snake](SnakeHandout/) |

### Spreadsheet

A spreadsheet application built from separate formula, dependency graph, and spreadsheet libraries.

- Evaluates arithmetic formulas with cell references and recalculates dependent cells after edits.
- Rejects circular dependencies while preserving the previous valid state.
- Supports text, numbers, formulas, and JSON save/load.
- Provides an editable A1–Z50 grid in Blazor.
- Includes a live dashboard with numeric summaries and a bar chart.
- Includes MSTest projects for formulas, dependency graphs, and spreadsheet behavior.

### TCP Chat

A client-server chat application that introduces the networking layer used in the later Snake project.

- Wraps TCP connections with line-based send and receive operations.
- Accepts multiple clients and broadcasts messages with player names.
- Provides connection controls and messaging through a Blazor interface.
- Uses synchronization when accessing shared client connections.

### Snake & Score Server

A Blazor multiplayer Snake client that connects to a separate course-provided game server.

- Processes JSON world updates and sends keyboard movement commands over TCP.
- Separates game state, connection handling, and rendering into models, a controller, and a view.
- Renders snakes, walls, food, and death effects on an HTML canvas.
- Includes a live leaderboard, follow-player camera, and full-map view.
- Records game sessions, player participation, and maximum scores in MySQL.
- Serves game history through a separate TCP-based HTTP server with `/`, `/games`, and `/games?gid=<id>` routes.

The game server controls movement, collisions, scoring, and respawning. The client displays server state and sends player input.

## Running the Projects

The current projects target **.NET 10**. Install a compatible .NET SDK and run the commands below from the repository root. For Blazor apps, open the local URL printed in the terminal.

### Spreadsheet

```sh
dotnet run --project Spreadsheet/GUI/GUI.csproj
```

Open the spreadsheet from the app's navigation menu. The solution also contains `FormulaTests`, `DependencyGraphTests`, and `SpreadsheetTests`, which can be run with an MSTest-compatible test runner in Rider or Visual Studio.

### TCP Chat

Start the server, then start the client app in another terminal:

```sh
dotnet run --project ps8_handout-1/ChatServer/ChatServer.csproj
dotnet run --project ps8_handout-1/ChatClient/ChatClient/ChatClient.csproj
```

Open `/chatclient` on the client app's local URL. For a local server, connect to `localhost` on port `11000`. Open multiple browser tabs to connect as separate users.

### Snake & Score Server

This project requires additional setup: a compatible course Snake game server and a MySQL database with the expected `Games` and `Players` tables. The game server and a database setup script are not included in this repository.

The current implementation uses database connection strings in `GameScoreRecorder.cs` and `WebServer/Program.cs`. Both components must point to your own configured database. Keep credentials outside version control. The Snake client records sessions during gameplay, so its database setup is part of running the client.

After configuring those dependencies, start the game server and run:

```sh
dotnet run --project SnakeHandout/GUI/GUI.csproj
```

Open **Game** in the app, enter the game server address and port (default `11000`), and connect with a player name. Use **WASD** or the **arrow keys** to steer.

To browse recorded game history, run the separate score web server:

```sh
dotnet run --project SnakeHandout/WebServer/WebServer.csproj
```

It listens on port `80` by default. Open `http://localhost/`; that port must be available. The chat server and the Snake game server also share a default port, so run them separately or configure different ports.

## Course Context and Attribution

This repository contains coursework, including course-provided starter code and collaborative assignments. Contributors identified in the source include **Zhifang Xiao** and **Qiaozheng Wang**; individual files and Git history provide attribution. The Snake game server is supplied separately by the course.

The applications' About pages document AI assistance used for specific features and assets. Existing source notices and attribution are preserved.

These projects are shared as a record of learning and development. If you are taking the course, follow your instructor's academic integrity policy and complete your own work.
