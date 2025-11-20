/*
using System;
using System.Collections.Generic;
using System.Linq;

namespace TrackRacingSim;

public static class MathUtil
{
    public static double Clamp(double x, double lo, double hi) => Math.Max(lo, Math.Min(hi, x));
    public static double Lerp(double a, double b, double t) => a + (b - a) * Clamp(t, 0.0, 1.0);

    // Gaussian noise via Box–Muller
    public static double Gauss(Random rng, double sigma)
    {
        if (sigma <= 0) return 0;
        double u = 1.0 - rng.NextDouble();
        double v = 1.0 - rng.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v) * sigma;
    }
}

public enum Discipline
{
    SHORT,
    LONG
}

public sealed class RacerConfig
{
    public string Id { get; }
    public Discipline Discipline { get; }
    public double EnduranceSpeed { get; }   // m/s
    public double SprintSpeed { get; }      // m/s
    public double MaxAccel { get; }         // m/s^2
    public double MaxDecel { get; }         // m/s^2
    public double FatigueRate { get; }      // 1/s
    public double RecoveryRate { get; }     // 1/s
    public double VariabilitySigma { get; } // m/s noise around target
    public double AccelGain { get; }        // proportional control gain

    public RacerConfig(
        string id,
        Discipline discipline,
        double enduranceSpeed,
        double sprintSpeed,
        double maxAccel,
        double maxDecel,
        double fatigueRate,
        double recoveryRate,
        double variabilitySigma = 0.1,
        double accelGain = 2.0)
    {
        Id = id;
        Discipline = discipline;
        EnduranceSpeed = enduranceSpeed;
        SprintSpeed = sprintSpeed;
        MaxAccel = maxAccel;
        MaxDecel = maxDecel;
        FatigueRate = fatigueRate;
        RecoveryRate = recoveryRate;
        VariabilitySigma = variabilitySigma;
        AccelGain = accelGain;
    }
}

public sealed class RacerSnapshot
{
    public string Id { get; init; } = "";
    public double Time { get; init; } = 0;       // s
    public double Position { get; init; } = 0;   // m
    public double Velocity { get; init; } = 0;   // m/s
    public double Stamina { get; init; } = 1;    // 0..1
    public bool Finished { get; init; } = false;
    public double? FinishTime { get; init; } = null;
}

public sealed class Racer
{
    private static readonly Random Rng = new Random();

    public string Id => _cfg.Id;
    private readonly RacerConfig _cfg;

    // Dynamic state
    private double _time;       // s
    private double _position;   // m
    private double _velocity;   // m/s
    private double _stamina;    // 0..1
    private bool _finished;
    private double? _finishTime;

    public Racer(RacerConfig cfg)
    {
        _cfg = cfg;
        Reset();
    }

    public void Reset()
    {
        _time = 0;
        _position = 0;
        _velocity = 0;
        _stamina = 1;
        _finished = false;
        _finishTime = null;
    }

    private double EffectiveMaxSpeed()
    {
        // Interpolates between endurance and sprint speeds based on stamina
        return _cfg.EnduranceSpeed + _stamina * (_cfg.SprintSpeed - _cfg.EnduranceSpeed);
    }

    private double TargetSpeed(double progress, double remaining)
    {
        double effMax = EffectiveMaxSpeed();

        if (_cfg.Discipline == Discipline.SHORT)
        {
            // Fast start -> settle -> kick
            double tgt =
                progress < 0.2
                    ? MathUtil.Lerp(effMax, _cfg.EnduranceSpeed * 1.05, progress / 0.2)
                    : MathUtil.Lerp(_cfg.EnduranceSpeed * 1.05, _cfg.EnduranceSpeed, (progress - 0.2) / 0.6);

            if (progress > 0.9 && _stamina > 0.2)
            {
                double kick = MathUtil.Lerp(0, (effMax - _cfg.EnduranceSpeed) * 0.5, (progress - 0.9) / 0.1);
                tgt += kick;
            }

            tgt += MathUtil.Gauss(Rng, _cfg.VariabilitySigma);
            return MathUtil.Clamp(tgt, 0, effMax);
        }
        else
        {
            // LONG: even pace near endurance, small late nudge/kick
            double tgt = _cfg.EnduranceSpeed;

            if (progress > 0.8)
            {
                double nudge = MathUtil.Lerp(0, _cfg.EnduranceSpeed * 0.05, (progress - 0.8) / 0.2);
                tgt += nudge;
            }
            if (progress > 0.9 && _stamina > 0.3)
            {
                double kick = MathUtil.Lerp(0, (effMax - _cfg.EnduranceSpeed) * 0.25, (progress - 0.9) / 0.1);
                tgt += kick;
            }

            tgt += MathUtil.Gauss(Rng, _cfg.VariabilitySigma);
            return MathUtil.Clamp(tgt, 0, effMax);
        }
    }

    private void UpdateStamina(double dt)
    {
        double above = Math.Max(0, _velocity - _cfg.EnduranceSpeed);
        double reserve = Math.Max(1e-6, _cfg.SprintSpeed - _cfg.EnduranceSpeed);
        double effort = above / reserve; // proportional cost when above endurance

        if (effort > 0)
        {
            _stamina -= _cfg.FatigueRate * effort * dt;
        }
        else
        {
            _stamina += _cfg.RecoveryRate * (1 - _stamina) * dt;
        }

        _stamina = MathUtil.Clamp(_stamina, 0, 1);
    }

    // Advance by dt seconds on a track of length raceDistance (meters)
    public RacerSnapshot Step(double dt, double raceDistance)
    {
        if (_finished)
            return Snapshot();

        double prevPos = _position;
        double progress = raceDistance > 0 ? _position / raceDistance : 0.0;
        double remaining = Math.Max(0.0, raceDistance - _position);

        // Proportional control towards target speed; acceleration bounded by capability and stamina
        double tgt = TargetSpeed(progress, remaining);
        double desiredDv = tgt - _velocity;
        double aRaw = desiredDv * _cfg.AccelGain;
        double maxA = _cfg.MaxAccel * (0.5 + 0.5 * _stamina);
        double a = MathUtil.Clamp(aRaw, -_cfg.MaxDecel, maxA);

        // Semi-implicit Euler integration
        _velocity = Math.Max(0.0, _velocity + a * dt);
        _position += _velocity * dt;

        UpdateStamina(dt);

        _time += dt;

        // Finish line crossing with interpolation for exact finish time
        if (_position >= raceDistance)
        {
            double posDelta = _position - prevPos;
            double overshoot = _position - raceDistance;
            double alpha = posDelta > 0 ? 1.0 - overshoot / posDelta : 1.0;

            _position = raceDistance;

            double dtToFinish = MathUtil.Clamp(alpha * dt, 0.0, dt);
            _time -= dt - dtToFinish;
            _finished = true;
            _finishTime = _time;
        }

        return Snapshot();
    }

    public RacerSnapshot Snapshot() => new RacerSnapshot
    {
        Id = _cfg.Id,
        Time = _time,
        Position = _position,
        Velocity = _velocity,
        Stamina = _stamina,
        Finished = _finished,
        FinishTime = _finishTime
    };
}

public sealed class RaceConfig
{
    public double Distance { get; } // meters
    public double Dt { get; }       // seconds per tick
    public double MaxTime { get; }  // safety cap (s)

    public RaceConfig(double distance, double dt, double maxTime = 24 * 60 * 60)
    {
        Distance = distance;
        Dt = dt;
        MaxTime = maxTime;
    }
}

public sealed class FinishEntry
{
    public string Id { get; init; } = string.Empty;
    public double FinishTime { get; init; }
}

public sealed class RaceResult
{
    public List<FinishEntry> Order { get; init; } = new List<FinishEntry>();
    public Dictionary<string, List<RacerSnapshot>> Traces { get; init; } = new Dictionary<string, List<RacerSnapshot>>();
}

public sealed class Race
{
    private readonly List<Racer> _racers;
    private readonly RaceConfig _cfg;

    public Race(IEnumerable<Racer> racers, RaceConfig cfg)
    {
        _racers = racers.ToList();
        _cfg = cfg;
    }

    public RaceResult Run()
    {
        var traces = new Dictionary<string, List<RacerSnapshot>>();
        foreach (var r in _racers)
        {
            r.Reset();
            traces[r.Id] = new List<RacerSnapshot> { r.Snapshot() };
        }

        double t = 0.0;
        int unfinished = _racers.Count;

        while (unfinished > 0 && t < _cfg.MaxTime)
        {
            foreach (var r in _racers)
            {
                bool before = r.Snapshot().Finished;
                var snap = r.Step(_cfg.Dt, _cfg.Distance);
                traces[r.Id].Add(snap);
                if (!before && snap.Finished) unfinished--;
            }
            t += _cfg.Dt;
        }

        var order = _racers
            .Select(r => r.Snapshot())
            .Where(s => s.FinishTime.HasValue)
            .OrderBy(s => s.FinishTime!.Value)
            .Select(s => new FinishEntry { Id = s.Id, FinishTime = s.FinishTime!.Value })
            .ToList();

        return new RaceResult
        {
            Order = order,
            Traces = traces
        };
    }
}

// Example usage
public static class Program
{
    public static void Main()
    {
        var sprinter = new Racer(new RacerConfig(
            id: "Sprinter",
            discipline: Discipline.SHORT,
            enduranceSpeed: 7.5,   // m/s
            sprintSpeed: 11.5,     // m/s
            maxAccel: 3.2,
            maxDecel: 4.0,
            fatigueRate: 0.9,
            recoveryRate: 0.25,
            variabilitySigma: 0.08,
            accelGain: 2.5
        ));

        var endurance = new Racer(new RacerConfig(
            id: "Endurance",
            discipline: Discipline.LONG,
            enduranceSpeed: 6.2,
            sprintSpeed: 9.0,
            maxAccel: 2.2,
            maxDecel: 3.0,
            fatigueRate: 0.45,
            recoveryRate: 0.4,
            variabilitySigma: 0.05,
            accelGain: 1.8
        ));

        // 1500m race @ 20ms tick
        var race1500 = new Race(new[] { sprinter, endurance }, new RaceConfig(distance: 1500, dt: 0.02));
        var result1500 = race1500.Run();
        Console.WriteLine("1500m order:");
        foreach (var e in result1500.Order)
            Console.WriteLine($"  {e.Id} -> {e.FinishTime:F2}s");

        // 10,000m race @ 50ms tick
        var race10k = new Race(new[] { sprinter, endurance }, new RaceConfig(distance: 10_000, dt: 0.05));
        var result10k = race10k.Run();
        Console.WriteLine("10k order:");
        foreach (var e in result10k.Order)
            Console.WriteLine($"  {e.Id} -> {e.FinishTime:F2}s");

        // Access a trace for rendering or analysis
        var sprinterTrace = result10k.Traces["Sprinter"];
        var last = sprinterTrace[^1];
        Console.WriteLine($"Sprinter final snapshot: pos={last.Position:F1}m, time={last.Time:F2}s, v={last.Velocity:F2}m/s, finished={last.Finished}");
    }
}

*/