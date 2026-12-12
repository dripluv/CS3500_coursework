using System.Net;
using System.Net.Sockets;
using System.Text;
using MySql.Data.MySqlClient;

const int port = 8080;
const string connectionString = "server=atr.eng.utah.edu;port=3306;database=u1516234;user=u1516234;password=W20040430qz;";

TcpListener listener = new TcpListener(IPAddress.Loopback, port);
listener.Start();

Console.WriteLine($"Web server is running at http://localhost:{port}/");

while (true)
{
    using TcpClient client = listener.AcceptTcpClient();
    using NetworkStream stream = client.GetStream();
    using StreamReader reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);

    string? requestLine = reader.ReadLine();
    if (requestLine == null)
    {
        continue;
    }
    string? headerLine;
    while ((headerLine = reader.ReadLine()) != null && headerLine.Length > 0)
    {
    }
    Console.WriteLine(requestLine);
    
    string[] requestParts = requestLine.Split(' ');
    string requestTarget = requestParts[1];
    string path = requestTarget.Split('?')[0];
    string query = requestTarget.Contains('?')
        ? requestTarget.Split('?')[1]
        : "";

    int? gameId = null;
    foreach (string parameter in query.Split('&'))
    {
        string[] parts = parameter.Split('=');
        if (parts.Length == 2 &&
            parts[0] == "gid" &&
            int.TryParse(parts[1], out int parsedId))
        {
            gameId = parsedId;
        }
    }
    
    string html = "<html>\r\n" +
                  "  <h3>Welcome to the Snake Games Database!</h3>\r\n" +
                  "  <a href=\"/games\">View Games</a>\r\n" +
                  "</html>";
    
    if (path == "/games" && gameId.HasValue)
    {
        html = "<html>\r\n" +
               $"  <h3>Game {gameId.Value}</h3>\r\n" +
               "  <table border=\"1\">\r\n" +
               "    <tr><th>Player ID</th><th>Name</th><th>Max Score</th><th>Enter Time</th><th>Leave Time</th></tr>\r\n";

        using MySqlConnection connection = new MySqlConnection(connectionString);

        connection.Open();

        string sql = "SELECT PlayerID, Name, MaxScore, EnterTime, LeaveTime " +
                     "FROM Players WHERE GameID = @gameId " +
                     "ORDER BY MaxScore DESC";

        using MySqlCommand command =
            new MySqlCommand(sql, connection);

        command.Parameters.AddWithValue("@gameId", gameId.Value);

        using MySqlDataReader dbReader = command.ExecuteReader();

        bool hasPlayers = false;

        while (dbReader.Read())
        {
            hasPlayers = true;
            int playerId = Convert.ToInt32(dbReader["PlayerID"]);
            string name = WebUtility.HtmlEncode(
                Convert.ToString(dbReader["Name"]) ?? "");
            int maxScore = Convert.ToInt32(dbReader["MaxScore"]);
            string enterTime = Convert.ToDateTime(dbReader["EnterTime"]).ToString();

            int leaveColumn = dbReader.GetOrdinal("LeaveTime");
            string leaveTime = dbReader.IsDBNull(leaveColumn)
                ? "Still Playing"
                : dbReader.GetDateTime(leaveColumn).ToString();

            html += $"<tr><td>{playerId}</td>" +
                    $"<td>{name}</td>" +
                    $"<td>{maxScore}</td>" +
                    $"<td>{enterTime}</td>" +
                    $"<td>{leaveTime}</td></tr>\r\n";
        }

        if (!hasPlayers)
        {
            html += "<tr><td colspan=\"5\">No players recorded.</td></tr>\r\n";
        }

        html += "  </table>\r\n" +
                "  <p><a href=\"/games\">Back to Games</a></p>\r\n" +
                "</html>";
    }
    
    else if (path == "/games")
    {
        html = "<html>\r\n" +
               "  <h3>All Games</h3>\r\n" +
               "  <table border=\"1\">\r\n" +
               "    <tr><th>Game ID</th><th>Start Time</th><th>End Time</th></tr>\r\n";

        using MySqlConnection connection = new MySqlConnection(connectionString);
        connection.Open();
        string sql = "SELECT GameID, StartTime, EndTime FROM Games ORDER BY GameID";

        using MySqlCommand command = new MySqlCommand(sql, connection);
        using MySqlDataReader dbReader = command.ExecuteReader();

        while (dbReader.Read())
        {
            int listedGameId = dbReader.GetInt32(dbReader.GetOrdinal("GameID"));
            string startTime = dbReader.GetDateTime(dbReader.GetOrdinal("StartTime")).ToString();
            int endTimeColumn = dbReader.GetOrdinal("EndTime");
            string endTime = dbReader.IsDBNull(endTimeColumn)
                ? "In Progress"
                : dbReader.GetDateTime(endTimeColumn).ToString();
            html += $"<tr><td><a href=\"/games?gid={listedGameId}\">{listedGameId}</a></td>" + $"<td>{startTime}</td><td>{endTime}</td></tr>\r\n";
        }
        html += "  </table>\r\n" +
                "  <p><a href=\"/\">Home</a></p>\r\n" +
                "</html>";
    }


    byte[] body = Encoding.UTF8.GetBytes(html);
    string header = "HTTP/1.1 200 OK\r\n" +
                    "Connection: close\r\n" +
                    "Content-Type: text/html; charset=UTF-8\r\n" +
                    $"Content-Length: {body.Length}\r\n" +
                    "\r\n";
    byte[] headerBytes = Encoding.ASCII.GetBytes(header);
    stream.Write(headerBytes, 0, headerBytes.Length);
    stream.Write(body, 0, body.Length);
}