namespace Bridge.Core;

/// <summary>
/// Åbnerens genmelding efter negativ dobling og cuebid, genåbning når auktionen
/// ellers slutter lavt, og svarerens svar på genåbningskontraen.
/// </summary>
public static class ÅbnerEfterIndmelding
{
    // ---- Efter negativ dobling -------------------------------------------

    public static Meldingsforslag EfterNegativDobling(Meldekontekst k)
    {
        if (k.MitFørsteBud is not { } åbning || k.Post(3) is not { } indmeldingspost)
        {
            return k.Pas("Auktionen er ikke som efter en negativ dobling.");
        }

        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var min = åbning.Farve;
        var deres = indmeldingspost.Melding;
        var umeldte = Konkurrence.UmeldteMajorer(min, deres.Farve);

        // 1. Den umeldte major med fire kort; spring med 16+.
        foreach (var major in umeldte.Where(f => h.Længde(f) >= 4).OrderByDescending(h.Længde))
        {
            if (k.BilligsteBud(major) is { } billigst)
            {
                if (Grænser.NegativDoblingSpring.Rummer(hp) && billigst.Trin < 3
                    && k.Forslag(billigst.Trin + 1, major,
                        $"{hp} point og {h.Længde(major)} {major.Navn()}. Makkers negative dobling viser den; spring viser {Grænser.NegativDoblingSpring}.") is { } spring)
                {
                    return spring;
                }

                if (k.Forslag(billigst,
                    $"{h.Længde(major)} {major.Navn()}, som makkers negative dobling viser fire i. Meld den billigst.") is { } fit)
                {
                    return fit;
                }
            }
        }

        // 2. Utrumf med hold i deres farve; med 18+ meldes udgangen direkte.
        if (h.ErJævn && h.HarHold(deres.Farve) && hp >= Grænser.GenmeldingToUt.Min && k.Forslag(3, Farve.UT,
            $"{hp} point, jævn hånd og hold i {deres.Farve.Navn()}. 3UT over for makkers negative dobling.") is { } stor)
        {
            return stor;
        }

        if (h.HarHold(deres.Farve) && k.BilligsteBud(Farve.UT) is { Trin: <= 2 } ut
            && k.Forslag(ut,
                $"{hp} point og hold i {deres.Farve.Navn()}. Utrumf er billigste beskrivelse efter den negative dobling.") is { } utForslag)
        {
            return utForslag;
        }

        // 3. Egen sekskortfarve.
        if (h.Længde(min) >= 6 && k.BilligsteBud(min) is { Trin: <= 3 } egen
            && k.Forslag(egen, $"{h.Længde(min)} {min.Navn()} og ingen major at vise. Genmeld farven.") is { } sekskort)
        {
            return sekskort;
        }

        // 4. Billigste firkortsfarve (ikke deres).
        var firkortsbud = Farver.Kulører
            .Where(f => f != deres.Farve && h.Længde(f) >= 4)
            .Select(f => k.BilligsteBud(f))
            .OfType<Melding>()
            .Where(b => b.Trin <= 3)
            .OrderBy(b => b.Rang)
            .ToList();

        if (firkortsbud.Count > 0
            && k.Forslag(firkortsbud[0],
                $"{h.Længde(firkortsbud[0].Farve)} {firkortsbud[0].Farve.Navn()}. Billigste firkortsfarve efter den negative dobling.") is { } firkortsforslag)
        {
            return firkortsforslag;
        }

        // 5. Ellers egen farve igen, så doblingen ikke efterlades uden svar.
        if (k.BilligsteBud(min) is { Trin: <= 3 } igen
            && k.Forslag(igen, $"Ingen anden beskrivelse. Meld {min.Navn()} igen efter den negative dobling.") is { } gentag)
        {
            return gentag;
        }

        return k.Pas($"{hp} point, og der er ikke plads til at svare på den negative dobling.");
    }

    // ---- Efter cuebid ----------------------------------------------------

    public static Meldingsforslag EfterCuebid(Meldekontekst k)
    {
        if (k.MitFørsteBud is not { } åbning)
        {
            return k.Pas("Auktionen er ikke som efter et cuebid.");
        }

        var h = k.Hånd;
        var min = åbning.Farve;
        int samlet = h.Honnørpoint + h.Fordelingspoint;

        if (samlet >= Grænser.TagInvitation
            && k.Forslag(min.Udgangstrin(), min,
                $"{samlet} point med fordeling over for makkers cuebid ({Grænser.IndmeldingCuebid}). Ekstra styrke: meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (k.BilligsteBud(min) is { } billigst && billigst.Trin <= min.Udgangstrin()
            && k.Forslag(billigst,
                $"{samlet} point med fordeling. Minimum over for makkers cuebid: billigste udgave af {min.Navn()}.") is { } minimum)
        {
            return minimum;
        }

        return k.Pas($"{samlet} point, og der er ikke plads til at svare på cuebiddet.");
    }

    // ---- Genåbning ---------------------------------------------------------

    public static Meldingsforslag Genåbning(Meldekontekst k)
    {
        if (k.MitFørsteBud is not { } åbning || k.Post(3) is not { } indmeldingspost)
        {
            return k.Pas("Der er ikke noget at genåbne.");
        }

        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var min = åbning.Farve;
        var deres = indmeldingspost.Melding.Farve;

        if (Grænser.GenåbningKontra.Rummer(hp) && h.Længde(deres) <= Grænser.GenåbningKortIDeres
            && k.Forslag(Melding.Kontra,
                $"{hp} point og højst {Grænser.GenåbningKortIDeres} {deres.Navn()}. Auktionen ender lavt; dobling genåbner for makker.") is { } kontra)
        {
            return kontra;
        }

        if (h.Længde(min) >= 6 && k.BilligsteBud(min) is { Trin: <= 3 } egen
            && k.Forslag(egen, $"{h.Længde(min)} {min.Navn()}. Genåbn med egen sekskortfarve.") is { } sekskort)
        {
            return sekskort;
        }

        if (Grænser.GenåbningUt.Rummer(hp) && h.ErJævn && h.HarHold(deres)
            && k.BilligsteBud(Farve.UT) is { Trin: <= 3 } ut
            && k.Forslag(ut, $"{hp} point, jævn hånd og hold i {deres.Navn()}. Genåbn i utrumf.") is { } utForslag)
        {
            return utForslag;
        }

        return k.Pas($"{hp} point. Intet at genåbne med — lad det stå.");
    }

    // ---- Svar på genåbningskontra -----------------------------------------

    public static Meldingsforslag SvarPåGenåbning(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (k.Post(5) is { } indmeldingspost)
        {
            var deres = indmeldingspost.Melding.Farve;

            if (h.Længde(deres) >= Grænser.GenåbningStrafLængde && Grænser.GenåbningStraf.Rummer(hp))
            {
                return k.Pas(
                    $"{hp} point og {h.Længde(deres)} {deres.Navn()}. Makkers genåbningsdobling passes til straf.");
            }
        }

        return SvarPåDobling.Vælg(k);
    }
}
