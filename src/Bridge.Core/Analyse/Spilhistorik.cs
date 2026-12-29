namespace Bridge.Core;

/// <summary>Et afsluttet spil, som det huskes mellem besøgene.</summary>
/// <param name="Point">Spillets score set fra nord/syd.</param>
/// <param name="TabteStik">Stik dine egne kort kostede; null hvis du ikke spillede nogen kort.</param>
/// <param name="TabtePoint">Hvad kontrakten kostede i snit mod den bedste; 0 når den var rigtig.</param>
public sealed record Spilpost(
    int Seed,
    DateOnly Dato,
    string Kontrakt,
    int Point,
    int RigtigeMeldinger,
    int Meldinger,
    int? TabteStik,
    int TabtePoint,
    bool Dagens)
{
    /// <summary>Antal ting der gik galt: kontrakten og kortspillet tæller hver for sig.</summary>
    public int Fejl => (TabtePoint > 0 ? 1 : 0) + (TabteStik > 0 ? 1 : 0);
}

/// <summary>Sammentælling af en række spil.</summary>
public sealed record Spiloversigt(int Antal, double RigtigKontrakt, double? RigtigeMeldinger, double? TabteStik, double Point)
{
    public static Spiloversigt? Af(IReadOnlyCollection<Spilpost> spil)
    {
        if (spil.Count == 0)
        {
            return null;
        }

        int meldinger = spil.Sum(s => s.Meldinger);
        var spillede = spil.Where(s => s.TabteStik is not null).ToList();

        return new(
            spil.Count,
            spil.Count(s => s.TabtePoint == 0) / (double)spil.Count,
            meldinger == 0 ? null : spil.Sum(s => s.RigtigeMeldinger) / (double)meldinger,
            spillede.Count == 0 ? null : spillede.Average(s => s.TabteStik!.Value),
            spil.Average(s => s.Point));
    }
}

public static class Spilhistorik
{
    /// <summary>Så mange spil vises udviklingen over.</summary>
    public const int Vindue = 20;

    public const int Højst = 200;

    /// <summary>
    /// Føjer spillet til historikken, ældste først. Kun første forsøg på et spil tæller,
    /// så "spil om" ikke pynter på tallene.
    /// </summary>
    public static bool Tilføj(List<Spilpost> spil, Spilpost post)
    {
        if (spil.Any(s => s.Seed == post.Seed))
        {
            return false;
        }

        spil.Add(post);

        if (spil.Count > Højst)
        {
            spil.RemoveRange(0, spil.Count - Højst);
        }

        return true;
    }
}

/// <summary>Dagens spil: samme nummer, og dermed samme kort, for alle samme dag.</summary>
public static class Dagensspil
{
    public static int Seed(DateOnly dato) => (int)(dato.DayNumber * 2_654_435_761L % 999_999) + 1;
}
