namespace TrackRaceWebSocket;

public class BasketballPlayer
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; }
    public BasketballPosition Pos { get; }
    // Core skills (0-100)
    public int Finishing { get; }         // layups, at rim
    public int MidRange { get; }
    public int ThreePoint { get; }
    public int FreeThrow { get; }
    public int RimTendency { get; }       // where they like to shoot
    public int MidTendency { get; }
    public int ThreeTendency { get; }
    public int Handling { get; }          // turnover resistance
    public int Passing { get; }
    public int Steal { get; }
    public int OnBallDefense { get; }
    public int Contest { get; }
    public int Block { get; }
    public int OReb { get; }
    public int DReb { get; }
    public int HeightInches { get; }      // affects rebounding/contests a bit
    public int Stamina { get; }           // reduces fatigue impact

    // In-game state
    public double Fatigue { get; set; }   // grows across possessions (0-1)

    // Box score
    public int MIN { get; set; }
    public int PTS { get; set; }
    public int FGM { get; set; }
    public int FGA { get; set; }
    public int TPM { get; set; }
    public int TPA { get; set; }
    public int FTM { get; set; }
    public int FTA { get; set; }
    public int OREB { get; set; }
    public int DREB { get; set; }
    public int REB => OREB + DREB;
    public int AST { get; set; }
    public int STL { get; set; }
    public int BLK { get; set; }
    public int TOV { get; set; }
    public int PF { get; set; }

    public BasketballPlayer(
        string name, BasketballPosition pos,
        int finishing, int mid, int three, int ft,
        int rimT, int midT, int threeT,
        int handling, int passing,
        int steal, int onBall, int contest, int block,
        int oreb, int dreb,
        int heightInches, int stamina)
    {
        Name = name; Pos = pos;
        Finishing = finishing; MidRange = mid; ThreePoint = three; FreeThrow = ft;
        RimTendency = rimT; MidTendency = midT; ThreeTendency = threeT;
        Handling = handling; Passing = passing;
        Steal = steal; OnBallDefense = onBall; Contest = contest; Block = block;
        OReb = oreb; DReb = dreb;
        HeightInches = heightInches; Stamina = stamina;
    }

    public override string ToString() => $"{Name} ({Pos})";
}