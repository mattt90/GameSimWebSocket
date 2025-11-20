namespace TrackRaceWebSocket;

public class ShotOutcome
{
    public BasketballPlayer Shooter { get; set; } = null!;
    public BasketballPlayer? Assistant { get; set; }
    public ShotType Type { get; set; }
    public (double x, double y) LocationFeet { get; set; }
    public bool Made { get; set; }
    public int Points => Type == ShotType.Three ? (Made ? 3 : 0) : (Made ? 2 : 0);
    public bool WasBlocked { get; set; }
    public BasketballPlayer? Blocker { get; set; }

    public override string ToString()
    {
        string loc = $"({LocationFeet.x:F1}ft, {LocationFeet.y:F1}ft)";
        string shot = Type switch
        {
            ShotType.Rim => "shot at rim",
            ShotType.Mid => "midrange",
            ShotType.Three => "three",
            _ => "shot"
        };
        string made = Made ? "made" : "missed";
        string ast = Assistant != null ? $" assisted by {Assistant.Name}" : string.Empty;
        string blk = WasBlocked && Blocker != null ? $" blocked by {Blocker.Name}" : string.Empty;
        return $"{Shooter.Name} {made} a {shot} {loc}{ast}{blk}";
    }
}