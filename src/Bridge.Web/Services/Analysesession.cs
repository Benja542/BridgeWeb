using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>Analysen efter et spil: kortspillet og kontrakten hver for sig.</summary>
public sealed class Analysesession(IDoubleDummy dd)
{
    public const int Fordelinger = 100;

    private CancellationTokenSource? spilKilde;
    private CancellationTokenSource? kontraktKilde;

    public event Action? Ændret;

    // Kortspillet ---------------------------------------------------------------

    public Spilanalyse? Spil { get; private set; }

    public int SpilFremskridt { get; private set; }

    public string? SpilFejl { get; private set; }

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
        SpilFremskridt = 0;
    }

    public bool SpilStartet => spilKilde is not null;

    public async Task AnalysérSpilAsync(Kortgivning givning, Auktion auktion, IReadOnlyList<Kort> spillede)
    {
        NulstilSpil();
        var kilde = spilKilde = new CancellationTokenSource();
        Kort[] kopi = [.. spillede];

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
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException e) when (!kilde.IsCancellationRequested)
        {
            SpilFejl = e.Message;
        }

        Ændret?.Invoke();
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

            var tabel = await dd.TabelAsync(givning);
            var par = await dd.ParAsync(tabel, givning.Giver, zone);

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
                var svar = await dd.StikAsync(prøve, opgaver);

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
