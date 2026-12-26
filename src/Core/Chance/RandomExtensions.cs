namespace Core.Chance;

public static class RandomExtensions
{
    public static T PickWeighted<T>(this Random random, IReadOnlyCollection<KeyValuePair<T, int>> weights, T otherwise)
    {
        int roll = random.Next(weights.Sum(each => each.Value));
        foreach ((T choice, int weight) in weights)
        {
            if (roll < weight)
            {
                return choice;
            }

            roll -= weight;
        }

        return otherwise;
    }

    public static double Between(this Random random, double min, double max)
    {
        return min + (random.NextDouble() * (max - min));
    }

    public static TimeSpan Between(this Random random, TimeSpan min, TimeSpan max)
    {
        return min + ((max - min) * random.NextDouble());
    }
}
