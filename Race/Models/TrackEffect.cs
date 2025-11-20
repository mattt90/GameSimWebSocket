namespace TrackRaceWebSocket.Models;

public class TrackEffect
{
    public int MaxSpeedBonus { get; set; } = 0;
    public int AccelerationStartBonus { get; set; } = 0; // TODO: use this
    public int MaxAccelerationBonus { get; set; } = 0;
    public double VarianceBonus { get; set; } = 0.0;
    public int MinSpeed { get; set; } = 1;
    public double MinSpeedVariance { get; set; } = 0.95;
    public double MaxSpeedVariance { get; set; } = 1.05;
}