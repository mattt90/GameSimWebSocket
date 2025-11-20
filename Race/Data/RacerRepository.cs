using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Data;

public class RacerRepository
{
    private readonly string _dbPath;
    public RacerRepository(string dbPath = "racers.db")
    {
        _dbPath = dbPath;
        InitDb();
    }

    private void InitDb()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Racers (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL,
            Color TEXT NOT NULL,
            MaxSpeed REAL,
            Acceleration REAL,
            Endurance REAL,
            Stamina REAL
        );";
        cmd.ExecuteNonQuery();
    }

    public List<Racer> LoadRacers()
    {
        var racers = new List<Racer>();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Color, MaxSpeed, Acceleration, Endurance, Stamina FROM Racers";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            racers.Add(new Racer {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Color = reader.GetString(2),
                MaxSpeed = reader.GetDouble(3),
                Acceleration = reader.GetDouble(4),
                Endurance = reader.GetDouble(5),
                Stamina = reader.GetDouble(6)
            });
        }
        return racers;
    }

    public void InsertRacer(Racer r)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Racers (Name, Color, MaxSpeed, Acceleration, Endurance, Stamina) VALUES ($name, $color, $max, $acc, $end, $sta)";
        cmd.Parameters.AddWithValue("$name", r.Name);
        cmd.Parameters.AddWithValue("$color", r.Color);
        cmd.Parameters.AddWithValue("$max", r.MaxSpeed);
        cmd.Parameters.AddWithValue("$acc", r.Acceleration);
        cmd.Parameters.AddWithValue("$end", r.Endurance);
        cmd.Parameters.AddWithValue("$sta", r.Stamina);
        cmd.ExecuteNonQuery();
    }

    public int? GetRacerIdByName(string name)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Racers WHERE Name = $name LIMIT 1";
        cmd.Parameters.AddWithValue("$name", name);
        var result = cmd.ExecuteScalar();
        return result == null ? null : (int?)(long)result;
    }
}
