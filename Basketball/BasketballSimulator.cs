namespace TrackRaceWebSocket;

public class BasketballSimulator
{
    private readonly Random _rng;
    private const int QuarterLength = 12 * 60; // 12 minutes in seconds
    private const int OvertimeQuarterLength = 5 * 60; // 5 minutes in seconds
    private const int ShotClock = 24; // 24 seconds per possession
    private const int MinPossessionLength = 5; // 5 seconds minimum possession length

    public List<QuarterOutcome> QuarterOutputs { get; set; } = new();
    public BasketballTeam Home { get; set; }
    public BasketballTeam Away { get; set; }
    public int CurrentQuarter { get; set; } = 1;
    public bool HomePossession { get; set; } = true;
    public double TimeLeftInQuarter { get; set; } = QuarterLength;
    public int HomeScore { get; set; } = 0;
    public int AwayScore { get; set; } = 0;
    public bool IsGameStarted { get; set; }
    public bool IsQuarterEnd { get; set; }
    public bool IsHomeWinTipOff { get; set; }
    public bool IsGameOver => CurrentQuarter > 4 && HomeScore != AwayScore;

    public BasketballSimulator(
        BasketballTeam home,
        BasketballTeam away,
        int? seed = null)
    {
        Home = home;
        Away = away;
        _rng = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    /*
    public QuarterOutcome SimulateQuarter(
        BasketballTeam home,
        BasketballTeam away,
        bool isHomePossession = true,
        int time = QuarterLength)
    {
        var outcome = new QuarterOutcome();

        do
        {
            // TODO: change this to take into what kind of offense (fast break, marquette stall, etc)
            var possessionTime = _rng.Next(MinPossessionLength, ShotClock + 1);

            var offense = isHomePossession ? home : away;
            var defense = isHomePossession ? away : home;

            if (possessionTime > time)
            {
                outcome.PossessionLog.Add($"{offense.Name} ran out the clock.");
                return outcome;
            }

            if (possessionTime > ShotClock)
            {
                // TODO: Implement shot clock violation logic
                outcome.PossessionLog.Add($"{offense.Name} shot clock violation.");
                isHomePossession = !isHomePossession;
            }
            else
            {
                var possessionOutcome = SimulatePossession();
                outcome.PossessionLog.AddRange(possessionOutcome.PossessionLog);

                if (isHomePossession)
                {
                    outcome.HomePoints += possessionOutcome.Points;
                }
                else
                {
                    outcome.AwayPoints += possessionOutcome.Points;
                }
            }

            // Nudge fatigue
            ApplyFatigue(offense.OnCourt);
            ApplyFatigue(defense.OnCourt);

            time -= possessionTime;
        }
        while (time > 0);

        return outcome;
    }
    */
/*
    public void SimulateGame(
        BasketballTeam home,
        BasketballTeam away,
        int quarterLength = QuarterLength,
        int overtimeQuarterLength = OvertimeQuarterLength,
        bool verbose = true)
    {
        int homeScore = 0, awayScore = 0;
        var log = new List<string>();
        //bool homeBall = true;

        var firstQuarterOutcome = SimulateQuarter(home, away, true, quarterLength);
        log.AddRange(firstQuarterOutcome.PossessionLog);
        var secondQuarterOutcome = SimulateQuarter(home, away, false, quarterLength);
        log.AddRange(secondQuarterOutcome.PossessionLog);
        var thirdQuarterOutcome = SimulateQuarter(home, away, false, quarterLength);
        log.AddRange(thirdQuarterOutcome.PossessionLog);
        var fourthQuarterOutcome = SimulateQuarter(home, away, true, quarterLength);
        log.AddRange(fourthQuarterOutcome.PossessionLog);

        homeScore += firstQuarterOutcome.HomePoints + secondQuarterOutcome.HomePoints + thirdQuarterOutcome.HomePoints + fourthQuarterOutcome.HomePoints;
        awayScore += firstQuarterOutcome.AwayPoints + secondQuarterOutcome.AwayPoints + thirdQuarterOutcome.AwayPoints + fourthQuarterOutcome.AwayPoints;

        while (homeScore == awayScore)
        {
            log.Add("Overtime!");
            var overtimeOutcome = SimulateQuarter(home, away, true, overtimeQuarterLength);
            log.AddRange(overtimeOutcome.PossessionLog);
        }

        // Output
        Console.WriteLine($"Final: {home.Name} {homeScore} - {away.Name} {awayScore}");
        Console.WriteLine();

        if (verbose)
        {
            foreach (var entry in log)
            {
                Console.WriteLine(entry);
            }
            Console.WriteLine();
        }

        PrintBoxScore(home, homeScore, "Home");
        PrintBoxScore(away, awayScore, "Away");
    }
    */

    public BasketballSimulatorOutput Next()
    {
        if (IsGameOver)
        {
            return new BasketballSimulatorOutput
            {
                OutputType = BasketballSimulatorOutputType.GameEnd,
                Data = new
                {
                    QuarterOutputs,
                    Home,
                    Away,
                },
            };
        }

        if (!IsGameStarted)
        {
            IsGameStarted = true;
            return new BasketballSimulatorOutput
            {
                OutputType = BasketballSimulatorOutputType.GameStart,
                Data = new
                {
                    Home,
                    Away,
                },
            };
        }

        if (IsQuarterEnd)
        {
            IsQuarterEnd = false;
            // Show scoreboard
            return new BasketballSimulatorOutput
            {
                OutputType = BasketballSimulatorOutputType.QuarterEnd,
                Data = new
                {
                    QuarterOutputs,
                    HomeScore,
                    AwayScore,
                },
            };
        }

        if (TimeLeftInQuarter == QuarterLength)
        {
            TimeLeftInQuarter--; 
            switch (CurrentQuarter)
            {
                case 1:
                    var jumpWinner = SimJumpBall();
                    HomePossession = jumpWinner == Home;
                    IsHomeWinTipOff = HomePossession;
                    return new BasketballSimulatorOutput
                    {
                        OutputType = BasketballSimulatorOutputType.JumpBall,
                        Data = new
                        {
                            JumpWinner = jumpWinner.Name,
                            HomePossession
                        }
                    };
                case 2:
                case 3:
                    HomePossession = !IsHomeWinTipOff;
                    break;
                case 4:
                    HomePossession = IsHomeWinTipOff;
                    break;
                default:
                    var jump = SimJumpBall();
                    HomePossession = jump == Home;

                    return new BasketballSimulatorOutput
                    {
                        OutputType = BasketballSimulatorOutputType.JumpBall,
                        Data = new
                        {
                            JumpWinner = jump.Name,
                            HomePossession
                        }
                    };
            }
        }

        if (TimeLeftInQuarter > 0)
        {
            var possessionOutcome = SimulatePossession();
            return new BasketballSimulatorOutput
            {
                OutputType = possessionOutcome.OutcomeType switch
                {
                    BasketballPossessionOutcomeType.MadeShot => BasketballSimulatorOutputType.ShotResult,
                    BasketballPossessionOutcomeType.MissedShot => BasketballSimulatorOutputType.ShotResult,
                    BasketballPossessionOutcomeType.Steal => BasketballSimulatorOutputType.PossessionChange,
                    BasketballPossessionOutcomeType.ShotClockViolation => BasketballSimulatorOutputType.PossessionChange,
                    BasketballPossessionOutcomeType.QuarterEnd => BasketballSimulatorOutputType.QuarterEnd,
                    BasketballPossessionOutcomeType.QuarterEndOvertime => BasketballSimulatorOutputType.QuarterEnd,
                    BasketballPossessionOutcomeType.GameOver => BasketballSimulatorOutputType.GameEnd,
                    _ => BasketballSimulatorOutputType.PossessionChange
                },
                Data = new
                {
                    CurrentQuarter,
                    TimeLeftInQuarter = (int)TimeLeftInQuarter,
                    HomePossession,
                    HomeScore,
                    AwayScore,
                    PossessionOutcome = possessionOutcome
                }
            };
        }

        // Fallback (shouldn't reach here)
        return new BasketballSimulatorOutput { };
    }

    
    // TODO: actually simulate jump ball
    public BasketballTeam SimJumpBall()
    {
        return _rng.Next(0, 2) == 0 ? Home : Away;
    }

    public PossessionOutcome SimulatePossession()
    {
        var offense = HomePossession ? Home : Away;
        var defense = HomePossession ? Away : Home;

        // Quarter is over
        if (TimeLeftInQuarter <= 0)
        {
            return QuarterEnd();
        }
        
        var possessionOutcome = new PossessionOutcome();

        var possessionTime = MinPossessionLength + _rng.NextDouble() * (ShotClock + 1 - MinPossessionLength);
        if (possessionTime > TimeLeftInQuarter)
        {   
            return QuarterEnd();
        }

        if (possessionTime > ShotClock)
        {
            // TODO: Implement shot clock violation logic
            possessionOutcome.PossessionLog = $"{offense.Name} shot clock violation.";
            possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.ShotClockViolation;
            HomePossession = !HomePossession;
            TimeLeftInQuarter -= possessionTime;
            return possessionOutcome;
        }

        TimeLeftInQuarter -= possessionTime;
        // Select ballhandler (lean guards/handlers)
        var handler = _rng.WeightedPick(offense.OnCourt, p => 0.4 * GameUtilities.Normalize(p.Handling) + (p.Pos is BasketballPosition.PG or BasketballPosition.SG ? 0.2 : 0.0) + 0.4 / offense.OnCourt.Count);

        // Early live-ball turnover via steal
        var primaryDefender = MatchupFor(handler, defense);
        double stealChance = Math.Clamp(0.02 + 0.002 * (primaryDefender.Steal - handler.Handling) + 0.001 * (primaryDefender.OnBallDefense - 50), 0.005, 0.12);
        if (_rng.Chance(stealChance))
        {
            possessionOutcome.StealBy = primaryDefender;
            possessionOutcome.TurnoverBy = handler;
            handler.TOV++;
            primaryDefender.STL++;
            possessionOutcome.PossessionLog = $"{primaryDefender.Name} poked it loose from {handler.Name}";
            HomePossession = !HomePossession;
            possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.Steal;
            possessionOutcome.StealBy = primaryDefender;
            return possessionOutcome;
        }

        // Choose shooter using tendencies blended with skill
        var shooter = _rng.WeightedPick(offense.OnCourt, p =>
        {
            double use = 0.0;
            use += 0.33 * GameUtilities.Normalize(p.RimTendency) * (0.6 + 0.4 * GameUtilities.Normalize(p.Finishing));
            use += 0.33 * GameUtilities.Normalize(p.MidTendency) * (0.6 + 0.4 * GameUtilities.Normalize(p.MidRange));
            use += 0.34 * GameUtilities.Normalize(p.ThreeTendency) * (0.6 + 0.4 * GameUtilities.Normalize(p.ThreePoint));
            // modest bias toward handler
            if (p == handler)
            {
                use *= 1.15;
            }
            return use;
        });

        var defender = MatchupFor(shooter, defense);

        // Pick shot type based on tendencies + skill
        var shotType = _rng.WeightedPick(new[] { ShotType.Rim, ShotType.Mid, ShotType.Three }, st =>
        {
            return st switch
            {
                ShotType.Rim => GameUtilities.Normalize(shooter.RimTendency) * (0.55 + 0.45 * GameUtilities.Normalize(shooter.Finishing)),
                ShotType.Mid => GameUtilities.Normalize(shooter.MidTendency) * (0.55 + 0.45 * GameUtilities.Normalize(shooter.MidRange)),
                ShotType.Three => GameUtilities.Normalize(shooter.ThreeTendency) * (0.55 + 0.45 * GameUtilities.Normalize(shooter.ThreePoint)),
                _ => 1.0
            };
        });

        // Generate location (half court, rim at 0,0; x: -25..25 ft, y: 0..47 ft)
        var (x, y, dist) = SampleShotLocation(shotType);

        // Contest/Block dynamics
        double contestLikelihood = Math.Clamp(0.25 + 0.003 * defender.OnBallDefense + 0.004 * defender.Contest + HeightFactor(defender) * 0.02, 0.10, 0.75);
        bool contested = _rng.Chance(contestLikelihood);

        bool blocked = false;
        BasketballPlayer? blocker = null;
        double blockChance = Math.Clamp(0.005 + 0.0008 * defender.Block + HeightFactor(defender) * 0.01 - (shotType == ShotType.Three ? 0.004 : 0), 0.001, 0.08);
        if (contested && _rng.Chance(blockChance))
        {
            blocked = true;
            blocker = defender;
            defender.BLK++;
        }

        // Shot make probability
        double baseMake = shotType switch
        {
            ShotType.Rim => 0.90,
            ShotType.Mid => 0.60,
            ShotType.Three => 0.36,
            _ => 0.50
        };

        // Skill adjustments
        double skill = shotType switch
        {
            ShotType.Rim => GameUtilities.Lerp(-0.14, +0.14, GameUtilities.Normalize(shooter.Finishing)),
            ShotType.Mid => GameUtilities.Lerp(-0.12, +0.12, GameUtilities.Normalize(shooter.MidRange)),
            ShotType.Three => GameUtilities.Lerp(-0.18, +0.18, GameUtilities.Normalize(shooter.ThreePoint)),
            _ => GameUtilities.Lerp(-0.12, +0.12, GameUtilities.Normalize(shooter.MidRange)),
        };

        // Distance falloff (slightly easier if closer inside the band, harder if deeper threes)
        double distanceAdj = shotType switch
        {
            ShotType.Rim => GameUtilities.Lerp(-0.05, +0.03, (float)Math.Clamp(1.0 - (dist / 5.0), 0, 1)),     // 0-5 ft
            ShotType.Mid => GameUtilities.Lerp(-0.05, +0.05, (float)Math.Clamp((21.0 - dist) / 13.0, 0, 1)), // 8-21 ft
            ShotType.Three => GameUtilities.Lerp(-0.07, +0.03, (float)Math.Clamp((24.0 - dist) / 4.0, 0, 1)), // 22-26 ft
            _ => GameUtilities.Lerp(-0.05, +0.05, (float)Math.Clamp((21.0 - dist) / 13.0, 0, 1))
        };

        // Contest penalty
        double contestPenalty = contested ? GameUtilities.Lerp(0.03, 0.13, GameUtilities.Normalize(defender.Contest + defender.OnBallDefense / 2)) : 0.0;

        // Fatigue penalty (less if high stamina)
        double fatigueFactor = shooter.Fatigue * (1.0 - GameUtilities.Normalize(shooter.Stamina) * 0.6); // up to ~0.4 penalty mitigated by stamina
        double fatiguePenalty = Math.Clamp(fatigueFactor * 0.12, 0, 0.12);

        double makeProb = Math.Clamp(baseMake + skill + distanceAdj - contestPenalty - fatiguePenalty, 0.03, 0.85);

        var outcome = new ShotOutcome
        {
            Shooter = shooter,
            Type = shotType,
            LocationFeet = (x, y),
            WasBlocked = blocked,
            Blocker = blocker
        };

        // Resolve shot
        bool made = !blocked && _rng.Chance(makeProb);
        outcome.Made = made;

        shooter.FGA++;
        if (shotType == ShotType.Three)
        {
            shooter.TPA++;
        }

        possessionOutcome.ShotBy = shooter;

        if (made)
        {
            if (shotType == ShotType.Three)
            {
                shooter.TPM++;
            }

            shooter.FGM++;
            shooter.PTS += outcome.Points;

            // Assist chance (higher if handler isn't shooter and team has good passers)
            var assister = PickAssistant(offense, shooter);
            if (assister != null && _rng.Chance(0.58 + 0.003 * assister.Passing))
            {
                assister.AST++;
                outcome.Assistant = assister;
            }

            possessionOutcome.Points = outcome.Points;
            possessionOutcome.PossessionLog = outcome.ToString();
            HomePossession = !HomePossession;
            possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.MadeShot;
            possessionOutcome.AssistBy = assister;
            return possessionOutcome;
        }

        // Miss leads to rebound
        var (rebounder, offenseKeeps) = ResolveRebound(offense, defense, shooter, shotType);

        possessionOutcome.ReboundBy = rebounder;
        possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.MissedShot;
        HomePossession = offenseKeeps;
        if (offense.OnCourt.Contains(rebounder))
        {
            rebounder.OREB++;
        }
        else
        {
            rebounder.DREB++;
        }

        return possessionOutcome;

        // If offensive rebound, extend possession with a follow-up (limit loop once to keep sim brisk)
        /*
        if (offenseKeeps)
        {
            // Simple put-back logic: at rim attempt
            var putbackType = ShotType.Rim;
            var (px, py, pdist) = SampleShotLocation(putbackType);
            double putbackProb = Math.Clamp(0.58 + GameUtilities.Lerp(-0.12, +0.12, GameUtilities.Normalize(rebounder!.Finishing)) - 0.05, 0.05, 0.85);
            bool putMade = _rng.Chance(putbackProb);
            var putOutcome = new ShotOutcome
            {
                Shooter = rebounder!,
                Type = putbackType,
                LocationFeet = (px, py),
                Made = putMade
            };

            // TODO: Remove putback logic from this method

            rebounder!.FGA++;
            if (putMade)
            {
                rebounder!.FGM++;
                rebounder!.PTS += 2;
                possessionOutcome.Points = 2;
                possessionOutcome.PossessionLog = outcome.ToString() + " | " + putOutcome.ToString();
                return possessionOutcome;
            }

            // Second rebound decides final possession end
            var (rebounder2, offenseKeeps2) = ResolveRebound(offense, defense, rebounder!, putbackType);
            if (rebounder2 != null)
            {
                if (offense.OnCourt.Contains(rebounder2)) rebounder2.OREB++;
                else rebounder2.DREB++;
            }
            possessionOutcome.PossessionLog = outcome.ToString() + " | " + putOutcome.ToString();
            return possessionOutcome;
        }
        */

        // Defensive board ends possession
        //possessionOutcome.PossessionLog = outcome.ToString();
        //return possessionOutcome;
    }

    private static BasketballPlayer MatchupFor(BasketballPlayer offensivePlayer, BasketballTeam defense)
    {
        // Naive: match positions; fallback to nearest height
        var posOrder = new[] { BasketballPosition.PG, BasketballPosition.SG, BasketballPosition.SF, BasketballPosition.PF, BasketballPosition.C };
        var samePos = defense.OnCourt.FirstOrDefault(p => p.Pos == offensivePlayer.Pos);
        if (samePos != null) return samePos;
        return defense.OnCourt.OrderBy(p => Math.Abs(p.HeightInches - offensivePlayer.HeightInches)).First();
    }

    private (BasketballPlayer rebounder, bool offenseKeeps) ResolveRebound(BasketballTeam offense, BasketballTeam defense, BasketballPlayer shooter, ShotType type)
    {
        // Team-level competition
        double offSum = offense.OnCourt.Sum(p => p.OReb * 1.0 + HeightFactor(p) * 8.0);
        double defSum = defense.OnCourt.Sum(p => p.DReb * 1.0 + HeightFactor(p) * 8.0) + 10.0; // inherent defensive advantage
        double offTeamProb = Math.Clamp(0.18 + 0.0008 * (offSum - defSum), 0.12, 0.36);

        bool offenseBoard = _rng.Chance(offTeamProb);
        var pool = offenseBoard ? offense.OnCourt : defense.OnCourt;

        // Individual weighted by role and proximity (shooter less likely to rebound their own three)
        BasketballPlayer reb = _rng.WeightedPick(pool, p =>
        {
            double baseW = offenseBoard ? (p.OReb * 1.0) : (p.DReb * 1.0);
            baseW += HeightFactor(p) * 50.0;
            if (p == shooter)
            {
                baseW *= type == ShotType.Three ? 0.35 : 0.6;
            }
            // Bigs bias
            if (p.Pos is BasketballPosition.PF or BasketballPosition.C) baseW *= 1.15;
            return baseW;
        });

        return (reb, offenseBoard);
    }

    private BasketballPlayer? PickAssistant(BasketballTeam offense, BasketballPlayer shooter)
    {
        var candidates = offense.OnCourt.Where(p => p != shooter).ToList();
        if (!candidates.Any()) return null;
        return _rng.WeightedPick(candidates, p => 0.5 + 1.2 * GameUtilities.Normalize(p.Passing));
    }

    private void ApplyFatigue(IEnumerable<BasketballPlayer> players)
    {
        foreach (var p in players)
        {
            // Increment fatigue lightly per possession; high stamina slows growth
            double delta = 0.01 * (1.0 - GameUtilities.Normalize(p.Stamina) * 0.6);
            p.Fatigue = Math.Clamp(p.Fatigue + delta, 0, 1);
        }
    }

    private (double x, double y, double dist) SampleShotLocation(ShotType type)
    {
        // Simple geometry around rim at (0,0)
        double angle = _rng.NextDouble() * Math.PI; // 0..180 degrees (half court)
        double r;
        switch (type)
        {
            case ShotType.Rim:
                r = 1.5 + _rng.NextDouble() * 3.5; // 1.5 - 5.0 ft
                break;
            case ShotType.Mid:
                r = 8.0 + _rng.NextDouble() * 13.0; // 8 - 21 ft
                break;
            case ShotType.Three:
                r = 22.0 + _rng.NextDouble() * 4.0; // 22 - 26 ft
                break;
            default:
                r = 10.0;
                break;
        }
        double x = Math.Cos(angle) * r * (_rng.Next(0, 2) == 0 ? 1 : -1); // left/right symmetry
        double y = Math.Sin(angle) * r;
        return (x, y, r);
    }
    
    private PossessionOutcome QuarterEnd()
    {
        IsQuarterEnd = true;
        var possessionOutcome = new PossessionOutcome();
        if (CurrentQuarter >= 4)
        {
            if (HomeScore == AwayScore)
            {
                // Overtime
                CurrentQuarter++;
                TimeLeftInQuarter = OvertimeQuarterLength;
                possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.QuarterEndOvertime;
                return possessionOutcome;
            }

            // Game over
            possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.GameOver;
            return possessionOutcome;
        }

        // Next quarter
        CurrentQuarter++;
        TimeLeftInQuarter = QuarterLength;
        possessionOutcome.OutcomeType = BasketballPossessionOutcomeType.QuarterEnd;
        return possessionOutcome;
    }

    // ----- Utilities -----

    public static double HeightFactor(BasketballPlayer p) => (p.HeightInches - 72) / 12.0; // 6'0" as baseline

    private static void PrintBoxScore(BasketballTeam team, int score, string label)
    {
        Console.WriteLine($"{label} - {team.Name} ({score})");
        Console.WriteLine("Player                 MIN  PTS  FGM/FGA  3PM/3PA  FTM/FTA  OREB DREB REB  AST STL BLK TOV");
        foreach (var p in team.OnCourt)
        {
            Console.WriteLine($"{p.Name,-20}  {p.MIN,3}  {p.PTS,3}   {p.FGM,2}/{p.FGA,-3}   {p.TPM,2}/{p.TPA,-3}   {p.FTM,2}/{p.FTA,-3}   {p.OREB,4} {p.DREB,4} {p.REB,3}  {p.AST,3} {p.STL,3} {p.BLK,3} {p.TOV,3}");
        }
        Console.WriteLine();
    }
}