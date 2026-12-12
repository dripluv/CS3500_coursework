
using MySql.Data.MySqlClient;

namespace GUI.Components.Controllers;

public class GameScoreRecorder
{
    private const string ConnectionString =
        "server=atr.eng.utah.edu;port=3306;database=u1516234;user=u1516234;password=W20040430qz;";

    public int StartGame()
    {
        using MySqlConnection connection = new MySqlConnection(ConnectionString);
        connection.Open();

        string sql = "INSERT INTO Games (StartTime) VALUES (@startTime)";
        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@startTime", DateTime.Now);
        command.ExecuteNonQuery();

        using MySqlCommand idCommand =
            new MySqlCommand("SELECT LAST_INSERT_ID()", connection);

        return Convert.ToInt32(idCommand.ExecuteScalar());
    }

    public void AddPlayer(int gameId, int playerId, string name, int score)
    {
        using MySqlConnection connection = new MySqlConnection(ConnectionString);
        connection.Open();

        string sql = "INSERT INTO Players " +
                     "(GameID, PlayerID, Name, MaxScore, EnterTime) " +
                     "VALUES (@gameId, @playerId, @name, @score, @enterTime)";

        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@gameId", gameId);
        command.Parameters.AddWithValue("@playerId", playerId);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@score", score);
        command.Parameters.AddWithValue("@enterTime", DateTime.Now);
        command.ExecuteNonQuery();
    }

    public void UpdateMaxScore(int gameId, int playerId, int score)
    {
        using MySqlConnection connection = new MySqlConnection(ConnectionString);
        connection.Open();

        string sql = "UPDATE Players SET MaxScore = @score " +
                     "WHERE GameID = @gameId AND PlayerID = @playerId";

        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@score", score);
        command.Parameters.AddWithValue("@gameId", gameId);
        command.Parameters.AddWithValue("@playerId", playerId);
        command.ExecuteNonQuery();
    }

    public void SetLeaveTime(int gameId, int playerId)
    {
        using MySqlConnection connection = new MySqlConnection(ConnectionString);
        connection.Open();

        string sql = "UPDATE Players SET LeaveTime = @leaveTime " +
                     "WHERE GameID = @gameId AND PlayerID = @playerId " +
                     "AND LeaveTime IS NULL";

        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@leaveTime", DateTime.Now);
        command.Parameters.AddWithValue("@gameId", gameId);
        command.Parameters.AddWithValue("@playerId", playerId);
        command.ExecuteNonQuery();
    }

    public void EndGame(int gameId)
    {
        using MySqlConnection connection = new MySqlConnection(ConnectionString);
        connection.Open();

        DateTime endTime = DateTime.Now;

        string playerSql = "UPDATE Players SET LeaveTime = @endTime " +
                           "WHERE GameID = @gameId AND LeaveTime IS NULL";

        using MySqlCommand playerCommand = new MySqlCommand(playerSql, connection);
        playerCommand.Parameters.AddWithValue("@endTime", endTime);
        playerCommand.Parameters.AddWithValue("@gameId", gameId);
        playerCommand.ExecuteNonQuery();

        string gameSql = "UPDATE Games SET EndTime = @endTime " +
                         "WHERE GameID = @gameId";

        using MySqlCommand gameCommand = new MySqlCommand(gameSql, connection);
        gameCommand.Parameters.AddWithValue("@endTime", endTime);
        gameCommand.Parameters.AddWithValue("@gameId", gameId);
        gameCommand.ExecuteNonQuery();
    }
}
