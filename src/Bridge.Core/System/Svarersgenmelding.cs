namespace Bridge.Core;

/// <summary>
/// Svarerens anden melding. Nu har begge hænder fortalt noget, så det er her
/// kontrakten skal placeres: pas i delkontrakt, invitation, eller udgang.
/// </summary>
public static class Svarersgenmelding
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (k.MakkersFørsteBud is not { } åbning
            || k.MakkersSidsteBud is not { } genmelding
            || k.MitFørsteBud is not { } mitSvar)
        {
            return k.Pas("Meldeforløbet er ikke fuldt nok til at placere kontrakten. Pas.");
        }

        // Efter Stayman eller en overføring er der en aftalt vej videre.
        if (åbning.Farve == Farve.UT && EfterUtÅbning(k, åbning, mitSvar, genmelding) is { } utsvar)
        {
            return utsvar;
        }

        if (åbning is { Trin: 2, Farve: Farve.Klør })
        {
            return EfterKravåbning(k, mitSvar, genmelding);
        }

        // Efter Stenbergs 2ut ved jeg nu om makker har en kortfarve og hvor
        // stærk åbningen er.
        if (åbning.Farve.ErMajor() && åbning.Trin == 1 && mitSvar is { Trin: 2, Farve: Farve.UT }
            && !Konkurrence.ErNaturligtToUtSvar(k))
        {
            return EfterStenberg(k, åbning.Farve, genmelding);
        }

        // Makker har allerede meldt udgang eller mere.
        if (genmelding.Trin >= genmelding.Farve.Udgangstrin())
        {
            return k.Pas("Makker har meldt udgangen. Lad den stå.");
        }

        // Efter mit cuebid har jeg limit eller mere med støtte; åbnerens billigste
        // udgave af sin farve er et minimum, der kun lukkes med de sidste point.
        if (åbning.Trin == 1 && genmelding.Farve == åbning.Farve && åbning.Farve.ErKulør()
            && Konkurrence.ErCuebid(k, mitSvar))
        {
            if (hp >= Grænser.CuebidUdgang
                && k.Forslag(åbning.Farve.Udgangstrin(), åbning.Farve,
                    $"{hp} HP efter mit cuebid og makkers minimum i {åbning.Farve.Navn()}. Meld udgangen.") is { } cueUdgang)
            {
                return cueUdgang;
            }

            return k.Pas($"{hp} HP efter mit cuebid. Makker har et minimum, og det rækker ikke til udgang.");
        }

        return Fordel(k, åbning, mitSvar, genmelding);
    }

    /// <summary>
    /// Placeringen efter en åbning på 1-trinnet: slem, udgang, invitation eller
    /// den bedste delkontrakt ud fra hvad makker mindst har vist.
    /// </summary>
    private static Meldingsforslag Fordel(Meldekontekst k, Melding åbning, Melding mitSvar, Melding genmelding)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        int makkersMindst = MakkersStyrke(åbning, genmelding);
        var trumf = Trumffarve(h, åbning, genmelding, mitSvar);
        int mine = hp + (trumf is null ? 0 : h.Fordelingspoint);
        int samlet = mine + makkersMindst;
        var x = åbning.Farve;
        var y = mitSvar.Farve;
        var z = genmelding.Farve;

        string grundlag = trumf is { } t
            ? $"{Pointtal.Af(mine, h)} og fit i {t.Navn()}, og makker har vist mindst {makkersMindst}"
            : $"{Pointtal.Af(mine, h)}, og makker har vist mindst {makkersMindst}";

        // Egen sekskortmajor er trumf, også uden fit.
        Farve? major = trumf is { } tm && tm.ErMajor() ? tm
            : y.ErMajor() && h.Længde(y) >= 6 ? y
            : null;

        if (hp + makkersMindst >= Grænser.PointTilSlem)
        {
            if (major is { } slemtrumf)
            {
                if (Slem.MakkerVilForstå(k, slemtrumf)
                    && k.Forslag(Slem.Esspørgsmål, $"{grundlag}. Slemstyrke — spørg efter esser.") is { } esser)
                {
                    return esser;
                }

                if (k.Forslag(6, slemtrumf, $"{grundlag} — {samlet} tilsammen. Meld lilleslem.") is { } direkte)
                {
                    return direkte;
                }
            }

            if (h.ErJævn && k.Forslag(6, Farve.UT, $"{grundlag} — {samlet} tilsammen. Meld lilleslem.") is { } slem)
            {
                return slem;
            }
        }

        if (samlet >= Grænser.PointTilUdgang)
        {
            if (major is { } m)
            {
                return k.Forslag(4, m, $"{grundlag} — {samlet} tilsammen. Meld udgangen.")
                    ?? k.Pas("Udgangen er nået.");
            }

            // 3UT når de umeldte farver er holdt, eller makker har meldt utrumf.
            var umeldte = Farver.Kulører.Where(f => f != x && f != y && f != z);
            if ((z == Farve.UT || umeldte.All(h.HarHold))
                && k.Forslag(3, Farve.UT, $"{grundlag} — {samlet} tilsammen. 3UT er udgangen.") is { } treUt)
            {
                return treUt;
            }

            if (trumf is { } minor
                && k.Forslag(minor.Udgangstrin(), minor, $"{grundlag} — {samlet} tilsammen. Meld udgangen.") is { } iMinor)
            {
                return iMinor;
            }

            if (k.Forslag(3, Farve.UT, $"{grundlag} — {samlet} tilsammen. Udgangen må spilles i utrumf.") is { } ellers)
            {
                return ellers;
            }
        }

        // Invitation: 23-24 tilsammen, eller 10-12 over for en minimumsåbning.
        if (samlet >= Grænser.PointTilUdgang - 2
            || (makkersMindst == Grænser.Åbning.Min && Grænser.SvarInviterende.Rummer(hp)))
        {
            if (major is { } m && k.BilligsteBud(m) is { } billigst && billigst.Trin < 4
                && k.Forslag(Math.Max(billigst.Trin, 3), m, $"{grundlag} — {samlet} tilsammen. Inviter til udgang.") is { } invit)
            {
                return invit;
            }

            if (y.ErKulør() && h.Længde(y) >= 6 && k.Forslag(3, y,
                $"{grundlag}. {h.Længde(y)} {y.Navn()}: springgenmelding inviterer.") is { } egen)
            {
                return egen;
            }

            if (trumf is null && (z == Farve.UT || Farver.Kulører.Where(f => f != x && f != y && f != z).All(h.HarHold))
                && k.Forslag(2, Farve.UT, $"{grundlag}. 2UT inviterer.") is { } toUt)
            {
                return toUt;
            }

            if (trumf is { } fit && k.BilligsteBud(fit) is { } hæv && hæv.Trin < fit.Udgangstrin()
                && k.Forslag(hæv, $"{grundlag} — {samlet} tilsammen. Inviter til udgang.") is { } hævet)
            {
                return hævet;
            }

            if (z.ErKulør() && h.Længde(x) >= 2 && k.BilligsteBud(x) is { Trin: <= 3 } præference && x != z
                && k.Forslag(Math.Max(præference.Trin, 3), x, $"{grundlag}. Springpræference inviterer.") is { } spring
                && h.Længde(x) >= 3)
            {
                return spring;
            }
        }

        // Minimum: find den bedste delkontrakt.
        if (z != y && y.ErKulør() && h.Længde(y) >= 6 && k.BilligsteBud(y) is { Trin: <= 2 } seks
            && k.Forslag(seks, $"{hp} HP og {h.Længde(y)} {y.Navn()}. Afslut i egen farve.") is { } afslut)
        {
            return afslut;
        }

        // Reversering (ny, højere farve på 2-trinnet) er krav i en runde og må ikke passes.
        if (z.ErKulør() && x.ErKulør() && z != x && z != y && z > x && genmelding.Trin == 2)
        {
            var (farve, hvorfor) = y.ErKulør() && h.Længde(y) >= 5 && k.BilligsteBud(y) is { Trin: <= 2 } ? (y, $"{h.Længde(y)} {y.Navn()}")
                : h.Længde(z) >= 4 ? (z, $"støtte til {z.Navn()}")
                : h.Længde(x) >= 3 ? (x, $"præference for {x.Navn()}")
                : (Farve.UT, "intet bedre");

            if (farve == Farve.UT && k.BilligsteBud(Farve.UT) is { Trin: <= 2 } ut
                && k.Forslag(ut, $"{hp} HP. Makkers reversering er krav; 2UT er det svage svar.") is { } toUt)
            {
                return toUt;
            }

            var valg = farve == Farve.UT ? x : farve;
            if (k.BilligsteBud(valg) is { Trin: <= 4 } bud
                && k.Forslag(bud, $"{hp} HP. Makkers reversering er krav: {hvorfor}.") is { } svar)
            {
                return svar;
            }
        }

        if (z.ErKulør() && z != x && z != y)
        {
            // Præference: tilbage til åbningsfarven, når den er mindst lige så lang som den nye.
            if (h.Længde(z) < 4 && h.Længde(x) >= 2 && h.Længde(x) >= h.Længde(z)
                && k.BilligsteBud(x) is { Trin: 2 } tilbage
                && k.Forslag(tilbage, $"{hp} HP. Præference for makkers første farve, {x.Navn()}.") is { } præ)
            {
                return præ;
            }

            if (y.ErKulør() && h.Længde(y) >= 5 && h.Længde(z) < 3 && h.Længde(x) < 2
                && k.BilligsteBud(y) is { Trin: <= 2 } igen
                && k.Forslag(igen, $"{hp} HP og {h.Længde(y)} {y.Navn()}. Bedre end makkers farver.") is { } egen)
            {
                return egen;
            }
        }

        // 1UT er det svage svar med hold i den fjerde farve.
        if (z.ErKulør() && z != x && z != y && h.Længde(z) < 4 && k.BilligsteBud(Farve.UT) is { Trin: 1 } etUt
            && Grænser.SvarSvag.Rummer(hp) && Farver.Kulører.Where(f => f != x && f != y && f != z).All(h.HarHold)
            && k.Forslag(etUt, $"{hp} HP og hold i den fjerde farve. 1UT viser {Grænser.SvarSvag} HP.") is { } svagUt)
        {
            return svagUt;
        }

        // Med fem i majoren over makkers 1UT spilles hellere i farven.
        if (genmelding == Melding.Bud(1, Farve.UT) && y.ErMajor() && h.Længde(y) >= 5
            && k.Forslag(2, y, $"{hp} HP og {h.Længde(y)} {y.Navn()}. Spil i farven.") is { } fem)
        {
            return fem;
        }

        return k.Pas($"{grundlag}. Det rækker ikke til udgang — bliv stående.");
    }

    /// <summary>
    /// Videre efter 1UT eller 2UT. Stayman og overføringerne har hver sin
    /// fortsættelse, der placerer kontrakten ud fra om der blev fundet fit.
    /// </summary>
    private static Meldingsforslag? EfterUtÅbning(
        Meldekontekst k, Melding åbning, Melding mitSvar, Melding makkers)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        int grundtrin = åbning.Trin;
        int svartrin = UtKonventioner.Svartrin(grundtrin);

        // Efter Stayman: fandt makker min major?
        if (UtKonventioner.ErStayman(mitSvar, grundtrin))
        {
            if (makkers.Farve.ErMajor() && h.Længde(makkers.Farve) >= 4)
            {
                return Placér(k, makkers.Farve, hp, grundtrin, "makker har vist firkortsmajoren, så vi har fit");
            }

            return PlacérIUtrumf(k, hp, grundtrin, "makker har ingen firkortsmajor");
        }

        // Efter en overføring: makker har accepteret i min major.
        if (UtKonventioner.ErOverføringTil(mitSvar, grundtrin) is { } mål)
        {
            // Med femfarve major og fire i den anden vises den anden også.
            if (hp >= Grænser.PlacérInvitation.Min && mål == Farve.Hjerter && h.Længde(Farve.Spar) >= 4
                && k.Forslag(svartrin, Farve.Spar,
                    $"{hp} HP, {h.Længde(mål)} hjerter og {h.Længde(Farve.Spar)} spar. Vis den anden major også.") is { } anden)
            {
                return anden;
            }

            int makkersMindst = grundtrin == 1 ? Grænser.EtUt.Min : Grænser.ToUt.Min;

            if (h.Længde(mål) >= 6)
            {
                if (hp + h.Fordelingspoint + makkersMindst >= Grænser.PointTilSlem
                    && k.Forslag(6, mål, $"{hp} HP og {h.Længde(mål)} {mål.Navn()}. Meld lilleslem.") is { } farveslem)
                {
                    return farveslem;
                }

                return Placér(k, mål, hp, grundtrin, $"{h.Længde(mål)} {mål.Navn()} er trumf nok i sig selv");
            }

            if (hp + makkersMindst >= Grænser.PointTilSlem
                && k.Forslag(6, Farve.UT, $"{hp} HP over for mindst {makkersMindst} er slemstyrke.") is { } utSlem)
            {
                return utSlem;
            }

            // Har makker sprunget til udgang i majoren, er 4UT ikke længere kvantitativt.
            if (hp + makkersMindst >= Grænser.PointTilSlem - 2 && makkers.Trin < mål.Udgangstrin()
                && k.Forslag(Slem.Esspørgsmål,
                    $"{hp} HP. 4UT efter overføringen er kvantitativt: meld slem med toppen.") is { } kvant)
            {
                return kvant;
            }

            return PlacérIUtrumf(k, hp, grundtrin, $"kun fem {mål.Navn()}, så utrumf kan lige så godt være stedet");
        }

        return null;
    }

    /// <summary>
    /// Efter 2♣ er der udgangskrav. Kun 2♣–2♦–2UT (22-24 jævn) må passes, og kun
    /// med 0-2 HP; ellers går det mod udgangen med 3UT eller 4 i major med fit.
    /// </summary>
    private static Meldingsforslag EfterKravåbning(Meldekontekst k, Melding mitSvar, Melding genmelding)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (genmelding.Trin >= genmelding.Farve.Udgangstrin())
        {
            return k.Pas("Makker har meldt udgangen. Lad den stå.");
        }

        if (mitSvar is { Trin: 2, Farve: Farve.Ruder } && genmelding is { Trin: 2, Farve: Farve.UT })
        {
            if (Grænser.ToKlørSvarerPas.Rummer(hp))
            {
                return k.Pas($"Kun {hp} HP. 2♣–2♦–2UT viser {Grænser.ToKlørToUt} HP jævn, og med {Grænser.ToKlørSvarerPas} HP må jeg passe.");
            }

            var lang = h.LangMajorHøjestFørst(6);
            if (lang is { } major && k.Forslag(4, major,
                $"{hp} HP og {h.Længde(major)} {major.Navn()}. Over {Grænser.ToKlørToUt} jævn er der udgang i majoren.") is { } seksfarve)
            {
                return seksfarve;
            }

            if (k.Forslag(3, Farve.UT,
                $"{hp} HP over for {Grænser.ToKlørToUt} jævn. Der er udgang — 3UT.") is { } treUt)
            {
                return treUt;
            }
        }

        return Kravauktion.TilUdgang(k, genmelding)
            ?? k.Pas("Der er ikke plads til at melde udgangen.");
    }

    /// <summary>Vælg mellem pas, invitation og udgang i en fundet trumffarve.</summary>
    private static Meldingsforslag Placér(Meldekontekst k, Farve trumf, int hp, int grundtrin, string grundlag)
    {
        int udgang = trumf.Udgangstrin();

        if (RækkerTilUdgang(hp, grundtrin) && k.Forslag(udgang, trumf, $"{hp} HP, og {grundlag}. Meld udgangen.") is { } spil)
        {
            return spil;
        }

        if (grundtrin == 1 && Grænser.PlacérInvitation.Rummer(hp) && k.BilligsteBud(trumf) is { } billigst && billigst.Trin < udgang
            && k.Forslag(billigst, $"{hp} HP, og {grundlag}. Det inviterer til udgang.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"Kun {hp} HP, og {grundlag}. Bliv stående.");
    }

    private static bool RækkerTilUdgang(int hp, int grundtrin) =>
        grundtrin == 1 ? Grænser.PlacérUdgang.Rummer(hp) : hp >= Grænser.ToUtUdgang.Min;

    private static Meldingsforslag PlacérIUtrumf(Meldekontekst k, int hp, int grundtrin, string grundlag)
    {
        if (RækkerTilUdgang(hp, grundtrin) && k.Forslag(3, Farve.UT, $"{hp} HP, og {grundlag}. 3UT er udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (grundtrin == 1 && Grænser.PlacérInvitation.Rummer(hp) && k.Forslag(2, Farve.UT, $"{hp} HP, og {grundlag}. 2UT inviterer.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"Kun {hp} HP, og {grundlag}. Bliv stående.");
    }

    /// <summary>
    /// Efter Stenbergs 2ut. Makkers svar har vist enten en kortfarve eller
    /// styrken, og nu skal der vælges mellem udgang og slem.
    /// </summary>
    private static Meldingsforslag EfterStenberg(Meldekontekst k, Farve trumf, Melding makkers)
    {
        var h = k.Hånd;
        int mine = h.Honnørpoint + h.Fordelingspoint;

        // 3 i trumffarven viser 15+; alt andet er et minimum eller en kortfarve.
        bool stærk = makkers.Farve == trumf && makkers.Trin == 3;
        bool kortfarve = makkers.Farve != trumf && makkers.Farve.ErKulør();
        int makkersMindst = stærk ? Grænser.StenbergStærk : Grænser.Åbning.Min;

        if ((stærk || kortfarve) && mine + makkersMindst >= Grænser.PointTilSlem)
        {
            string grundlag = $"{Pointtal.Af(mine, h)} over for {(stærk ? "en åbning i den gode ende" : "en kortfarve")}";

            if ((Slem.KanStandsePåFem(h, trumf)
                    ? k.Forslag(Slem.Esspørgsmål, $"{grundlag}. Spørg efter esser.")
                    : k.Forslag(6, trumf, $"{grundlag}. Meld lilleslem.")) is { } slem)
            {
                return slem;
            }
        }

        int udgang = trumf.Udgangstrin();

        if (makkers.Trin >= udgang && makkers.Farve == trumf)
        {
            return k.Pas("Makker har meldt udgangen. Lad den stå.");
        }

        if (k.Forslag(udgang, trumf, $"{Pointtal.Af(mine, h)} og fit i {trumf.Navn()}. Meld udgangen.") is { } spil)
        {
            return spil;
        }

        return k.Pas("Kontrakten står allerede højt nok.");
    }

    /// <summary>
    /// Hvad makkers to meldinger som mindstemål lover. En springmelding eller en
    /// reversering viser mere end en minimumsåbning.
    /// </summary>
    public static int MakkersStyrke(Melding åbning, Melding genmelding)
    {
        if (åbning.Farve == Farve.UT)
        {
            return åbning.Trin == 1 ? Grænser.EtUt.Min : Grænser.ToUt.Min;
        }

        if (åbning.Trin >= 2)
        {
            // Svag to eller spærreåbning.
            return Grænser.SpærÅbnerMindst;
        }

        // 2UT som genmelding efter en åbning på 1-trinnet viser 18-19.
        if (genmelding.Farve == Farve.UT && genmelding.Trin == 2)
        {
            return Grænser.GenmeldingToUt.Min;
        }

        // Reversering: ny farve der rangerer højere end åbningen, på 2-trinnet.
        if (genmelding.Farve != åbning.Farve
            && genmelding.Farve != Farve.UT
            && genmelding.Farve > åbning.Farve
            && genmelding.Trin >= 2)
        {
            return Grænser.GenmeldingMellem.Min;
        }

        // Springgenmelding på 3-trinnet viser en ekstra god åbning.
        if (genmelding.Trin >= 3)
        {
            return Grænser.GenmeldingMellem.Min;
        }

        return Grænser.Åbning.Min;
    }

    /// <summary>Den farve vi har fundet otte trumf i, hvis vi har.</summary>
    private static Farve? Trumffarve(Hånd h, Melding åbning, Melding genmelding, Melding mitSvar)
    {
        // Makker har støttet min farve — så har vi mindst otte tilsammen.
        if (genmelding.Farve == mitSvar.Farve && mitSvar.Farve.ErKulør())
        {
            return mitSvar.Farve;
        }

        // Makker har genmeldt sin åbningsfarve og lover dermed seks.
        if (genmelding.Farve == åbning.Farve && åbning.Farve.ErKulør() && h.Længde(åbning.Farve) >= 2)
        {
            return åbning.Farve;
        }

        // Makker har vist en ny farve; fire hos mig er nok når makker har fire.
        if (genmelding.Farve.ErKulør() && h.Længde(genmelding.Farve) >= 4)
        {
            return genmelding.Farve;
        }

        // Ny, lavere farve på et nyt trin lover fem i åbningsfarven, så tre er nok.
        if (genmelding.Farve.ErKulør() && åbning.Farve.ErKulør() && genmelding.Farve != åbning.Farve
            && genmelding.Farve < mitSvar.Farve && genmelding.Trin == mitSvar.Trin + 1
            && h.Længde(åbning.Farve) >= 3)
        {
            return åbning.Farve;
        }

        // Åbningsfarven er kun vores med otte trumfer: 1♠ lover fem, de andre måske kun fire.
        if (åbning.Farve.ErKulør() && h.Længde(åbning.Farve) >= (åbning.Farve == Farve.Spar ? 3 : 4))
        {
            return åbning.Farve;
        }

        return null;
    }
}
