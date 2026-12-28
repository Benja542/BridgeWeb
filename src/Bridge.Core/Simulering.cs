namespace Bridge.Core;

/// <summary>Et antal forekomster af en nøgle. Hvordan nøglen vises, er op til den der præsenterer den.</summary>
public sealed record Tælling<TNøgle>(TNøgle Nøgle, int Antal)
{
    public double Andel(int afSpil) => afSpil == 0 ? 0 : (double)Antal / afSpil;
}

/// <summary>Et makkerpar ved bordet.</summary>
public enum Makkerpar
{
    NordSyd,
    ØstVest,
}

/// <summary>
/// Hvordan et spil endte, som data: den sidste melding, doblingsgraden og
/// spilførerens side — eller (Bud er null) at alle passede ud.
/// </summary>
public sealed record Slutkontrakt(Melding? Bud, Dobling Dobling, Makkerpar? Spilfører)
{
    public static readonly Slutkontrakt PassetUd = new(null, Dobling.Ingen, null);

    public bool ErPassetUd => Bud is null;

    public static Slutkontrakt Fra(Auktion auktion)
    {
        if (auktion.ErPassetUd || auktion.Kontrakt is not { } kontrakt)
        {
            return PassetUd;
        }

        var side = kontrakt.Spilfører is Position.Nord or Position.Syd ? Makkerpar.NordSyd : Makkerpar.ØstVest;
        return new Slutkontrakt(Melding.Bud(kontrakt.Trin, kontrakt.Farve), kontrakt.Dobling, side);
    }
}

/// <param name="MeldingerPrSpil">Antal spil fordelt på hvor mange meldinger forløbet havde (indeks = antal meldinger).</param>
public sealed record Simuleringsresultat(
    int AntalSpil,
    IReadOnlyList<Tælling<Melding>> Åbningsmeldinger,
    IReadOnlyList<Tælling<Slutkontrakt>> Slutkontrakter,
    IReadOnlyList<int> HonnørpointFordeling,
    double GennemsnitligtGiverpoint,
    int AntalÅbninger,
    int AntalPassetUd,
    double GennemsnitligtAntalMeldinger,
    IReadOnlyList<int> MeldingerPrSpil)
{
    public double AndelÅbninger => AntalSpil == 0 ? 0 : (double)AntalÅbninger / AntalSpil;

    public double AndelPassetUd => AntalSpil == 0 ? 0 : (double)AntalPassetUd / AntalSpil;
}

/// <summary>
/// Kører et antal spil igennem og opgør hvordan meldingerne falder ud. Kaldes
/// kun når brugeren beder om det — der simuleres ikke af sig selv.
/// </summary>
public static class Simulering
{
    public static Simuleringsresultat Kør(int antalSpil, Random? tilfældig = null)
    {
        if (antalSpil < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(antalSpil), "Der skal simuleres mindst ét spil.");
        }

        var opgørelse = new Simuleringsopgørelse(tilfældig);
        opgørelse.Simulér(antalSpil);
        return opgørelse.Resultat();
    }
}

/// <summary>
/// Opgør spillene efterhånden som de simuleres, så en lang simulering kan køres
/// i bidder — og browseren kan nå at tegne fremgangen ind imellem.
/// </summary>
public sealed class Simuleringsopgørelse(Random? tilfældig = null)
{
    private readonly Random tilfældig = tilfældig ?? Random.Shared;
    private readonly Dictionary<Melding, int> åbninger = [];
    private readonly Dictionary<Slutkontrakt, int> kontrakter = [];

    // Alle fire hænder tælles med. Højest mulige honnørpoint på én hånd er
    // 37, så indeks 0-37 dækker alt.
    private readonly int[] hpFordeling = new int[38];
    private readonly List<int> meldingerPrSpil = [];
    private long hpIAlt;
    private long meldingerIAlt;
    private int antalÅbninger;
    private int antalPassetUd;

    public int AntalSpil { get; private set; }

    public void Simulér(int antal)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(antal);

        for (int i = 0; i < antal; i++)
        {
            SimulérEt();
        }
    }

    private void SimulérEt()
    {
        // Standardrotationen: spil i er mappe (i % 16) + 1 med den mappes giver og zone.
        int mappe = AntalSpil % 16 + 1;
        var givning = Kortgiver.Giv(tilfældig, Zoner.GiverForMappe(mappe));
        var auktion = Meldemaskine.Meld(givning, Zoner.ForMappe(mappe)).Auktion;
        AntalSpil++;

        foreach (var position in Positioner.Alle)
        {
            hpFordeling[givning[position].Honnørpoint]++;
        }

        hpIAlt += givning[givning.Giver].Honnørpoint;
        meldingerIAlt += auktion.Antal;

        while (meldingerPrSpil.Count <= auktion.Antal)
        {
            meldingerPrSpil.Add(0);
        }

        meldingerPrSpil[auktion.Antal]++;

        var førsteMelding = auktion.Poster.Count > 0 ? auktion.Poster[0].Melding : Melding.Pas;
        Tæl(åbninger, førsteMelding);

        var slutkontrakt = Slutkontrakt.Fra(auktion);
        Tæl(kontrakter, slutkontrakt);

        if (slutkontrakt.ErPassetUd)
        {
            antalPassetUd++;
        }
        else if (auktion.Åbner is not null)
        {
            antalÅbninger++;
        }
    }

    public Simuleringsresultat Resultat()
    {
        if (AntalSpil == 0)
        {
            throw new InvalidOperationException("Der er ikke simuleret nogen spil endnu.");
        }

        return new Simuleringsresultat(
            AntalSpil,
            Sortér(åbninger),
            Sortér(kontrakter),
            hpFordeling.ToArray(),
            (double)hpIAlt / AntalSpil,
            antalÅbninger,
            antalPassetUd,
            (double)meldingerIAlt / AntalSpil,
            meldingerPrSpil.ToArray());
    }

    private static void Tæl<TNøgle>(Dictionary<TNøgle, int> tælling, TNøgle nøgle) where TNøgle : notnull =>
        tælling[nøgle] = tælling.GetValueOrDefault(nøgle) + 1;

    /// <summary>Hyppigst først; ved lige antal i nøglens naturlige tekstrækkefølge, så resultatet er stabilt.</summary>
    private static List<Tælling<TNøgle>> Sortér<TNøgle>(Dictionary<TNøgle, int> tælling) where TNøgle : notnull => tælling
        .Select(kv => new Tælling<TNøgle>(kv.Key, kv.Value))
        .OrderByDescending(t => t.Antal)
        .ThenBy(t => t.Nøgle.ToString(), StringComparer.Ordinal)
        .ToList();
}
