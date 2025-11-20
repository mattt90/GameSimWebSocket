namespace TrackRaceWebSocket.Models;

public class RaceData
{
    public string Name { get; set; } = string.Empty;
    public string Track { get; set; } = string.Empty;
    public string TrackStyle { get; set; } = string.Empty;
    public int TrackLength { get; set; } = 1000;
}
