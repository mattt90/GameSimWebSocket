namespace TrackRaceWebSocket;

public class BasketballGameState
{
    public int HomeScore { get; set; }
    public int AwayScore { get; set; }
    public int Quarter { get; set; } = 1;
    public TimeSpan TimeRemaining { get; set; } = TimeSpan.FromMinutes(12);
    public bool IsHomePossession { get; set; } = true;
    public bool IsOvertime { get; set; }
}