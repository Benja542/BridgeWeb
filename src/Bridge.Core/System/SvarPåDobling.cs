namespace Bridge.Core;

/// <summary>
/// Svar på makkers oplysningsdobling. Doblingen beder om en farve, så pas er
/// kun en mulighed hvis der intet er at melde — og styrken vises med hvor højt
/// der springes.
/// </summary>
public static class SvarPåDobling
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        int medFordeling = hp + h.Fordelingspoint;
        var deres = DoblesBud(k).Farve;

        // Makker har strafdoblet modpartens UT: lad doblingen stå. Kun en svag
        // hånd med en lang farve flygter.
        if (deres == Farve.UT)
        {
            return EfterStrafdobling(k, hp);
        }

        // Utrumf kræver hold i modpartens farve.
        if (h.HarHold(deres))
        {
            if (Grænser.SvarUdgang.Rummer(hp) && k.Forslag(3, Farve.UT,
                $"{hp} point og godt hold i {deres.Navn()}. 3ut er udgangen.") is { } treUt)
            {
                return treUt;
            }

            if (Grænser.SvarInviterende.Rummer(hp) && k.Forslag(2, Farve.UT,
                $"{hp} point og godt hold i {deres.Navn()}. 2ut inviterer.") is { } toUt)
            {
                return toUt;
            }

            if (Grænser.SvarSvag.Rummer(hp) && k.Forslag(1, Farve.UT,
                $"{hp} point og hold i {deres.Navn()}.") is { } etUt)
            {
                return etUt;
            }
        }

        // Spring til udgang i major med femfarve og udgangsstyrke.
        if (Grænser.SvarUdgang.Rummer(medFordeling) && h.LangMajorHøjestFørst(5) is { } udgangsmajor
            && k.Forslag(4, udgangsmajor,
                $"{medFordeling} point med fordeling og {h.Længde(udgangsmajor)} {udgangsmajor.Navn()}. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        var farve = Svarfarve(h, deres);
        var billigst = k.BilligsteBud(farve);

        if (billigst is not { } bud)
        {
            return k.Pas($"{hp} point, men der er ikke plads til at svare på doblingen.");
        }

        // Dobbeltspring med femfarve og 9-12.
        if (Grænser.DoblingSpring.Rummer(medFordeling) && h.Længde(farve) >= 5
            && k.Forslag(bud.Trin + 2, farve,
                $"{medFordeling} point og {h.Længde(farve)} {farve.Navn()}. Et dobbeltspring viser farven og styrken.") is { } dobbeltspring)
        {
            return dobbeltspring;
        }

        // Enkeltspring med 9-11.
        if (Grænser.DoblingSpring.Rummer(medFordeling)
            && k.Forslag(bud.Trin + 1, farve,
                $"{medFordeling} point og {h.Længde(farve)} {farve.Navn()}. Et spring viser 9-11.") is { } spring)
        {
            return spring;
        }

        return k.Forslag(bud,
                $"{hp} point og {h.Længde(farve)} {farve.Navn()}. Makkers dobling beder om en farve — meld den billigst.")
            ?? k.Pas($"{hp} point og intet at melde.");
    }

    /// <summary>Buddet makker doblede: det sidste bud før makkers kontra.</summary>
    private static Melding DoblesBud(Meldekontekst k)
    {
        var poster = k.Auktion.Poster;
        int dobling = poster.ToList().FindLastIndex(p => p.Position == k.Makker && p.Melding.Type == Meldingstype.Kontra);

        return poster.Take(dobling).Last(p => p.Melding.ErBud).Melding;
    }

    /// <summary>
    /// Makker har strafdoblet UT. Pas er normalt; med 0-4 point og en femfarve
    /// flygtes der til den billigste udgave af den længste farve.
    /// </summary>
    private static Meldingsforslag EfterStrafdobling(Meldekontekst k, int hp)
    {
        var h = k.Hånd;
        var lang = h.LængsteFarve;

        if (Grænser.DoblingFlugt.Rummer(hp) && h.Længde(lang) >= 5 && k.BilligsteBud(lang) is { Trin: <= 3 } flugt
            && k.Forslag(flugt,
                $"Kun {hp} point og {h.Længde(lang)} {lang.Navn()}. Makkers dobling er straf, men her er {flugt} bedre end at lade UT stå doblet.") is { } flugtbud)
        {
            return flugtbud;
        }

        return k.Pas($"{hp} point. Makkers dobling af UT er straf — lad den stå.");
    }

    /// <summary>
    /// Den farve doblingen beder om: den længste umeldte, og ved lige længde en
    /// major frem for en minor.
    /// </summary>
    private static Farve Svarfarve(Hånd hånd, Farve deres) => Farver.Kulører
        .Where(f => f != deres)
        .OrderByDescending(hånd.Længde)
        .ThenByDescending(f => f.ErMajor())
        .ThenByDescending(f => f)
        .First();
}
