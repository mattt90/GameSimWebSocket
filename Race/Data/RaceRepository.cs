using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Data;

public class RaceRepository
{
    private readonly string _dbPath;
    public RaceRepository(string dbPath = "racers.db")
    {
        _dbPath = dbPath;
        InitDb();
    }
    private void InitDb()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Race (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Date TEXT NOT NULL,
            Name TEXT,
            Stadium TEXT,
            TrackId INTEGER NOT NULL
        );";
        cmd.ExecuteNonQuery();
    }
    public int CreateRace(string name, string stadium, int trackId)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Race (Date, Name, Stadium, TrackId) VALUES ($date, $name, $stadium, $trackId); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$date", System.DateTime.UtcNow.ToString("s"));
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$stadium", stadium);
        cmd.Parameters.AddWithValue("$trackId", trackId);
        var raceId = (long)cmd.ExecuteScalar();
        return (int)raceId;
    }
    public List<Race> GetRecentRaces(int limit = 10)
    {
        var races = new List<Race>();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT Id, Date, Name, Stadium, TrackId FROM Race ORDER BY Id DESC LIMIT {limit}";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            races.Add(new Race
            {
                Id = reader.GetInt32(0),
                Date = System.DateTime.Parse(reader.GetString(1)),
                Name = reader.GetString(2),
                Stadium = reader.GetString(3),
                TrackId = reader.GetInt32(4),
            });
        }
        return races;
    }

    public Race? GetRace(int id)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Date, Name, Stadium, TrackId FROM Race WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new Race {
                Id = reader.GetInt32(0),
                Date = System.DateTime.Parse(reader.GetString(1)),
                Name = reader.GetString(2),
                Stadium = reader.GetString(3),
                TrackId = reader.GetInt32(4),
            };
        }
        return null;
    }
}
