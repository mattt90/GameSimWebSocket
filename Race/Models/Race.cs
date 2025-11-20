using System;
using System.Collections.Generic;

namespace TrackRaceWebSocket.Models;

public class Race
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Stadium { get; set; } = string.Empty;
    public List<int> RacerIds { get; set; } = new();
    public int TrackId { get; set; }
    public double Variability { get; set; } = 0.50; //0.95;
}
