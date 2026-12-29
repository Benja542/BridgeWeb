using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>Et helt parti: brugeren melder syd, spiller kortene og får analysen.</summary>
public sealed class Partisession
{
    public Partisession(IDoubleDummy dd, Brugerindstillinger? indstillinger = null)
    {
        Kort = new Kortspilsession(dd, indstillinger);
        Analyse = new Analysesession(dd);
        Kort.Ændret += KortÆndret;
        Kort.Startet += Analyse.NulstilSpil;
        Meldinger.Ændret += KortÆndret;
        Analyse.Ændret += () => Ændret?.Invoke();
    }

    public event Action? Ændret;

    public Øvesession Meldinger { get; } = new();

    public Kortspilsession Kort { get; }

    public Analysesession Analyse { get; }

    /// <summary>Passet ud, og alle meldingerne er vist.</summary>
    public bool PassetUd => Meldinger is { ViserMeldinger: false, Auktion: { ErSluttet: true, ErPassetUd: true } };

    /// <summary>Spillet er færdigt: alle kort spillet, eller passet ud.</summary>
    public bool ErSlut => PassetUd || Kort.Resultat is not null;

    public void Giv(int seed, Position giver, Zone zone)
    {
        Analyse.Nulstil();
        Kort.Afslut();
        Meldinger.Start(seed, giver, zone);
        Analysér();
    }

    public void Meld(Melding melding)
    {
        Meldinger.Meld(melding);
        Analysér();
        Ændret?.Invoke();
    }

    public void Fortryd()
    {
        Analyse.Nulstil();
        Meldinger.Fortryd();
        Ændret?.Invoke();
    }

    public void SpilKortene() =>
        Kort.Start(Meldinger.Givning!, Meldinger.Auktion!, Meldinger.Zone);

    /// <summary>Spil om fra begyndelsen af stik 1-13; de tidligere kort bliver liggende.</summary>
    public void SpilOmFra(int stik)
    {
        Analyse.NulstilSpil();
        Kort.Start(
            Meldinger.Givning!,
            Meldinger.Auktion!,
            Meldinger.Zone,
            Kort.Spillede.Take((stik - 1) * 4).ToList(),
            Kort.Brugerkort.ToList());
    }

    public void AnalysérKontraktIgen() => _ = Analyse.AnalysérKontraktAsync(
        Meldinger.Givning!, Meldinger.Auktion!, Meldinger.Zone, Meldinger.Seed!.Value);

    public void AnalysérSpilIgen()
    {
        if (Meldinger is { Givning: { } givning, Auktion: { } auktion })
        {
            _ = Analyse.AnalysérSpilAsync(givning, auktion, Kort.Spillede, Meldinger.Zone, Kort.Brugerkort);
        }
    }

    private void KortÆndret()
    {
        Analysér();
        Ændret?.Invoke();
    }

    // Starter analysen når partiet netop er slut.
    private void Analysér()
    {
        if (!ErSlut)
        {
            return;
        }

        if (Kort.Resultat is not null && !Analyse.SpilStartet)
        {
            _ = Analyse.AnalysérSpilAsync(Meldinger.Givning!, Meldinger.Auktion!, Kort.Spillede, Meldinger.Zone, Kort.Brugerkort);
        }

        if (!Analyse.KontraktStartet)
        {
            AnalysérKontraktIgen();
        }
    }
}
