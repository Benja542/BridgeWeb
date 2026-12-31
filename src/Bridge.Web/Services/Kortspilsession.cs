using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>
/// Kortspillet på bordet. Brugeren sidder syd og spiller selv de kort, som er
/// hans: spiller nord/syd kontrakten, både som spilfører og blind; ellers kun syd.
/// Computeren spiller resten med en kort pause mellem kortene, uden at blokere.
/// Modparten (øst/vest) spiller efter indstillingen: perfekt (ser alle kort, double dummy) eller realistisk (gætter som makker).
/// Brugeren kan fortryde tilbage til sit seneste valg: sit sidste kort, eller
/// dér hvor han lod computeren spille resten.
/// </summary>
public sealed class Kortspilsession
{
    public const Position Bruger = Position.Syd;

    /// <summary>Pause før computerens kort; den varierer lidt, som ved et rigtigt bord.</summary>
    public static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(700);

    /// <summary>Længere pause lige efter et stik, så det kan nå at blive set.</summary>
    public static readonly TimeSpan PauseEfterStik = TimeSpan.FromMilliseconds(1400);

    /// <summary>Når computeren spiller resten, går det hurtigere, men ikke på et øjeblik.</summary>
    public static readonly TimeSpan HurtigPause = TimeSpan.FromMilliseconds(350);

    public static readonly TimeSpan HurtigPauseEfterStik = TimeSpan.FromMilliseconds(850);

    private readonly IDoubleDummy? dd;
    private readonly Simuleringsspiller? robot;
    private readonly List<Kort> spillede = [];
    private readonly HashSet<int> brugerkort = [];

    // Antal spillede kort, hver gang brugeren lod computeren spille resten.
    private readonly SortedSet<int> overdragelser = [];

    private Kortgivning? givning;
    private Auktion? auktion;
    private CancellationTokenSource? annullering;
    private bool kører;
    private bool hurtig;

    private readonly Brugerindstillinger? indstillinger;

    // Modspillet ligger fast for hele spillet, også hvis indstillingen ændres undervejs.
    private bool realistiskModspil;

    public Kortspilsession(IDoubleDummy? dd = null, Brugerindstillinger? indstillinger = null)
    {
        this.dd = dd;
        this.indstillinger = indstillinger;
        robot = dd is null ? null : new Simuleringsspiller(dd);
        Gennemspil = new Gennemspilning(dd);
        Gennemspil.Ændret += () => Ændret?.Invoke();
    }

    /// <summary>Sker hver gang spillet har ændret sig, så visningen kan tegnes igen.</summary>
    public event Action? Ændret;

    /// <summary>Sker når spillet startes, også forfra eller fra et tidligere kort.</summary>
    public event Action? Startet;

    public Spilforløb? Spil { get; private set; }

    /// <summary>Gennemgangen af spillet, når det er slut: jeres kort eller det optimale spil.</summary>
    public Gennemspilning Gennemspil { get; }

    private Zone zone;

    /// <summary>De spillede kort i rækkefølge.</summary>
    public IReadOnlyList<Kort> Spillede => spillede;

    /// <summary>Double dummy-motoren svarede ikke på computerens seneste kort.</summary>
    public bool UdenMotor { get; private set; }

    /// <summary>Numrene (0-51) på de kort brugeren selv har valgt.</summary>
    public IReadOnlySet<int> Brugerkort => brugerkort;

    /// <summary>Er spilføreren i zonen? Afgør score og resultattekst.</summary>
    public bool IZonen => Spil is { } spil && zone.ErIZonen(spil.Kontrakt.Spilfører);

    public bool ErStartet => Spil is not null;

    public Spilresultat? Resultat => Spil is { ErFærdigt: true } spil ? spil.Resultat(IZonen) : null;

    /// <summary>Kortene i det aktuelle spil.</summary>
    public Kortgivning? Givning => givning;

    /// <summary>Zonen i det aktuelle spil.</summary>
    public Zone Zone => zone;

    /// <summary>Spiller modparten realistisk (gætter de skjulte hænder) i dette spil?</summary>
    public bool RealistiskModspil => realistiskModspil;

    public bool HørerTil(Kortgivning? andenGivning) =>
        Spil is not null && ReferenceEquals(givning, andenGivning);

    /// <summary>Er det brugeren der vælger kortet fra denne plads?</summary>
    public bool ErBrugerstyret(Position position) =>
        Spil is { } spil && (spil.Kontrakt.ErSpilfører(Bruger)
            ? position.SammeSide(Bruger)
            : position == Bruger);

    public bool ErBrugersTur => !hurtig && Spil is { ErFærdigt: false } spil && ErBrugerstyret(spil.ITur);

    /// <summary>
    /// Forklaringen på udspillet, når det er spillet. Under spillet bygger den kun på udspillerens
    /// hånd, hvis det er brugerens egen; ellers på det, alle ved.
    /// </summary>
    public string? Udspilstekst
    {
        get
        {
            if (spillede.Count == 0 || givning is null || auktion is null)
            {
                return null;
            }

            var før = new Spilforløb(givning, auktion);
            var udspiller = før.ITur;
            bool serHånden = udspiller == Bruger || Spil is { ErFærdigt: true };
            return Udspilsforklaring.Forklar(før, spillede[0], ValgAfUdspil(udspiller), serHånden);
        }
    }

    /// <summary>Hvem der valgte udspillet: modparten spiller det bedste kort, ellers brugeren eller computerens gæt.</summary>
    public Udspilsvalg ValgAfUdspil(Position udspiller) =>
        !udspiller.SammeSide(Bruger) ? (realistiskModspil ? Udspilsvalg.Gæt : Udspilsvalg.Bedste)
        : brugerkort.Contains(0) ? Udspilsvalg.Bruger
        : Udspilsvalg.Gæt;

    /// <summary>Computeren er ved at spille resten af kortene.</summary>
    public bool SpillerResten => hurtig && Spil is { ErFærdigt: false };

    /// <summary>Er der et valg at gå tilbage til?</summary>
    public bool KanFortryde => Spil is not null && Fortrydmål is not null;

    // Brugerens seneste valg: før hans sidste kort, eller hvor han overlod resten til computeren.
    private int? Fortrydmål =>
        brugerkort.Concat(overdragelser).Where(i => i <= spillede.Count).Select(i => (int?)i).Max();

    /// <summary>Kort brugeren kan klikke på lige nu.</summary>
    public IReadOnlyList<Kort> KlikbareKort =>
        ErBrugersTur && Spil is { } spil ? spil.LovligeKort() : [];

    /// <summary>
    /// Starter kortspillet for en afsluttet auktion. Med <paramref name="forspil"/>
    /// genoptages spillet efter de kort; <paramref name="forspillerBrugerkort"/>
    /// siger hvilke af dem brugeren valgte.
    /// </summary>
    public void Start(
        Kortgivning nyGivning,
        Auktion auktion,
        Zone spilZone = Zone.Ingen,
        IReadOnlyList<Kort>? forspil = null,
        IEnumerable<int>? forspillerBrugerkort = null)
    {
        // Kopieres før Afslut, for listerne kan være sessionens egne.
        Kort[] tidligere = [.. forspil ?? []];
        int[] valgte = [.. (forspillerBrugerkort ?? []).Where(i => i < tidligere.Length)];

        Afslut();
        Startet?.Invoke();

        zone = spilZone;
        UdenMotor = false;
        realistiskModspil = indstillinger?.Modspil == Modspil.Realistisk;
        givning = nyGivning;
        this.auktion = auktion;
        Spil = new Spilforløb(nyGivning, auktion);

        foreach (var kort in tidligere)
        {
            Spil.Spil(kort);
            spillede.Add(kort);
        }

        brugerkort.UnionWith(valgte);
        hurtig = false;
        StartGennemspil(Spil);
        annullering = new CancellationTokenSource();

        Ændret?.Invoke();
        _ = KørAsync(annullering.Token);
    }

    /// <summary>Stopper og glemmer spillet.</summary>
    public void Afslut()
    {
        annullering?.Cancel();
        annullering?.Dispose();
        annullering = null;
        kører = false;
        hurtig = false;
        UdenMotor = false;
        Spil = null;
        givning = null;
        auktion = null;
        spillede.Clear();
        brugerkort.Clear();
        overdragelser.Clear();
        Gennemspil.Nulstil();
        Ændret?.Invoke();
    }

    /// <summary>Brugerens kort. Ignoreres hvis det ikke er brugerens tur eller kortet er ulovligt.</summary>
    public Task SpilKortAsync(Kort kort)
    {
        if (Spil is not { } spil || !ErBrugersTur || !spil.ErLovligt(kort))
        {
            return Task.CompletedTask;
        }

        brugerkort.Add(spillede.Count);
        Læg(spil, kort);

        return annullering is { } kilde ? KørAsync(kilde.Token) : Task.CompletedTask;
    }

    /// <summary>Lader computeren spille alle de resterende kort, også brugerens.</summary>
    public Task SpilRestenAsync()
    {
        if (Spil is not { ErFærdigt: false } || annullering is not { } kilde)
        {
            return Task.CompletedTask;
        }

        overdragelser.Add(spillede.Count);
        hurtig = true;
        Ændret?.Invoke();
        return KørAsync(kilde.Token);
    }

    /// <summary>Stopper "spil resten": computeren holder inde, når det er brugerens tur.</summary>
    public void Stop()
    {
        if (hurtig)
        {
            hurtig = false;
            Ændret?.Invoke();
        }
    }

    /// <summary>Går tilbage til brugerens seneste valg og spiller videre derfra.</summary>
    public void Fortryd()
    {
        if (Fortrydmål is { } mål)
        {
            SpilVidereFra(mål, spillede.Take(mål).ToList());
        }
    }

    /// <summary>
    /// Spiller videre efter de første kort i <paramref name="forspil"/>, fx en
    /// stilling fra gennemspilningen. Brugerens tidligere valg tæller med, så
    /// længe kortene er de samme som i spillet.
    /// </summary>
    public void SpilVidereFra(IReadOnlyList<Kort> forspil) => SpilVidereFra(forspil.Count, forspil);

    private void SpilVidereFra(int antal, IReadOnlyList<Kort> forspil)
    {
        if (givning is not { } g || auktion is not { } a)
        {
            return;
        }

        int fælles = 0;
        while (fælles < antal && fælles < spillede.Count && forspil[fælles] == spillede[fælles])
        {
            fælles++;
        }

        // Overdragelser før stedet bevares; den man går tilbage til, er brugt.
        int[] tidligere = [.. overdragelser.Where(i => i < Math.Min(fælles, antal))];
        Start(g, a, zone, forspil.Take(antal).ToList(), brugerkort.Where(i => i < fælles).ToList());
        overdragelser.UnionWith(tidligere);
        Ændret?.Invoke();
    }

    private void Læg(Spilforløb spil, Kort kort)
    {
        spil.Spil(kort);
        spillede.Add(kort);
        StartGennemspil(spil);
        Ændret?.Invoke();
    }

    private void StartGennemspil(Spilforløb spil)
    {
        if (spil is { ErFærdigt: true, Auktion: { } auktion } && givning is { } g)
        {
            Gennemspil.Start(g, auktion, spillede, ValgAfUdspil(spil.Kontrakt.Udspiller));
        }
    }

    // Spiller computerens kort ét ad gangen, til det er brugerens tur eller spillet er slut.
    private async Task KørAsync(CancellationToken token)
    {
        if (kører)
        {
            return;
        }

        var spil = Spil;
        kører = true;

        try
        {
            while (spil is { ErFærdigt: false } && ReferenceEquals(spil, Spil)
                && (hurtig || !ErBrugerstyret(spil.ITur)))
            {
                // Pausen løber samtidig med at robotten tænker.
                var pause = Task.Delay(Ventetid(efterStik: spil.AktueltStik.Count == 0 && spil.Afsluttede.Count > 0), token);

                // Robotten tænker på en kopi: efter "Stop" kan brugeren lægge et kort imens.
                if (givning is not { } g || auktion is not { } a)
                {
                    break;
                }

                var stilling = new Spilforløb(g, a);
                foreach (var tidligere in spillede)
                {
                    stilling.Spil(tidligere);
                }

                int antal = spillede.Count;
                var kort = await ComputerkortAsync(stilling, token);
                await pause;

                if (token.IsCancellationRequested)
                {
                    return;
                }

                // Brugeren har lagt et kort imens: det beregnede kort er forældet.
                if (spillede.Count != antal)
                {
                    continue;
                }

                // Stoppet undervejs: brugeren spiller selv sit kort.
                if (!hurtig && ErBrugerstyret(spil.ITur))
                {
                    break;
                }

                Læg(spil, kort);
            }
        }
        catch (OperationCanceledException)
        {
            // Spillet blev afbrudt, fx fordi der er givet nye kort.
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                kører = false;
            }
        }
    }

    /// <summary>Pausen før computerens kort, ±20 %, så rytmen ikke virker mekanisk.</summary>
    private TimeSpan Ventetid(bool efterStik)
    {
        var grund = (hurtig, efterStik) switch
        {
            (true, true) => HurtigPauseEfterStik,
            (true, false) => HurtigPause,
            (false, true) => PauseEfterStik,
            _ => Pause,
        };

        return grund * (0.8 + 0.4 * Random.Shared.NextDouble());
    }

    private async Task<Kort> ComputerkortAsync(Spilforløb spil, CancellationToken token)
    {
        // Udspillet følger altid reglerne, så man kan lære dem af computeren.
        bool udspil = spil.Afsluttede.Count == 0 && spil.AktueltStik.Count == 0;

        if (!udspil && dd is not null && robot is not null && spil.LovligeKort().Count > 1)
        {
            try
            {
                // Perfekt modspil: modparten ser alle kort og spiller altid det bedste.
                // Makker (og realistisk modspil) gætter de skjulte hænder. "Spil resten" må gerne være hurtigt, så der simuleres mindre.
                var valgt = !spil.ITur.SammeSide(Bruger) && !realistiskModspil
                    ? await Optimalspil.BedsteAsync(dd, spil)
                    : hurtig
                        ? await robot.VælgAsync(spil, zone, 8, TimeSpan.FromMilliseconds(250), token)
                        : await robot.VælgAsync(spil, zone, token: token);

                if (!token.IsCancellationRequested)
                {
                    UdenMotor = false;
                }

                return valgt;
            }
            catch (JSException)
            {
                // Uden motor spilles der efter tommelfingerreglerne; den prøves igen ved næste kort.
                if (!token.IsCancellationRequested)
                {
                    UdenMotor = true;
                }
            }
        }

        return Kortspiller.Vælg(spil);
    }
}
