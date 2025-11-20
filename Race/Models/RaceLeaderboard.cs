namespace TrackRaceWebSocket.Models;

public class RaceLeaderboard
{
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public double Position { get; set; }
    public double Speed { get; set; }
    public bool Finished { get; set; }
    public double FinishedTime { get; set; }
    public int Index { get; set; }
    public int Place { get; set; }
}
