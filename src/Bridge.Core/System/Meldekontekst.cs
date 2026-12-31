namespace Bridge.Core;

/// <summary>
/// Alt hvad en meldebeslutning skal bruge: hånden, meldeforløbet, og hvem der
/// har sagt hvad. Samlet ét sted så reglerne kan læses uden at grave i auktionen.
/// </summary>
public sealed class Meldekontekst
{
    public Meldekontekst(Auktion auktion, Hånd hånd, Zone zone = Zone.Ingen)
    {
        Auktion = auktion;
        Hånd = hånd;
        Zone = zone;
        Mig = auktion.ITur;

        // Listerne regnes ud én gang; reglerne slår dem op mange gange.
        Mine = auktion.Fra(Mig).ToList();
        Makkers = auktion.Fra(Makker).ToList();
        Modpartens = auktion.Poster.Where(p => !p.Position.SammeSide(Mig)).ToList();

        MitFørsteBud = FørsteBud(Mine);
        MitSidsteBud = SidsteBud(Mine);
        MakkersFørsteBud = FørsteBud(Makkers);
        MakkersSidsteBud = SidsteBud(Makkers);
        ModpartensSidsteBud = Modpartens
            .Where(p => p.Melding.ErBud)
            .Select(p => (Melding?)p.Melding)
            .LastOrDefault();

        AntalMineBud = Mine.Count(m => m.ErBud);
        AntalMakkersBud = Makkers.Count(m => m.ErBud);

        Fase = BeregnFase();
    }

    public Auktion Auktion { get; }

    public Hånd Hånd { get; }

    public Position Mig { get; }

    public Position Makker => Mig.Makker();

    public Zone Zone { get; }

    public bool ViErIZonen => Zone.ErIZonen(Mig);

    public bool DeErIZonen => Zone.ErIZonen(Mig.Næste());

    public int Point => Hånd.Honnørpoint;

    /// <summary>Hvor i meldeforløbet vi er. Beregnes ét sted, så reglerne kan vælges med en switch.</summary>
    public Meldefase Fase { get; }

    public IReadOnlyList<Melding> Mine { get; }

    public IReadOnlyList<Melding> Makkers { get; }

    public IReadOnlyList<Meldingspost> Modpartens { get; }

    public int AntalMineBud { get; }

    public int AntalMakkersBud { get; }

    public bool JegHarBudt => AntalMineBud > 0;

    public bool MakkerHarBudt => AntalMakkersBud > 0;

    public Melding? MitFørsteBud { get; }

    public Melding? MitSidsteBud { get; }

    public Melding? MakkersFørsteBud { get; }

    public Melding? MakkersSidsteBud { get; }

    /// <summary>Makkers seneste melding overhovedet — også pas eller kontra.</summary>
    public Melding? MakkersSeneste => Makkers.Count > 0 ? Makkers[^1] : null;

    public Melding? ModpartensSidsteBud { get; }

    /// <summary>Vores sides meldinger uden pas, hvis modparten kun har passet; ellers null.</summary>
    public IReadOnlyList<Melding>? Uforstyrret =>
        Modpartens.Any(p => !p.Melding.ErPas)
            ? null
            : [.. Auktion.Poster.Where(p => p.Position.SammeSide(Mig) && !p.Melding.ErPas).Select(p => p.Melding)];

    /// <summary>Har modparten blandet sig med et bud?</summary>
    public bool ModpartHarBudt => Modpartens.Any(p => p.Melding.ErBud);

    /// <summary>Højeste bud på bordet lige nu.</summary>
    public Melding? HøjesteBud => Auktion.SidsteBud?.Melding;

    public Position? Åbner => Auktion.Åbner;

    public bool ViÅbnede => Åbner is { } å && å.SammeSide(Mig);

    public bool JegÅbnede => Åbner == Mig;

    public bool MakkerÅbnede => Åbner == Makker;

    /// <summary>Ingen har budt endnu — så er det en åbningsbeslutning.</summary>
    public bool IngenHarÅbnet => Auktion.SidsteBud is null;

    public int Længde(Farve farve) => Hånd.Længde(farve);

    /// <summary>Er buddet lovligt at afgive nu?</summary>
    public bool ErLovlig(Melding melding) => Auktion.ErLovlig(melding);

    /// <summary>
    /// Laveste lovlige trin i en farve. Null hvis farven er meldt væk over 7-trinnet.
    /// </summary>
    public Melding? BilligsteBud(Farve farve)
    {
        for (int trin = 1; trin <= 7; trin++)
        {
            var bud = Melding.Bud(trin, farve);
            if (ErLovlig(bud))
            {
                return bud;
            }
        }

        return null;
    }

    /// <summary>Kan farven meldes på netop det trin?</summary>
    public bool KanMelde(int trin, Farve farve) =>
        trin is >= 1 and <= 7 && ErLovlig(Melding.Bud(trin, farve));

    /// <summary>Et forslag, hvis buddet er lovligt — ellers null.</summary>
    public Meldingsforslag? Forslag(Melding melding, string forklaring) =>
        ErLovlig(melding) ? new Meldingsforslag(melding, forklaring) : null;

    public Meldingsforslag? Forslag(int trin, Farve farve, string forklaring) =>
        trin is >= 1 and <= 7 ? Forslag(Melding.Bud(trin, farve), forklaring) : null;

    public Meldingsforslag Pas(string forklaring) => new(Melding.Pas, forklaring);

    /// <summary>
    /// 3UT frem for en udgang i en minor: ni stik i utrumf er lettere end elleve
    /// i farven, når der er hold i alle farver. <paramref name="fit"/> er den
    /// fundne farve; null betyder at der ikke er fundet nogen, og så er 3UT det
    /// eneste sted at lande. Null hvis farven er en major eller holdet mangler.
    /// </summary>
    public Meldingsforslag? TreUtFremForMinor(Farve? fit, string grundlag)
    {
        if (fit is { } farve && !farve.ErMinor())
        {
            return null;
        }

        if (!Hånd.HarHoldOveralt)
        {
            return null;
        }

        string hvorfor = fit is { } minor
            ? $"3UT er en billigere udgang end fem i {minor.Navn()}"
            : "3UT er udgangen";

        return Forslag(3, Farve.UT, $"{grundlag} og hold i alle farver. {hvorfor}.");
    }

    /// <summary>Hvilket sæde jeg sidder i på denne auktion: 1 = giveren, 4 = giverens højre side.</summary>
    public int Sæde => Auktion.Poster.Count % 4 + 1;

    /// <summary>Posten <paramref name="fraSlut"/> pladser fra enden af auktionen (1 = seneste). Null hvis den ikke findes.</summary>
    public Meldingspost? Post(int fraSlut) =>
        fraSlut >= 1 && fraSlut <= Auktion.Poster.Count ? Auktion.Poster[^fraSlut] : null;

    /// <summary>Makker åbnede på 1-trinnet i farve, og modparten meldte en farve ind lige efter.</summary>
    private bool ErIndmeldingOverMakkersÅbning() =>
        Post(1) is { } indmelding && Post(2) is { } åbning && åbning.Position == Makker
        && Konkurrence.ErIndmeldingEfterMinÅbning(indmelding, åbning, this);

    /// <summary>
    /// Makker åbnede, modparten meldte ind, jeg passede, og makker har genåbnet med
    /// kontra efter pas fra modparten.
    /// </summary>
    private bool ErGenåbningskontraFraMakker() =>
        Post(1) is { Melding.Type: Meldingstype.Pas }
        && Post(2) is { Melding.Type: Meldingstype.Kontra } dobling && dobling.Position == Makker
        && Post(3) is { Melding.Type: Meldingstype.Pas }
        && Post(4) is { Melding.Type: Meldingstype.Pas } mitPas && mitPas.Position == Mig
        && Post(5) is { Melding.Trin: <= 2 }
        && Konkurrence.ErIndmeldingEfterMinÅbning(Post(5), Post(6), this);

    /// <summary>Har jeg passet efter makkers åbning (ikke blot før den)?</summary>
    private bool HarPassetEfterMakkersÅbning()
    {
        var poster = Auktion.Poster;
        int åbning = poster.ToList().FindIndex(p => p.Melding.ErBud);

        return åbning >= 0
            && poster.Skip(åbning + 1).Any(p => p.Position == Mig && p.Melding.Type == Meldingstype.Pas);
    }

    private static Melding? FørsteBud(IReadOnlyList<Melding> meldinger) =>
        meldinger.Where(m => m.ErBud).Select(m => (Melding?)m).FirstOrDefault();

    private static Melding? SidsteBud(IReadOnlyList<Melding> meldinger) =>
        meldinger.Where(m => m.ErBud).Select(m => (Melding?)m).LastOrDefault();

    private Meldefase BeregnFase()
    {
        if (IngenHarÅbnet)
        {
            return Meldefase.Åbning;
        }

        // Slemzonen går forud for alt andet: et esspørgsmål skal besvares, og et
        // svar skal følges op.
        if (Slem.ErEsspørgsmål(this))
        {
            return Meldefase.SvarPåEsspørgsmål;
        }

        if (MitSidsteBud == Slem.Esspørgsmål && MakkersSidsteBud is { Trin: 5 })
        {
            return Meldefase.EfterEsssvar;
        }

        if (!ViÅbnede)
        {
            // Makker har doblet modpartens åbning og beder mig vælge farve.
            if (MakkersSeneste == Melding.Kontra && !JegHarBudt)
            {
                return Meldefase.SvarPåDobling;
            }

            // Modparten åbnede. Har ingen af os sagt noget endnu, er det en
            // indmeldingsbeslutning.
            return !JegHarBudt && !MakkerHarBudt ? Meldefase.Indmelding : Meldefase.Senere;
        }

        if (MakkerÅbnede && !JegHarBudt)
        {
            // Har jeg doblet negativt, er det aldrig et nyt første svar, heller ikke
            // når makker har passet over modpartens næste melding.
            if (Mine.Contains(Melding.Kontra))
            {
                return Meldefase.EfterEgenNegativDobling;
            }

            if (ErGenåbningskontraFraMakker())
            {
                return Meldefase.SvarPåGenåbning;
            }

            if (ErIndmeldingOverMakkersÅbning())
            {
                return Meldefase.SvarEfterIndmelding;
            }

            // Jeg passede i første runde efter makkers åbning (højst ca. 5 point
            // eller en fældepas) og er i tur igen: det er ikke et nyt første svar.
            if (HarPassetEfterMakkersÅbning())
            {
                return Meldefase.Senere;
            }

            return Meldefase.Svar;
        }

        if (JegÅbnede && AntalMineBud == 1)
        {
            if (Konkurrence.ErIndmeldingEfterMinÅbning(Post(3), Post(4), this))
            {
                if (Post(2) is { Melding.Type: Meldingstype.Kontra } dobling && dobling.Position == Makker)
                {
                    return Meldefase.EfterNegativDobling;
                }

                if (Post(2) is { Melding.ErBud: true } cue && cue.Position == Makker
                    && Post(3) is { } indmelding && cue.Melding.Farve == indmelding.Melding.Farve)
                {
                    return Meldefase.EfterCuebid;
                }

                // Genåbning kun, når indmeldingen er på højst 2-trinnet.
                if (Post(3) is { Melding.Trin: <= 2 } && Post(1) is { Melding.Type: Meldingstype.Pas }
                    && Post(2) is { Melding.Type: Meldingstype.Pas } makkersPas && makkersPas.Position == Makker)
                {
                    return Meldefase.Genåbning;
                }
            }

            if (MakkerHarBudt)
            {
                return Meldefase.Genmelding;
            }
        }

        // Makker åbnede, jeg svarede, og makker har genmeldt: nu skal kontrakten
        // placeres.
        if (MakkerÅbnede && AntalMineBud == 1 && AntalMakkersBud >= 2)
        {
            return Meldefase.Svarersgenmelding;
        }

        return Meldefase.Senere;
    }
}
