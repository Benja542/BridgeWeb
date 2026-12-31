namespace Bridge.Core;

/// <summary>
/// Udgangskrav (2♣-åbningen og de konventionelle krav): parret må ikke stoppe under udgang.
/// Eneste undtagelse er 2♣–2♦–2UT (22-24 jævn), som svareren må passe med 0-2 HP.
/// </summary>
public static class Kravauktion
{
    private static readonly Melding[] UtUndtagelsen =
    [
        Melding.Bud(2, Farve.Klør), Melding.Bud(2, Farve.Ruder), Melding.Bud(2, Farve.UT),
    ];

    /// <summary>Åbnede vores side med 2♣?</summary>
    public static bool ErKravauktion(Meldekontekst k) =>
        k.ViÅbnede && k.Auktion.Poster.First(p => p.Melding.ErBud).Melding is { Trin: 2, Farve: Farve.Klør };

    /// <summary>
    /// Må vi ikke passe på <paramref name="bud"/>? Ja i en kravauktion, så længe
    /// buddet er under udgang og vi ikke er i 2♣–2♦–2UT-undtagelsen.
    /// </summary>
    public static bool MåIkkePasse(Meldekontekst k, Melding bud)
    {
        if (!bud.ErBud || bud.Trin >= bud.Farve.Udgangstrin() || bud == Slem.Esspørgsmål)
        {
            return false;
        }

        if ((k.Uforstyrret is { } v && Aftaler.ErUdgangskrav(v)) || NyFarvePåTreTrin(k))
        {
            return true;
        }

        if (!ErKravauktion(k))
        {
            return false;
        }

        var vores = k.Auktion.Poster
            .Where(p => p.Position.SammeSide(k.Mig) && p.Melding.ErBud)
            .Select(p => p.Melding);

        return !vores.SequenceEqual(UtUndtagelsen);
    }

    /// <summary>Åbning, farveindmelding og svarerens nye farve billigst på 3-trinnet er udgangskrav.</summary>
    private static bool NyFarvePåTreTrin(Meldekontekst k)
    {
        var bud = k.Auktion.Poster.SkipWhile(p => !p.Melding.ErBud).Take(3).ToList();

        return bud is [var å, var ind, var svar]
            && å.Position.SammeSide(k.Mig)
            && å.Melding is { Trin: 1 } && å.Melding.Farve.ErKulør()
            && ind.Melding.ErBud && ind.Melding.Farve.ErKulør()
            && svar.Melding is { ErBud: true, Trin: 3 } && svar.Melding.Farve.ErKulør()
            && svar.Melding.Farve != å.Melding.Farve && svar.Melding.Farve != ind.Melding.Farve
            && (ind.Melding.Trin == 3 || (ind.Melding.Trin == 2 && svar.Melding.Farve < ind.Melding.Farve));
    }

    /// <summary>
    /// Makkers bud i modpartens farve er et cuebid og må aldrig passes. Null hvis
    /// det øverste bud ikke er et cuebid fra makker.
    /// </summary>
    public static Meldingsforslag? SvarPåCuebid(Meldekontekst k)
    {
        var poster = k.Auktion.Poster;
        var deresFørste = poster.FirstOrDefault(p => !p.Position.SammeSide(k.Mig) && p.Melding.ErBud);

        // Over deres UT og stærke 2♣ siger farverne intet om hvad de har.
        if (k.Auktion.SidsteBud is not { } top || top.Position != k.Makker
            || !deresFørste.Melding.ErBud || deresFørste.Melding.Farve == Farve.UT
            || deresFørste.Melding == Melding.Bud(2, Farve.Klør)
            || !top.Melding.Farve.ErKulør() || top.Melding.Trin > 4)
        {
            return null;
        }

        // Et cuebid er modpartens første farve. Har de vist to farver, tæller også dem
        // de byder bagefter. Farver vi selv har nævnt først, er vores.
        var førsteIFarven = poster.First(p => p.Melding.ErBud && p.Melding.Farve == top.Melding.Farve);
        var vores = poster.FirstOrDefault(p => p.Position.SammeSide(k.Mig) && p.Melding.ErBud);
        bool deresTofarve = vores.Melding.ErBud
            && (deresFørste.Melding == Melding.Bud(2, vores.Melding.Farve) || deresFørste.Melding == Melding.Bud(2, Farve.UT));

        if (førsteIFarven.Position.SammeSide(k.Mig) || (top.Melding.Farve != deresFørste.Melding.Farve && !deresTofarve))
        {
            return null;
        }

        var h = k.Hånd;
        var deres = top.Melding.Farve;
        const string Grund = "Makkers bud i modpartens farve er et cuebid og må ikke passes.";

        List<Farve> Farverne(Position p) =>
        [
            .. poster.Where(x => x.Position == p && x.Melding.ErBud && x.Melding.Farve.ErKulør() && x.Melding.Farve != deres)
                .Select(x => x.Melding.Farve),
        ];

        foreach (var f in Farverne(k.Makker))
        {
            if (h.Længde(f) >= 3 && k.BilligsteBud(f) is { } støtte && k.Forslag(støtte, $"{Grund} Fit i {f.Navn()}.") is { } fit)
            {
                return fit;
            }
        }

        if (h.HarHold(deres) && k.BilligsteBud(Farve.UT) is { } billigstUt
            && k.Forslag(billigstUt, $"{Grund} Hold i {deres.Navn()}.") is { } ut)
        {
            return ut;
        }

        var egen = Farverne(k.Mig).Concat(Farver.Kulører.Where(f => f != deres).OrderByDescending(h.Længde)).First();
        return k.BilligsteBud(egen) is { } bud ? k.Forslag(bud, $"{Grund} Bedste farve er {egen.Navn()}.") : null;
    }

    /// <summary>Makkers seneste bud der faktisk siger noget om den farve det nævner.</summary>
    public static Melding? SidsteNaturlige(Meldekontekst k)
    {
        if (k.Uforstyrret is not { } v)
        {
            return null;
        }

        var kunstige = Aftaler.Kunstige(v);

        for (int i = v.Count - 1; i >= 0; i -= 2)
        {
            if (!kunstige.Contains(i))
            {
                return v[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Næste melding mod udgangen efter makkers <paramref name="makkers"/>: 4 i major
    /// med fit (tre kort), ellers 3UT, ellers udgang i en farve. Null hvis intet
    /// lovligt bud når udgangen.
    /// </summary>
    public static Meldingsforslag? TilUdgang(Meldekontekst k, Melding makkers)
    {
        var h = k.Hånd;
        var farve = makkers.Farve;

        if (farve.ErKulør() && h.Længde(farve) >= 3)
        {
            if (farve.ErMajor() && k.Forslag(4, farve,
                $"{h.Længde(farve)} {farve.Navn()} er fit. 2♣ er udgangskrav, så meld 4{farve.Symbol()}.") is { } major)
            {
                return major;
            }

            if (farve.ErMinor()
                && k.TreUtFremForMinor(farve, $"Fit i {farve.Navn()}. 2♣ er udgangskrav") is { } minorUt)
            {
                return minorUt;
            }

            if (farve.ErMinor() && k.Forslag(5, farve,
                $"{h.Længde(farve)} {farve.Navn()} er fit. 2♣ er udgangskrav, så meld udgangen.") is { } minor)
            {
                return minor;
            }
        }

        if (k.Forslag(3, Farve.UT, "2♣ er udgangskrav og der er intet fit. 3UT er udgangen.") is { } treUt)
        {
            return treUt;
        }

        foreach (var major in h.FarverMedMindst(5).Where(f => f.ErMajor()))
        {
            if (k.Forslag(4, major,
                $"{h.Længde(major)} {major.Navn()}. 2♣ er udgangskrav, så meld 4{major.Symbol()}.") is { } egen)
            {
                return egen;
            }
        }

        if (farve.ErKulør() && k.Forslag(farve.Udgangstrin(), farve,
            "2♣ er udgangskrav, og 3UT er ikke længere muligt. Meld udgangen i makkers farve.") is { } makkersFarve)
        {
            return makkersFarve;
        }

        var lang = h.LængsteFarve;
        return k.Forslag(lang.Udgangstrin(), lang,
            $"2♣ er udgangskrav. Meld udgangen i den længste farve, {lang.Navn()}.");
    }
}
