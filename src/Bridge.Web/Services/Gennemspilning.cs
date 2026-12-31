using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>
/// Spillet gennemgået kort for kort, når det er slut: enten jeres kort eller det
/// optimale spil (double dummy), fra start eller fra et kort i jeres spil.
/// </summary>
public sealed class Gennemspilning(IDoubleDummy? dd)
{
    private readonly Dictionary<int, Optimalspil> linjer = [];
    private Kortgivning? givning;
    private Auktion? auktion;
    private Kort[] spillede = [];
    private Udspilsvalg jeresUdspil;
    private string? udspilsnote;
    private readonly Dictionary<(bool Optimalt, int Fra, int Trin), IReadOnlyList<Kortstik>?> stikPrKort = [];
    private readonly HashSet<(bool, int, int)> regnerStik = [];
    private int generation;
    private CancellationTokenSource? kilde;
    private int? regnerFra;

    public event Action? Ændret;

    public bool ErStartet => givning is not null;

    /// <summary>Kan det optimale spil beregnes? Det kræver double dummy.</summary>
    public bool KanOptimalt => dd is not null;

    /// <summary>Viser det optimale spil; ellers jeres.</summary>
    public bool Optimalt { get; private set; }

    /// <summary>Antal af jeres kort, før det optimale spil tager over.</summary>
    public int Fra { get; private set; }

    /// <summary>Antal kort der er lagt på bordet i visningen, 0-52.</summary>
    public int Trin { get; private set; }

    /// <summary>Det optimale spil fra <see cref="Fra"/>, når det er beregnet.</summary>
    public Optimalspil? Linje => Optimalt ? linjer.GetValueOrDefault(Fra) : null;

    /// <summary>Det optimale spil fra et bestemt kort, hvis det allerede er beregnet.</summary>
    public Optimalspil? LinjeFra(int fra) => linjer.GetValueOrDefault(fra);

    /// <summary>Kort beregnet indtil videre i det optimale spil.</summary>
    public int Fremskridt { get; private set; }

    public string? Fejl { get; private set; }

    public bool Regner => Optimalt && Linje is null && Fejl is null;

    /// <summary>Jeres spillede kort.</summary>
    public IReadOnlyList<Kort> Spillede => spillede;

    /// <summary>Kortene i den viste linje, så langt de kendes.</summary>
    public IReadOnlyList<Kort> Kort => !Optimalt ? spillede : Linje?.Kort ?? spillede[..Fra];

    /// <summary>Det næste kort i linjen, hvis det kendes.</summary>
    public Kort? Næste => Trin < Kort.Count ? Kort[Trin] : null;

    /// <summary>
    /// Double dummy-værdien af hvert lovligt kort i den viste stilling (stik til den der har tur,
    /// fra nu af). Null mens den regnes; så kommer <see cref="Ændret"/>, når den er klar.
    /// </summary>
    public IReadOnlyList<Kortstik>? StikPrKort()
    {
        if (dd is null || givning is null || Trin >= 52)
        {
            return null;
        }

        var nøgle = (Optimalt, Fra, Trin);
        if (stikPrKort.TryGetValue(nøgle, out var værdier))
        {
            return værdier;
        }

        if (regnerStik.Add(nøgle))
        {
            _ = RegnStikAsync(nøgle, Stilling(), generation);
        }

        return null;
    }

    private async Task RegnStikAsync((bool, int, int) nøgle, Spilforløb stilling, int gen)
    {
        IReadOnlyList<Kortstik>? værdier = null;

        try
        {
            værdier = await dd!.LøsAsync(stilling);
        }
        catch (JSException)
        {
            // Uden motor vises der ingen tal.
        }

        if (gen != generation)
        {
            return;
        }

        stikPrKort[nøgle] = værdier;
        regnerStik.Remove(nøgle);
        Ændret?.Invoke();
    }

    /// <summary>Forklaringen på udspillet i den viste linje (alle hænder er synlige her).</summary>
    public string? Udspilstekst()
    {
        if (givning is null || auktion is null || Kort.Count == 0)
        {
            return null;
        }

        var valg = Optimalt && Fra == 0 ? Udspilsvalg.Bedste : jeresUdspil;
        var tekst = Udspilsforklaring.Forklar(new Spilforløb(givning, auktion), Kort[0], valg, serHånden: true);
        return udspilsnote is null ? tekst : $"{tekst} {udspilsnote}";
    }

    private async Task RegnNoteAsync(Spilforløb før, int gen)
    {
        try
        {
            var note = Udspilsforklaring.Note(før, await dd!.LøsAsync(før));
            if (gen == generation)
            {
                udspilsnote = note;
                Ændret?.Invoke();
            }
        }
        catch (JSException)
        {
            // Uden motor er der ingen note.
        }
    }

    /// <param name="udspil">Hvem der valgte udspillet i jeres spil.</param>
    public void Start(Kortgivning nyGivning, Auktion nyAuktion, IReadOnlyList<Kort> kort, Udspilsvalg udspil = Udspilsvalg.Bedste)
    {
        Nulstil();
        givning = nyGivning;
        auktion = nyAuktion;
        jeresUdspil = udspil;
        spillede = [.. kort];
        Trin = spillede.Length;
        Ændret?.Invoke();

        // Det optimale spil fra start regnes i baggrunden, så det er klar, når det vælges.
        if (KanOptimalt)
        {
            _ = BeregnAsync(0);
            _ = RegnNoteAsync(new Spilforløb(nyGivning, nyAuktion), generation);
        }
    }

    public void Nulstil()
    {
        kilde?.Cancel();
        kilde = null;
        regnerFra = null;
        linjer.Clear();
        stikPrKort.Clear();
        regnerStik.Clear();
        generation++;
        udspilsnote = null;
        givning = null;
        auktion = null;
        spillede = [];
        Optimalt = false;
        Fra = Trin = Fremskridt = 0;
        Fejl = null;
    }

    /// <summary>Stillingen efter de første <see cref="Trin"/> kort.</summary>
    public Spilforløb Stilling() => Spillet(Kort.Take(Trin));

    /// <summary>De hele stik i den viste linje, så langt den kendes.</summary>
    public IReadOnlyList<Afsluttetstik> Stikliste() => Spillet(Kort).Afsluttede;

    /// <summary>Spilførerens stik i jeres spil.</summary>
    public int JeresStik => Spillet(spillede).StikSpilfører;

    private Spilforløb Spillet(IEnumerable<Kort> kort)
    {
        var spil = new Spilforløb(givning!, auktion!);

        foreach (var k in kort)
        {
            spil.Spil(k);
        }

        return spil;
    }

    public void VisJeres()
    {
        Optimalt = false;
        Fejl = null;
        Ændret?.Invoke();
    }

    /// <summary>Det optimale spil efter de første <paramref name="fra"/> af jeres kort; visningen starter dér.</summary>
    public void VisOptimalt(int fra = 0)
    {
        if (!ErStartet || !KanOptimalt)
        {
            return;
        }

        Optimalt = true;
        Fra = Math.Clamp(fra, 0, spillede.Length);
        Trin = Fra;
        Fejl = null;
        Ændret?.Invoke();

        if (!linjer.ContainsKey(Fra) && regnerFra != Fra)
        {
            _ = BeregnAsync(Fra);
        }
    }

    public void GåTil(int trin)
    {
        Trin = Math.Clamp(trin, 0, Kort.Count);
        Ændret?.Invoke();
    }

    public void NæsteKort() => GåTil(Trin + 1);

    public void ForrigeKort() => GåTil(Trin - 1);

    /// <summary>Til slutningen af stikket, eller af det næste hvis stikket er helt.</summary>
    public void NæsteStik() => GåTil((Trin / 4 + 1) * 4);

    /// <summary>Til slutningen af det forrige stik.</summary>
    public void ForrigeStik() => GåTil((Trin - 1) / 4 * 4);

    private async Task BeregnAsync(int fra)
    {
        kilde?.Cancel();
        var egen = kilde = new CancellationTokenSource();
        regnerFra = fra;
        Fremskridt = fra;

        try
        {
            var linje = await Optimalspil.LavAsync(dd!, givning!, auktion!, spillede[..fra], n =>
            {
                if (!egen.IsCancellationRequested)
                {
                    Fremskridt = n;
                    Ændret?.Invoke();
                }
            }, egen.Token);

            if (!egen.IsCancellationRequested)
            {
                linjer[fra] = linje;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException e) when (!egen.IsCancellationRequested)
        {
            Fejl = e.Message;
        }

        if (!egen.IsCancellationRequested)
        {
            regnerFra = null;
            Ændret?.Invoke();
        }
    }
}
