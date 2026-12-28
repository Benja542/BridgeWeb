namespace Bridge.Core;

public enum Meldingstype
{
    Pas,
    Bud,
    Kontra,
    Redobling,
}

/// <summary>
/// Én melding: enten et bud på et trin i en farve, eller pas, dobling eller redobling.
/// </summary>
public readonly record struct Melding : IComparable<Melding>
{
    private Melding(Meldingstype type, int trin, Farve farve)
    {
        Type = type;
        Trin = trin;
        Farve = farve;
    }

    public Meldingstype Type { get; }

    /// <summary>1-7 for et bud, ellers 0.</summary>
    public int Trin { get; }

    /// <summary>Kun meningsfuld når <see cref="Type"/> er <see cref="Meldingstype.Bud"/>.</summary>
    public Farve Farve { get; }

    public static readonly Melding Pas = new(Meldingstype.Pas, 0, Farve.UT);
    public static readonly Melding Kontra = new(Meldingstype.Kontra, 0, Farve.UT);
    public static readonly Melding Redobling = new(Meldingstype.Redobling, 0, Farve.UT);

    public static Melding Bud(int trin, Farve farve)
    {
        if (trin is < 1 or > 7)
        {
            throw new ArgumentOutOfRangeException(nameof(trin), trin, "Et bud ligger på trin 1-7.");
        }

        return new Melding(Meldingstype.Bud, trin, farve);
    }

    public bool ErBud => Type == Meldingstype.Bud;

    public bool ErPas => Type == Meldingstype.Pas;

    /// <summary>Alle 35 mulige bud, lavest først.</summary>
    public static IEnumerable<Melding> AlleBud()
    {
        for (int trin = 1; trin <= 7; trin++)
        {
            foreach (var farve in new[] { Farve.Klør, Farve.Ruder, Farve.Hjerter, Farve.Spar, Farve.UT })
            {
                yield return Bud(trin, farve);
            }
        }
    }

    /// <summary>Budets plads i rækkefølgen 1♣ = 0 ... 7UT = 34. Kun for bud.</summary>
    public int Rang => ErBud ? (Trin - 1) * 5 + (int)Farve : -1;

    /// <summary>Sammenligner to bud. Ikke-bud rangerer under alle bud.</summary>
    public int CompareTo(Melding andet) => Rang.CompareTo(andet.Rang);

    public static bool operator >(Melding a, Melding b) => a.CompareTo(b) > 0;

    public static bool operator <(Melding a, Melding b) => a.CompareTo(b) < 0;

    public static bool operator >=(Melding a, Melding b) => a.CompareTo(b) >= 0;

    public static bool operator <=(Melding a, Melding b) => a.CompareTo(b) <= 0;

    public override string ToString() => Type switch
    {
        Meldingstype.Pas => "Pas",
        Meldingstype.Kontra => "X",
        Meldingstype.Redobling => "XX",
        _ => $"{Trin}{Farve.Symbol()}",
    };

    /// <summary>Meldingen læst op, fx "1 spar" eller "dobling".</summary>
    public string Tekst => Type switch
    {
        Meldingstype.Pas => "pas",
        Meldingstype.Kontra => "dobling",
        Meldingstype.Redobling => "redobling",
        _ => $"{Trin} {Farve.Navn()}",
    };
}
