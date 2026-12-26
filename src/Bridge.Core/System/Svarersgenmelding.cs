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
        if (åbning.Farve.ErMajor() && åbning.Trin == 1 && mitSvar is { Trin: 2, Farve: Farve.UT })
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
                    $"{hp} point efter mit cuebid og makkers minimum i {åbning.Farve.Navn()}. Meld udgangen.") is { } cueUdgang)
            {
                return cueUdgang;
            }

            return k.Pas($"{hp} point efter mit cuebid. Makker har et minimum, og det rækker ikke til udgang.");
        }

        int makkersMindst = MakkersStyrke(k, åbning, genmelding);
        var trumf = Trumffarve(h, åbning, genmelding, mitSvar);
        int mine = hp + (trumf is null ? 0 : h.Fordelingspoint);
        int samlet = mine + makkersMindst;

        string grundlag = trumf is { } t
            ? $"{mine} point med fordeling og fit i {t.Navn()}, og makker har vist mindst {makkersMindst}"
            : $"{mine} point, og makker har vist mindst {makkersMindst}";

        // Nok til udgang. Elleve stik i en minor er sværere end ni i utrumf, så
        // med hold i alle farver vælges 3ut frem for 5 i en minor.
        if (samlet >= Grænser.PointTilUdgang)
        {
            if (k.TreUtFremForMinor(trumf, $"{grundlag} — {samlet} tilsammen") is { } treUt)
            {
                return treUt;
            }

            if (trumf is { } farve
                && k.Forslag(farve.Udgangstrin(), farve, $"{grundlag} — {samlet} tilsammen. Meld udgangen.") is { } udgang)
            {
                return udgang;
            }
        }

        // Tæt på udgang: inviter ved at hæve ét trin.
        if (samlet >= Grænser.PointTilUdgang - 2 && trumf is { } inviterFarve)
        {
            var billigst = k.BilligsteBud(inviterFarve);

            if (billigst is { } bud && bud.Trin < inviterFarve.Udgangstrin()
                && k.Forslag(bud, $"{grundlag} — {samlet} tilsammen. Inviter til udgang.") is { } invit)
            {
                return invit;
            }
        }

        // Makker har genmeldt sin egen farve og jeg har ingen støtte: bliv i den
        // billigste delkontrakt frem for at klatre videre.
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
                return Placér(k, makkers.Farve, hp, "makker har vist firkortsmajoren, så vi har fit");
            }

            return PlacérIUtrumf(k, hp, "makker har ingen firkortsmajor");
        }

        // Efter en overføring: makker har accepteret i min major.
        if (UtKonventioner.ErOverføringTil(mitSvar, grundtrin) is { } mål)
        {
            // Med femfarve major og fire i den anden vises den anden også.
            if (hp >= Grænser.PlacérInvitation.Min && mål == Farve.Hjerter && h.Længde(Farve.Spar) >= 4
                && k.Forslag(svartrin, Farve.Spar,
                    $"{hp} point, {h.Længde(mål)} hjerter og {h.Længde(Farve.Spar)} spar. Vis den anden major også.") is { } anden)
            {
                return anden;
            }

            if (h.Længde(mål) >= 6)
            {
                return Placér(k, mål, hp, $"{h.Længde(mål)} {mål.Navn()} er trumf nok i sig selv");
            }

            return PlacérIUtrumf(k, hp, $"kun fem {mål.Navn()}, så utrumf kan lige så godt være stedet");
        }

        return null;
    }

    /// <summary>
    /// Efter 2♣ er der udgangskrav. Kun 2♣–2♦–2UT (22-24 jævn) må passes, og kun
    /// med 0-2 point; ellers går det mod udgangen med 3UT eller 4 i major med fit.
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
                return k.Pas($"Kun {hp} point. 2♣–2♦–2UT viser {Grænser.ToKlørToUt} jævn, og med {Grænser.ToKlørSvarerPas} point må jeg passe.");
            }

            var lang = h.LangMajorHøjestFørst(6);
            if (lang is { } major && k.Forslag(4, major,
                $"{hp} point og {h.Længde(major)} {major.Navn()}. Over {Grænser.ToKlørToUt} jævn er der udgang i majoren.") is { } seksfarve)
            {
                return seksfarve;
            }

            if (k.Forslag(3, Farve.UT,
                $"{hp} point over for {Grænser.ToKlørToUt} jævn. Der er udgang — 3UT.") is { } treUt)
            {
                return treUt;
            }
        }

        return Kravauktion.TilUdgang(k, genmelding)
            ?? k.Pas("Der er ikke plads til at melde udgangen.");
    }

    /// <summary>Vælg mellem pas, invitation og udgang i en fundet trumffarve.</summary>
    private static Meldingsforslag Placér(Meldekontekst k, Farve trumf, int hp, string grundlag)
    {
        int udgang = trumf.Udgangstrin();

        if (Grænser.PlacérUdgang.Rummer(hp) && k.Forslag(udgang, trumf, $"{hp} point, og {grundlag}. Meld udgangen.") is { } spil)
        {
            return spil;
        }

        if (Grænser.PlacérInvitation.Rummer(hp) && k.BilligsteBud(trumf) is { } billigst && billigst.Trin < udgang
            && k.Forslag(billigst, $"{hp} point, og {grundlag}. Det inviterer til udgang.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"Kun {hp} point, og {grundlag}. Bliv stående.");
    }

    private static Meldingsforslag PlacérIUtrumf(Meldekontekst k, int hp, string grundlag)
    {
        if (Grænser.PlacérUdgang.Rummer(hp) && k.Forslag(3, Farve.UT, $"{hp} point, og {grundlag}. 3UT er udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (Grænser.PlacérInvitation.Rummer(hp) && k.Forslag(2, Farve.UT, $"{hp} point, og {grundlag}. 2UT inviterer.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"Kun {hp} point, og {grundlag}. Bliv stående.");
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

        if ((stærk || kortfarve) && mine + makkersMindst >= Grænser.PointTilSlem
            && k.Forslag(Slem.Esspørgsmål,
                $"{mine} point med fordeling over for {(stærk ? "en åbning i den gode ende" : "en kortfarve")}. Spørg efter esser.") is { } esser)
        {
            return esser;
        }

        int udgang = trumf.Udgangstrin();

        if (makkers.Trin >= udgang && makkers.Farve == trumf)
        {
            return k.Pas("Makker har meldt udgangen. Lad den stå.");
        }

        if (k.Forslag(udgang, trumf, $"{mine} point med fordeling og fit i {trumf.Navn()}. Meld udgangen.") is { } spil)
        {
            return spil;
        }

        return k.Pas("Kontrakten står allerede højt nok.");
    }

    /// <summary>
    /// Hvad makkers to meldinger som mindstemål lover. En springmelding eller en
    /// reversering viser mere end en minimumsåbning.
    /// </summary>
    private static int MakkersStyrke(Meldekontekst k, Melding åbning, Melding genmelding)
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

        // Åbningsfarven kan stadig være vores, hvis jeg har nok i den.
        if (åbning.Farve.ErKulør() && h.HarStøtte(åbning.Farve))
        {
            return åbning.Farve;
        }

        return null;
    }
}
