using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace TrackRaceWebSocket.Data;

public class RaceRacersRepository
{
    private readonly string _dbPath;
    public RaceRacersRepository(string dbPath = "racers.db")
    {
        _dbPath = dbPath;
        InitDb();
    }
    private void InitDb()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS RaceRacers (
            RaceId INTEGER NOT NULL,
            RacerId INTEGER NOT NULL,
            PRIMARY KEY (RaceId, RacerId),
            FOREIGN KEY(RaceId) REFERENCES Race(Id),
            FOREIGN KEY(RacerId) REFERENCES Racers(Id)
        );";
        cmd.ExecuteNonQuery();
    }
    public void AddRacersToRace(int raceId, List<int> racerIds)
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        foreach (var racerId in racerIds)
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO RaceRacers (RaceId, RacerId) VALUES ($raceId, $racerId)";
            cmd.Parameters.AddWithValue("$raceId", raceId);
            cmd.Parameters.AddWithValue("$racerId", racerId);
            cmd.ExecuteNonQuery();
        }
    }
    public List<int> GetRacersForRace(int raceId)
    {
        var ids = new List<int>();
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT RacerId FROM RaceRacers WHERE RaceId = $raceId";
        cmd.Parameters.AddWithValue("$raceId", raceId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            ids.Add(reader.GetInt32(0));
        return ids;
    }
}
