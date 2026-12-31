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
            return $"{første} Efter reglerne.";
        }

        // Uden at se hånden kan reglernes valg ikke begrundes.
        if (!serHånden)
        {
            return valg == Udspilsvalg.Bedste
                ? $"{første} {navn} ser alle kort og afviger fra reglerne, fordi det giver flere stik."
                : $"{første} {navn} afviger fra reglerne efter et gæt på de skjulte hænder.";
        }

        return $"{første} Reglen siger {Tekst(regel)}: {Begrundelse(spil, udspiller, regel, kort)}";
    }

    /// <summary>Hvorfor reglernes kort er bedre end det udspillede.</summary>
    private static string Begrundelse(Spilforløb spil, Position udspiller, Kort regel, Kort kort)
    {
        var farve = IFarve(spil.Hånd(udspiller), regel.Farve);
        var udspilsregel = Kortspiller.Udspilskort(farve, spil.Kontrakt.Trumf is null).Regel;

        if (regel.Farve != kort.Farve)
        {
            return Kortspiller.MakkersFarver(spil, udspiller).Contains(regel.Farve) ? "i makkers farve sidder styrken sandsynligvis."
                : regel.Farve == spil.Kontrakt.Trumf ? "der er kun trumf at spille ud."
                : udspilsregel == Udspilsregel.Sekvens ? "en sekvens rejser stik uden risiko."
                : "den lange farve kan give længdestik.";
        }

        return udspilsregel switch
        {
            Udspilsregel.Sekvens => "toppen af en sekvens viser honnøren under og forærer intet væk.",
            Udspilsregel.IndreSekvens => "toppen af den indre sekvens viser kortet under og gemmer den høje honnør.",
            Udspilsregel.Dobbeltton => "højest fra to viser en kort farve.",
            Udspilsregel.Es => "spil aldrig fra under et es mod en trumfkontrakt.",
            Udspilsregel.Invitation => "et lille kort lover makker en honnør i farven.",
            _ => "toppen af ingenting fortæller makker, at du ingen honnør har.",
        };
    }

    /// <summary>
    /// Noten om det, man kun kan se bagefter: et udspil, der med alle kort synlige giver flere
    /// stik end reglernes. Null når reglernes udspil er lige så godt.
    /// </summary>
    /// <param name="spil">Stillingen før udspillet.</param>
    /// <param name="værdier">Double dummy-værdien af hvert udspil.</param>
    public static string? Note(Spilforløb spil, IReadOnlyList<Kortstik> værdier)
    {
        var regel = Kortspiller.Vælg(spil);
        var bedst = værdier.MaxBy(v => v.Stik);
        int mere = bedst.Stik - værdier.First(v => v.Kort == regel).Stik;

        return mere > 0
            ? $"Note: med åbne kort giver {Tekst(bedst.Kort)} {(mere == 1 ? "et" : Tal[mere])} stik mere end {Tekst(regel)}" +
                $"{Makkershjælp(spil, spil.ITur, bedst.Kort.Farve)}."
            : null;
    }

    /// <summary>Makkers honnører i den udspillede farve og dem i blind, som de sidder efter.</summary>
    private static string Makkershjælp(Spilforløb spil, Position udspiller, Farve farve)
    {
        var makkers = Honnører(spil.Hånd(udspiller.Makker()), farve);

        if (makkers.Count == 0 || makkers[0].Værdi < KortVærdi.Knægt)
        {
            return "";
        }

        var blinds = Honnører(spil.Hånd(spil.Kontrakt.Blind), farve);
        string efter = blinds.Count > 0 ? $" bag blinds {Holdingtekst(blinds)}" : "";

        return $": makker har {Holdingtekst(makkers)}{efter}";

        static List<Kort> Honnører(IEnumerable<Kort> hånd, Farve farve) =>
            [.. IFarve(hånd, farve).Where(k => k.Værdi >= KortVærdi.Ti)];

        static string Holdingtekst(List<Kort> kort) =>
            $"{kort[0].Farve.Symbol()}{string.Join("-", kort.Select(k => k.Værdi.Tekst()))}";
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
            return "trumfudspil, så spilføreren får færre at trumfe med";
        }

        if (antal == 1)
        {
            return trumf is null ? "eneste kort i farven" : "single i håb om at trumfe næste gang";
        }

        var (regelkort, regel) = Kortspiller.Udspilskort(farve, trumf is null);

        if (kort == regelkort)
        {
            return regel switch
            {
                Udspilsregel.Sekvens => $"top af sekvensen {farve[0].Værdi.Tekst()}-{farve[1].Værdi.Tekst()}",
                Udspilsregel.IndreSekvens => $"top af den indre sekvens {farve[1].Værdi.Tekst()}-{farve[2].Værdi.Tekst()}",
                Udspilsregel.Dobbeltton => "højt fra to kort",
                Udspilsregel.Es => "esset, så der ikke spilles fra under det",
                Udspilsregel.Invitation => $"lille kort fra en honnør ({Tal[antal]} kort)",
                _ => $"toppen af ingenting ({Tal[antal]} kort)",
            };
        }

        if (antal == 2)
        {
            return nr == 0 ? "højt fra to kort" : "lavt fra to kort";
        }

        string plads = nr switch
        {
            0 => "øverst",
            _ when nr == antal - 1 => "lavest",
            1 => "næsthøjeste",
            2 => "tredjehøjeste",
            3 => "fjerdehøjeste",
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
            return "trumfudspil, så spilføreren får færre at trumfe med";
        }

        return kort.Værdi switch
        {
            KortVærdi.Es => "et es lover normalt kongen",
            KortVærdi.Konge => "en konge lover normalt damen",
            KortVærdi.Dame => "en dame lover normalt knægten",
            KortVærdi.Knægt => "en knægt lover normalt tieren",
            KortVærdi.Ti => "en tier lover normalt nieren",
            >= KortVærdi.Syv => "et højt småkort viser ingen honnør eller en kort farve",
            _ => "et lavt kort lover en honnør i farven",
        };
    }

    private static List<Kort> IFarve(IEnumerable<Kort> hånd, Farve farve) =>
        [.. hånd.Where(k => k.Farve == farve).OrderByDescending(k => k.Værdi)];

    private static string Tekst(Kort kort) => $"{kort.Farve.Symbol()}{kort.Værdi.Tekst()}";
}
