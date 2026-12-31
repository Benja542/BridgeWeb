using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>Et af dine fejlkort målt i procent.</summary>
public enum Kortdom { Ukendt, Regner, Fejl, Dårligere, Uheld }

/// <summary>Analysen efter et spil: kortspillet og kontrakten hver for sig.</summary>
public sealed class Analysesession(IDoubleDummy dd, IDoubleDummy? baggrund = null)
{
    private readonly IDoubleDummy baggrund = baggrund ?? dd;
    private CancellationTokenSource? computerKilde;
    private Task? computerspil;
    private (Kortgivning, Auktion, Zone)? computerNøgle;

    public const int Fordelinger = 100;

    private CancellationTokenSource? spilKilde;
    private CancellationTokenSource? kontraktKilde;

    public event Action? Ændret;

    // Kortspillet ---------------------------------------------------------------

    public Spilanalyse? Spil { get; private set; }

    public int SpilFremskridt { get; private set; }

    public string? SpilFejl { get; private set; }

    /// <summary>Stikanalysen og procentvurderingen er begge færdige.</summary>
    public bool SpilKlar { get; private set; }

    /// <summary>Spilførerens stik, når computeren spiller alle fire hænder uden at se de skjulte; null til det er regnet.</summary>
    public int? Computerstik { get; private set; }

    /// <summary>Kort spillet indtil videre i computerens gennemspilning.</summary>
    public int ComputerFremskridt { get; private set; }

    /// <summary>Stik dine egne kort kostede, uden dem hvor kortet var rigtigt i procent.</summary>
    public int TabteStik(IReadOnlySet<int> brugerkort) => Spil?.Fejl
        .Where(f => f.Position.SammeSide(Position.Syd) && brugerkort.Contains(f.Nummer) && Bedøm(f).Dom != Kortdom.Uheld)
        .Sum(f => f.Tab) ?? 0;

    /// <summary>
    /// Kortet målt i procent mod det bedste kort, på de fordelinger der passer til meldingerne og spillet:
    /// en reel fejl, et lidt dårligere kort, eller et rigtigt kort som kortenes placering straffede.
    /// </summary>
    public (Kortdom Dom, Kortprocent? Din, Kortprocent? Bedst) Bedøm(Kortvurdering f)
    {
        if (f.ErRegeludspil)
        {
            return (Kortdom.Uheld, null, null);
        }

        if (!procent.TryGetValue(f.Nummer, out var vurdering))
        {
            return (RegnerProcent ? Kortdom.Regner : Kortdom.Ukendt, null, null);
        }

        if (vurdering?.For(f.Kort) is not { } din)
        {
            return (Kortdom.Ukendt, null, null);
        }

        var bedst = vurdering.Bedste;
        var dom = din.Andel < bedst.Andel - 0.03 ? Kortdom.Fejl
            : din.Stik < bedst.Stik - 0.15 ? Kortdom.Dårligere
            : Kortdom.Uheld;
        return (dom, din, bedst);
    }

    /// <summary>Dommen over kontrakten; null til alle fordelinger er regnet.</summary>
    public Kontraktdom? Dommen => Prøver >= Fordelinger && Bedste.Count > 0
        ? Kontraktdom.Bedøm(Bedste[0], Egen, Forskel.Middel, Forskel.Standardfejl)
        : null;

    /// <summary>Dine fejlkort vurderet i procent, efter kortets nummer (0-51).</summary>
    public IReadOnlyDictionary<int, Procentvurdering?> Procent => procent;

    /// <summary>Procentvurderingen er i gang.</summary>
    public bool RegnerProcent { get; private set; }

    private readonly Dictionary<int, Procentvurdering?> procent = [];

    // Kontrakten ----------------------------------------------------------------

    /// <summary>Træk kun øst/vest-hænder som passer til deres meldinger.</summary>
    public bool Filtrér { get; set; } = true;

    public bool KontraktStartet { get; private set; }

    public string? KontraktFejl { get; private set; }

    public DdTabel? Tabel { get; private set; }

    public Par? Par { get; private set; }

    /// <summary>Den kontrakt systemet ville være endt i; null er passet ud.</summary>
    public Spilkontrakt? Systemets { get; private set; }

    public int Prøver { get; private set; }

    /// <summary>Hvor mange af prøverne der opfyldte filteret.</summary>
    public int Passende { get; private set; }

    public Kontraktudfald? Egen { get; private set; }

    public Kontraktudfald? System { get; private set; }

    /// <summary>Bedste N/S-kontrakt pr. trumf, bedste først.</summary>
    public IReadOnlyList<Kontraktudfald> Bedste { get; private set; } = [];

    /// <summary>Bedste N/S-kontrakt minus den spillede: middelforskel og standardfejl.</summary>
    public (double Middel, double Standardfejl) Forskel { get; private set; }

    public void Nulstil()
    {
        NulstilSpil();

        computerKilde?.Cancel();
        computerKilde = null;
        computerspil = null;
        computerNøgle = null;
        Computerstik = null;
        ComputerFremskridt = 0;

        kontraktKilde?.Cancel();
        kontraktKilde = null;
        KontraktStartet = false;
        KontraktFejl = null;
        Tabel = null;
        Par = null;
        Systemets = null;
        Egen = null;
        System = null;
        Bedste = [];
        Prøver = 0;
        Passende = 0;
    }

    public void NulstilSpil()
    {
        spilKilde?.Cancel();
        spilKilde = null;
        Spil = null;
        SpilFejl = null;
        SpilKlar = false;
        SpilFremskridt = 0;
        procent.Clear();
        RegnerProcent = false;
    }

    public bool SpilStartet => spilKilde is not null;

    /// <param name="brugerkort">Numrene på de kort brugeren selv valgte; deres fejl vurderes også i procent.</param>
    public async Task AnalysérSpilAsync(Kortgivning givning, Auktion auktion, IReadOnlyList<Kort> spillede,
        Zone zone = Zone.Ingen, IReadOnlySet<int>? brugerkort = null)
    {
        NulstilSpil();
        var kilde = spilKilde = new CancellationTokenSource();
        Kort[] kopi = [.. spillede];
        int[] egne = [.. brugerkort ?? new HashSet<int>()];

        try
        {
            var resultat = await Spilanalyse.LavAsync(dd, givning, auktion, kopi, n =>
            {
                SpilFremskridt = n;
                Ændret?.Invoke();
            }, kilde.Token);

            if (!kilde.IsCancellationRequested)
            {
                Spil = resultat;
                Ændret?.Invoke();
                await VurderProcentAsync(givning, auktion, kopi, zone, resultat.Fejl.Where(f => egne.Contains(f.Nummer)), kilde.Token);
                SpilKlar = true;
                Ændret?.Invoke();

                await StartComputerspil(givning, auktion, zone).WaitAsync(kilde.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException e) when (!kilde.IsCancellationRequested)
        {
            SpilFejl = e.Message;
            RegnerProcent = false;
        }

        Ændret?.Invoke();
    }

    /// <summary>
    /// Regner <see cref="Computerstik"/> i baggrunden. Det afhænger ikke af jeres kort, så det
    /// kan regnes, mens I spiller; samme spil regnes kun én gang.
    /// </summary>
    public Task StartComputerspil(Kortgivning givning, Auktion auktion, Zone zone)
    {
        if (computerspil is { IsFaulted: false, IsCanceled: false } && computerNøgle == (givning, auktion, zone))
        {
            return computerspil;
        }

        computerKilde?.Cancel();
        computerKilde = new CancellationTokenSource();
        computerNøgle = (givning, auktion, zone);
        Computerstik = null;
        ComputerFremskridt = 0;
        return computerspil = RegnAsync(computerKilde.Token);

        async Task RegnAsync(CancellationToken token)
        {
            int stik = await Computerspil.SpilAsync(baggrund, givning, auktion, zone, new Random(givning.GetHashCode()), n =>
            {
                if (!token.IsCancellationRequested)
                {
                    ComputerFremskridt = n;
                    Ændret?.Invoke();
                }
            }, token);

            token.ThrowIfCancellationRequested();
            Computerstik = stik;
            Ændret?.Invoke();
        }
    }

    /// <summary>Vurderer hvert af dine fejlkort i procent, ét ad gangen.</summary>
    private async Task VurderProcentAsync(Kortgivning givning, Auktion auktion, Kort[] spillede, Zone zone,
        IEnumerable<Kortvurdering> fejl, CancellationToken token)
    {
        RegnerProcent = true;
        var tilfældig = new Random(givning.GetHashCode());

        foreach (var f in fejl)
        {
            var spil = new Spilforløb(givning, auktion);
            foreach (var kort in spillede.Take(f.Nummer))
            {
                spil.Spil(kort);
            }

            // Lad siden tegne, før fordelingerne trækkes.
            await Task.Delay(1, token);
            procent[f.Nummer] = await Procentanalyse.VurderAsync(dd, spil, zone, tilfældig, token: token);
            Ændret?.Invoke();
        }

        RegnerProcent = false;
    }

    public async Task AnalysérKontraktAsync(Kortgivning givning, Auktion auktion, Zone zone, int seed)
    {
        kontraktKilde?.Cancel();
        var kilde = kontraktKilde = new CancellationTokenSource();
        var token = kilde.Token;

        KontraktStartet = true;
        KontraktFejl = null;
        Egen = System = null;
        Bedste = [];
        Prøver = Passende = 0;

        try
        {
            var egen = Spilkontrakt.Fra(auktion);
            Systemets = Spilkontrakt.Fra(Meldemaskine.Meld(givning, zone).Auktion);
            Ændret?.Invoke();

            var tabel = await baggrund.TabelAsync(givning);
            var par = await baggrund.ParAsync(tabel, givning.Giver, zone);

            if (token.IsCancellationRequested)
            {
                return;
            }

            Tabel = tabel;
            Par = par;
            Ændret?.Invoke();

            // Fem trumfer for N/S, plus de spillede og systemets kombination.
            var opgaver = Kontraktvurdering.Opgaver(auktion).ToList();
            int nordSyd = opgaver.Count;

            foreach (var kontrakt in new[] { egen, Systemets })
            {
                if (kontrakt is { } k && !opgaver.Contains((k.Farve, k.Spilfører)))
                {
                    opgaver.Add((k.Farve, k.Spilfører));
                }
            }

            var stik = opgaver.Select(_ => new List<int>()).ToList();
            var tilfældig = new Random(seed);

            for (int i = 1; i <= Fordelinger; i++)
            {
                var (prøve, passer) = Modparter.Træk(givning, auktion, zone, tilfældig, Filtrér);
                var svar = await baggrund.StikAsync(prøve, opgaver);

                if (token.IsCancellationRequested)
                {
                    return;
                }

                for (int j = 0; j < opgaver.Count; j++)
                {
                    stik[j].Add(svar[j]);
                }

                Prøver = i;
                Passende += passer ? 1 : 0;

                if (i % 10 == 0)
                {
                    Opgør(egen, opgaver, nordSyd, stik, zone);
                }

                Ændret?.Invoke();

                // Giv brugerfladen mulighed for at tegne.
                await Task.Delay(1, token);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException e) when (!token.IsCancellationRequested)
        {
            KontraktFejl = e.Message;
            Ændret?.Invoke();
        }
    }

    private void Opgør(
        Spilkontrakt? egen,
        List<(Farve Trumf, Position Spilfører)> opgaver,
        int nordSyd,
        List<List<int>> stik,
        Zone zone)
    {
        IReadOnlyList<int> StikFor(Spilkontrakt k) => stik[opgaver.IndexOf((k.Farve, k.Spilfører))];

        Egen = egen is { } e ? Kontraktvurdering.Vurder(e, StikFor(e), zone) : null;
        System = Systemets is { } s ? Kontraktvurdering.Vurder(s, StikFor(s), zone) : null;

        // Spiller Ø/V, kan N/S kun vælge bud over deres.
        var mindst = egen is { } x && !x.Spilfører.SammeSide(Position.Syd) ? x : (Spilkontrakt?)null;

        Bedste = Kontraktvurdering.BedstePrFarve(
            opgaver.Take(nordSyd).ToList(), stik.Take(nordSyd).ToList<IReadOnlyList<int>>(), zone, mindst);

        if (Bedste.Count > 0)
        {
            var bedst = Bedste[0].Kontrakt;
            Forskel = Kontraktvurdering.Forskel(
                bedst, StikFor(bedst), egen, egen is { } y ? StikFor(y) : null, zone);
        }
    }
}
