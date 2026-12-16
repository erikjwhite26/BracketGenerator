namespace BlazorApp.Data;

public enum TournamentDivision
{
    Mens,
    Womens
}

public class TeamStats
{
    public int TeamId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Seed { get; set; }
    public double NetEff { get; set; }  // Offensive Eff - Defensive Eff per 100 possessions
    public double EfgPct { get; set; }  // Effective Field Goal %
    public double ToPct { get; set; }   // Turnover %
    public double OrbPct { get; set; }  // Offensive Rebound %
}

public class ModelWeights
{
    public double Intercept { get; init; }

    public double NetEffDiffWeight { get; init; }
    public double NetEffDiffMean { get; init; }
    public double NetEffDiffScale { get; init; }

    public double EfgDiffWeight { get; init; }
    public double EfgDiffMean { get; init; }
    public double EfgDiffScale { get; init; }

    public double ToDiffWeight { get; init; }
    public double ToDiffMean { get; init; }
    public double ToDiffScale { get; init; }

    public double OrbDiffWeight { get; init; }
    public double OrbDiffMean { get; init; }
    public double OrbDiffScale { get; init; }

    public double SeedDiffWeight { get; init; }
    public double SeedDiffMean { get; init; }
    public double SeedDiffScale { get; init; }
}

public class BracketAiService
{
    private readonly Random _random = new();

    // === Mens MODEL WEIGHTS (Trained on 1449 tournament games) ===
    public static readonly ModelWeights Mens = new()
    {
        Intercept = 0.000000,
        NetEffDiffWeight = 0.346481, NetEffDiffMean = 0.000000, NetEffDiffScale = 9.426091,
        EfgDiffWeight = 0.033973, EfgDiffMean = 0.000000, EfgDiffScale = 3.744543,
        ToDiffWeight = -0.157011, ToDiffMean = 0.000000, ToDiffScale = 2.654970,
        OrbDiffWeight = 0.169211, OrbDiffMean = 0.000000, OrbDiffScale = 5.668674,
        SeedDiffWeight = -0.898418, SeedDiffMean = 0.000000, SeedDiffScale = 7.472055,
    };

    // === Womens MODEL WEIGHTS (Trained on 961 tournament games) ===
    public static readonly ModelWeights Womens = new()
    {
        Intercept = 0.000000,
        NetEffDiffWeight = 0.528658, NetEffDiffMean = 0.000000, NetEffDiffScale = 14.962968,
        EfgDiffWeight = 0.119181, EfgDiffMean = 0.000000, EfgDiffScale = 5.225478,
        ToDiffWeight = -0.093459, ToDiffMean = 0.000000, ToDiffScale = 3.148516,
        OrbDiffWeight = 0.173255, OrbDiffMean = 0.000000, OrbDiffScale = 6.811483,
        SeedDiffWeight = -1.683963, SeedDiffMean = 0.000000, SeedDiffScale = 7.339968,
    };
    private static double Scale(double diff, double mean, double scale) =>
        scale == 0 ? 0 : (diff - mean) / scale;

    /// <summary>
    /// Calculates Team A's win probability (0.0 to 1.0) for a given division and chaos level.
    /// chaosLevel: 0.0 (All Chalk) -> 0.3 (Realistic AI) -> 1.0 (Total Madness)
    /// </summary>
    public static double GetWinProbability(
        TeamStats teamA,
        TeamStats teamB,
        TournamentDivision division = TournamentDivision.Mens,
        double chaosLevel = 0.30)
    {
        var w = division == TournamentDivision.Womens ? Womens : Mens;

        // 1. Calculate standardized feature differentials (Team A - Team B)
        double dNetEff = Scale(teamA.NetEff - teamB.NetEff, w.NetEffDiffMean, w.NetEffDiffScale);
        double dEfg    = Scale(teamA.EfgPct - teamB.EfgPct, w.EfgDiffMean, w.EfgDiffScale);
        double dTo     = Scale(teamA.ToPct - teamB.ToPct, w.ToDiffMean, w.ToDiffScale);
        double dOrb    = Scale(teamA.OrbPct - teamB.OrbPct, w.OrbDiffMean, w.OrbDiffScale);
        double dSeed   = Scale(teamA.Seed - teamB.Seed, w.SeedDiffMean, w.SeedDiffScale);

        // 2. Compute raw log-odds (z)
        double z = w.Intercept
                    + (w.NetEffDiffWeight * dNetEff)
                    + (w.EfgDiffWeight * dEfg)
                    + (w.ToDiffWeight * dTo)
                    + (w.OrbDiffWeight * dOrb)
                    + (w.SeedDiffWeight * dSeed);

        // 3. Apply Chaos Slider temperature scaling
        // Clamps chaosLevel safely between 0.0 and 1.0
        double clampedChaos = Math.Clamp(chaosLevel, 0.0, 1.0);
        double temperature = 0.25 + Math.Pow(clampedChaos, 1.5) * 4.25;

        return 1.0 / (1.0 + Math.Exp(-z / temperature));
    }

    /// <summary>
    /// Simulates a single matchup using your site's random decimal check.
    /// </summary>
    public TeamStats SimulateMatchup(
        TeamStats teamA,
        TeamStats teamB,
        TournamentDivision division = TournamentDivision.Mens,
        double chaosLevel = 0.30)
    {
        double teamAWinProb = GetWinProbability(teamA, teamB, division, chaosLevel);
        double randomDecimal = _random.NextDouble();

        // Team A wins if the random roll falls within Team A's win probability
        return randomDecimal <= teamAWinProb ? teamA : teamB;
    }
}