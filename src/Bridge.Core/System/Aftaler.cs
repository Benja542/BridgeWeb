namespace Bridge.Core;

/// <summary>
/// Genkender de aftalte (konventionelle) sekvenser ud fra meldingerne alene.
/// Alle prædikater får vores sides meldinger uden pas, i rækkefølge, fra et
/// forløb hvor modparten har tiet: indeks 0 er åbningen, 1 svaret, osv.
/// </summary>
public static class Aftaler
{
    private static readonly Melding ToKlør = Melding.Bud(2, Farve.Klør);

    /// <summary>1♥ eller 1♠.</summary>
    private static bool MajorÅbning(IReadOnlyList<Melding> v) =>
        v.Count > 0 && v[0] is { Trin: 1 } å && å.Farve.ErMajor();

    private static bool FarveÅbning(IReadOnlyList<Melding> v) =>
        v.Count > 0 && v[0] is { Trin: 1 } å && å.Farve.ErKulør();

    /// <summary>Dobbeltspring i ny farve efter 1♥/1♠.</summary>
    public static bool ErSplinter(IReadOnlyList<Melding> v)
    {
        if (v.Count < 2 || !MajorÅbning(v) || !v[1].Farve.ErKulør() || v[1].Farve == v[0].Farve)
        {
            return false;
        }

        return v[1].Trin == (v[1].Farve > v[0].Farve ? 3 : 4);
    }

    /// <summary>1M–2M og en ny farve under 3M.</summary>
    public static bool ErUdgangsforsøg(IReadOnlyList<Melding> v) =>
        v.Count >= 3 && MajorÅbning(v)
        && v[1] == Melding.Bud(2, v[0].Farve)
        && v[2].Farve.ErKulør() && v[2].Farve != v[0].Farve
        && v[2] < Melding.Bud(3, v[0].Farve);

    /// <summary>Tre farver er meldt, og svareren melder den fjerde. 1♣–1♦–1♥–1♠ er naturligt.</summary>
    public static bool ErFjerdeFarve(IReadOnlyList<Melding> v)
    {
        if (v.Count < 4 || !FarveÅbning(v) || v[3] == Melding.Bud(1, Farve.Spar))
        {
            return false;
        }

        var farver = v.Take(4).Select(m => m.Farve).ToList();
        return farver.All(f => f.ErKulør()) && farver.Distinct().Count() == 4 && v[2].Trin <= 2;
    }

    /// <summary>1x–1M–1UT–2♣ og 1x–1M–2UT–3♣.</summary>
    public static bool ErCheckback(IReadOnlyList<Melding> v)
    {
        if (v.Count < 4 || !FarveÅbning(v) || v[1].Trin != 1 || !v[1].Farve.ErMajor())
        {
            return false;
        }

        return (v[2] == Melding.Bud(1, Farve.UT) && v[3] == ToKlør)
            || (v[2] == Melding.Bud(2, Farve.UT) && v[3] == Melding.Bud(3, Farve.Klør));
    }

    /// <summary>
    /// Den plads i rækken hvor majoren blev aftalt på 3-trinnet, så en ny farve
    /// under udgang er en kontrolmelding. Null ellers.
    /// </summary>
    public static int? KontrolAftale(IReadOnlyList<Melding> v)
    {
        if (MajorÅbning(v) && v.Count >= 2 && v[1] == Melding.Bud(3, v[0].Farve))
        {
            return 1;
        }

        if (v.Count >= 3 && FarveÅbning(v) && v[1].Trin == 1 && v[1].Farve.ErMajor()
            && v[2] == Melding.Bud(3, v[1].Farve))
        {
            return 2;
        }

        if (MajorÅbning(v) && v.Count >= 3 && v[1] == Melding.Bud(2, Farve.UT) && v[2] == Melding.Bud(3, v[0].Farve))
        {
            return 2;
        }

        return null;
    }

    /// <summary>Pladserne for de kontrolmeldinger der er afgivet.</summary>
    public static IEnumerable<int> Kontrolmeldinger(IReadOnlyList<Melding> v)
    {
        if (KontrolAftale(v) is not { } aftale)
        {
            yield break;
        }

        var trumf = v[aftale].Farve;
        for (int i = aftale + 1; i < v.Count && v[i].Farve.ErKulør() && v[i].Farve != trumf && v[i] < Melding.Bud(4, trumf); i++)
        {
            yield return i;
        }
    }

    /// <summary>Majoren som en konvention eller en hævning har aftalt som trumf.</summary>
    public static Farve? AftaltMajor(IReadOnlyList<Melding> v)
    {
        if (ErSplinter(v))
        {
            return v[0].Farve;
        }

        if (MajorÅbning(v) && v.Count >= 2 && (v[1] == Melding.Bud(2, v[0].Farve) || v[1] == Melding.Bud(2, Farve.UT)))
        {
            return v[0].Farve;
        }

        return KontrolAftale(v) is { } i ? v[i].Farve : null;
    }

    /// <summary>Er 4UT kvantitativt (et spørgsmål om styrke) og ikke et esspørgsmål?</summary>
    public static bool ErKvantitativ(IReadOnlyList<Melding> v)
    {
        int q = 0;
        while (q < v.Count && v[q] != Slem.Esspørgsmål)
        {
            q++;
        }

        if (q == v.Count || q == 0)
        {
            return false;
        }

        // Lige over UT-åbningen, eller lige efter svaret på Stayman/overføring.
        if (v[0].Farve == Farve.UT)
        {
            return q == 1 || (q == 3 && Kunstige(v.Take(3).ToList()).Contains(1));
        }

        return v[0] == ToKlør && q == 3 && v[2] == Melding.Bud(2, Farve.UT);
    }

    /// <summary>Pladserne for de meldinger der ikke siger noget om farven de nævner.</summary>
    public static IReadOnlySet<int> Kunstige(IReadOnlyList<Melding> v)
    {
        var kunstige = new HashSet<int>();

        if (v.Count == 0)
        {
            return kunstige;
        }

        if (v[0] == ToKlør)
        {
            kunstige.Add(0);
            if (v.Count > 1 && v[1] == Melding.Bud(2, Farve.Ruder))
            {
                kunstige.Add(1);
            }
        }
        else if (v[0].Farve == Farve.UT && v.Count > 1)
        {
            int trin = v[0].Trin;
            bool stayman = UtKonventioner.ErStayman(v[1], trin);

            if (stayman || UtKonventioner.ErOverføringTil(v[1], trin) is not null
                || (trin == 1 && v[1] == Melding.Bud(2, Farve.Spar)))
            {
                kunstige.Add(1);
            }

            if (stayman && v.Count > 2 && v[2].Farve == Farve.Ruder)
            {
                kunstige.Add(2);
            }
        }

        if (ErSplinter(v))
        {
            kunstige.Add(1);
        }

        if (ErUdgangsforsøg(v))
        {
            kunstige.Add(2);
        }

        if (ErFjerdeFarve(v))
        {
            kunstige.Add(3);
        }

        if (ErCheckback(v))
        {
            kunstige.Add(3);
            if (v.Count > 4 && v[4].Farve == Farve.Ruder)
            {
                kunstige.Add(4);
            }
        }

        kunstige.UnionWith(Kontrolmeldinger(v));
        return kunstige;
    }

    /// <summary>1x–1y–spring i en tredje farve: åbneren har 19+.</summary>
    private static bool ErSpringskift(IReadOnlyList<Melding> v) =>
        v.Count >= 3 && FarveÅbning(v) && v[1].Farve.ErKulør() && v[2].Farve.ErKulør()
        && v[0].Farve != v[1].Farve && v[2].Farve != v[0].Farve && v[2].Farve != v[1].Farve
        && v[2].Trin == v[1].Trin + (v[2].Farve > v[1].Farve ? 1 : 2);

    /// <summary>Sekvenser hvor parret har lovet at nå udgang (ud over 2♣).</summary>
    public static bool ErUdgangskrav(IReadOnlyList<Melding> v) =>
        ErSplinter(v)
        || ErSpringskift(v)
        || (ErCheckback(v) && v[3].Trin == 3)
        || (MajorÅbning(v) && v.Count >= 2 && v[1] == Melding.Bud(2, Farve.UT))
        || (v.Count >= 2 && v[0] == Melding.Bud(1, Farve.UT) && v[1].Trin == 3 && v[1].Farve.ErMinor());
}
