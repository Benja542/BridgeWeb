namespace Bridge.Core;

/// <summary>Ét kort lagt i et stik, med hvem der spillede det.</summary>
public readonly record struct Spilletkort(Position Position, Kort Kort);

/// <summary>Et færdigt stik med fire kort og den der vandt det.</summary>
public sealed record Afsluttetstik(IReadOnlyList<Spilletkort> Kort, Position Vinder)
{
    public Position Udspiller => Kort[0].Position;
}

/// <summary>
/// Kortspillet efter meldingerne: de fire hænder, hvis tur det er, hvilke kort der
/// lovligt kan spilles, hvem der vinder stikkene, og hvor mange stik hver side har.
/// </summary>
public sealed class Spilforløb
{
    private readonly Dictionary<Position, List<Kort>> hænder = [];
    private readonly List<Spilletkort> aktuelt = [];
    private readonly List<Afsluttetstik> stik = [];

    public Spilforløb(Kortgivning givning, Spilkontrakt kontrakt, Auktion? auktion = null)
    {
        Kontrakt = kontrakt;
        Auktion = auktion;

        foreach (var position in Positioner.Alle)
        {
            hænder[position] = [.. givning[position].Kort];
        }
    }

    public Spilforløb(Kortgivning givning, Auktion auktion)
        : this(givning, Spilkontrakt.Fra(auktion)
            ?? throw new ArgumentException("Auktionen har ingen kontrakt.", nameof(auktion)), auktion)
    {
    }

    private Spilforløb(Spilforløb kilde, IReadOnlyDictionary<Position, IReadOnlyList<Kort>> andre)
    {
        Kontrakt = kilde.Kontrakt;
        Auktion = kilde.Auktion;
        aktuelt = [.. kilde.aktuelt];
        stik = [.. kilde.stik];

        foreach (var position in Positioner.Alle)
        {
            hænder[position] = andre.TryGetValue(position, out var kort) ? [.. kort.Order()] : [.. kilde.hænder[position]];
        }
    }

    /// <summary>Samme stilling, men med andre kort på de angivne pladser — til simulering af skjulte hænder.</summary>
    public Spilforløb MedHænder(IReadOnlyDictionary<Position, IReadOnlyList<Kort>> andre) => new(this, andre);

    public Spilkontrakt Kontrakt { get; }

    /// <summary>Meldingerne, hvis de er kendt — bruges af kortspilleren til at se makkers farver.</summary>
    public Auktion? Auktion { get; }

    public IReadOnlyList<Spilletkort> AktueltStik => aktuelt;

    public IReadOnlyList<Afsluttetstik> Afsluttede => stik;

    public Afsluttetstik? SidsteStik => stik.Count > 0 ? stik[^1] : null;

    public bool ErFærdigt => stik.Count == 13;

    /// <summary>Blind lægges frem når udspillet er set.</summary>
    public bool ErBlindAfsløret => stik.Count > 0 || aktuelt.Count > 0;

    /// <summary>Farven der skal bekendes, hvis stikket er i gang.</summary>
    public Farve? Udspilsfarve => aktuelt.Count > 0 ? aktuelt[0].Kort.Farve : null;

    /// <summary>Hvem der skal spille nu. Meningsløs når spillet er færdigt.</summary>
    public Position ITur => aktuelt.Count > 0
        ? aktuelt[^1].Position.Næste()
        : stik.Count > 0 ? stik[^1].Vinder : Kontrakt.Udspiller;

    /// <summary>De kort spilleren har tilbage, sorteret efter farve og værdi.</summary>
    public IReadOnlyList<Kort> Hånd(Position position) => hænder[position];

    /// <summary>De kort spilleren kan spille nu: bekend farve hvis muligt.</summary>
    public IReadOnlyList<Kort> LovligeKort() => ErFærdigt ? [] : LovligeKort(ITur);

    public IReadOnlyList<Kort> LovligeKort(Position position)
    {
        if (ErFærdigt || position != ITur)
        {
            return [];
        }

        var hånd = hænder[position];

        if (Udspilsfarve is { } farve && hånd.Any(k => k.Farve == farve))
        {
            return hånd.Where(k => k.Farve == farve).ToList();
        }

        return hånd;
    }

    public bool ErLovligt(Kort kort) => LovligeKort().Contains(kort);

    /// <summary>Stik vundet af den side som <paramref name="position"/> sidder på.</summary>
    public int StikFor(Position position) => stik.Count(s => s.Vinder.SammeSide(position));

    public int StikSpilfører => StikFor(Kontrakt.Spilfører);

    public int StikForsvar => stik.Count - StikSpilfører;

    public Spilresultat Resultat(bool iZonen) => new(Kontrakt, StikSpilfører, iZonen);

    /// <summary>
    /// Spiller et kort fra den der har tur. Returnerer det færdige stik, hvis kortet
    /// var det fjerde.
    /// </summary>
    public Afsluttetstik? Spil(Kort kort)
    {
        if (!ErLovligt(kort))
        {
            throw new InvalidOperationException($"{kort} kan ikke spilles af {ITur.Navn()} nu.");
        }

        var position = ITur;
        hænder[position].Remove(kort);
        aktuelt.Add(new Spilletkort(position, kort));

        if (aktuelt.Count < 4)
        {
            return null;
        }

        var færdigt = new Afsluttetstik([.. aktuelt], Bedst(Kontrakt.Trumf, aktuelt).Position);
        stik.Add(færdigt);
        aktuelt.Clear();
        return færdigt;
    }

    /// <summary>Det kort der vinder et (måske ufærdigt) stik: trumf slår, ellers højeste i udspillets farve.</summary>
    public static Spilletkort Bedst(Farve? trumf, IReadOnlyList<Spilletkort> kort)
    {
        var bedst = kort[0];

        for (int i = 1; i < kort.Count; i++)
        {
            if (Slår(kort[i].Kort, bedst.Kort, trumf))
            {
                bedst = kort[i];
            }
        }

        return bedst;
    }

    /// <summary>Slår <paramref name="nyt"/> det kort der indtil nu vinder stikket?</summary>
    public static bool Slår(Kort nyt, Kort bedst, Farve? trumf) =>
        nyt.Farve == bedst.Farve
            ? nyt.Værdi > bedst.Værdi
            : trumf is { } t && nyt.Farve == t;
}
