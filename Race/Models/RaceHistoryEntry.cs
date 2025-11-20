namespace TrackRaceWebSocket.Models;

public class RaceHistoryEntry
{
    public int Id { get; set; }
    public int RacerId { get; set; }
    public string RacerName { get; set; } = string.Empty;
    public double FinishedTime { get; set; }
    public int Place { get; set; }
    public string RaceTimestamp { get; set; } = string.Empty;
}
