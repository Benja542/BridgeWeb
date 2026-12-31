namespace Bridge.Core;

/// <summary>Svar på makkers naturlige indmelding og indmelderens næste melding.</summary>
public static class SvarPåIndmelding
{
    public static Meldingsforslag? Vælg(Meldekontekst k)
    {
        var poster = k.Auktion.Poster;
        var vores = poster.Where(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas).ToList();
        var åbning = poster.First(p => p.Melding.ErBud).Melding;

        // Min oplysningsdobling er besvaret: vis ekstra styrke.
        if (vores.Count == 2 && vores[0].Position == k.Mig && vores[0].Melding == Melding.Kontra
            && vores[1].Position == k.Makker && vores[1].Melding.ErBud && åbning.Farve != Farve.UT)
        {
            return EfterDobling(k, åbning.Farve, vores[1].Melding);
        }

        // Mit cuebid som svar på makkers oplysningsdobling er udgangskrav.
        if (!k.ViÅbnede && vores.Count == 3 && åbning.Farve != Farve.UT
            && vores[0].Position == k.Makker && vores[0].Melding == Melding.Kontra
            && vores[1].Position == k.Mig && vores[1].Melding.ErBud
            && vores[1].Melding.Farve == DobletBud(poster, k.Makker).Farve
            && vores[2].Position == k.Makker && vores[2].Melding.ErBud
            && k.Auktion.SidsteBud is { } top && top.Position == k.Makker)
        {
            return EfterEgetCuebid(k, top.Melding);
        }

        // Overføring over for makkers 1UT-indmelding, som efter en 1UT-åbning.
        if (vores.Count >= 2 && vores[0].Melding == Melding.Bud(1, Farve.UT) && åbning.Farve != Farve.UT
            && UtKonventioner.ErOverføringTil(vores[1].Melding, 1) is { } mål && mål != åbning.Farve
            && EfterOverføring(k, vores, mål) is { } overført)
        {
            return overført;
        }

        // Svaret på mit eller makkers spørgsmål om top eller bund.
        if (vores.Count >= 3 && TopEllerBund(k, vores, åbning.Farve) is { } svarPåSpørgsmål)
        {
            return svarPåSpørgsmål;
        }

        // Makker har hævet min indmelding under udgang: med udgangsstyrke meldes den,
        // med invitation spørges der med 2UT om top eller bund.
        if (vores.Count == 2 && vores[0].Position == k.Mig && vores[1].Position == k.Makker
            && vores[0].Melding is { ErBud: true } min && min.Farve.ErKulør() && min.Farve != åbning.Farve
            && vores[1].Melding is { ErBud: true } hævet && hævet.Farve == min.Farve && hævet.Trin < min.Farve.Udgangstrin()
            && k.Auktion.SidsteBud is { } øverst && øverst.Position == k.Makker)
        {
            int styrke = k.Hånd.SamledePoint;

            if (min.Farve.ErMajor() && styrke > Grænser.IndmeldingSpørg.Max
                && k.Forslag(4, min.Farve, $"{Pointtal.Af(styrke, k.Hånd)}. Meld udgangen.") is { } spil)
            {
                return spil;
            }

            return min.Farve.ErMajor() && hævet.Trin == 2 && Grænser.IndmeldingSpørg.Rummer(styrke)
                && k.Forslag(2, Farve.UT, $"{Pointtal.Af(styrke, k.Hånd)}. 2UT spørger, om makker er i toppen eller bunden.") is { } spørg
                    ? spørg
                    : k.Pas("Makkers støtte viser 6-9. Lad den stå.");
        }

        if (vores.Count is 0 or > 2 || !vores[0].Melding.ErBud || åbning.Farve == Farve.UT)
        {
            return null;
        }

        var indmelding = vores[0].Melding;

        if (vores.Count == 1 && vores[0].Position == k.Makker)
        {
            return indmelding.Farve == Farve.UT
                ? OverUt(k, indmelding)
                : indmelding.Farve == åbning.Farve ? null : Støt(k, åbning.Farve, indmelding);
        }

        if (vores.Count == 2 && vores[0].Position == k.Mig && vores[1].Melding.ErBud
            && vores[1].Melding.Farve == åbning.Farve && indmelding.Farve.ErKulør() && indmelding.Farve != åbning.Farve)
        {
            return EfterCuebid(k, indmelding.Farve);
        }

        if (vores.Count == 2 && vores[0].Position == k.Mig && vores[1].Position == k.Makker
            && indmelding.Farve.ErKulør() && vores[1].Melding is { ErBud: true, Farve: Farve.UT } ut && ut.Trin <= 2)
        {
            return EfterUtSvar(k, ut);
        }

        return null;
    }

    /// <summary>
    /// Oplysningsdoblerens anden melding. Et billigt svar lover intet, et spring
    /// 9-12. Null hvis der ikke er noget at vise ud over selve doblingen.
    /// </summary>
    private static Meldingsforslag? EfterDobling(Meldekontekst k, Farve deres, Melding svar)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var doblet = DobletBud(k.Auktion.Poster, k.Mig).Farve;

        // Makkers cuebid i den doblede farve skal besvares.
        if (svar.Farve == doblet)
        {
            return EfterMakkersCuebid(k, doblet);
        }

        if (svar.Farve == deres)
        {
            return null;
        }

        var før = k.Auktion.Poster
            .TakeWhile(p => p.Position != k.Makker || p.Melding != svar)
            .Last(p => p.Melding.ErBud).Melding;
        bool spring = svar.Trin > (svar.Farve > før.Farve ? før.Trin : før.Trin + 1);
        int makker = svar.Farve == Farve.UT ? (svar.Trin >= 2 ? 11 : 6) : spring ? 9 : 4;
        bool fit = svar.Farve.ErKulør() && h.Længde(svar.Farve) >= 4;
        int styrke = fit ? h.SamledePoint : hp;

        // Et billigt svar lover 0-8: kun den stærke dobling melder igen.
        if (makker is 4 or 6 && !Grænser.IndmeldingStærk.Rummer(styrke))
        {
            return k.Pas($"{hp} HP. Makker har højst 8, så kun med {Grænser.IndmeldingStærk} meldes der igen.");
        }

        if (styrke >= 14 && styrke + makker >= Grænser.PointTilUdgang)
        {
            if (fit && svar.Farve.ErMajor() && svar.Trin < 4
                && k.Forslag(4, svar.Farve, $"{Pointtal.Af(styrke, h)} med fit over for makkers svar. Meld udgangen.") is { } major)
            {
                return major;
            }

            if (h.HarHold(deres)
                && k.Forslag(3, Farve.UT, $"{hp} HP og hold i {deres.Navn()} over for makkers svar. 3UT.") is { } treUt)
            {
                return treUt;
            }
        }

        if (styrke >= Grænser.GenmeldingMellem.Min && fit && k.BilligsteBud(svar.Farve) is { Trin: <= 3 } hæv
            && k.Forslag(hæv, $"{Pointtal.Af(styrke, h)} med fit. Hævning efter doblingen viser ekstra styrke.") is { } støtte)
        {
            return støtte;
        }

        if (hp >= Grænser.GenmeldingToUt.Min)
        {
            foreach (var egen in h.FarverMedMindst(5))
            {
                if (egen != deres && egen != svar.Farve && k.BilligsteBud(egen) is { Trin: <= 3 } bud
                    && k.Forslag(bud, $"{hp} HP og {h.Længde(egen)} {egen.Navn()}. Egen farve efter doblingen er stærk.") is { } ny)
                {
                    return ny;
                }
            }

            if (h.HarHold(deres) && k.BilligsteBud(Farve.UT) is { Trin: <= 3 } ut
                && k.Forslag(ut, $"{hp} HP og hold i {deres.Navn()}. Utrumf efter doblingen er stærkt.") is { } stærk)
            {
                return stærk;
            }
        }

        return null;
    }

    /// <summary>Det bud <paramref name="dobler"/> doblede første gang.</summary>
    private static Melding DobletBud(IReadOnlyList<Meldingspost> poster, Position dobler) => poster
        .TakeWhile(p => p.Position != dobler || p.Melding != Melding.Kontra)
        .Last(p => p.Melding.ErBud).Melding;

    /// <summary>
    /// Oplysningsdobleren svarer på makkers cuebid: firkortsmajor, ellers UT med
    /// hold, ellers den længste umeldte farve — altid billigst muligt.
    /// </summary>
    private static Meldingsforslag? EfterMakkersCuebid(Meldekontekst k, Farve deres)
    {
        var h = k.Hånd;
        var umeldte = Farver.Kulører
            .Where(f => f != deres && !k.Modpartens.Any(p => p.Melding.ErBud && p.Melding.Farve == f))
            .OrderByDescending(h.Længde)
            .ThenByDescending(f => f)
            .ToList();

        foreach (var major in umeldte.Where(f => f.ErMajor() && h.Længde(f) >= 4))
        {
            if (k.BilligsteBud(major) is { Trin: <= 4 } bud
                && k.Forslag(bud, $"{h.Længde(major)} {major.Navn()}. Makkers cuebid er udgangskrav; vis majoren.") is { } fit)
            {
                return fit;
            }
        }

        if (h.HarHold(deres) && k.BilligsteBud(Farve.UT) is { Trin: <= 3 } ut
            && k.Forslag(ut, $"Hold i {deres.Navn()}. Makkers cuebid er udgangskrav.") is { } utrumf)
        {
            return utrumf;
        }

        return umeldte.Count > 0 && k.BilligsteBud(umeldte[0]) is { } lang
            ? k.Forslag(lang, $"{h.Længde(umeldte[0])} {umeldte[0].Navn()}. Makkers cuebid er udgangskrav; meld den længste farve.")
            : null;
    }

    /// <summary>
    /// Cuebidderens anden melding: udgangskravet indfries. 4 i makkers major med
    /// tre kort, 5 i minoren med fire, ellers 3UT.
    /// </summary>
    private static Meldingsforslag EfterEgetCuebid(Meldekontekst k, Melding makkers)
    {
        var h = k.Hånd;
        var farve = makkers.Farve;

        if (makkers.Trin >= farve.Udgangstrin())
        {
            return k.Pas("Udgangen er nået. Lad den stå.");
        }

        if (farve.ErKulør() && h.Længde(farve) >= (farve.ErMajor() ? 3 : 4)
            && k.Forslag(farve.Udgangstrin(), farve,
                $"{h.Længde(farve)} {farve.Navn()} efter mit cuebid. Meld udgangen.") is { } fit)
        {
            return fit;
        }

        if (k.Forslag(3, Farve.UT, "Intet fit efter mit cuebid. 3UT er udgangen.") is { } treUt)
        {
            return treUt;
        }

        return farve.ErKulør() && k.Forslag(farve.Udgangstrin(), farve,
            "Mit cuebid er udgangskrav, og 3UT er ikke længere muligt.") is { } udgang
            ? udgang
            : k.Pas("Der er ikke plads til en udgang.");
    }

    /// <summary>Indmelderen hæver makkers utrumf, når der er point til det.</summary>
    private static Meldingsforslag? EfterUtSvar(Meldekontekst k, Melding ut)
    {
        int hp = k.Hånd.Honnørpoint;
        int samlet = hp + (ut.Trin == 1 ? 8 : 10);

        if (samlet >= Grænser.PointTilUdgang
            && k.Forslag(3, Farve.UT, $"{hp} HP over for makkers utrumf. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        return ut.Trin == 1 && samlet >= Grænser.PointTilUdgang - 2
            && k.Forslag(2, Farve.UT, $"{hp} HP. 2UT inviterer.") is { } invit
            ? invit
            : null;
    }

    private static Meldingsforslag Støt(Meldekontekst k, Farve deres, Melding indmelding)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var farve = indmelding.Farve;
        int støtte = h.Længde(farve);
        int samlet = h.SamledePoint;
        bool spring = indmelding.Trin >= 2 && poster(k).Any(p => p.Melding.ErBud && p.Melding.Trin == 1 && p.Melding < Melding.Bud(1, farve))
            && indmelding.Trin > (farve > deres ? 1 : 2);

        if (spring)
        {
            // Spærrende indmelding: kun udgang med fit og styrke, eller flere trumf.
            if (farve.ErMajor() && støtte >= 3 && (samlet >= 15 || (støtte >= 4 && samlet < 10))
                && k.Forslag(4, farve, $"{støtte} {farve.Navn()} over for makkers spærrende indmelding.") is { } op)
            {
                return op;
            }

            return k.Pas($"{hp} HP. Makkers spring er spærrende — lad det stå.");
        }

        // Indmelding på 2-trinnet lover mere, så UT kræver lidt mindre.
        int rabat = indmelding.Trin >= 2 ? 2 : 0;

        if (støtte >= 3)
        {
            // Med fire trumf eller flere spærres der på honnørpoint.
            int styrke = støtte >= 4 ? hp : samlet;

            if (styrke >= 10)
            {
                if (k.BilligsteBud(deres) is { Trin: <= 3 } cue
                    && k.Forslag(cue,
                        $"{Pointtal.Af(styrke, h)} og {støtte} {farve.Navn()}. Cuebid i modpartens farve viser 10+ med støtte.") is { } cuebid)
                {
                    return cuebid;
                }

                if (farve.ErMajor() && k.Forslag(4, farve, $"{Pointtal.Af(styrke, h)} og {støtte} {farve.Navn()}. Meld udgangen.") is { } udgang)
                {
                    return udgang;
                }
            }

            // 6-9: tre trumf hæver billigst, fire et trin højere, fem to trin højere.
            if (samlet >= 6 && k.BilligsteBud(farve) is { } billig)
            {
                int trin = Math.Max(billig.Trin, Math.Min(billig.Trin + Math.Min(støtte, 5) - 3, farve.ErMajor() ? 4 : 3));

                if (trin <= 4 && k.Forslag(trin, farve,
                    $"{støtte} {farve.Navn()} og {Pointtal.Af(samlet, h)}. Antallet af trumf afgør højden.") is { } støttet)
                {
                    return støttet;
                }
            }
        }

        if (h.HarHold(deres))
        {
            if (hp >= 15 - rabat && k.Forslag(3, Farve.UT, $"{hp} HP og hold i {deres.Navn()}. 3UT.") is { } treUt)
            {
                return treUt;
            }

            if (hp >= 8 && k.BilligsteBud(Farve.UT) is { Trin: <= 2 } billigst
                && k.Forslag(hp >= 12 - rabat ? 2 : billigst.Trin, Farve.UT,
                    $"{hp} HP og hold i {deres.Navn()}. Utrumf over makkers indmelding.") is { } ut)
            {
                return ut;
            }
        }

        if (hp >= 8)
        {
            foreach (var egen in h.FarverMedMindst(5))
            {
                if (egen != farve && egen != deres && k.BilligsteBud(egen) is { } bud && bud.Trin <= (hp >= 10 ? 3 : 2)
                    && k.Forslag(bud, $"{hp} HP og {h.Længde(egen)} {egen.Navn()}. Egen farve.") is { } ny)
                {
                    return ny;
                }
            }
        }

        return k.Pas($"{hp} HP og {støtte} {farve.Navn()}. Ikke nok til at svare på indmeldingen.");

        static IReadOnlyList<Meldingspost> poster(Meldekontekst k) => k.Auktion.Poster;
    }

    private static Meldingsforslag OverUt(Meldekontekst k, Melding indmelding)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        // 2UT-indmelding er en tofarvemelding og håndteres der.
        if (indmelding.Trin != 1)
        {
            return k.Pas($"{hp} HP. Lad makkers utrumf stå.");
        }

        if (h.LangMajorHøjestFørst(5) is { } femfarve && k.Modpartens.All(x => x.Melding.Farve != femfarve || !x.Melding.ErBud)
            && UtKonventioner.Overføring(k, 1) is { } overføring)
        {
            return overføring;
        }

        if (h.LangMajorHøjestFørst(6) is { } lang && hp >= 9
            && k.Forslag(4, lang, $"{h.Længde(lang)} {lang.Navn()} og {hp} HP. Meld udgangen.") is { } major)
        {
            return major;
        }

        if (hp >= 10 && k.Forslag(3, Farve.UT, $"{hp} HP over for {Grænser.EtUt}. 3UT.") is { } treUt)
        {
            return treUt;
        }

        if (hp >= 8 && k.Forslag(2, Farve.UT, $"{hp} HP. 2UT inviterer.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"{hp} HP. 1UT er et fint sted at stoppe.");
    }

    /// <summary>
    /// Indmelding i major, støtte på 2-trinnet og 2UT: støtteren melder 4 i toppen og 3 i
    /// bunden, og indmelderen lader svaret stå.
    /// </summary>
    private static Meldingsforslag? TopEllerBund(Meldekontekst k, IReadOnlyList<Meldingspost> vores, Farve deres)
    {
        var ind = vores[0];
        var major = ind.Melding.Farve;

        if (!ind.Melding.ErBud || !major.ErMajor() || major == deres
            || vores[1].Melding != Melding.Bud(2, major) || vores[2].Melding != Melding.Bud(2, Farve.UT)
            || vores[1].Position == ind.Position || vores[2].Position != ind.Position)
        {
            return null;
        }

        if (vores.Count == 3 && vores[1].Position == k.Mig)
        {
            int styrke = k.Hånd.SamledePoint;
            bool top = styrke >= Grænser.IndmeldingStøtteTop;

            return k.Forslag(top ? 4 : 3, major,
                top ? $"{Pointtal.Af(styrke, k.Hånd)} er i toppen af støtten. Meld udgangen." : $"{Pointtal.Af(styrke, k.Hånd)} er i bunden af støtten.");
        }

        return vores.Count == 4 && ind.Position == k.Mig ? k.Pas("Makker har svaret. Lad den stå.") : null;
    }

    /// <summary>Acceptér overføringen, placér kontrakten, og ret 3UT til majoren med tre trumf.</summary>
    private static Meldingsforslag? EfterOverføring(Meldekontekst k, IReadOnlyList<Meldingspost> vores, Farve mål)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (vores.Count == 2 && vores[0].Position == k.Mig)
        {
            return UtKonventioner.AcceptOverføring(k, 1, mål);
        }

        if (vores.Count == 3 && vores[1].Position == k.Mig)
        {
            if (h.Længde(mål) >= 6 && hp >= 9 && k.Forslag(4, mål, $"{h.Længde(mål)} {mål.Navn()}. Meld udgangen.") is { } farve)
            {
                return farve;
            }

            if (hp >= 10 && k.Forslag(3, Farve.UT, $"{hp} HP og fem {mål.Navn()}. Makker vælger udgangen.") is { } treUt)
            {
                return treUt;
            }

            return hp >= 8 && k.Forslag(2, Farve.UT, $"{hp} HP og fem {mål.Navn()}. 2UT inviterer.") is { } invit
                ? invit
                : k.Pas($"{hp} HP. Der er ikke udgang.");
        }

        if (vores.Count == 4 && vores[0].Position == k.Mig && vores[3].Melding is { ErBud: true, Farve: Farve.UT } ut)
        {
            bool fit = h.Længde(mål) >= 3;

            if (ut.Trin == 3)
            {
                return fit && k.Forslag(4, mål, $"Fit i {mål.Navn()}: ret til majoren.") is { } ret
                    ? ret
                    : k.Pas("Intet fit. 3UT bliver stående.");
            }

            return hp >= Grænser.TagUtInvitation(1)
                && k.Forslag(fit ? Melding.Bud(4, mål) : Melding.Bud(3, Farve.UT), $"{hp} HP i toppen. Tag imod invitationen.") is { } tag
                    ? tag
                    : k.Pas($"{hp} HP er minimum. Afslå invitationen.");
        }

        return null;
    }

    private static Meldingsforslag EfterCuebid(Meldekontekst k, Farve min)
    {
        var h = k.Hånd;
        int samlet = h.SamledePoint;

        if (samlet >= 14 && min.ErMajor()
            && k.Forslag(4, min, $"{Pointtal.Af(samlet, h)} over for makkers cuebid. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (samlet >= 15 && k.Forslag(3, Farve.UT, $"{Pointtal.Af(samlet, h)} over for makkers cuebid. 3UT.") is { } treUt)
        {
            return treUt;
        }

        return k.BilligsteBud(min) is { } bud
            && k.Forslag(bud, $"Minimum over for makkers cuebid: {min.Navn()} billigst muligt.") is { } minimum
            ? minimum
            : k.Pas("Minimum. Lad det stå.");
    }
}
