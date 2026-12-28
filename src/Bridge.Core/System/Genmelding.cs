namespace Bridge.Core;

/// <summary>Åbnerens anden melding — svaret på makkers svar.</summary>
public static class Genmelding
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        if (k.MitFørsteBud is not { } åbning || k.MakkersSidsteBud is not { } svar)
        {
            return k.Pas("Makker har ikke meldt endnu, og der er ikke mere at fortælle.");
        }

        if (åbning.Farve == Farve.UT)
        {
            return EfterUtÅbning(k, åbning, svar);
        }

        if (åbning is { Trin: 2, Farve: Farve.Klør })
        {
            return EfterKravåbning(k, svar);
        }

        if (åbning.Trin >= 2)
        {
            return k.Pas("Åbningen har allerede beskrevet hånden — svag med en lang farve. Lad makker bestemme.");
        }

        return EfterÉnIFarve(k, åbning.Farve, svar);
    }

    // ---- Efter 1UT og 2UT ----------------------------------------------

    private static Meldingsforslag EfterUtÅbning(Meldekontekst k, Melding åbning, Melding svar)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        int grundtrin = åbning.Trin; // 1UT svares på 2-trinnet, 2UT på 3-trinnet

        if (UtKonventioner.ErStayman(svar, grundtrin)
            && UtKonventioner.SvarPåStayman(k, grundtrin) is { } stayman)
        {
            return stayman;
        }

        if (UtKonventioner.ErOverføringTil(svar, grundtrin) is { } mål
            && UtKonventioner.AcceptOverføring(k, grundtrin, mål) is { } accept)
        {
            return accept;
        }

        // 2♠ efter 1UT viser fem-fem i minorfarverne; vælg den længste.
        if (grundtrin == 1 && svar is { Trin: 2, Farve: Farve.Spar })
        {
            var minor = h.Åbningsminor();
            if (k.Forslag(3, minor,
                $"Makker har fem-fem i minorfarverne. Med {h.Længde(minor)} {minor.Navn()} er det den bedste af dem.") is { } valgt)
            {
                return valgt;
            }
        }

        // 3♣/3♦ over 1UT er naturligt med en lang minor og udgangsstyrke.
        if (grundtrin == 1 && svar.Trin == 3 && svar.Farve.ErMinor()
            && k.Forslag(3, Farve.UT, $"Makker har en lang {svar.Farve.Navn()} og udgangsstyrke. 3UT.") is { } minorUdgang)
        {
            return minorUdgang;
        }

        // Kvantitativt 4UT.
        if (svar == Slem.Esspørgsmål)
        {
            if (hp >= (grundtrin == 1 ? Grænser.EtUt.Max : Grænser.ToUt.Max)
                && k.Forslag(6, Farve.UT, $"{hp} point er toppen af åbningen. Meld lilleslem.") is { } slem)
            {
                return slem;
            }

            return k.Pas($"{hp} point er ikke toppen. 4UT bliver stående.");
        }

        // Invitationer i utrumf.
        if (grundtrin == 1 && svar == Melding.Bud(2, Farve.UT))
        {
            if (hp >= Grænser.TagUtInvitation(grundtrin) && k.Forslag(grundtrin + 2, Farve.UT,
                $"{hp} point er toppen af åbningen. Tag imod invitationen.") is { } tag)
            {
                return tag;
            }

            return k.Pas($"{hp} point er bunden af åbningen. Afslå invitationen.");
        }

        if (svar.Farve == Farve.UT && svar.Trin >= grundtrin + 2)
        {
            return k.Pas($"Makker har placeret kontrakten. Med {hp} point er der ikke mere at sige.");
        }

        return k.Pas($"Makker har beskrevet hånden, og {hp} point ændrer det ikke.");
    }

    // ---- Efter 2♣ -------------------------------------------------------

    private static Meldingsforslag EfterKravåbning(Meldekontekst k, Melding svar)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        bool ventesvar = svar is { Trin: 2, Farve: Farve.Ruder };

        // Et positivt svar viser en farve: hæv den med fit.
        if (!ventesvar && svar.Farve.ErKulør() && h.Længde(svar.Farve) >= 3
            && k.Forslag(svar.Trin + 1, svar.Farve,
                $"{h.Længde(svar.Farve)} {svar.Farve.Navn()} er fit for makkers positive svar. Hæv farven — 2♣ er udgangskrav.") is { } fit)
        {
            return fit;
        }

        if (h.ErJævn)
        {
            // Efter 2♦ er 2UT 22-24 og 3UT 25-27; efter et positivt svar er
            // UT-meldingerne naturlige med samme styrke.
            if (hp >= Grænser.ToKlørTreUt.Min && k.Forslag(3, Farve.UT,
                $"{hp} point og jævn fordeling. 3UT viser {Grænser.ToKlørTreUt}.") is { } treUt)
            {
                return treUt;
            }

            if (k.Forslag(2, Farve.UT, $"{hp} point og jævn fordeling. 2UT efter 2♣ viser {Grænser.ToKlørToUt}.") is { } toUt)
            {
                return toUt;
            }

            if (k.Forslag(3, Farve.UT, $"{hp} point og jævn fordeling. 3UT er udgangen.") is { } udgang)
            {
                return udgang;
            }
        }

        var lang = h.LængsteFarve;
        if (k.Forslag(2, lang, $"{hp} point og {h.Længde(lang)} {lang.Navn()}. Vis farven.") is { } billigt)
        {
            return billigt;
        }

        if (k.BilligsteBud(lang) is { } bud && k.Forslag(bud, $"{hp} point og {h.Længde(lang)} {lang.Navn()}.") is { } højere)
        {
            return højere;
        }

        return k.Pas("Der er ikke plads til mere.");
    }

    // ---- Efter en åbning på 1-trinnet i farve ---------------------------

    private static Meldingsforslag EfterÉnIFarve(Meldekontekst k, Farve min, Melding svar)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        // Stenbergs 2ut: makker har udgangskrav og ægte støtte, og spørger til
        // min fordeling.
        // Efter en farveindmelding er 2ut derimod naturligt og besvares som et UT-svar.
        if (min.ErMajor() && svar is { Trin: 2, Farve: Farve.UT } && !Konkurrence.ErNaturligtToUtSvar(k))
        {
            return EfterStenberg(k, min, hp);
        }

        // Makker har støttet min farve. I konkurrence er den billigste hævning simpel,
        // også på 3-trinnet; kun et spring over den er spærrende.
        bool overBilligste = svar.Farve == min && svar.Trin > BilligsteHævningstrin(k, min, svar);

        if (overBilligste && svar.Trin == 3 && k.ModpartHarBudt)
        {
            int samletKonkurrence = hp + h.Fordelingspoint;

            if (samletKonkurrence >= Grænser.FortsætTilUdgang)
            {
                if (min.ErMinor() && k.TreUtFremForMinor(min, $"{samletKonkurrence} point med fordeling") is { } treUt)
                {
                    return treUt;
                }

                if (k.Forslag(min.Udgangstrin(), min,
                    $"{samletKonkurrence} point med fordeling over for makkers spærrende spring i {min.Navn()}. Meld udgangen.") is { } udgang)
                {
                    return udgang;
                }
            }

            return k.Pas($"{samletKonkurrence} point med fordeling. Makkers spring i {min.Navn()} er spærrende — lad det stå.");
        }

        if (svar.Farve == min)
        {
            // Uden modpart er 3 i farven altid et spring og dermed en invitation.
            return EfterStøtte(k, min, svar, overBilligste && svar.Trin == 3, hp + h.Fordelingspoint);
        }

        // Makker har meldt utrumf.
        if (svar.Farve == Farve.UT)
        {
            return EfterUtSvar(k, min, svar, hp);
        }

        // Makker har meldt en ny farve. Støtte går forud for alt andet.
        if (h.Længde(svar.Farve) >= 4)
        {
            int samlet = hp + h.Fordelingspoint;
            int udgang = svar.Farve.Udgangstrin();

            var styrke = Grænser.GenmeldingsstyrkeFor(samlet);

            if (styrke == Genmeldingsstyrke.Stærk && k.Forslag(udgang, svar.Farve,
                $"{samlet} point med fordeling og {h.Længde(svar.Farve)} {svar.Farve.Navn()}. Meld udgangen.") is { } tilUdgang)
            {
                return tilUdgang;
            }

            if (styrke >= Genmeldingsstyrke.Mellem && k.Forslag(svar.Trin + 2, svar.Farve,
                $"{samlet} point med fordeling og {h.Længde(svar.Farve)} {svar.Farve.Navn()}. Springhævning inviterer til udgang.") is { } spring)
            {
                return spring;
            }

            if (k.Forslag(svar.Trin + 1, svar.Farve,
                $"{h.Længde(svar.Farve)} {svar.Farve.Navn()} og {hp} point. En simpel hævning viser en minimumsåbning.") is { } simpel)
            {
                return simpel;
            }
        }

        // Sekskortfarve genmeldes.
        if (h.Længde(min) >= 6)
        {
            if (hp >= Grænser.GenmeldingMellem.Min && k.BilligsteBud(min) is { } billigst && billigst.Trin < 7
                && k.Forslag(billigst.Trin + 1, min,
                    $"{h.Længde(min)} {min.Navn()} og {hp} point. Springgenmelding viser en god åbning.") is { } spring)
            {
                return spring;
            }

            if (k.BilligsteBud(min) is { } bud
                && k.Forslag(bud, $"{h.Længde(min)} {min.Navn()} og {hp} point. Genmeld farven.") is { } genmeld)
            {
                return genmeld;
            }
        }

        // En anden firfarve kan vises, hvis den kan nås billigt.
        foreach (var anden in h.FarverMedMindst(4))
        {
            if (anden == min || anden == svar.Farve)
            {
                continue;
            }

            // En reversering er en ny farve der både rangerer højere end
            // åbningsfarven og skal meldes på et højere trin — så makker ikke
            // kan vende tilbage til den første farve uden at gå et trin op.
            bool reversering = anden > min && k.BilligsteBud(anden) is { Trin: > 1 };
            if (reversering && hp < Grænser.GenmeldingMellem.Min)
            {
                continue;
            }

            if (k.BilligsteBud(anden) is { } bud && k.Forslag(bud,
                reversering
                    ? $"{hp} point og {h.Længde(anden)} {anden.Navn()}. Reversering viser en ekstra god åbning."
                    : $"{h.Længde(anden)} {anden.Navn()} ved siden af {min.Navn()}. Vis den anden farve.") is { } nyFarve)
            {
                return nyFarve;
            }
        }

        // Ellers utrumf i den styrke hånden har.
        if (hp >= Grænser.GenmeldingToUt.Min && k.Forslag(2, Farve.UT, $"{hp} point og jævn hånd. 2UT viser {Grænser.GenmeldingToUt}.") is { } toUt)
        {
            return toUt;
        }

        if (k.BilligsteBud(Farve.UT) is { } utBud && utBud.Trin <= 2
            && k.Forslag(utBud, $"{hp} point og ingen bedre beskrivelse. {utBud} viser en minimumsåbning.") is { } ut)
        {
            return ut;
        }

        return k.Pas($"{hp} point og alt er fortalt.");
    }

    /// <summary>
    /// Svaret på Stenbergs 2ut. En kort farve er det mest værd at fortælle om,
    /// for det er dér makkers tabere kan trumfes af. Uden kortfarve viser 3 i
    /// majoren en ekstra god åbning og 4 i majoren et minimum.
    /// </summary>
    private static Meldingsforslag EfterStenberg(Meldekontekst k, Farve trumf, int hp)
    {
        var h = k.Hånd;

        if (h.Kortfarve(trumf) is { } kort)
        {
            bool renonce = h.Længde(kort) == 0;

            // Renoncen vises på 4-trinnet, men kun hvis det ikke løfter
            // kontrakten over udgangen i trumffarven.
            if (renonce && Melding.Bud(4, kort) < Melding.Bud(4, trumf)
                && k.Forslag(4, kort, $"Renonce i {kort.Navn()}. Det er det vigtigste makker kan få at vide.") is { } fireKort)
            {
                return fireKort;
            }

            if (k.Forslag(3, kort,
                $"{(renonce ? "Renonce" : "Singleton")} i {kort.Navn()}. Kortfarven vises frem for styrken.") is { } treKort)
            {
                return treKort;
            }
        }

        if (hp >= Grænser.StenbergStærk && k.Forslag(3, trumf,
            $"{hp} point og ingen kortfarve. 3{trumf.Symbol()} viser en åbning i den gode ende.") is { } stærk)
        {
            return stærk;
        }

        if (k.Forslag(4, trumf,
            $"{hp} point og ingen kortfarve. 4{trumf.Symbol()} viser en minimumsåbning.") is { } minimum)
        {
            return minimum;
        }

        return k.Pas("Der er ikke plads til at svare på Stenberg.");
    }

    /// <summary>Det laveste trin makker kunne have hævet til, da han meldte <paramref name="svar"/>.</summary>
    private static int BilligsteHævningstrin(Meldekontekst k, Farve min, Melding svar)
    {
        var før = k.Auktion.Poster
            .TakeWhile(p => p.Position != k.Makker || p.Melding != svar)
            .Last(p => p.Melding.ErBud)
            .Melding;

        return Melding.Bud(før.Trin, min) > før ? før.Trin : før.Trin + 1;
    }

    private static Meldingsforslag EfterStøtte(Meldekontekst k, Farve min, Melding svar, bool invitation, int samlet)
    {
        int udgang = min.Udgangstrin();

        if (svar.Trin >= udgang)
        {
            return k.Pas("Makker har meldt udgangen. Lad den stå.");
        }

        // Elleve stik i en minor er sværere end ni i utrumf.
        if (min.ErMinor() && samlet >= Grænser.MinorTilTreUt
            && k.TreUtFremForMinor(min, $"{samlet} point med fordeling") is { } treUt)
        {
            return treUt;
        }

        // Makker inviterede med et spring til 3-trinnet.
        if (invitation)
        {
            if (samlet >= Grænser.TagInvitation && k.Forslag(udgang, min,
                $"{samlet} point med fordeling over for en invitation. Meld udgangen.") is { } tag)
            {
                return tag;
            }

            return k.Pas($"Kun {samlet} point med fordeling. Afslå invitationen.");
        }

        // Simpel hævning: makker har 6-9.
        var styrke = Grænser.GenmeldingsstyrkeFor(samlet);

        if (styrke == Genmeldingsstyrke.Stærk && k.Forslag(udgang, min,
            $"{samlet} point med fordeling. Selv over for en simpel hævning er der udgang.") is { } udgangsbud)
        {
            return udgangsbud;
        }

        if (styrke >= Genmeldingsstyrke.Mellem && k.Forslag(svar.Trin + 1, min,
            svar.Trin + 1 >= udgang
                ? $"{samlet} point med fordeling er ekstra styrke. Meld udgangen."
                : $"{samlet} point med fordeling. Inviter til udgang.") is { } invit)
        {
            return invit;
        }

        return k.Pas($"{samlet} point med fordeling over for makkers {Grænser.SvarSvag}. Der er ikke udgang.");
    }

    private static Meldingsforslag EfterUtSvar(Meldekontekst k, Farve min, Melding svar, int hp)
    {
        var h = k.Hånd;

        if (svar.Trin >= 3)
        {
            return k.Pas("Makker har meldt udgangen i utrumf.");
        }

        if (svar.Trin == 2)
        {
            if (hp >= Grænser.TagInvitation && k.Forslag(3, Farve.UT, $"{hp} point over for en invitation. Meld udgangen.") is { } udgang)
            {
                return udgang;
            }

            return k.Pas($"{hp} point er ikke nok til at tage imod invitationen.");
        }

        // Makker svarede 1UT med 6-9.
        if (hp >= Grænser.GenmeldingToUt.Min && k.Forslag(2, Farve.UT, $"{hp} point og jævn hånd. 2UT viser {Grænser.GenmeldingToUt} og inviterer.") is { } toUt)
        {
            return toUt;
        }

        if (h.Længde(min) >= 6)
        {
            if (hp >= Grænser.GenmeldingMellem.Min && k.Forslag(3, min,
                $"{h.Længde(min)} {min.Navn()} og {hp} point. Springgenmelding inviterer.") is { } spring)
            {
                return spring;
            }

            if (k.Forslag(2, min, $"{h.Længde(min)} {min.Navn()}. Genmeld farven — makker har kun {Grænser.SvarSvag}.") is { } genmeld)
            {
                return genmeld;
            }
        }

        foreach (var anden in h.FarverMedMindst(4))
        {
            if (anden == min)
            {
                continue;
            }

            if (k.BilligsteBud(anden) is { Trin: <= 2 } bud
                && k.Forslag(bud, $"{h.Længde(anden)} {anden.Navn()} ved siden af {min.Navn()}.") is { } nyFarve)
            {
                return nyFarve;
            }
        }

        return k.Pas($"{hp} point og en jævn hånd. 1UT er et fint sted at stoppe.");
    }
}
