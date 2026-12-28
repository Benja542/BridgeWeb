namespace Bridge.Core;

/// <summary>
/// Svar på makkers åbning på 1-trinnet i farve, når modparten har meldt en farve
/// ind på højst 2-trinnet: cuebid, spærrende spring, hævning, ny farve, negativ
/// dobling og utrumf med hold. Rækkefølgen er prioriteten.
/// </summary>
public static class SvarEfterIndmelding
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        if (k.MakkersFørsteBud is not { } åbning || k.ModpartensSidsteBud is not { } deres)
        {
            return k.Pas("Makker har ikke åbnet, eller modparten har ikke meldt ind.");
        }

        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var min = åbning.Farve;
        var deresFarve = deres.Farve;
        int støtte = h.Længde(min);
        bool harStøtte = støtte >= Konkurrence.MindsteStøtte(min);

        // 1. Cuebid i deres farve: limit eller mere med støtte.
        if (Grænser.IndmeldingCuebid.Rummer(hp) && harStøtte
            && k.BilligsteBud(deresFarve) is { Trin: <= 3 } cue
            && k.Forslag(cue,
                $"{hp} point og {støtte} {min.Navn()}. Et bud i modpartens farve viser {Grænser.IndmeldingCuebid} og støtte (limit eller mere).") is { } cuebid)
        {
            return cuebid;
        }

        // 2. Spærrende spring i støtte: masser af trumf og få point. Springet er ét
        // trin over den billigste hævning.
        if (støtte >= 4 && Grænser.IndmeldingSpringHævning.Rummer(hp)
            && (hp < Grænser.IndmeldingHævning.Min || støtte > Konkurrence.MindsteStøtte(min))
            && k.BilligsteBud(min) is { Trin: <= 3 } under
            && k.Forslag(under.Trin + 1, min,
                $"{støtte} {min.Navn()} og kun {hp} point. Et spring i makkers farve er spærrende ({Grænser.IndmeldingSpringHævning}).") is { } spring)
        {
            return spring;
        }

        // 3. Simpel hævning.
        if (Grænser.IndmeldingHævning.Rummer(hp) && harStøtte
            && k.BilligsteBud(min) is { Trin: <= 3 } hævning
            && k.Forslag(hævning,
                $"{støtte} {min.Navn()} og {hp} point. Simpel hævning viser {Grænser.IndmeldingHævning} med støtte.") is { } hæv)
        {
            return hæv;
        }

        var umeldte = Konkurrence.UmeldteMajorer(min, deresFarve);

        // 4. Ny major på 1-trinnet med fem kort. Med fire er negativ dobling vejen
        // (trin 6); kun hvis dobling ikke kan bruges, meldes en firkortsmajor (trin 7).
        if (Grænser.IndmeldingNyFarveEtTrin.Rummer(hp))
        {
            if (umeldte.Where(f => h.Længde(f) >= 5).OrderByDescending(h.Længde).ThenByDescending(f => f)
                    .Select(f => (Farve?)f).FirstOrDefault() is { } major
                && k.BilligsteBud(major) is { Trin: 1 } bud
                && k.Forslag(bud,
                    $"{hp} point og {h.Længde(major)} {major.Navn()}. Ny farve på 1-trinnet viser {Grænser.IndmeldingNyFarveEtTrin} og er krav en runde.") is { } nyMajor)
            {
                return nyMajor;
            }
        }

        // 5. Ny farve på 2-trinnet: femfarve og 10+.
        if (Grænser.IndmeldingNyFarveToTrin.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5))
            {
                if (farve != min && farve != deresFarve && k.BilligsteBud(farve) is { Trin: 2 } toTrin
                    && k.Forslag(toTrin,
                        $"{hp} point og {h.Længde(farve)} {farve.Navn()}. Ny farve på 2-trinnet viser {Grænser.IndmeldingNyFarveToTrin} og mindst fem kort.") is { } nyFarve)
                {
                    return nyFarve;
                }
            }
        }

        // 6. Negativ dobling.
        if (NegativDobling(k, min, deres, hp, umeldte) is { } dobling)
        {
            return dobling;
        }

        // 7. To umeldte majorer og fire i den ene, men for svagt til dobling.
        if (Grænser.IndmeldingNyFarveEtTrin.Rummer(hp) && umeldte.Count == 2)
        {
            foreach (var major in umeldte.Where(f => h.Længde(f) >= 4).OrderByDescending(h.Længde))
            {
                if (k.BilligsteBud(major) is { Trin: 1 } bud
                    && k.Forslag(bud, $"{hp} point og {h.Længde(major)} {major.Navn()}. Ny farve på 1-trinnet er krav en runde.") is { } nyMajor)
                {
                    return nyMajor;
                }
            }
        }

        // 8. Utrumf med hold i deres farve.
        if (h.HarHold(deresFarve))
        {
            if (Grænser.IndmeldingTreUt.Rummer(hp) && k.Forslag(3, Farve.UT,
                $"{hp} point og hold i {deresFarve.Navn()}. 3UT viser {Grænser.IndmeldingTreUt}.") is { } treUt)
            {
                return treUt;
            }

            if (Grænser.IndmeldingToUt.Rummer(hp) && k.Forslag(2, Farve.UT,
                $"{hp} point og hold i {deresFarve.Navn()}. 2UT viser {Grænser.IndmeldingToUt}.") is { } toUt)
            {
                return toUt;
            }

            if (Grænser.IndmeldingEtUt.Rummer(hp) && k.Forslag(1, Farve.UT,
                $"{hp} point og hold i {deresFarve.Navn()}. 1UT viser {Grænser.IndmeldingEtUt}.") is { } etUt)
            {
                return etUt;
            }
        }

        // 9. Opsamling: med udgangsstyrke og ingen anden passende melding er negativ
        // dobling bedre end pas. Den viser styrke, og næste melding afklarer.
        if (Grænser.NegativDoblingOpsamling.Rummer(hp) && deres.Trin <= 2
            && k.Forslag(Melding.Kontra,
                $"{hp} point uden fit, egen farve eller hold. Negativ dobling som opsamling viser {Grænser.NegativDoblingOpsamling}; næste melding afklarer.") is { } opsamling)
        {
            return opsamling;
        }

        return k.Pas($"{hp} point, og hånden passer ikke til nogen melding over modpartens {deres.Tekst}.");
    }

    /// <summary>
    /// Jeg har doblet negativt med udgangsstyrke: der må ikke passes under udgang.
    /// Fit i major giver 4 i major (tre kort er nok til makkers femkortsfarve), ellers
    /// 3UT med hold, ellers cuebid eller egen farve som krav.
    /// </summary>
    private static Meldingsforslag? TilUdgangEfterDobling(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (k.Auktion.SidsteBud is not { } top)
        {
            return null;
        }

        if (top.Melding.Trin >= top.Melding.Farve.Udgangstrin())
        {
            return k.Pas("Udgangen er nået. Lad den stå.");
        }

        // Makkers seneste bud og åbningen er de farver, et fit kan ligge i.
        var kandidater = new List<Farve>();
        if (k.MakkersSeneste is { ErBud: true } seneste && seneste.Farve.ErMajor())
        {
            kandidater.Add(seneste.Farve);
        }

        if (k.MakkersFørsteBud is { } åbning && åbning.Farve.ErMajor() && !kandidater.Contains(åbning.Farve))
        {
            kandidater.Add(åbning.Farve);
        }

        foreach (var major in kandidater.Where(f => h.Længde(f) >= 3))
        {
            if (k.Forslag(4, major,
                $"{hp} point og {h.Længde(major)} {major.Navn()} efter min negative dobling. Meld udgangen.") is { } fit)
            {
                return fit;
            }
        }

        if (k.ModpartensSidsteBud is { } deres && deres.Farve.ErKulør())
        {
            if (h.HarHold(deres.Farve) && k.Forslag(3, Farve.UT,
                $"{hp} point og hold i {deres.Farve.Navn()} efter min negative dobling. 3UT er udgangen.") is { } treUt)
            {
                return treUt;
            }

            if (k.BilligsteBud(deres.Farve) is { Trin: <= 3 } cue
                && k.Forslag(cue,
                    $"{hp} point efter min negative dobling og intet fit eller hold. Cuebid i {deres.Farve.Navn()} er krav.") is { } cuebid)
            {
                return cuebid;
            }
        }

        foreach (var farve in h.FarverMedMindst(5))
        {
            if (k.BilligsteBud(farve) is { Trin: <= 4 } egen
                && k.Forslag(egen,
                    $"{hp} point og {h.Længde(farve)} {farve.Navn()} efter min negative dobling. Egen farve er krav.") is { } egenFarve)
            {
                return egenFarve;
            }
        }

        return k.Forslag(3, Farve.UT, $"{hp} point efter min negative dobling. Meld udgangen i utrumf.");
    }

    /// <summary>
    /// Negativ dobling: 7+ efter indmelding på 1-trinnet og 8+ på 2-trinnet. Viser
    /// fire kort i den umeldte major (begge, hvis der er to), og er begge majors
    /// meldt, begge minorfarver.
    /// </summary>
    private static Meldingsforslag? NegativDobling(
        Meldekontekst k, Farve min, Melding deres, int hp, IReadOnlyList<Farve> umeldte)
    {
        var h = k.Hånd;
        var krav = deres.Trin == 1 ? Grænser.NegativDoblingEtTrin : Grænser.NegativDoblingToTrin;

        if (!krav.Rummer(hp))
        {
            return null;
        }

        if (umeldte.Count > 0)
        {
            if (umeldte.All(f => h.Længde(f) >= 4))
            {
                string farver = string.Join(" og ", umeldte.Select(f => f.Navn()));
                return k.Forslag(Melding.Kontra,
                    $"{hp} point og fire kort i {farver}. Negativ dobling efter {deres.Tekst} viser {krav} og de umeldte majorer.");
            }

            return null;
        }

        var minorer = new[] { Farve.Klør, Farve.Ruder };
        if (minorer.All(f => h.Længde(f) >= 4))
        {
            return k.Forslag(Melding.Kontra,
                $"{hp} point og fire kort i begge minorfarver. Negativ dobling efter {deres.Tekst} viser {krav} og, når begge majors er meldt, begge minorer.");
        }

        return null;
    }

    /// <summary>
    /// Jeg har doblet negativt, og makker har meldt en farve. Med fit hæves der efter
    /// styrke; ellers lades det stå.
    /// </summary>
    public static Meldingsforslag EfterEgenDobling(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        // Med udgangsstyrke må der ikke passes, før udgangen er nået.
        if (Grænser.NegativDoblingOpsamling.Rummer(hp) && TilUdgangEfterDobling(k) is { } kravbud)
        {
            return kravbud;
        }

        // Har makker passet, er der intet bud at hæve; hånden er allerede beskrevet.
        if (k.MakkersSeneste is { ErBud: true }
            && k.MakkersSidsteBud is { } makkers && makkers.Farve.ErKulør() && h.Længde(makkers.Farve) >= 4)
        {
            int udgang = makkers.Farve.Udgangstrin();
            int samlet = hp + h.Fordelingspoint;

            if (makkers.Trin >= udgang)
            {
                return k.Pas("Makker har meldt udgangen. Lad den stå.");
            }

            if (samlet >= Grænser.PlacérUdgang.Min + 3 && k.Forslag(udgang, makkers.Farve,
                $"{samlet} point med fordeling og {h.Længde(makkers.Farve)} {makkers.Farve.Navn()} efter min negative dobling. Meld udgangen.") is { } tilUdgang)
            {
                return tilUdgang;
            }

            if (samlet >= Grænser.PlacérUdgang.Min && k.BilligsteBud(makkers.Farve) is { } billigst && billigst.Trin < udgang
                && k.Forslag(billigst,
                    $"{samlet} point med fordeling og fit i {makkers.Farve.Navn()}. Inviter til udgang.") is { } invit)
            {
                return invit;
            }
        }

        return k.Pas($"{hp} point. Den negative dobling er besvaret, og der er ikke mere at tilføje.");
    }
}
