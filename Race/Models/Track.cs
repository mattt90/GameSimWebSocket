namespace TrackRaceWebSocket.Models;

public enum TrackStyle
{
      Rubber,
      Gravel,
      Sand,
      Snow,
      Dirt,
      Grass,
      Stone,
      Blacktop,
      Clay
}

public class Track
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Length { get; set; } = 1000;
    public TrackStyle Style { get; set; } = TrackStyle.Blacktop;
}
