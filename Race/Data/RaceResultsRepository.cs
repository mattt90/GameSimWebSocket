using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Data;

public class RaceResultsRepository
{
    private readonly string _dbPath;
    public RaceResultsRepository(string dbPath = "racers.db")
    {
        _dbPath = dbPath;
        InitDb();
    }
    private void InitDb()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS RaceResults (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            RaceId INTEGER NOT NULL,
            RacerId INTEGER NOT NULL,
            FinishedTime REAL,
            Place INTEGER,
            FOREIGN KEY(RaceId) REFERENCES Race(Id),
            FOREIGN KEY(RacerId) REFERENCES Racers(Id)
        );";
        cmd.ExecuteNonQuery();
    }
    public void SaveRaceResults(int raceId, List<(int RacerId, double FinishedTime, int Place)> results)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        foreach (var r in results)
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO RaceResults (RaceId, RacerId, FinishedTime, Place) VALUES ($raceId, $racerId, $time, $place)";
            cmd.Parameters.AddWithValue("$raceId", raceId);
            cmd.Parameters.AddWithValue("$racerId", r.RacerId);
            cmd.Parameters.AddWithValue("$time", r.FinishedTime);
            cmd.Parameters.AddWithValue("$place", r.Place);
            cmd.ExecuteNonQuery();
        }
    }
    public List<RaceResult> GetRaceResults(int raceId)
    {
        var results = new List<RaceResult>();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT Id, RaceId, RacerId, FinishedTime, Place FROM RaceResults WHERE RaceId = $raceId ORDER BY Place ASC";
        cmd.Parameters.AddWithValue("$raceId", raceId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new RaceResult {
                Id = reader.GetInt32(0),
                RaceId = reader.GetInt32(1),
                RacerId = reader.GetInt32(2),
                FinishedTime = reader.GetDouble(3),
                Place = reader.GetInt32(4)
            });
        }
        return results;
    }
    public List<RaceResult> GetAllResultsForRacer(int racerId)
    {
        var results = new List<RaceResult>();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT Id, RaceId, RacerId, FinishedTime, Place FROM RaceResults WHERE RacerId = $racerId ORDER BY RaceId DESC";
        cmd.Parameters.AddWithValue("$racerId", racerId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new RaceResult {
                Id = reader.GetInt32(0),
                RaceId = reader.GetInt32(1),
                RacerId = reader.GetInt32(2),
                FinishedTime = reader.GetDouble(3),
                Place = reader.GetInt32(4)
            });
        }
        return results;
    }
}
