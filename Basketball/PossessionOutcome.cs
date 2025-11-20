namespace TrackRaceWebSocket;

public class PossessionOutcome
{
    public int Points { get; set; }
    public BasketballPlayer? StealBy { get; set; }
    public BasketballPlayer? TurnoverBy { get; set; }
    public BasketballPlayer? ShotBy { get; set; }
    public BasketballPlayer? AssistBy { get; set; }
    public BasketballPlayer? ReboundBy { get; set; }
    public string PossessionLog { get; set; }
    public BasketballPossessionOutcomeType OutcomeType { get; set; }
}