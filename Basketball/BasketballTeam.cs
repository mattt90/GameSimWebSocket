namespace TrackRaceWebSocket;

public class BasketballTeam
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public List<BasketballPlayer> OnCourt { get; }

    public BasketballTeam(string name, IEnumerable<BasketballPlayer> five)
    {
        Name = name;
        OnCourt = five.ToList();
        foreach (var p in OnCourt)
        {
            p.MIN = 48; // treat starters as full-game for simplicity
        }
    }
}