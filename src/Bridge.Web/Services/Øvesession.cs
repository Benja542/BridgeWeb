using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>Systemets dom over én melding fra eleven.</summary>
public sealed record Retning(Melding Valgt, Melding Systemets, string Forklaring, bool Rigtig);

/// <summary>Det systemet selv ville have meldt, med begrundelsen.</summary>
public sealed record Systemforslag(Melding Melding, string Forklaring);

/// <summary>
/// En melding i forløbet. For elevens egen melding er <see cref="Alternativ"/>
/// sat når den afviger fra systemet; så hører <see cref="Forklaring"/> ikke til
/// elevens melding, men til systemets alternativ, og er derfor tom her.
/// </summary>
public sealed record Meldelinje(
    Position Position,
    Melding Melding,
    string Forklaring,
    bool FraEleven,
    Systemforslag? Alternativ = null,
    Meldeemne? Emne = null);

/// <summary>
/// Øvemodus: eleven sidder i syd og melder sin egen hånd, mens systemet melder
/// de tre andre. Efter hver melding vurderes den mod det systemet selv ville
/// have gjort.
/// </summary>
public sealed class Øvesession
{
    /// <summary>Nøglen til Øv-sidens eget kortspil i tjenesterne.</summary>
    public const string Kortspilnøgle = "øv";

    /// <summary>Pause før hver af systemets meldinger vises, så de kommer én ad gangen.</summary>
    public static readonly TimeSpan Meldepause = TimeSpan.FromMilliseconds(700);

    private readonly List<Meldelinje> linjer = [];
    private CancellationTokenSource? visning;

    /// <summary>Sker hver gang en af systemets meldinger bliver vist.</summary>
    public event Action? Ændret;

    /// <summary>Antal meldinger der er vist indtil nu; systemets vises én ad gangen.</summary>
    public int Vist { get; private set; }

    /// <summary>Systemets meldinger er ved at blive vist; eleven må vente.</summary>
    public bool ViserMeldinger => Auktion is { } a && Vist < a.Poster.Count;

    public Position Elev { get; } = Position.Syd;

    public Kortgivning? Givning { get; private set; }

    public Auktion? Auktion { get; private set; }

    public Retning? Seneste { get; private set; }

    /// <summary>Spilnummeret, så samme hånd kan prøves igen.</summary>
    public int? Seed { get; private set; }

    /// <summary>Zonen for det aktuelle spil.</summary>
    public Zone Zone { get; private set; }

    /// <summary>Bridgemappens nummer (1-16) for det aktuelle spil.</summary>
    public int? Mappe => Seed is { } seed ? Zoner.Mappenummer(seed) : null;

    public int Rigtige { get; private set; }

    public int Forsøg { get; private set; }

    public IReadOnlyList<Meldelinje> Linjer => linjer;

    /// <summary>Emnet nye spil vælges efter.</summary>
    public Meldeemne Emne { get; set; } = Meldeemne.Alle;

    /// <summary>Det seneste nye spil passede ikke til emnet: der blev ikke fundet et i tide.</summary>
    public bool FandtIkkeEmne { get; private set; }

    /// <summary>Rigtige og forsøg pr. emne, for elevens egne meldinger.</summary>
    public IReadOnlyDictionary<Meldeemne, (int Rigtige, int Forsøg)> Emnestatistik => emnestatistik;

    private readonly Dictionary<Meldeemne, (int Rigtige, int Forsøg)> emnestatistik = [];

    /// <summary>Er alle elevens meldinger i spillet som systemets?</summary>
    public bool AlleRigtige => linjer.Where(l => l.FraEleven).All(l => l.Alternativ is null);

    /// <summary>
    /// Systemets begrundelse for melding nummer i; for brugerens afvigende melding hvad systemet
    /// ville have meldt. Begrundelsen bygger på den hånd der meldte, så for de andre pladser gives
    /// den kun, når <paramref name="alleSynlige"/> (spillet er slut); ellers null.
    /// </summary>
    public string? Forklaring(int i, bool alleSynlige = false)
    {
        if (i >= linjer.Count)
        {
            return null;
        }

        var linje = linjer[i];

        if (!linje.FraEleven && !alleSynlige)
        {
            return null;
        }

        return linje.Alternativ is { } systemets
            ? $"Din melding afviger fra systemet. Systemet ville melde {systemets.Melding.Tekst}: {systemets.Forklaring}"
            : linje.Forklaring;
    }

    public bool ErIGang => Auktion is not null;

    public bool ErSluttet => Auktion is { ErSluttet: true };

    public bool MinTur => Auktion is { ErSluttet: false } a && a.ITur == Elev;

    public bool KanFortryde => linjer.Any(l => l.FraEleven);

    public Hånd? MinHånd => Givning?[Elev];

    public Kontrakt? Kontrakt => Auktion?.ErSluttet == true ? Auktion.Kontrakt : null;

    public double Andel => Forsøg == 0 ? 0 : (double)Rigtige / Forsøg;

    public void NytSpil()
    {
        // Giver og zone følger bridgemappen, så eleven skiftevis åbner, svarer og melder ind.
        int seed = Spillebord.NytSeed();
        int mappe = Zoner.Mappenummer(seed);

        Start(seed, Zoner.GiverForMappe(mappe), Zoner.ForMappe(mappe));
    }

    /// <summary>
    /// Et nyt spil i det valgte emne: der gives spil, til systemet ville give eleven en melding
    /// i emnet. Søgningen holder små pauser, så siden ikke fryser.
    /// </summary>
    public async Task NytSpilAsync()
    {
        FandtIkkeEmne = false;

        if (Emne == Meldeemne.Alle)
        {
            NytSpil();
            return;
        }

        var ur = System.Diagnostics.Stopwatch.StartNew();
        int seed = Spillebord.NytSeed();

        while (ur.Elapsed < TimeSpan.FromSeconds(5))
        {
            var bid = System.Diagnostics.Stopwatch.StartNew();

            while (bid.ElapsedMilliseconds < 40)
            {
                seed = Spillebord.NytSeed();
                int mappe = Zoner.Mappenummer(seed);
                var givning = Kortgiver.Giv(seed, Zoner.GiverForMappe(mappe));

                if (Meldeemner.Passer(givning, Zoner.ForMappe(mappe), Emne, Elev))
                {
                    StartMedSeed(seed);
                    return;
                }
            }

            await Task.Delay(1);
        }

        FandtIkkeEmne = true;
        StartMedSeed(seed);
    }

    /// <summary>Spillet med dette nummer; giver og zone følger bridgemappen.</summary>
    public void StartMedSeed(int seed)
    {
        int mappe = Zoner.Mappenummer(seed);
        Start(seed, Zoner.GiverForMappe(mappe), Zoner.ForMappe(mappe));
    }

    /// <summary>Sætter statistikken pr. emne, fx fra det der er gemt i browseren.</summary>
    public void SætEmnestatistik(IReadOnlyDictionary<Meldeemne, (int Rigtige, int Forsøg)> statistik)
    {
        emnestatistik.Clear();
        foreach (var (emne, (rigtige, forsøg)) in statistik)
        {
            emnestatistik[emne] = (Math.Clamp(rigtige, 0, Math.Max(0, forsøg)), Math.Max(0, forsøg));
        }
    }

    /// <summary>Samme hånd, samme giver og zone — fra start.</summary>
    public void PrøvIgen()
    {
        if (Seed is { } seed && Givning is { } givning)
        {
            Start(seed, givning.Giver, Zone);
        }
    }

    /// <summary>
    /// Afgiver elevens melding. Meldingen bliver stående som den er — også når
    /// den afviger fra systemet; det er sådan man opdager hvad afvigelsen fører til.
    /// </summary>
    public void Meld(Melding valgt)
    {
        if (ViserMeldinger || Auktion is not { ErSluttet: false } auktion || auktion.ITur != Elev || !auktion.ErLovlig(valgt))
        {
            return;
        }

        var systemets = Meldesystem.Foreslå(auktion, MinHånd!, Zone);
        bool rigtig = valgt == systemets.Melding;
        var emne = Meldeemner.Emne(auktion, MinHånd!, Zone, systemets.Melding);

        if (emne is { } e)
        {
            var (r, f) = emnestatistik.GetValueOrDefault(e);
            emnestatistik[e] = (r + (rigtig ? 1 : 0), f + 1);
        }

        Seneste = new Retning(valgt, systemets.Melding, systemets.Forklaring, rigtig);
        Forsøg++;

        if (rigtig)
        {
            Rigtige++;
        }

        int egen = auktion.Poster.Count;
        auktion.Meld(valgt);
        linjer.Add(rigtig
            ? new Meldelinje(Elev, valgt, systemets.Forklaring, FraEleven: true, Emne: emne)
            : new Meldelinje(Elev, valgt, string.Empty, FraEleven: true,
                new Systemforslag(systemets.Melding, systemets.Forklaring), emne));

        KørIndtilMinTur();
        VisMeldinger(egen + 1);
    }

    /// <summary>
    /// Fjerner elevens seneste melding og alt systemet har meldt efter den, og
    /// ruller Rigtige/Forsøg tilbage tilsvarende.
    /// </summary>
    public void Fortryd()
    {
        int sidste = linjer.FindLastIndex(l => l.FraEleven);

        if (sidste < 0 || Givning is null)
        {
            return;
        }

        bool varRigtig = linjer[sidste].Alternativ is null;

        if (linjer[sidste].Emne is { } emne && emnestatistik.TryGetValue(emne, out var tal))
        {
            emnestatistik[emne] = (Math.Max(0, tal.Rigtige - (varRigtig ? 1 : 0)), Math.Max(0, tal.Forsøg - 1));
        }

        linjer.RemoveRange(sidste, linjer.Count - sidste);
        Forsøg = Math.Max(0, Forsøg - 1);

        if (varRigtig)
        {
            Rigtige = Math.Max(0, Rigtige - 1);
        }

        var auktion = new Auktion(Givning.Giver);

        foreach (var linje in linjer)
        {
            auktion.Meld(linje.Melding);
        }

        Auktion = auktion;
        Seneste = null;
        VisMeldinger(auktion.Poster.Count);
    }

    /// <summary>Sætter statistikken, fx fra det der er gemt i browseren.</summary>
    public void SætStatistik(int rigtige, int forsøg)
    {
        Forsøg = Math.Max(0, forsøg);
        Rigtige = Math.Clamp(rigtige, 0, Forsøg);
    }

    public void NulstilStatistik()
    {
        Rigtige = 0;
        Forsøg = 0;
        emnestatistik.Clear();
    }

    public void Nulstil()
    {
        Givning = null;
        Auktion = null;
        VisMeldinger(0);
        Seneste = null;
        Seed = null;
        Zone = Zone.Ingen;
        linjer.Clear();
        NulstilStatistik();
    }

    /// <summary>Et bestemt spil, fra start.</summary>
    public void Start(int seed, Position giver, Zone zone)
    {
        Seed = seed;
        Zone = zone;
        Givning = Kortgiver.Giv(seed, giver);
        Auktion = new Auktion(giver);
        Seneste = null;
        linjer.Clear();

        KørIndtilMinTur();
        VisMeldinger(0);
    }

    /// <summary>Viser de første <paramref name="fra"/> meldinger med det samme og resten én ad gangen.</summary>
    private void VisMeldinger(int fra)
    {
        visning?.Cancel();
        visning = null;
        Vist = fra;

        if (ViserMeldinger)
        {
            visning = new CancellationTokenSource();
            _ = VisAsync(visning.Token);
        }
    }

    private async Task VisAsync(CancellationToken token)
    {
        try
        {
            while (Auktion is { } auktion && Vist < auktion.Poster.Count)
            {
                await Task.Delay(Meldepause, token);
                Vist++;
                Ændret?.Invoke();
            }
        }
        catch (OperationCanceledException)
        {
            // Nyt spil eller fortrudt.
        }
    }

    private void KørIndtilMinTur()
    {
        while (Auktion is { ErSluttet: false } auktion && auktion.ITur != Elev)
        {
            var forslag = Meldesystem.Foreslå(auktion, Givning![auktion.ITur], Zone);
            var hvem = auktion.ITur;

            auktion.Meld(forslag.Melding);
            linjer.Add(new Meldelinje(hvem, forslag.Melding, forslag.Forklaring, FraEleven: false));
        }
    }
}
