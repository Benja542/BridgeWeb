namespace Bridge.Core;

/// <summary>
/// Tofarvemeldinger over en åbning på 1-trinnet i farve, mindst 5-5. Cuebid på
/// 2-trinnet (Michaels): over en minor begge majors, over en major den anden major
/// og en minor. 2UT: de to laveste umeldte farver.
/// </summary>
public static class Tofarver
{
    private static readonly Melding ToUt = Melding.Bud(2, Farve.UT);

    private static bool ErTofarve(Melding åbning, Melding bud) =>
        åbning is { Trin: 1 } && åbning.Farve.ErKulør()
        && (bud == ToUt || bud == Melding.Bud(2, åbning.Farve));

    /// <summary>De farver meldingen lover. Over en major lover cuebidet kun den anden major for sikkert.</summary>
    private static IReadOnlyList<Farve> Lovede(Farve åbning, Melding bud)
    {
        if (bud == ToUt)
        {
            return [.. Farver.Kulører.Where(f => f != åbning).OrderBy(f => f).Take(2)];
        }

        return åbning.ErMajor()
            ? [åbning == Farve.Hjerter ? Farve.Spar : Farve.Hjerter]
            : [Farve.Hjerter, Farve.Spar];
    }

    /// <summary>Tofarveindmeldingen, hvis hånden har den. Ellers null.</summary>
    public static Meldingsforslag? Indmeld(Meldekontekst k, Melding åbning)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var min = k.ViErIZonen ? Grænser.TofarveIZonen : Grænser.Tofarve;

        // Kun som første indsats over selve åbningen; senere forstår makker den ikke.
        if (åbning is not { Trin: 1 } || !åbning.Farve.ErKulør() || !min.Rummer(hp)
            || k.Auktion.Poster.Count(p => p.Melding.ErBud) != 1
            || k.Auktion.Poster.Any(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas))
        {
            return null;
        }

        var deres = åbning.Farve;
        var lange = Farver.Kulører.Where(f => f != deres && h.Længde(f) >= 5).ToList();

        if (lange.Count != 2 || lange.Sum(f => h.IFarve(f).Sum(c => c.Honnørpoint)) < 5)
        {
            return null;
        }

        var cue = Melding.Bud(2, deres);
        bool michaels = deres.ErMajor()
            ? lange.Contains(Lovede(deres, cue)[0]) && lange.Any(f => f.ErMinor())
            : lange.All(f => f.ErMajor());
        string farver = string.Join(" og ", lange.Select(f => f.Navn()));

        if (michaels)
        {
            return k.Forslag(cue, $"{hp} HP og fem-fem i {farver}. Tofarvemelding i modpartens farve (Michaels).");
        }

        return lange.All(Lovede(deres, ToUt).Contains)
            ? k.Forslag(ToUt, $"{hp} HP og fem-fem i {farver}. 2UT viser de to laveste umeldte farver.")
            : null;
    }

    /// <summary>Det videre forløb på den side der har meldt tofarven.</summary>
    public static Meldingsforslag? Fortsæt(Meldekontekst k)
    {
        var poster = k.Auktion.Poster;
        var åbning = poster.First(p => p.Melding.ErBud).Melding;
        var vores = poster.Where(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas).ToList();

        if (vores.Count == 0 || !vores[0].Melding.ErBud || !ErTofarve(åbning, vores[0].Melding)
            || poster.Where(p => p.Melding.ErBud).Skip(1).FirstOrDefault() != vores[0]
            || k.ModpartensSidsteBud is not { } deres)
        {
            return null;
        }

        // Kun hvis tofarven var vores første indsats direkte over åbningen eller svaret.
        bool egen = vores[0].Position == k.Mig;

        if (!egen && vores.Count == 1)
        {
            return Støt(k, åbning.Farve, vores[0].Melding, deres);
        }

        if (egen && vores.Count == 2)
        {
            return Uddyb(k, åbning.Farve, vores[0].Melding, vores[1].Melding);
        }

        return null;
    }

    /// <summary>Makker har meldt to farver: vælg den bedste, med spring efter styrke.</summary>
    private static Meldingsforslag Støt(Meldekontekst k, Farve deres, Melding tofarve, Melding sidste)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var lovede = Lovede(deres, tofarve);
        var bedst = lovede.OrderByDescending(h.Længde).ThenByDescending(f => f).First();
        bool fit = h.Længde(bedst) >= 3;
        int samlet = fit ? h.SamledePoint : hp;
        bool modpartenMeldte = k.Auktion.SidsteBud is { } top && top.Melding != tofarve;

        if (fit && bedst.ErMajor() && samlet >= 13
            && k.Forslag(4, bedst, $"{Pointtal.Af(samlet, h)} og fit i {bedst.Navn()}. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (samlet >= 15 && h.HarHold(deres) && k.Forslag(3, Farve.UT, $"{hp} HP og hold i {deres.Navn()}.") is { } treUt)
        {
            return treUt;
        }

        if (fit && samlet >= 10 && k.BilligsteBud(bedst) is { } billigst && billigst.Trin < bedst.Udgangstrin()
            && k.Forslag(billigst.Trin + 1, bedst, $"{Pointtal.Af(samlet, h)} og fit i {bedst.Navn()}. Spring inviterer.") is { } invit)
        {
            return invit;
        }

        if (modpartenMeldte)
        {
            return h.Længde(bedst) >= 4 && k.BilligsteBud(bedst) is { Trin: <= 3 } med
                && k.Forslag(med, $"{h.Længde(bedst)} {bedst.Navn()}. Konkurrer i makkers farve.") is { } konkurrer
                ? konkurrer
                : k.Pas("Modparten har meldt igen, og der er ikke nok til at gå videre.");
        }

        // Cuebid over en major med kun to kort i den anden major: spørg efter minoren.
        if (deres.ErMajor() && tofarve != ToUt && !fit
            && k.Forslag(2, Farve.UT, "Intet fit i majoren. 2UT spørger efter makkers minor.") is { } spørg)
        {
            return spørg;
        }

        return k.BilligsteBud(bedst) is { } bud
            && k.Forslag(bud, $"Makkers tofarvemelding er krav. {bedst.Navn()} er min bedste af dem.") is { } valg
            ? valg
            : k.Pas("Der er ikke plads til at vælge farve.");
    }

    private static Meldingsforslag Uddyb(Meldekontekst k, Farve deres, Melding tofarve, Melding makker)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (makker == ToUt && tofarve != ToUt)
        {
            var minor = h.Længde(Farve.Ruder) > h.Længde(Farve.Klør) ? Farve.Ruder : Farve.Klør;
            return k.BilligsteBud(minor) is { } bud
                && k.Forslag(bud, $"Min minor er {minor.Navn()}.") is { } vis
                ? vis
                : k.Pas("Der er ikke plads til at vise minoren.");
        }

        if (!makker.Farve.ErKulør() || h.Længde(makker.Farve) < 4 || makker.Trin >= makker.Farve.Udgangstrin())
        {
            return k.Pas("Makker har valgt. Lad det stå.");
        }

        bool inviterede = makker.Trin >= 3 && k.Auktion.Poster.Any(p => p.Melding == makker);

        if ((h.SamledePoint >= 19 || (inviterede && hp >= 11))
            && k.Forslag(makker.Farve.Udgangstrin(), makker.Farve, $"{hp} HP med to lange farver. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        return k.Pas($"{hp} HP. Makker har valgt. Lad det stå.");
    }

    /// <summary>Svareren over for modpartens tofarvemelding.</summary>
    public static Meldingsforslag? SvarImod(Meldekontekst k)
    {
        if (!k.MakkerÅbnede || k.JegHarBudt || k.Mine.Any(m => !m.ErPas)
            || k.MakkersFørsteBud is not { } åbning || k.Post(1) is not { } sidste
            || !sidste.Melding.ErBud || !ErTofarve(åbning, sidste.Melding)
            || k.Auktion.Poster.Count(p => p.Melding.ErBud) != 2
            || k.Modpartens.Count(p => !p.Melding.ErPas) != 1)
        {
            return null;
        }

        var h = k.Hånd;
        var min = åbning.Farve;
        int hp = h.Honnørpoint;
        int støtte = h.Længde(min);

        if (støtte >= Konkurrence.MindsteStøtte(min))
        {
            int samlet = h.SamledePoint;

            if (samlet >= 13 && min.ErMajor() && k.Forslag(4, min, $"{Pointtal.Af(samlet, h)} og støtte. Meld udgangen.") is { } udgang)
            {
                return udgang;
            }

            if (samlet >= 6 && k.BilligsteBud(min) is { Trin: <= 3 } billigst
                && k.Forslag(billigst.Trin + (samlet >= 10 && billigst.Trin < 3 ? 1 : 0), min,
                    $"{Pointtal.Af(samlet, h)} og støtte til {min.Navn()} over modpartens tofarvemelding.") is { } hæv)
            {
                return hæv;
            }
        }

        if (hp >= 10 && k.Forslag(Melding.Kontra,
            $"{hp} HP uden støtte. Dobling over tofarvemeldingen viser styrke.") is { } kontra)
        {
            return kontra;
        }

        return k.Pas($"{hp} HP. Ikke nok til at melde over modpartens tofarvemelding.");
    }
}
