namespace Bridge.Core;

/// <summary>
/// Esspørgsmål med 4ut efter 1430-skalaen. Nøglekortene er de fire esser plus
/// trumfkongen, og svarene er:
/// 5♣ = 1 eller 4, 5♦ = 0 eller 3, 5♥ = 2 uden trumfdame, 5♠ = 2 med trumfdame.
/// </summary>
public static class Slem
{
    public static readonly Melding Esspørgsmål = Melding.Bud(4, Farve.UT);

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
        var mineBud = k.Auktion.Fra(k.Mig).Where(m => m.ErBud).ToList();
        var makkersBud = k.Auktion.Fra(k.Makker).Where(m => m.ErBud).ToList();

        // Stenbergs 2ut aftaler majoren som trumf med det samme.
        if (mineBud.FirstOrDefault() is { Trin: 1 } minÅbning && minÅbning.Farve.ErMajor()
            && makkersBud.Any(m => m is { Trin: 2, Farve: Farve.UT }))
        {
            return minÅbning.Farve;
        }

        if (makkersBud.FirstOrDefault() is { Trin: 1 } makkersÅbning && makkersÅbning.Farve.ErMajor()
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

        // Ellers makkers farve, hvis jeg har ægte støtte i den.
        foreach (var farve in Enumerable.Reverse(makkers))
        {
            if (farve.ErKulør() && k.Hånd.Længde(farve) >= 4)
            {
                return farve;
            }
        }

        // Eller min egen lange farve, hvis makker har støttet den.
        foreach (var farve in Enumerable.Reverse(mine))
        {
            if (farve.ErKulør() && makkers.Contains(farve))
            {
                return farve;
            }
        }

        return null;
    }
}
