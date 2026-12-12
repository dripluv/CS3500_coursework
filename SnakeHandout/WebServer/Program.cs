using System.Net;
using System.Text;
using MySql.Data.MySqlClient;
using Networking;

namespace WebServer;

/// <summary>
/// Displays recorded Snake games using the networking library.
/// </summary>
public static class WebServer
{
    /// <summary>
    /// The port used by the server.
    /// </summary>
    private const int Port = 80;
    
    /// <summary>
    /// Connection string for the database
    /// </summary>
    private const string ConnectionString = "server=atr.eng.utah.edu;port=3306;database=u1516234;user=u1516234;password=W20040430qz;";
    
    /// <summary>
    /// HTTP headers for successful response.
    /// </summary>
    private const string HttpOkHeader =
        "HTTP/1.1 200 OK\r\n" +
        "Connection: close\r\n" +
        "Content-Type: text/html; charset=UTF-8\r\n";

    /// <summary>
    /// HTTP header for 404 response.
    /// </summary>
    private const string HttpBadHeader =
        "HTTP/1.1 404 Not Found\r\n" +
        "Connection: close\r\n" +
        "Content-Type: text/html; charset=UTF-8\r\n";

    /// <summary>
    /// Starts the web server.
    /// </summary>
    /// <param name="args"></param>
    public static void Main(string[] args)
    {
        Console.WriteLine($"Web server is running at http://localhost:{Port}/");
        Server.StartServer(HandleHttpConnection, Port);
    }

    /// <summary>
    /// Reads an HTTP request and sends the matching HTML page.
    /// </summary>
    /// <param name="client">The network connection.</param>
    private static void HandleHttpConnection(NetworkConnection client)
    {
        try
        {
            Console.WriteLine("new client");
            string request = client.ReadLine();

            string responseHeader = HttpOkHeader;
            Console.WriteLine(request);

            string[] requestParts = request.Split(' ');
            string requestTarget = requestParts[1];
            string path = requestTarget.Split('?')[0];
            string query;
            if (requestTarget.Contains('?'))
            {
                query = requestTarget.Split('?')[1];
            }
            else
            {
                query = "";
            }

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

                bool hasPlayers = false;

                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    using (MySqlCommand command = connection.CreateCommand())
                    {
                        command.CommandText =
                            "SELECT PlayerID, Name, MaxScore, EnterTime, LeaveTime " +
                            $"FROM Players WHERE GameID = {gameId.Value} " +
                            "ORDER BY MaxScore DESC";

                        using (MySqlDataReader dbReader = command.ExecuteReader())
                        {
                            while (dbReader.Read())
                            {
                                hasPlayers = true;
                                int playerId = Convert.ToInt32(dbReader["PlayerID"]);
                                string name = WebUtility.HtmlEncode(Convert.ToString(dbReader["Name"]) ?? "");
                                int maxScore = Convert.ToInt32(dbReader["MaxScore"]);
                                string enterTime = Convert.ToDateTime(dbReader["EnterTime"]).ToString();

                                string leaveTime;
                                if (dbReader["LeaveTime"] == DBNull.Value)
                                {
                                    leaveTime = "Still Playing";
                                }
                                else
                                {
                                    leaveTime = Convert.ToDateTime(dbReader["LeaveTime"]).ToString();
                                }

                                html += $"<tr><td>{playerId}</td>" +
                                        $"<td>{name}</td>" +
                                        $"<td>{maxScore}</td>" +
                                        $"<td>{enterTime}</td>" +
                                        $"<td>{leaveTime}</td></tr>\r\n";
                            }
                        }
                    }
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

                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    using (MySqlCommand command = connection.CreateCommand())
                    {
                        command.CommandText = "SELECT GameID, StartTime, EndTime FROM Games ORDER BY GameID";
                        using (MySqlDataReader dbReader = command.ExecuteReader())
                        {
                            while (dbReader.Read())
                            {
                                int listedGameId = Convert.ToInt32(dbReader["GameID"]);
                                string startTime = Convert.ToDateTime(dbReader["StartTime"]).ToString();
                                string endTime;
                                if (dbReader["EndTime"] == DBNull.Value)
                                {
                                    endTime = "In Progress";
                                }
                                else
                                {
                                    endTime = Convert.ToDateTime(dbReader["EndTime"]).ToString();
                                }
                                html += $"<tr><td><a href=\"/games?gid={listedGameId}\">{listedGameId}</a></td>" + $"<td>{startTime}</td><td>{endTime}</td></tr>\r\n";
                            }
                        }
                    }
                }
                html += "  </table>\r\n" +
                        "  <p><a href=\"/\">Home</a></p>\r\n" +
                        "</html>";
            }
            else if (path != "/")
            {
                responseHeader = HttpBadHeader;
                html = "<html><h3>Page not found</h3></html>";
            }

            int contentLength = Encoding.UTF8.GetByteCount(html + Environment.NewLine);
            string response = responseHeader + $"Content-Length: {contentLength}\r\n\r\n" + html;
            client.Send(response);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Request failed: " + ex.Message);
        }

        try { client.Disconnect(); }
        catch (Exception ex) { Console.WriteLine("Connection close failed: " + ex.Message); }
    }
}
