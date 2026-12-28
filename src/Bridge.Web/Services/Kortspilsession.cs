using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>
/// Kortspillet på bordet. Brugeren sidder syd og spiller selv de kort, som er
/// hans: spiller nord/syd kontrakten, både som spilfører og blind; ellers kun syd.
/// Computeren spiller resten med en kort pause mellem kortene, uden at blokere.
/// </summary>
public sealed class Kortspilsession
{
    public const Position Bruger = Position.Syd;

    /// <summary>Pause før computerens kort.</summary>
    public static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(400);

    /// <summary>Længere pause lige efter et stik, så det kan nå at blive set.</summary>
    public static readonly TimeSpan PauseEfterStik = TimeSpan.FromMilliseconds(900);

    private readonly IDoubleDummy? dd;
    private readonly Simuleringsspiller? robot;
    private readonly List<Kort> spillede = [];
    private readonly HashSet<int> brugerkort = [];

    private Kortgivning? givning;
    private CancellationTokenSource? annullering;
    private bool kører;
    private bool hurtig;

    public Kortspilsession(IDoubleDummy? dd = null)
    {
        this.dd = dd;
        robot = dd is null ? null : new Simuleringsspiller(dd);
    }

    /// <summary>Sker hver gang spillet har ændret sig, så visningen kan tegnes igen.</summary>
    public event Action? Ændret;

    public Spilforløb? Spil { get; private set; }

    private Zone zone;

    /// <summary>Lad modstanderne se alle kort (double dummy) i stedet for at gætte de skjulte hænder.</summary>
    public bool PerfektModspil { get; set; }

    /// <summary>De spillede kort i rækkefølge.</summary>
    public IReadOnlyList<Kort> Spillede => spillede;

    /// <summary>Numrene (0-51) på de kort brugeren selv har valgt.</summary>
    public IReadOnlySet<int> Brugerkort => brugerkort;

    /// <summary>Er spilføreren i zonen? Afgør score og resultattekst.</summary>
    public bool IZonen => Spil is { } spil && zone.ErIZonen(spil.Kontrakt.Spilfører);

    public bool ErStartet => Spil is not null;

    public Spilresultat? Resultat => Spil is { ErFærdigt: true } spil ? spil.Resultat(IZonen) : null;

    public bool HørerTil(Kortgivning? andenGivning) =>
        Spil is not null && ReferenceEquals(givning, andenGivning);

    /// <summary>Er det brugeren der vælger kortet fra denne plads?</summary>
    public bool ErBrugerstyret(Position position) =>
        Spil is { } spil && (spil.Kontrakt.ErSpilfører(Bruger)
            ? position.SammeSide(Bruger)
            : position == Bruger);

    public bool ErBrugersTur => Spil is { ErFærdigt: false } spil && ErBrugerstyret(spil.ITur);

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

        zone = spilZone;
        givning = nyGivning;
        Spil = new Spilforløb(nyGivning, auktion);

        foreach (var kort in tidligere)
        {
            Spil.Spil(kort);
            spillede.Add(kort);
        }

        brugerkort.UnionWith(valgte);
        hurtig = false;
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
        Spil = null;
        givning = null;
        spillede.Clear();
        brugerkort.Clear();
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

        hurtig = true;
        return KørAsync(kilde.Token);
    }

    private void Læg(Spilforløb spil, Kort kort)
    {
        spil.Spil(kort);
        spillede.Add(kort);
        Ændret?.Invoke();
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
                var pause = hurtig
                    ? Task.CompletedTask
                    : Task.Delay(spil.AktueltStik.Count == 0 && spil.Afsluttede.Count > 0
                        ? PauseEfterStik
                        : Pause, token);

                var kort = await ComputerkortAsync(spil, token);
                await pause;

                if (token.IsCancellationRequested)
                {
                    return;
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

    private async Task<Kort> ComputerkortAsync(Spilforløb spil, CancellationToken token)
    {
        if (dd is not null && robot is not null && spil.LovligeKort().Count > 1)
        {
            try
            {
                if (PerfektModspil && !spil.ITur.SammeSide(Bruger))
                {
                    return Kortspiller.VælgBedste(spil, await dd.LøsAsync(spil));
                }

                // "Spil resten" må gerne være hurtigt, så der simuleres mindre.
                return hurtig
                    ? await robot.VælgAsync(spil, zone, 8, TimeSpan.FromMilliseconds(250), token)
                    : await robot.VælgAsync(spil, zone, token: token);
            }
            catch (JSException)
            {
                // Uden motor spilles der efter tommelfingerreglerne.
            }
        }

        return Kortspiller.Vælg(spil);
    }
}
