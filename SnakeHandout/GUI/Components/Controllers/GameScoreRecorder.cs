
using MySql.Data.MySqlClient;

namespace GUI.Components.Controllers;

/// <summary>
/// Stores game sessions and player scores in the database.
/// </summary>
public class GameScoreRecorder
{
    /// <summary>
    /// Connection string for the database.
    /// </summary>
    private const string ConnectionString = "server=atr.eng.utah.edu;port=3306;database=u1516234;user=u1516234;password=W20040430qz;";

    /// <summary>
    /// Creates a new game record.
    /// </summary>
    /// <param name="startTime">The time the client connected</param>
    /// <returns>The new game id.</returns>
    public int StartGame(DateTime startTime)
    {
        using (MySqlConnection connection = new MySqlConnection(ConnectionString))
        {
            connection.Open();

            using (MySqlCommand command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Games (StartTime) VALUES (@startTime)";
                command.Parameters.AddWithValue("@startTime", startTime);
                command.ExecuteNonQuery();
            }

            using (MySqlCommand idCommand = connection.CreateCommand())
            {
                idCommand.CommandText = "SELECT LAST_INSERT_ID()";
                using (MySqlDataReader reader = idCommand.ExecuteReader())
                {
                    reader.Read();
                    return Convert.ToInt32(reader[0]);
                }
            }
        }
    }

    /// <summary>
    /// Adds a player when first seen in the game.
    /// </summary>
    /// <param name="gameId">The game id.</param>
    /// <param name="playerId">The player id from the server.</param>
    /// <param name="name">the player's name.</param>
    /// <param name="score">the player's score</param>
    public void AddPlayer(int gameId, int playerId, string name, int score)
    {
        using (MySqlConnection connection = new MySqlConnection(ConnectionString))
        {
            connection.Open();
            using (MySqlCommand command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Players " +
                                      "(GameID, PlayerID, Name, MaxScore, EnterTime) " +
                                      "VALUES (@gameId, @playerId, @name, @score, @enterTime)";
                command.Parameters.AddWithValue("@gameId", gameId);
                command.Parameters.AddWithValue("@playerId", playerId);
                command.Parameters.AddWithValue("@name", name);
                command.Parameters.AddWithValue("@score", score);
                command.Parameters.AddWithValue("@enterTime", DateTime.Now);
                command.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// Updates the player's maximum score.
    /// </summary>
    /// <param name="gameId">The game id.</param>
    /// <param name="playerId">The player id.</param>
    /// <param name="score">The new maximum score.</param>
    public void UpdateMaxScore(int gameId, int playerId, int score)
    {
        using (MySqlConnection connection = new MySqlConnection(ConnectionString))
        {
            connection.Open();
            using (MySqlCommand command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE Players SET MaxScore = @score " +
                                      "WHERE GameID = @gameId AND PlayerID = @playerId";
                command.Parameters.AddWithValue("@score", score);
                command.Parameters.AddWithValue("@gameId", gameId);
                command.Parameters.AddWithValue("@playerId", playerId);
                command.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// Records leave time if no leave time is set.
    /// </summary>
    /// <param name="gameId">The game id.</param>
    /// <param name="playerId">The player id.</param>
    public void SetLeaveTime(int gameId, int playerId)
    {
        using (MySqlConnection connection = new MySqlConnection(ConnectionString))
        {
            connection.Open();
            using (MySqlCommand command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE Players SET LeaveTime = @leaveTime " +
                                      "WHERE GameID = @gameId AND PlayerID = @playerId " +
                                      "AND LeaveTime IS NULL";
                command.Parameters.AddWithValue("@leaveTime", DateTime.Now);
                command.Parameters.AddWithValue("@gameId", gameId);
                command.Parameters.AddWithValue("@playerId", playerId);
                command.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// Ends the game and records leave time for players.
    /// </summary>
    /// <param name="gameId">The game id.</param>
    public void EndGame(int gameId)
    {
        using (MySqlConnection connection = new MySqlConnection(ConnectionString))
        {
            connection.Open();
            DateTime endTime = DateTime.Now;

            using (MySqlCommand playerCommand = connection.CreateCommand())
            {
                playerCommand.CommandText = "UPDATE Players SET LeaveTime = @endTime " +
                                            "WHERE GameID = @gameId AND LeaveTime IS NULL";
                playerCommand.Parameters.AddWithValue("@endTime", endTime);
                playerCommand.Parameters.AddWithValue("@gameId", gameId);
                playerCommand.ExecuteNonQuery();
            }

            using (MySqlCommand gameCommand = connection.CreateCommand())
            {
                gameCommand.CommandText = "UPDATE Games SET EndTime = @endTime " +
                                          "WHERE GameID = @gameId";
                gameCommand.Parameters.AddWithValue("@endTime", endTime);
                gameCommand.Parameters.AddWithValue("@gameId", gameId);
                gameCommand.ExecuteNonQuery();
            }
        }
    }
}
