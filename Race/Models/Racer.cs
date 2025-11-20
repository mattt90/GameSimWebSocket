namespace TrackRaceWebSocket.Models;

public class Racer
{
    public Racer() {}
    public Racer(
        int speedPoints,
        int accelerationPoints,
        int endurancePoints,
        int staminaPoints)
    {
        MaxSpeed = 200 + (speedPoints * 10);
        Acceleration = 50 + (accelerationPoints * 5);
        Endurance = 0.5 + (endurancePoints * 0.1);
        Stamina = 1 + (staminaPoints * 0.2);
    }

    private const double DT = 0.005;
    private static readonly Random rnd = new();
    public int Id { get; set; } // Database primary key
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public double MaxSpeed { get; set; }
    public double Acceleration { get; set; }
    public double Endurance { get; set; }
    public double Stamina { get; set; }

    // Runtime
    public double Position { get; set; } = 0;
    public double Speed { get; set; } = 0;
    public bool Finished { get; set; } = false;
    public double FinishedTime { get; set; } = 0.0;
    private double _time = 0.0;
    private int _tick = 0;

    public void Reset()
    {
        Finished = false;
        Speed = 0;
        Position = 0;
        FinishedTime = 0.0;
        _time = 0.0;
        _tick = 0;
    }

    public int UpdatePosition(
        Track track,
        TrackEffect trackEffect,
        double variability)
    {
        _tick++;
        _time += DT;
        // fatigue + stamina
        var frac = Position / track.Length;
        var drop = frac * (1 - Endurance) / Stamina;
        var fatigue = Math.Max(0.1, 1 - drop);

        // jittered accel
        var jitter = (rnd.NextDouble() * 2 - 1) * (variability + trackEffect.VarianceBonus);
        var acc = (Acceleration + trackEffect.MaxAccelerationBonus) * (1 + jitter);

        // speed update
        Speed += acc * DT;
        var cappedSpeed = (MaxSpeed + trackEffect.MaxSpeedBonus) * fatigue;
        if (Speed > cappedSpeed)
        {
            Speed = cappedSpeed;
        }

        if (Speed < 0)
        {
            Speed = trackEffect.MinSpeed;
        }

        var min = trackEffect.MinSpeedVariance;
        var max = trackEffect.MaxSpeedVariance;
        var variance = min + (rnd.NextDouble() * (max - min));

        Speed = Speed * variance;

        Position += Speed * DT;

        if (Position >= track.Length)
        {
            Position = track.Length;
            Finished = true;
            FinishedTime = _time;
        }
        var x = (int)(DT * 1000);
        return x;
    }
}
