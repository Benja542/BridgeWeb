namespace Bridge.Core;

/// <summary>
/// Esspørgsmål med 4ut efter 1430-skalaen. Nøglekortene er de fire esser plus
/// trumfkongen, og svarene er:
/// 5♣ = 1 eller 4, 5♦ = 0 eller 3, 5♥ = 2 uden trumfdame, 5♠ = 2 med trumfdame.
/// </summary>
public static class Slem
{
    public static readonly Melding Esspørgsmål = Melding.Bud(4, Farve.UT);

    public static readonly Melding Kongespørg = Melding.Bud(5, Farve.UT);

    /// <summary>
    /// 5UT og det følgende. Svaret er den billigste sidekonge under 6 i trumf,
    /// ellers 6 i trumf; spørgeren melder storslem med mindst to sidekonger.
    /// </summary>
    public static Meldingsforslag? Kongeforløb(Meldekontekst k)
    {
        if (k.MakkersSeneste is not { ErBud: true } makkers || Trumf(k) is not { } trumf)
        {
            return null;
        }

        var sidefarver = Farver.Kulører.Where(f => f != trumf).ToList();
        bool HarKonge(Farve f) => k.Hånd.IFarve(f).Any(c => c.Værdi == KortVærdi.Konge);

        // Makker spørger efter konger (jeg har netop vist mine nøglekort).
        if (makkers == Kongespørg && k.MitSidsteBud is { Trin: 5 } mit && mit.Farve.ErKulør())
        {
            foreach (var f in sidefarver.Where(HarKonge).OrderBy(f => f))
            {
                var bud = Melding.Bud(6, f);
                if (bud < Melding.Bud(6, trumf) && k.Forslag(bud, $"Konge i {f.Navn()}.") is { } svar)
                {
                    return svar;
                }
            }

            return k.Forslag(6, trumf, "Ingen sidekonge at vise under lilleslem.");
        }

        // Makker har svaret på mit kongespørgsmål.
        if (k.MitSidsteBud == Kongespørg && makkers.Trin == 6)
        {
            var konger = sidefarver.Where(HarKonge).ToHashSet();
            if (makkers.Farve != trumf && makkers.Farve.ErKulør())
            {
                konger.Add(makkers.Farve);
            }

            if (konger.Count >= (makkers.Farve == trumf ? 3 : 2)
                && k.Forslag(7, trumf, $"Alle nøglekort, trumfdamen og {konger.Count} sidekonger. Meld storeslem.") is { } stor)
            {
                return stor;
            }

            return makkers.Farve == trumf
                ? k.Pas("Lilleslem er nok.")
                : k.Forslag(6, trumf, "Ikke nok til storeslem. Spil lilleslem.");
        }

        return null;
    }

    /// <summary>Er makkers seneste melding et esspørgsmål med aftalt trumf?</summary>
    public static bool ErEsspørgsmål(Meldekontekst k) =>
        k.MakkersSeneste == Esspørgsmål && Trumf(k) is not null;

    /// <summary>Svaret på 4ut ud fra antal nøglekort.</summary>
    public static Meldingsforslag Svar(Meldekontekst k)
    {
        if (Trumf(k) is not { } trumf)
        {
            return k.Pas("Der er ikke aftalt nogen trumf at svare på esspørgsmålet i.");
        }

        int nøgler = k.Hånd.Nøglekort(trumf);
        bool dame = k.Hånd.HarTrumfdame(trumf);

        var (bud, tekst) = nøgler switch
        {
            1 or 4 => (Melding.Bud(5, Farve.Klør), $"{nøgler} nøglekort"),
            0 or 3 => (Melding.Bud(5, Farve.Ruder), $"{nøgler} nøglekort"),
            // I 1430 betyder 5♥/5♠ "2 eller 5" nøglekort: fem (alle fire esser og
            // trumfkongen) meldes som to, og makker skelner med sine egne nøglekort.
            2 or 5 => dame
                ? (Melding.Bud(5, Farve.Spar), $"{nøgler} nøglekort og trumfdamen")
                : (Melding.Bud(5, Farve.Hjerter), $"{nøgler} nøglekort uden trumfdamen"),
            _ => throw new InvalidOperationException($"Nøglekort kan kun være 0 til 5, ikke {nøgler}."),
        };

        return k.Forslag(bud, $"{tekst} med {trumf.Navn()} som trumf.")
            ?? k.Pas("Der er ikke plads til at svare på esspørgsmålet.");
    }

    /// <summary>
    /// Hvor mange nøglekort makker har ud fra svaret. 5♣ (1 eller 4), 5♦ (0
    /// eller 3) og 5♥/5♠ (2 eller 5) er tvetydige; her regnes forsigtigt med det lave tal. Overloaden
    /// der kender point vælger det høje tal, når det lave er umuligt.
    /// </summary>
    public static int MakkersNøglekort(Melding svar) => svar.Farve switch
    {
        Farve.Klør => 1,
        Farve.Ruder => 0,
        _ => 2,
    };

    /// <summary>
    /// Som <see cref="MakkersNøglekort(Melding)"/>, men tvetydigheden afgøres med
    /// point: det høje tal (4 eller 3) vælges, når det lave er umuligt. Det lave er
    /// umuligt, når modparten skulle have flere nøglekort, end de har point til
    /// (es = 4, konge = 3) efter 40 − egne point − makkers viste minimum — eller
    /// når det høje ville give flere end fem nøglekort tilsammen.
    /// </summary>
    public static int MakkersNøglekort(Melding svar, Hånd hånd, Farve trumf, int makkersMinimum)
    {
        int lav = MakkersNøglekort(svar);
        if (svar.Farve is not (Farve.Klør or Farve.Ruder or Farve.Hjerter or Farve.Spar))
        {
            return lav;
        }

        // Alle tre tvetydigheder ligger tre fra hinanden: 1/4, 0/3 og 2/5.
        int høj = lav + 3;
        int mine = hånd.Nøglekort(trumf);
        bool harTrumfkonge = trumf.ErKulør() && hånd.IFarve(trumf).Any(kort => kort.Værdi == KortVærdi.Konge);

        if (mine + høj > 5)
        {
            return lav;
        }

        // Nøglekort hos modparten hvis makker kun har det lave tal.
        int mangler = 5 - mine - lav;
        int behov = mangler <= 0
            ? 0
            : harTrumfkonge ? 4 * mangler : 3 + 4 * (mangler - 1);
        int tilbage = 40 - hånd.Honnørpoint - makkersMinimum;

        return behov > tilbage ? høj : lav;
    }

    /// <summary>
    /// Efter makkers svar på 4ut: tæl nøglekortene sammen og placer kontrakten.
    /// Mangler der to, standses der på 5-trinnet.
    /// </summary>
    public static Meldingsforslag EfterSvar(Meldekontekst k)
    {
        if (k.MakkersSidsteBud is not { } svar)
        {
            return k.Pas("Makker har ikke svaret på esspørgsmålet endnu.");
        }

        var trumf = Trumf(k) ?? k.Hånd.LængsteFarve;

        int mine = k.Hånd.Nøglekort(trumf);
        int ialt = mine + MakkersNøglekort(svar, k.Hånd, trumf, Konkurrence.MakkersMinimum(k));

        // Alle nøglekort og trumfdamen: spørg efter konger med storslem for øje.
        bool dame = k.Hånd.HarTrumfdame(trumf) || svar.Farve == Farve.Spar;
        if (ialt >= 5 && dame && k.Hånd.SamledePoint + Konkurrence.MakkersMinimum(k) >= Grænser.Kongespørg
            && k.Forslag(Kongespørg, "Alle nøglekort og trumfdamen. 5UT spørger efter konger.") is { } konger)
        {
            return konger;
        }

        if (ialt >= 4
            && k.Forslag(6, trumf, $"{ialt} af de fem nøglekort. Meld lilleslem.") is { } slem)
        {
            return slem;
        }

        int udgang = Math.Max(5, trumf.Udgangstrin());

        if (k.Forslag(udgang, trumf,
            $"Kun {ialt} nøglekort — der mangler to. Stands på {udgang}{trumf.Symbol()}.") is { } stop)
        {
            return stop;
        }

        return k.Pas($"{ialt} nøglekort, og der er ikke plads til at rette kontrakten.");
    }

    /// <summary>Svag to (ikke 2♣, som er kravåbning) og spærreåbninger på 3-trinnet og derover.</summary>
    private static bool ErSpærreåbning(Melding åbning) =>
        åbning is { Trin: >= 2 } && åbning.Farve.ErKulør() && åbning is not { Trin: 2, Farve: Farve.Klør };

    /// <summary>
    /// Støtte der skal til for at gøre åbnerens farve til trumf: tre kort over
    /// for en svag to (seks kort), to over for en spærring på 3-trinnet (syv kort).
    /// </summary>
    public static int StøtteVedSpærreåbning(Melding åbning) => åbning.Trin == 2 ? 3 : 2;

    /// <summary>
    /// Den farve de to hænder har aftalt som trumf: den senest støttede farve.
    /// </summary>
    public static Farve? Trumf(Meldekontekst k)
    {
        var vores = k.Uforstyrret;

        if (vores is not null)
        {
            if (Aftaler.ErKvantitativ(vores))
            {
                return null;
            }

            if (Aftaler.AftaltMajor(vores) is { } aftalt)
            {
                return aftalt;
            }
        }

        // Kun naturlige bud før selve esspørgsmålet siger noget om trumfen.
        var kunstige = vores is null ? new HashSet<int>() : (IReadOnlySet<int>)Aftaler.Kunstige(vores);
        var natur = k.Auktion.Poster
            .Where(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas)
            .Select((p, i) => (Post: p, Indeks: i))
            .TakeWhile(x => x.Post.Melding != Esspørgsmål)
            .Where(x => x.Post.Melding.ErBud && !kunstige.Contains(x.Indeks))
            .Select(x => x.Post)
            .ToList();

        var mineBud = natur.Where(p => p.Position == k.Mig).Select(p => p.Melding).ToList();
        var makkersBud = natur.Where(p => p.Position == k.Makker).Select(p => p.Melding).ToList();

        // Stenbergs 2ut aftaler majoren som trumf med det samme.
        bool stenberg = !Konkurrence.ErNaturligtToUtSvar(k);

        if (stenberg && mineBud.FirstOrDefault() is { Trin: 1 } minÅbning && minÅbning.Farve.ErMajor()
            && makkersBud.Any(m => m is { Trin: 2, Farve: Farve.UT }))
        {
            return minÅbning.Farve;
        }

        if (stenberg && makkersBud.FirstOrDefault() is { Trin: 1 } makkersÅbning && makkersÅbning.Farve.ErMajor()
            && mineBud.Any(m => m is { Trin: 2, Farve: Farve.UT }))
        {
            return makkersÅbning.Farve;
        }

        // Spærreåbning: åbnerens farve er trumf, selv om makker aldrig har støttet
        // den og kun har meldt utrumf. Svareren kræver støtte nok til at tælle med.
        if (k.JegÅbnede && mineBud.FirstOrDefault() is { } minSpær && ErSpærreåbning(minSpær)
            && makkersBud.All(m => !m.Farve.ErKulør()))
        {
            return minSpær.Farve;
        }

        if (k.MakkerÅbnede && makkersBud.FirstOrDefault() is { } makkersSpær && ErSpærreåbning(makkersSpær)
            && k.Hånd.Længde(makkersSpær.Farve) >= StøtteVedSpærreåbning(makkersSpær))
        {
            return makkersSpær.Farve;
        }

        // En farve begge har budt er trumf.
        var mine = mineBud.Select(m => m.Farve).ToList();
        var makkers = makkersBud.Select(m => m.Farve).ToList();

        var fælles = makkers.LastOrDefault(f => f.ErKulør() && mine.Contains(f));
        if (fælles.ErKulør() && makkers.Contains(fælles) && mine.Contains(fælles))
        {
            return fælles;
        }

        // Ellers den sidst meldte naturlige farve før 4ut — begge spillere ser den ens.
        return natur.Count > 0 && natur[^1].Melding.Farve.ErKulør() && ErSpurgt(k)
            ? natur[^1].Melding.Farve
            : null;
    }

    /// <summary>
    /// Kan der spørges med 4UT, så alle svar der giver højst tre nøglekort i alt
    /// stadig lader 5 i trumf være meldbart (eller selv er 5 i trumf)?
    /// </summary>
    public static bool KanStandsePåFem(Hånd hånd, Farve trumf)
    {
        int mine = hånd.Nøglekort(trumf);
        var standsning = Melding.Bud(5, trumf);

        // Har jeg ikke selv trumfdamen, kan makker med to nøglekort svare 5♠.
        var medTo = hånd.HarTrumfdame(trumf) ? Farve.Hjerter : Farve.Spar;

        for (int makkers = 0; makkers <= 3 - mine; makkers++)
        {
            var svar = Melding.Bud(5, makkers switch
            {
                1 => Farve.Klør,
                2 => medTo,
                _ => Farve.Ruder,
            });

            if (standsning < svar)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Kan makker se at 4UT spørger med <paramref name="trumf"/> som trumf? Ellers
    /// må der ikke spørges, for så kan svaret og placeringen blive i en forkert farve.
    /// Der spørges heller ikke, hvis svaret kan skyde forbi 5 i trumf.
    /// </summary>
    public static bool MakkerVilForstå(Meldekontekst k, Farve trumf)
    {
        var auktion = new Auktion(k.Auktion.Giver);
        foreach (var post in k.Auktion.Poster)
        {
            auktion.Meld(post.Melding);
        }

        if (!auktion.ErLovlig(Esspørgsmål) || !KanStandsePåFem(k.Hånd, trumf))
        {
            return false;
        }

        auktion.Meld(Esspørgsmål);
        auktion.Meld(Melding.Pas);
        return Trumf(new Meldekontekst(auktion, k.Hånd, k.Zone)) == trumf;
    }

    private static bool ErSpurgt(Meldekontekst k) =>
        k.Auktion.Poster.Any(p => p.Position.SammeSide(k.Mig) && p.Melding == Esspørgsmål);
}
