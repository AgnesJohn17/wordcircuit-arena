using System.Text.Json;
using Microsoft.Data.Sqlite;
using WordCircuit.Arena.Domain;

namespace WordCircuit.Arena.Api;

/// <summary>SQLite state snapshots with atomic expected-version writes.</summary>
public sealed class ArenaStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string _connectionString;

    public ArenaStore(string file)
    {
        var path = Path.GetFullPath(file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE IF NOT EXISTS games (id TEXT PRIMARY KEY NOT NULL, version INTEGER NOT NULL, state_json TEXT NOT NULL);";
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void Add(ArenaGame game)
    {
        using var connection = Open(); using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO games(id,version,state_json) VALUES($id,$version,$json)";
        command.Parameters.AddWithValue("$id", game.Id.ToString());
        command.Parameters.AddWithValue("$version", game.Version);
        command.Parameters.AddWithValue("$json", JsonSerializer.Serialize(game, Json));
        command.ExecuteNonQuery();
    }

    public ArenaGame? Find(Guid id)
    {
        using var connection = Open(); using var command = connection.CreateCommand();
        command.CommandText = "SELECT state_json FROM games WHERE id=$id";
        command.Parameters.AddWithValue("$id", id.ToString());
        var raw = command.ExecuteScalar() as string;
        return raw is null ? null : JsonSerializer.Deserialize<ArenaGame>(raw, Json);
    }

    public bool Update(ArenaGame game, int expectedVersion)
    {
        using var connection = Open(); using var command = connection.CreateCommand();
        command.CommandText = "UPDATE games SET version=$next,state_json=$json WHERE id=$id AND version=$expected";
        command.Parameters.AddWithValue("$next", game.Version);
        command.Parameters.AddWithValue("$json", JsonSerializer.Serialize(game, Json));
        command.Parameters.AddWithValue("$id", game.Id.ToString());
        command.Parameters.AddWithValue("$expected", expectedVersion);
        return command.ExecuteNonQuery() == 1;
    }

    public IReadOnlyList<ArenaGame> All()
    {
        using var connection = Open(); using var command = connection.CreateCommand();
        command.CommandText = "SELECT state_json FROM games";
        using var reader = command.ExecuteReader();
        var games = new List<ArenaGame>();
        while (reader.Read())
        {
            var game = JsonSerializer.Deserialize<ArenaGame>(reader.GetString(0), Json);
            if (game is not null) games.Add(game);
        }
        return games;
    }
}
