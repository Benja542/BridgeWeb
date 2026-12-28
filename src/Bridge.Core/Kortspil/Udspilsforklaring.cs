namespace Bridge.Core;

/// <summary>Hvem der valgte udspillet; det afgør, hvad forklaringen kan sige om afvigelser fra reglerne.</summary>
public enum Udspilsvalg
{
    /// <summary>Det bedste kort double dummy: modparten, der ser alle kort, eller det optimale spil.</summary>
    Bedste,

    /// <summary>Brugeren valgte selv kortet.</summary>
    Bruger,

    /// <summary>Computeren valgte kortet ud fra et gæt på de skjulte hænder.</summary>
    Gæt,
}

/// <summary>
/// Forklarer udspillet ud fra udspilsreglerne i <see cref="Kortspiller"/>: hvad kortet viser,
/// og om det er det kort, reglerne vælger.
/// </summary>
public static class Udspilsforklaring
{
    private static readonly string[] Tal = ["nul", "et", "to", "tre", "fire", "fem", "seks", "syv", "otte", "ni", "ti", "elleve", "tolv", "tretten"];

    /// <param name="spil">Stillingen før udspillet.</param>
    /// <param name="kort">Udspillet.</param>
    /// <param name="valg">Hvem der valgte kortet.</param>
    /// <param name="serHånden">
    /// Må forklaringen bygge på udspillerens hånd? Ellers bruger den kun det, alle ved:
    /// kortet, kontrakten og meldingerne.
    /// </param>
    public static string Forklar(Spilforløb spil, Kort kort, Udspilsvalg valg, bool serHånden)
    {
        if (spil.AktueltStik.Count > 0 || spil.Afsluttede.Count > 0)
        {
            throw new ArgumentException("Stillingen skal være før udspillet.", nameof(spil));
        }

        var udspiller = spil.ITur;
        string navn = udspiller.Navn();
        string hvem = valg == Udspilsvalg.Bruger ? "Du" : navn;
        bool makkers = Kortspiller.MakkersFarver(spil, udspiller).Contains(kort.Farve);
        string hvad = serHånden ? Holding(spil, udspiller, kort) : Betydning(spil, kort);

        string første = $"{hvem} spiller {Tekst(kort)} ud{(makkers ? " i makkers meldte farve" : "")}: {hvad}.";

        var regel = Kortspiller.Vælg(spil);

        if (regel == kort)
        {
            return $"{første} Det følger udspilsreglerne.";
        }

        string anden = valg switch
        {
            Udspilsvalg.Bruger => $"Efter reglerne ville udspillet være {Tekst(regel)}.",
            Udspilsvalg.Bedste when serHånden =>
                $"Efter reglerne ville {navn.ToLowerInvariant()} spille {Tekst(regel)} ud, men {Tekst(kort)} giver forsvaret flere stik.",
            Udspilsvalg.Bedste =>
                $"{navn} ser alle kort og har valgt et andet udspil end reglerne, fordi det giver forsvaret flere stik.",
            _ when serHånden =>
                $"Efter reglerne ville {navn.ToLowerInvariant()} spille {Tekst(regel)} ud; computeren valgte {Tekst(kort)} ud fra et gæt på de skjulte hænder.",
            _ => $"{navn} har valgt et andet udspil end reglerne ud fra et gæt på de skjulte hænder.",
        };

        return $"{første} {anden}";
    }

    /// <summary>Hvad kortet er i udspillerens farve, fx "fjerdehøjeste fra den længste farve (fem kort)".</summary>
    private static string Holding(Spilforløb spil, Position udspiller, Kort kort)
    {
        var hånd = spil.Hånd(udspiller);
        var trumf = spil.Kontrakt.Trumf;
        var farve = IFarve(hånd, kort.Farve);
        int antal = farve.Count;
        int nr = farve.IndexOf(kort);

        if (kort.Farve == trumf)
        {
            return "trumfudspil, så spilføreren kan trumfe mindre";
        }

        if (antal == 1)
        {
            return trumf is null ? "eneste kort i farven" : "single, så forsvaret måske kan trumfe, når farven kommer igen";
        }

        if (nr == 0 && Kortspiller.ErSekvens(farve))
        {
            return $"top af sekvensen {farve[0].Værdi.Tekst()}-{farve[1].Værdi.Tekst()}, som ikke giver noget væk";
        }

        if (antal == 2)
        {
            return nr == 0 ? "højt fra to kort" : "lavt fra to kort";
        }

        string plads = nr switch
        {
            0 => "øverst",
            3 => "fjerdehøjeste",
            _ when nr == antal - 1 => "lavest",
            1 => "næsthøjeste",
            2 => "tredjehøjeste",
            _ => $"{nr + 1}.-højeste",
        };

        int længst = Farver.Kulører.Where(f => f != trumf).Max(f => hånd.Count(k => k.Farve == f));

        return antal >= 4 && antal == længst
            ? $"{plads} fra den længste farve ({Tal[antal]} kort)"
            : $"{plads} fra {Tal[antal]} kort";
    }

    /// <summary>Hvad kortet normalt viser efter reglerne, uden at se udspillerens hånd.</summary>
    private static string Betydning(Spilforløb spil, Kort kort)
    {
        if (kort.Farve == spil.Kontrakt.Trumf)
        {
            return "trumfudspil, så spilføreren kan trumfe mindre";
        }

        return kort.Værdi switch
        {
            KortVærdi.Es => "et es viser normalt også kongen (E-K)",
            KortVærdi.Konge => "en konge viser normalt også damen (K-D)",
            KortVærdi.Dame => "en dame viser normalt også knægten (D-B)",
            KortVærdi.Knægt => "en knægt viser normalt også tieren (B-10)",
            >= KortVærdi.Otte => "et højt småkort viser normalt en kort farve (single eller det øverste af to kort)",
            _ => "et lavt kort viser normalt en længere farve (fjerdehøjeste fra fire eller flere kort eller lavest fra tre)",
        };
    }

    private static List<Kort> IFarve(IEnumerable<Kort> hånd, Farve farve) =>
        [.. hånd.Where(k => k.Farve == farve).OrderByDescending(k => k.Værdi)];

    private static string Tekst(Kort kort) => $"{kort.Farve.Symbol()}{kort.Værdi.Tekst()}";
}
