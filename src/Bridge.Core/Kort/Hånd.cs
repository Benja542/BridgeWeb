namespace Bridge.Core;

/// <summary>
/// De tretten kort én spiller har fået, med de opgørelser meldelogikken bygger på.
/// Alt beregnes én gang i konstruktøren — en hånd ændrer sig ikke.
/// </summary>
public sealed class Hånd
{
    private readonly int[] længder = new int[4];

    public Hånd(IEnumerable<Kort> kort)
    {
        Kort = kort.OrderBy(k => k).ToList();

        foreach (var k in Kort)
        {
            længder[(int)k.Farve]++;
            Honnørpoint += k.Honnørpoint;
        }

        Fordelingspoint = Farver.Kulører.Sum(f => længder[(int)f] switch
        {
            0 => 3,
            1 => 2,
            2 => 1,
            _ => 0,
        });
    }

    public IReadOnlyList<Kort> Kort { get; }

    /// <summary>Es 4, konge 3, dame 2, knægt 1.</summary>
    public int Honnørpoint { get; }

    /// <summary>Renonce 3, singleton 2, dobbeltton 1 — kun relevant med trumffit.</summary>
    public int Fordelingspoint { get; }

    /// <summary>Honnørpoint plus fordelingspoint.</summary>
    public int SamledePoint => Honnørpoint + Fordelingspoint;

    public int Længde(Farve farve) => farve == Farve.UT ? 0 : længder[(int)farve];

    /// <summary>
    /// En jævn hånd er 4-3-3-3, 4-4-3-2 eller 5-3-3-2: ingen renonce eller
    /// singleton, og højst én dobbeltton.
    /// </summary>
    public bool ErJævn =>
        Farver.Kulører.All(f => Længde(f) >= 2) &&
        Farver.Kulører.Count(f => Længde(f) == 2) <= 1;

    /// <summary>Længste farve. Ved lige længde vælges den højest rangerende.</summary>
    public Farve LængsteFarve => Farver.Kulører
        .OrderByDescending(Længde)
        .ThenByDescending(f => f)
        .First();

    /// <summary>Længste farve blandt de angivne. Ved lige længde den højest rangerende.</summary>
    public Farve Længste(params Farve[] blandt) => blandt
        .OrderByDescending(Længde)
        .ThenByDescending(f => f)
        .First();

    /// <summary>Farverne med mindst så mange kort, længste først.</summary>
    public IEnumerable<Farve> FarverMedMindst(int antal) => Farver.Kulører
        .Where(f => Længde(f) >= antal)
        .OrderByDescending(Længde)
        .ThenByDescending(f => f);

    /// <summary>Kortene i én farve, højeste først.</summary>
    public IReadOnlyList<Kort> IFarve(Farve farve) =>
        Kort.Where(k => k.Farve == farve).ToList();

    /// <summary>
    /// Hold i en farve: es, konge med et kort til, dame med to, eller fire små.
    /// Bruges når der skal meldes utrumf med modparten i gang i en farve.
    /// </summary>
    public bool HarHold(Farve farve)
    {
        if (farve == Farve.UT)
        {
            return true;
        }

        var kort = IFarve(farve);
        int længde = kort.Count;

        if (kort.Any(k => k.Værdi == KortVærdi.Es))
        {
            return true;
        }

        if (kort.Any(k => k.Værdi == KortVærdi.Konge) && længde >= 2)
        {
            return true;
        }

        if (kort.Any(k => k.Værdi == KortVærdi.Dame) && længde >= 3)
        {
            return true;
        }

        return længde >= 4;
    }

    /// <summary>Hold i alle fire farver.</summary>
    public bool HarHoldOveralt => Farver.Kulører.All(HarHold);

    public int Antal(KortVærdi værdi) => Kort.Count(k => k.Værdi == værdi);

    /// <summary>Fordelingen skrevet som "5-4-3-1", længste først.</summary>
    public string Fordeling => string.Join("-", Farver.Kulører
        .Select(Længde)
        .OrderByDescending(l => l));

    public override string ToString() => string.Join(" ", Farver.Kulører
        .Reverse()
        .Select(f => f.Symbol() + (Længde(f) == 0
            ? "-"
            : string.Concat(IFarve(f).Select(k => k.Værdi.Tekst())))));
}
