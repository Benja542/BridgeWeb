using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>Et helt parti: brugeren melder syd, spiller kortene og får analysen.</summary>
public sealed class Partisession
{
    public Partisession(IDoubleDummy dd, Historik historik, Brugerindstillinger? indstillinger = null)
    {
        this.historik = historik;
        Kort = new Kortspilsession(dd, indstillinger);
        Analyse = new Analysesession(dd, (dd as DdsTjeneste)?.Baggrund);
        Kort.Ændret += KortÆndret;
        Kort.Startet += Analyse.NulstilSpil;
        Meldinger.Ændret += KortÆndret;
        Analyse.Ændret += () =>
        {
            Husk();
            Ændret?.Invoke();
        };
    }

    private readonly Historik historik;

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

    /// <summary>Lægger kortene væk, så forsiden vises igen.</summary>
    public void Ryd()
    {
        Meldinger.Nulstil();
        Analyse.Nulstil();
        Kort.Afslut();
        Ændret?.Invoke();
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

    // Gemmer spillet i historikken, når analysen er færdig.
    private void Husk()
    {
        if (!ErSlut || Analyse.Dommen is not { } dom || Kort.Resultat is not null && !Analyse.SpilKlar
            || Meldinger is not { Seed: { } seed, Auktion: { } auktion, Givning: { } givning })
        {
            return;
        }

        var resultat = Kort.Resultat;
        int point = resultat is { } r ? (r.Kontrakt.Spilfører.SammeSide(Position.Syd) ? r.Point : -r.Point) : 0;
        var egne = Meldinger.Linjer.Where(l => l.FraEleven).ToList();
        var idag = DateOnly.FromDateTime(DateTime.Now);
        int mappe = Zoner.Mappenummer(seed);
        bool dagens = seed == Dagensspil.Seed(idag)
            && givning.Giver == Zoner.GiverForMappe(mappe) && Meldinger.Zone == Zoner.ForMappe(mappe);

        _ = historik.TilføjAsync(new Spilpost(
            seed,
            idag,
            Spilkontrakt.Fra(auktion)?.ToString() ?? "passet ud",
            point,
            egne.Count(l => l.Alternativ is null),
            egne.Count,
            resultat is null || Kort.Brugerkort.Count == 0 ? null : Analyse.TabteStik(Kort.Brugerkort),
            dom.TabtePoint,
            dagens));
    }

    // Det tunge regnes, så snart meldingerne er slut, så det er klar, når kortene er spillet.
    private void Analysér()
    {
        if (Meldinger is not { ViserMeldinger: false, Auktion: { ErSluttet: true } auktion, Givning: { } givning })
        {
            return;
        }

        if (!auktion.ErPassetUd)
        {
            _ = Analyse.StartComputerspil(givning, auktion, Meldinger.Zone);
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
