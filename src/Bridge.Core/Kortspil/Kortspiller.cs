namespace Bridge.Core;

/// <summary>
/// Simpel, deterministisk computerspiller. Den ser sin egen hånd, blind (når den
/// er lagt frem, eller når den selv er spilfører) og de kort der er spillet — ikke
/// modpartens skjulte hænder. Spilføreren bruger samme heuristik som forsvaret.
/// </summary>
public static class Kortspiller
{
    /// <summary>Vælger et lovligt kort for den der har tur.</summary>
    public static Kort Vælg(Spilforløb spil)
    {
        var lovlige = spil.LovligeKort();

        if (lovlige.Count == 0)
        {
            throw new InvalidOperationException("Der er ingen kort at spille.");
        }

        if (lovlige.Count == 1)
        {
            return lovlige[0];
        }

        return spil.AktueltStik.Count == 0
            ? Udspil(spil, lovlige)
            : Følg(spil, lovlige);
    }

    /// <summary>
    /// Perfekt spil (double dummy): det kort der giver flest stik. Mellem lige gode
    /// kort vælges heuristikkens, ellers det laveste.
    /// </summary>
    public static Kort VælgBedste(Spilforløb spil, IReadOnlyList<Kortstik> værdier)
    {
        int bedst = værdier.Max(v => v.Stik);
        var kandidater = værdier.Where(v => v.Stik == bedst).Select(v => v.Kort).ToList();
        var normalt = Vælg(spil);

        return kandidater.Contains(normalt)
            ? normalt
            : kandidater.OrderBy(k => k.Farve == spil.Kontrakt.Trumf).ThenBy(k => k.Værdi).ThenBy(k => k.Farve).First();
    }

    // Udspil ------------------------------------------------------------------

    private static Kort Udspil(Spilforløb spil, IReadOnlyList<Kort> hånd)
    {
        var trumf = spil.Kontrakt.Trumf;
        var farver = Farver.Kulører
            .Where(f => hånd.Any(k => k.Farve == f))
            .ToList();

        var sidefarver = farver.Where(f => f != trumf).ToList();

        if (sidefarver.Count == 0)
        {
            return Udspilskort(IFarve(hånd, farver[0]));
        }

        // 1. Makkers meldte farve.
        foreach (var f in MakkersFarver(spil, spil.ITur))
        {
            if (sidefarver.Contains(f))
            {
                return Udspilskort(IFarve(hånd, f));
            }
        }

        // 2. Top af en sekvens (KD, DB, EK ...), den længste først.
        var sekvens = sidefarver
            .Where(f => ErSekvens(IFarve(hånd, f)))
            .OrderByDescending(f => IFarve(hånd, f).Count)
            .ThenByDescending(f => IFarve(hånd, f)[0].Værdi)
            .ThenByDescending(f => f)
            .Cast<Farve?>()
            .FirstOrDefault();

        if (sekvens is { } sekvensfarve)
        {
            return IFarve(hånd, sekvensfarve)[0];
        }

        // 3. Fjerde-højeste fra den længste farve. Mod farvekontrakt helst ikke
        //    fra en es uden konge.
        var kandidater = sidefarver;

        if (trumf is not null)
        {
            var uden = sidefarver.Where(f => !ErEsUdenKonge(IFarve(hånd, f))).ToList();
            if (uden.Count > 0)
            {
                kandidater = uden;
            }
        }

        var længste = kandidater
            .OrderByDescending(f => IFarve(hånd, f).Count)
            .ThenByDescending(f => f)
            .First();

        return Udspilskort(IFarve(hånd, længste));
    }

    private static Kort Udspilskort(IReadOnlyList<Kort> farve)
    {
        if (farve.Count == 1)
        {
            return farve[0];
        }

        if (ErSekvens(farve))
        {
            return farve[0];
        }

        return farve.Count switch
        {
            2 => farve[0],
            3 => farve[2],
            _ => farve[3],
        };
    }

    /// <summary>Mindst to ved siden af hinanden stående honnører øverst: KD, DB, B10, EK.</summary>
    private static bool ErSekvens(IReadOnlyList<Kort> farve) =>
        farve.Count >= 2
        && farve[0].Værdi >= KortVærdi.Knægt
        && (int)farve[0].Værdi - (int)farve[1].Værdi == 1;

    private static bool ErEsUdenKonge(IReadOnlyList<Kort> farve) =>
        farve.Any(k => k.Værdi == KortVærdi.Es) && farve.All(k => k.Værdi != KortVærdi.Konge);

    /// <summary>Farver makker har budt, og som modparten ikke har budt, og som ikke er trumf.</summary>
    private static IEnumerable<Farve> MakkersFarver(Spilforløb spil, Position position)
    {
        if (spil.Auktion is not { } auktion)
        {
            yield break;
        }

        var modstandere = Positioner.Alle.Where(p => !p.SammeSide(position)).ToList();
        var budtAfModstandere = auktion.Poster
            .Where(p => p.Melding.ErBud && modstandere.Contains(p.Position))
            .Select(p => p.Melding.Farve)
            .ToHashSet();

        foreach (var farve in auktion.Fra(position.Makker()).Where(m => m.ErBud).Select(m => m.Farve).Distinct())
        {
            if (farve.ErKulør() && farve != spil.Kontrakt.Trumf && !budtAfModstandere.Contains(farve))
            {
                yield return farve;
            }
        }
    }

    // Følg ---------------------------------------------------------------------

    private static Kort Følg(Spilforløb spil, IReadOnlyList<Kort> lovlige)
    {
        var position = spil.ITur;
        var trumf = spil.Kontrakt.Trumf;
        var stik = spil.AktueltStik;
        var udspil = stik[0].Kort.Farve;
        var bedst = Spilforløb.Bedst(trumf, stik);
        bool makkerVinder = bedst.Position.ErMakkerTil(position);

        // Lovlige kort er fra den farve der skal bekendes, hvis man har den.
        if (lovlige[0].Farve == udspil)
        {
            var slående = lovlige.Where(k => Spilforløb.Slår(k, bedst.Kort, trumf)).ToList();
            var lavest = lovlige[^1];

            switch (stik.Count)
            {
                case 1: // anden hånd lavt
                    return lavest;

                case 2: // tredje hånd højt, men billigst vindende
                    if (makkerVinder && ErSikkerVinder(spil, position, bedst.Kort))
                    {
                        return lavest;
                    }

                    var sikre = slående.Where(k => ErSikkerVinder(spil, position, k)).ToList();
                    if (sikre.Count > 0)
                    {
                        return sikre[^1];
                    }

                    return slående.Count > 0 ? slående[0] : lavest;

                default: // fjerde hånd: vind billigt, men ikke over makker
                    return !makkerVinder && slående.Count > 0 ? slående[^1] : lavest;
            }
        }

        // Kan ikke bekende.
        if (trumf is { } t && !makkerVinder)
        {
            var trumfkort = lovlige.Where(k => k.Farve == t).ToList();
            var slåendeTrumf = trumfkort.Where(k => Spilforløb.Slår(k, bedst.Kort, trumf)).ToList();

            if (slåendeTrumf.Count > 0)
            {
                return slåendeTrumf[^1];
            }
        }

        return Afkast(lovlige, trumf);
    }

    /// <summary>Det laveste kort fra den korteste og svageste farve (helst ikke trumf).</summary>
    private static Kort Afkast(IReadOnlyList<Kort> hånd, Farve? trumf)
    {
        var farver = Farver.Kulører.Where(f => hånd.Any(k => k.Farve == f)).ToList();
        var uden = farver.Where(f => f != trumf).ToList();

        if (uden.Count > 0)
        {
            farver = uden;
        }

        var svageste = farver
            .OrderBy(f => IFarve(hånd, f).Sum(k => k.Honnørpoint))
            .ThenBy(f => IFarve(hånd, f).Count)
            .ThenBy(f => f)
            .First();

        return IFarve(hånd, svageste)[^1];
    }

    /// <summary>
    /// Er kortet sikkert højere end alt hvad modparten kan have tilbage? Et kort
    /// regnes kun som sikkert, hvis ingen usete kort i farven er højere, og der
    /// ikke er usete trumf, som kan stikke det.
    /// </summary>
    private static bool ErSikkerVinder(Spilforløb spil, Position position, Kort kort)
    {
        var usete = Usete(spil, position);
        var trumf = spil.Kontrakt.Trumf;

        if (usete.Any(k => k.Farve == kort.Farve && k.Værdi > kort.Værdi))
        {
            return false;
        }

        return trumf is null || kort.Farve == trumf || !usete.Any(k => k.Farve == trumf);
    }

    /// <summary>De kort spilleren ikke selv har set endnu.</summary>
    private static List<Kort> Usete(Spilforløb spil, Position position)
    {
        var sete = new HashSet<Kort>();
        var kontrakt = spil.Kontrakt;

        // Blind spilles af spilføreren, som derfor ser begge hænder.
        var seer = position == kontrakt.Blind ? kontrakt.Spilfører : position;
        sete.UnionWith(spil.Hånd(seer));

        if (seer == kontrakt.Spilfører || spil.ErBlindAfsløret)
        {
            sete.UnionWith(spil.Hånd(kontrakt.Blind));
        }

        foreach (var s in spil.Afsluttede)
        {
            sete.UnionWith(s.Kort.Select(k => k.Kort));
        }

        sete.UnionWith(spil.AktueltStik.Select(k => k.Kort));

        return Kortgiver.Kortspil().Where(k => !sete.Contains(k)).ToList();
    }

    /// <summary>Kortene i én farve, højeste først (hånden er allerede sorteret).</summary>
    private static List<Kort> IFarve(IReadOnlyList<Kort> hånd, Farve farve) =>
        hånd.Where(k => k.Farve == farve).OrderByDescending(k => k.Værdi).ToList();
}
