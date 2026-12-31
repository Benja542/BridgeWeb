namespace Bridge.Core;

/// <summary>Den udspilsregel der vælger kortet i en farve.</summary>
internal enum Udspilsregel
{
    Eneste,
    Sekvens,
    IndreSekvens,
    Dobbeltton,
    Es,
    Invitation,
    ToppenAfIngenting,
}

/// <summary>
/// Simpel, deterministisk computerspiller — reserve når double dummy ikke er til rådighed. Den ser sin egen hånd, blind (når den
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

    /// <summary>
    /// Vælger mellem kort der er lige gode double dummy: konventionelle udspil,
    /// billigste vinder, markering når der lægges til på makkers udspil, og
    /// ellers det mindst værdifulde kort.
    /// </summary>
    public static Kort VælgBlandt(Spilforløb spil, IReadOnlyList<Kort> kandidater)
    {
        if (kandidater.Count == 1)
        {
            return kandidater[0];
        }

        var normalt = Vælg(spil);
        var position = spil.ITur;
        var trumf = spil.Kontrakt.Trumf;
        bool forsvar = !position.SammeSide(spil.Kontrakt.Spilfører);
        var stik = spil.AktueltStik;

        if (stik.Count == 0)
        {
            if (kandidater.Contains(normalt))
            {
                return normalt;
            }

            // Samme farve som reglerne ville vælge, ellers den med flest ligeværdige kort.
            var farve = kandidater.Any(k => k.Farve == normalt.Farve)
                ? normalt.Farve
                : kandidater.GroupBy(k => k.Farve).OrderBy(g => g.Key == trumf).ThenByDescending(g => g.Count()).First().Key;
            var iFarven = IFarve(kandidater, farve);
            return ErSekvens(IFarve(spil.Hånd(position), farve)) ? iFarven[0] : iFarven[^1];
        }

        var udspil = stik[0].Kort.Farve;
        var bedst = Spilforløb.Bedst(trumf, stik);
        var tabende = kandidater.Where(k => !Spilforløb.Slår(k, bedst.Kort, trumf)).ToList();

        if (tabende.Count == 0)
        {
            // Alle vinder indtil videre: billigste vinder.
            return kandidater.OrderBy(k => k.Værdi).ThenBy(k => k.Farve).First();
        }

        if (tabende[0].Farve == udspil && tabende.All(k => k.Farve == udspil))
        {
            var lavt = IFarve(tabende, udspil);

            // Markering på makkers udspil: lavt opfordrer, højt afviser.
            if (forsvar && stik.Count < 4 && stik[0].Position.ErMakkerTil(position))
            {
                bool kanLide = spil.Hånd(position).Any(k => k.Farve == udspil && k.Værdi >= KortVærdi.Dame);
                var småkort = lavt.Where(k => k.Værdi <= KortVærdi.Ni).ToList();

                return kanLide || småkort.Count == 0 ? lavt[^1] : småkort[0];
            }

            return lavt[^1];
        }

        // Afkast eller trumfning: helst ikke trumf, og fra den farve der har færrest honnører.
        var kast = tabende.OrderBy(k => k.Farve == trumf).ThenBy(k => IFarve(spil.Hånd(position), k.Farve).Sum(x => x.Honnørpoint))
            .ThenBy(k => k.Værdi >= KortVærdi.Ti)
            .First();
        var samme = IFarve(tabende, kast.Farve);
        var spot = samme.Where(k => k.Værdi <= KortVærdi.Ni).ToList();

        // En høj småkort-afkastning afviser farven.
        return forsvar && kast.Farve != trumf && spot.Count > 0 ? spot[0] : samme[^1];
    }

    /// <summary>Har hånden kortet lige under i samme farve? Så koster det intet at dække med det øverste.</summary>
    private static bool ErSekvensUnder(IReadOnlyList<Kort> hånd, Kort kort) =>
        hånd.Any(k => k.Farve == kort.Farve && (int)k.Værdi == (int)kort.Værdi - 1);

    // Udspil ------------------------------------------------------------------

    private static Kort Udspil(Spilforløb spil, IReadOnlyList<Kort> hånd)
    {
        var trumf = spil.Kontrakt.Trumf;
        var farver = Farver.Kulører
            .Where(f => hånd.Any(k => k.Farve == f))
            .ToList();

        var sidefarver = farver.Where(f => f != trumf).ToList();

        // Spilføreren trækker trumf, så længe modparten har nogen og vi har flest.
        if (trumf is { } t && spil.ITur.SammeSide(spil.Kontrakt.Spilfører) && farver.Contains(t))
        {
            var usete = Usete(spil, spil.ITur).Where(k => k.Farve == t).ToList();
            var egne = IFarve(hånd, t);
            var makkers = spil.Hånd(spil.ITur.Makker()).Count(k => k.Farve == t);

            if (usete.Count > 0 && egne.Count + makkers > usete.Count)
            {
                return egne[0].Værdi > usete.Max(k => k.Værdi) ? egne[0] : egne[^1];
            }
        }

        if (sidefarver.Count == 0)
        {
            return Udspilskort(IFarve(hånd, farver[0]), trumf is null).Kort;
        }

        if (!spil.ITur.SammeSide(spil.Kontrakt.Spilfører) && Fortsæt(spil, sidefarver) is { } tilbage)
        {
            return Udspilskort(IFarve(hånd, tilbage), trumf is null).Kort;
        }

        // Har makker afvist en farve, vælges en anden, hvis der er en.
        var afvist = sidefarver.Where(f => Markering(spil, f) == false).ToList();
        if (afvist.Count < sidefarver.Count)
        {
            sidefarver = sidefarver.Except(afvist).ToList();
        }

        // 1. Makkers meldte farve.
        foreach (var f in MakkersFarver(spil, spil.ITur))
        {
            if (sidefarver.Contains(f))
            {
                return Udspilskort(IFarve(hånd, f), trumf is null).Kort;
            }
        }

        // 2. En sekvens (KD, DB, EK ...), den længste først.
        var sekvens = sidefarver
            .Where(f => ErSekvens(IFarve(hånd, f)))
            .OrderByDescending(f => IFarve(hånd, f).Count)
            .ThenByDescending(f => IFarve(hånd, f)[0].Værdi)
            .ThenByDescending(f => f)
            .Cast<Farve?>()
            .FirstOrDefault();

        if (sekvens is { } sekvensfarve)
        {
            return Udspilskort(IFarve(hånd, sekvensfarve), trumf is null).Kort;
        }

        // 3. Den længste farve. Mod farvekontrakt helst ikke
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

        return Udspilskort(IFarve(hånd, længste), trumf is null).Kort;
    }

    /// <summary>
    /// Kortet der spilles ud fra en farve (højeste kort først), og hvilken regel der vælger det:
    /// højest fra sekvens og dobbeltton, lavt fra en honnør, ellers toppen af ingenting. Mod UT
    /// spilles der lavt fra en uægte sekvens (K-D-6-4-2), og mod trumf aldrig fra under et es.
    /// </summary>
    internal static (Kort Kort, Udspilsregel Regel) Udspilskort(IReadOnlyList<Kort> farve, bool sans)
    {
        if (farve.Count == 1)
        {
            return (farve[0], Udspilsregel.Eneste);
        }

        if (ErSekvens(farve))
        {
            bool uægte = sans && farve.Count >= 4 && (int)farve[1].Værdi - (int)farve[2].Værdi > 2;
            return uægte ? (farve[^1], Udspilsregel.Invitation) : (farve[0], Udspilsregel.Sekvens);
        }

        if (farve.Count == 2)
        {
            return (farve[0], Udspilsregel.Dobbeltton);
        }

        if (!sans && farve[0].Værdi == KortVærdi.Es)
        {
            return (farve[0], Udspilsregel.Es);
        }

        // Indre sekvens: K-10-9, K-B-10, E-10-9.
        if (farve[0].Værdi >= KortVærdi.Knægt && farve[1].Værdi >= KortVærdi.Ti
            && (int)farve[1].Værdi - (int)farve[2].Værdi == 1)
        {
            return (farve[1], Udspilsregel.IndreSekvens);
        }

        return farve[0].Værdi >= KortVærdi.Ti
            ? (farve[^1], Udspilsregel.Invitation)
            : (farve[0], Udspilsregel.ToppenAfIngenting);
    }

    /// <summary>Mindst to ved siden af hinanden stående honnører øverst: EK, KD, DB, B10, 109.</summary>
    internal static bool ErSekvens(IReadOnlyList<Kort> farve) =>
        farve.Count >= 2
        && farve[0].Værdi >= KortVærdi.Ti
        && (int)farve[0].Værdi - (int)farve[1].Værdi == 1;

    /// <summary>
    /// Forsvarets fortsættelse: farven makker har kaldt i, og ellers makkers udspilsfarve,
    /// medmindre makker selv har afvist den.
    /// </summary>
    private static Farve? Fortsæt(Spilforløb spil, IReadOnlyList<Farve> mine)
    {
        var makker = spil.ITur.Makker();

        var kaldt = mine.Where(f => Markering(spil, f) == true).Cast<Farve?>().FirstOrDefault();

        return kaldt ?? spil.Afsluttede
            .Where(s => s.Kort[0].Position == makker)
            .Select(s => (Farve?)s.Kort[0].Kort.Farve)
            .FirstOrDefault(f => mine.Contains(f!.Value) && Markering(spil, f.Value) != false);
    }

    /// <summary>
    /// Makkers seneste markering på mit udspil i farven: sand for et lille kort (kald), falsk
    /// for et større (afvisning), null når makker ikke har markeret.
    /// </summary>
    private static bool? Markering(Spilforløb spil, Farve farve)
    {
        foreach (var stik in spil.Afsluttede.Reverse())
        {
            if (stik.Kort[0].Position != spil.ITur || stik.Kort[0].Kort.Farve != farve)
            {
                continue;
            }

            var svar = stik.Kort.First(k => k.Position == spil.ITur.Makker()).Kort;

            // Honnører og trumfninger er forsøg på at vinde stikket, ikke markeringer.
            if (svar.Farve == farve && svar.Værdi <= KortVærdi.Ni)
            {
                return svar.Værdi <= KortVærdi.Fem;
            }
        }

        return null;
    }

    private static bool ErEsUdenKonge(IReadOnlyList<Kort> farve) =>
        farve.Any(k => k.Værdi == KortVærdi.Es) && farve.All(k => k.Værdi != KortVærdi.Konge);

    /// <summary>Farver makker har budt, og som modparten ikke har budt, og som ikke er trumf.</summary>
    internal static IEnumerable<Farve> MakkersFarver(Spilforløb spil, Position position)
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
                case 1: // anden hånd lavt, men dæk en honnør med en honnør
                    return stik[0].Kort.Værdi >= KortVærdi.Knægt && stik[0].Kort.Værdi < KortVærdi.Es
                        && slående.Count > 0 && slående[^1].Værdi >= KortVærdi.Dame
                        && ErSekvensUnder(lovlige, slående[^1])
                        ? slående[^1]
                        : lavest;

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
