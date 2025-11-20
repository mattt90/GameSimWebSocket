namespace TrackRaceWebSocket.Models;

public class RaceResult
{
    public int Id { get; set; }
    public int RaceId { get; set; }
    public int RacerId { get; set; }
    public double FinishedTime { get; set; }
    public int Place { get; set; }
}
