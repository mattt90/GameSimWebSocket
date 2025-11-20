namespace TrackRaceWebSocket;

public static class GameUtilities
{
    
    public static double Normalize(int rating)
    {
        return Math.Clamp((rating - 0) / 100.0, 0.0, 1.0);
    }

    public static double Lerp(double a, double b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

    public static bool Chance(this Random random, double p) // TODO: move to RandomExtensions
    {
        return random.NextDouble() < p;
    }

    public static T WeightedPick<T>(this Random random, IEnumerable<T> items, Func<T, double> weight) // TODO: move to RandomExtensions
    {
        var list = items.ToList();
        double[] w = list.Select(weight).Select(v => v < 0 ? 0 : v).ToArray();
        double sum = w.Sum();
        if (sum <= 0)
        {
            // Uniform fallback
            return list[random.Next(list.Count)];
        }
        double r = random.NextDouble() * sum;
        double acc = 0;
        for (int i = 0; i < list.Count; i++)
        {
            acc += w[i];
            if (r <= acc) return list[i];
        }
        return list.Last();
    }

    public static T WeightedPickEnum<T>(this Random random, IEnumerable<T> items, Func<T, double> weight) where T : Enum // TODO: move to RandomExtensions
    {
        var list = items.ToList();
        double[] w = list.Cast<T>().Select(weight).ToArray();
        double sum = w.Sum();
        if (sum <= 0) return list[0];
        double r = random.NextDouble() * sum;
        double acc = 0;
        for (int i = 0; i < list.Count; i++)
        {
            acc += w[i];
            if (r <= acc) return list[i];
        }
        return list.Last();
    }

}