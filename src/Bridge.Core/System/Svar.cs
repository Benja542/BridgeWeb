namespace Bridge.Core;

/// <summary>Svar på makkers åbning.</summary>
public static class Svar
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        if (k.MakkersFørsteBud is not { } åbning)
        {
            return k.Pas("Makker har ikke åbnet, så der er intet at svare på.");
        }

        if (åbning.Farve == Farve.UT)
        {
            return åbning.Trin == 1 ? PåEtUt(k) : PåToUt(k);
        }

        if (åbning is { Trin: 2, Farve: Farve.Klør })
        {
            return PåKravåbning(k);
        }

        if (åbning.Trin >= 2)
        {
            return PåSpærreåbning(k, åbning);
        }

        return PåÉnIFarve(k, åbning.Farve);
    }

    // ---- 1UT (15-17) ---------------------------------------------------

    private static Meldingsforslag PåEtUt(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        // Overføring med femkortsmajor, uanset styrke: makker bliver spilfører,
        // og udspillet kommer op i den stærke hånd.
        if (UtKonventioner.Overføring(k, 1) is { } overføring)
        {
            return overføring;
        }

        // 2♠ viser fem-fem i minorfarverne, uanset styrke.
        if (h.Længde(Farve.Klør) >= 5 && h.Længde(Farve.Ruder) >= 5
            && k.Forslag(2, Farve.Spar, "Fem-fem i minorfarverne. 2♠ viser netop det.") is { } femFem)
        {
            return femFem;
        }

        if (Grænser.EtUtStorslem.Rummer(hp) && k.Forslag(7, Farve.UT,
            $"{hp} HP over for {Grænser.EtUt} er 37 tilsammen. Meld storeslem.") is { } stor)
        {
            return stor;
        }

        if (Grænser.EtUtLilleslem.Rummer(hp) && k.Forslag(6, Farve.UT,
            $"{hp} HP over for {Grænser.EtUt} er 33 tilsammen. Meld lilleslem.") is { } lille)
        {
            return lille;
        }

        // Stayman med præcis en firkortsmajor.
        if (Grænser.EtUtStayman.Rummer(hp) && h.BedsteMajorAtMelde(4) is { } fire && h.Længde(fire) == 4
            && UtKonventioner.Stayman(k, 1, fire) is { } stayman)
        {
            return stayman;
        }

        if (Grænser.EtUtKvantitativ.Rummer(hp) && k.Forslag(4, Farve.UT,
            $"{hp} HP over for {Grænser.EtUt}. 4UT er kvantitativt og spørger om makker har toppen.") is { } kvant)
        {
            return kvant;
        }

        // Ubalanceret med en lang minor spilles hellere i farven end i utrumf.
        if (hp >= Grænser.EtUtUdgang.Min && !h.ErJævn && h.Længde(h.Åbningsminor()) >= 6)
        {
            var minor = h.Åbningsminor();
            if (k.Forslag(3, minor,
                $"{hp} HP og {h.Længde(minor)} {minor.Navn()} på en skæv hånd.") is { } lav)
            {
                return lav;
            }
        }

        if (hp >= Grænser.EtUtUdgang.Min && k.Forslag(3, Farve.UT,
            $"{hp} HP over for {Grænser.EtUt} giver mindst 25 tilsammen. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (hp >= Grænser.EtUtInvitation.Min && k.Forslag(2, Farve.UT,
            $"{hp} HP. 2UT inviterer — makker melder udgang med {Grænser.EtUtKvantitativ}.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"Kun {hp} HP. Der er ikke udgang, og 1UT er et fint sted at stoppe.");
    }

    // ---- 2UT (20-21) ---------------------------------------------------

    private static Meldingsforslag PåToUt(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (UtKonventioner.Overføring(k, 2) is { } overføring)
        {
            return overføring;
        }

        if (Grænser.ToUtLilleslem.Rummer(hp) && k.Forslag(6, Farve.UT,
            $"{hp} HP over for {Grænser.ToUt} er 33 tilsammen. Meld lilleslem.") is { } slem)
        {
            return slem;
        }

        if (hp >= Grænser.ToUtUdgang.Min && h.BedsteMajorAtMelde(4) is { } fire
            && UtKonventioner.Stayman(k, 2, fire) is { } stayman)
        {
            return stayman;
        }

        if (hp >= Grænser.ToUtUdgang.Min && k.Forslag(3, Farve.UT,
            $"{hp} HP over for {Grænser.ToUt} rækker til udgang.") is { } udgang)
        {
            return udgang;
        }

        return k.Pas($"Kun {hp} HP. Selv over for {Grænser.ToUt} er der ikke udgang.");
    }

    // ---- 2♣ kravåbning -------------------------------------------------

    private static Meldingsforslag PåKravåbning(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        // Med 8+ og en god femfarve vises den med det samme; ellers er 2♦ det
        // afventende svar, der ikke lover noget som helst.
        if (Grænser.PositivtSvar.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5))
            {
                // 2♦ er det afventende svar, så et positivt svar i en minor
                // meldes på 3-trinnet.
                int trin = farve.ErMinor() ? 3 : 2;

                if (h.ErGodFarve(farve) && k.Forslag(trin, farve,
                    $"{hp} HP og {h.Længde(farve)} {farve.Navn()}. Et positivt svar viser farven med det samme.") is { } positivt)
                {
                    return positivt;
                }
            }
        }

        if (k.Forslag(2, Farve.Ruder,
            hp < Grænser.PositivtSvar.Min
                ? $"Kun {hp} HP. 2♦ er det afventende svar og lover ingenting."
                : $"{hp} HP, men ingen god femfarve at vise. 2♦ er afventende.") is { } afventende)
        {
            return afventende;
        }

        return k.Pas("Der er ikke plads til andet.");
    }

    // ---- Svag to og spærreåbninger --------------------------------------

    private static Meldingsforslag PåSpærreåbning(Meldekontekst k, Melding åbning)
    {
        var h = k.Hånd;
        var farve = åbning.Farve;
        int hp = h.Honnørpoint;
        int støtte = h.Længde(farve);

        // Med slemstyrke og støtte spørges der efter esser.
        if (Grænser.SpærSlem.Rummer(hp) && støtte >= Slem.StøtteVedSpærreåbning(åbning)
            && Slem.KanStandsePåFem(h, farve)
            && k.Forslag(Slem.Esspørgsmål, $"{hp} HP og {støtte} {farve.Navn()}. Spørg efter esser.") is { } esser)
        {
            return esser;
        }

        // Slemstyrke, men 4UT kan ikke bruges: meld udgangen.
        if (Grænser.SpærSlem.Rummer(hp) && støtte >= Slem.StøtteVedSpærreåbning(åbning))
        {
            if (farve.ErMinor() && k.TreUtFremForMinor(farve, $"{hp} HP") is { } minorUt)
            {
                return minorUt;
            }

            if (k.Forslag(farve.Udgangstrin(), farve,
                $"{hp} HP og {støtte} {farve.Navn()}. Et svar på 4UT kunne skyde forbi 5 i trumf, så meld udgangen.") is { } iStedet)
            {
                return iStedet;
            }
        }

        if (Grænser.SpærUdgang.Rummer(hp) && støtte >= 3 && farve.ErMajor()
            && k.Forslag(4, farve, $"{hp} HP og {støtte} {farve.Navn()}. Makkers lange farve giver udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (hp >= Grænser.SpærUdgang.Min && h.HarHoldOveralt
            && k.Forslag(3, Farve.UT, $"{hp} HP og hold i alle farver. Makkers lange farve giver stikkene i 3ut.") is { } treUt)
        {
            return treUt;
        }

        // Spærrende hævninger: jo mere støtte, jo højere — uanset styrken.
        if (støtte >= 4 && Grænser.SpærHævning.Rummer(hp) && farve.ErMajor()
            && k.Forslag(4, farve,
                $"{støtte} {farve.Navn()} over for makkers seksfarve. Hæv helt op og tag pladsen fra modparten.") is { } spærUdgang)
        {
            return spærUdgang;
        }

        // Hævningen må ikke gå over udgangen.
        if (støtte >= 3 && Grænser.SpærHævning.Rummer(hp) && åbning.Trin < farve.Udgangstrin()
            && k.Forslag(åbning.Trin + 1, farve,
                $"{støtte} {farve.Navn()} og {hp} HP. Hæv ét trin for at tage plads fra modparten.") is { } spær)
        {
            return spær;
        }

        return k.Pas($"{hp} HP og {støtte} {farve.Navn()}. Makker har vist en svag hånd — lad det stå.");
    }

    // ---- 1 i farve -----------------------------------------------------

    private static Meldingsforslag PåÉnIFarve(Meldekontekst k, Farve åbning)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (hp < Grænser.SvarSvag.Min)
        {
            return k.Pas($"Kun {hp} HP. Der skal {Grænser.SvarSvag.Min} til for at svare.");
        }

        int medFordeling = hp + h.Fordelingspoint;
        int støtte = h.Længde(åbning);

        if (åbning.ErMajor())
        {
            if (StøtteSvarIMajor(k, åbning, hp, medFordeling, støtte) is { } støttesvar)
            {
                return støttesvar;
            }
        }

        // Ny major på 1-trinnet — billigst muligt, så makker kan nå at svare.
        if (h.BedsteMajorAtMelde(4) is { } major && major != åbning
            && k.Forslag(1, major, $"{hp} HP og {h.Længde(major)} {major.Navn()}. Vis farven på 1-trinnet: det er billigt, leder efter fit i major og holder auktionen i gang.") is { } nyMajor)
        {
            return nyMajor;
        }

        // 1♦ over 1♣. Med støtte og 6-9 hæves der i stedet.
        if (åbning == Farve.Klør && h.Længde(Farve.Ruder) >= 4 && (støtte < 4 || medFordeling > Grænser.SvarSvag.Max)
            && k.Forslag(1, Farve.Ruder, $"{hp} HP og {h.Længde(Farve.Ruder)} ruder. Vis farven på 1-trinnet.") is { } ruder)
        {
            return ruder;
        }

        // Ny farve på 2-trinnet kræver mere.
        if (hp >= Grænser.SvarInviterende.Min)
        {
            foreach (var farve in h.FarverMedMindst(4))
            {
                if (farve == åbning)
                {
                    continue;
                }

                // Hjerter over spar kræver femfarve, ellers bliver 2-trinnet for dyrt.
                if (farve == Farve.Hjerter && åbning == Farve.Spar && h.Længde(farve) < 5)
                {
                    continue;
                }

                if (k.Forslag(2, farve,
                    $"{hp} HP og {h.Længde(farve)} {farve.Navn()}. Ny farve på 2-trinnet lover mindst {Grænser.SvarInviterende.Min} point.") is { } toTrin)
                {
                    return toTrin;
                }
            }
        }

        if (åbning.ErMinor() && støtte >= 4)
        {
            var styrke = Grænser.SvarstyrkeFor(medFordeling);

            if (styrke == Svarstyrke.Udgang && h.ErJævn
                && k.TreUtFremForMinor(åbning, $"{hp} HP og jævn hånd") is { } treUt)
            {
                return treUt;
            }

            // Udgangsstyrke uden en 3UT-melding: en ny farve holder meldingerne i gang.
            if (styrke == Svarstyrke.Udgang && hp >= Grænser.SvarInviterende.Min
                && UdgangskravNyFarve(k, åbning) is { } krav)
            {
                return krav;
            }

            if (styrke >= Svarstyrke.Inviterende && !h.ErJævn
                && InviterendeHævning(k, åbning, støtte, medFordeling) is { } invit)
            {
                return invit;
            }

            // Kun den svage hånd hæver til 2.
            if (styrke == Svarstyrke.Svag && SimpelHævning(k, åbning, støtte, medFordeling) is { } simpel)
            {
                return simpel;
            }
        }

        if (Grænser.SvarUdgang.Rummer(hp) && h.ErJævn
            && k.Forslag(3, Farve.UT, $"{hp} HP og jævn fordeling. Der er udgang, og ingen farve at spille den i.") is { } udgangUt)
        {
            return udgangUt;
        }

        if (hp >= Grænser.SvarToUt.Min && h.ErJævn
            && k.Forslag(2, Farve.UT, $"{hp} HP og jævn fordeling. 2UT inviterer til 3UT.") is { } invitUt)
        {
            return invitUt;
        }

        if (k.Forslag(1, Farve.UT, $"{hp} HP og intet bedre at melde. 1UT viser {Grænser.SvarSvag} HP og holder meldingerne i gang.") is { } etUt)
        {
            return etUt;
        }

        return k.Pas($"{hp} HP, men modparten har taget pladsen. Pas.");
    }

    /// <summary>
    /// Hævninger efter 1♥ og 1♠. Tre kort støtter 1♠, mens 1♥ helst kræver fire.
    /// Med kun tre kort og udgangsstyrke meldes der en ny farve først.
    /// </summary>
    private static Meldingsforslag? StøtteSvarIMajor(
        Meldekontekst k, Farve åbning, int hp, int medFordeling, int støtte)
    {
        var h = k.Hånd;
        var styrke = Grænser.SvarstyrkeFor(medFordeling);

        // 1♠ lover fem, så tre trumfer er støtte. 1♥ lover kun fire: med tre hjertere og
        // fire spar meldes spar først.
        if (støtte < 3 || (støtte == 3 && åbning == Farve.Hjerter && h.Længde(Farve.Spar) >= 4))
        {
            return null;
        }

        // Splinter går forud for Stenberg, når hånden har en kortfarve og ikke for meget.
        if (Splinter.Svar(k, åbning) is { } splinter)
        {
            return splinter;
        }

        // Stenbergs 2ut: udgangskrav med ægte støtte.
        if (Grænser.Stenberg.Rummer(hp) && støtte >= 4
            && k.Forslag(2, Farve.UT,
                $"{hp} HP og {støtte} {åbning.Navn()}. Stenbergs 2UT er udgangskrav og spørger efter makkers kortfarve.") is { } stenberg)
        {
            return stenberg;
        }

        // Spærrende hævning til udgang: masser af trumf, men få point.
        if (støtte >= 5 && Grænser.SvarSvag.Rummer(hp) && !h.ErJævn
            && k.Forslag(4, åbning,
                $"{støtte} {åbning.Navn()} og en skæv hånd med kun {hp} HP. Hæv til udgang og tag pladsen fra modparten.") is { } spær)
        {
            return spær;
        }

        if (støtte >= 4 && styrke == Svarstyrke.Inviterende
            && InviterendeHævning(k, åbning, støtte, medFordeling) is { } invit)
        {
            return invit;
        }

        // Med kun tre korts støtte tæller honnørpoint: 6-9 hæver, med mere vises en
        // ny farve først.
        if (støtte == 3)
        {
            return hp < Grænser.SvarInviterende.Min ? SimpelHævning(k, åbning, støtte, hp) : null;
        }

        if (styrke == Svarstyrke.Svag && SimpelHævning(k, åbning, støtte, medFordeling) is { } simpel)
        {
            return simpel;
        }

        if (støtte >= 4 && styrke == Svarstyrke.Udgang
            && k.Forslag(4, åbning, $"{støtte} {åbning.Navn()} og {Pointtal.Af(medFordeling, h)}. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        return null;
    }

    /// <summary>
    /// Ny farve med udgangsstyrke, når minorstøtten ikke har sin egen melding og
    /// der ingen firfarve er ved siden af: den anden minor går forud for majorerne,
    /// så makker ikke tror på en majorfit.
    /// </summary>
    private static Meldingsforslag? UdgangskravNyFarve(Meldekontekst k, Farve åbning)
    {
        var h = k.Hånd;
        var farve = Farver.Kulører
            .Where(f => f != åbning)
            .OrderByDescending(f => h.Længde(f) >= 3)
            .ThenByDescending(f => f.ErMinor())
            .ThenByDescending(h.Længde)
            .ThenBy(f => f)
            .First();

        return k.BilligsteBud(farve) is { Trin: <= 2 } bud
            ? k.Forslag(bud, $"{h.Honnørpoint} HP og støtte i {åbning.Navn()}. En ny farve kræver, at makker melder igen.")
            : null;
    }

    /// <summary>2 i åbningsfarven: den simple hævning, som viser en svag hånd med støtte.</summary>
    private static Meldingsforslag? SimpelHævning(Meldekontekst k, Farve åbning, int støtte, int medFordeling) =>
        k.Forslag(2, åbning,
            $"{støtte} {åbning.Navn()} og {Pointtal.Af(medFordeling, k.Hånd)}. En simpel hævning viser {Grænser.SvarSvag}.");

    /// <summary>3 i åbningsfarven: den inviterende hævning.</summary>
    private static Meldingsforslag? InviterendeHævning(Meldekontekst k, Farve åbning, int støtte, int medFordeling) =>
        k.Forslag(3, åbning,
            $"{støtte} {åbning.Navn()} og {Pointtal.Af(medFordeling, k.Hånd)}. 3{åbning.Symbol()} inviterer til udgang ({Grænser.SvarInviterende}).");
}
