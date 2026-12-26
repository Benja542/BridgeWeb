namespace Bridge.Core;

/// <summary>De fire hænder i ét givet spil.</summary>
public sealed class Kortgivning
{
    public Kortgivning(IReadOnlyDictionary<Position, Hånd> hænder, Position giver)
    {
        Hænder = hænder;
        Giver = giver;
    }

    public IReadOnlyDictionary<Position, Hånd> Hænder { get; }

    public Position Giver { get; }

    public Hånd this[Position position] => Hænder[position];
}

public static class Kortgiver
{
    /// <summary>Et helt spil kort, usorteret.</summary>
    public static List<Kort> Kortspil()
    {
        var kort = new List<Kort>(52);

        foreach (var farve in Farver.Kulører)
        {
            foreach (var værdi in Kortværdier.Alle)
            {
                kort.Add(new Kort(farve, værdi));
            }
        }

        return kort;
    }

    public static void Bland<T>(IList<T> liste, Random tilfældig)
    {
        for (int n = liste.Count - 1; n > 0; n--)
        {
            int k = tilfældig.Next(n + 1);
            (liste[k], liste[n]) = (liste[n], liste[k]);
        }
    }

    /// <summary>
    /// Giver det samme spil hver gang for samme <paramref name="seed"/> og giver,
    /// så et spil kan genindlæses og deles.
    /// </summary>
    public static Kortgivning Giv(int seed, Position giver) => Giv(new Random(seed), giver);

    /// <summary>Blander et spil kort og deler det ud på de fire pladser.</summary>
    public static Kortgivning Giv(Random? tilfældig = null, Position giver = Position.Syd)
    {
        tilfældig ??= Random.Shared;

        var kort = Kortspil();
        Bland(kort, tilfældig);

        var hænder = new Dictionary<Position, Hånd>(4);

        for (int i = 0; i < 4; i++)
        {
            hænder[Positioner.Alle[i]] = new Hånd(kort.GetRange(i * 13, 13));
        }

        return new Kortgivning(hænder, giver);
    }
}
