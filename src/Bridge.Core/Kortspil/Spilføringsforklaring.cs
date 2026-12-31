namespace Bridge.Core;

/// <summary>
/// Sætter navn på teknikken bag et kort fra spilførersiden: knibning, opspil, dukning,
/// trumftræk, afblokering osv. Alle fire hænder bruges, så forklaringen er en efterrationalisering:
/// den siger også, hvor de manglende kort sad.
/// </summary>
public static class Spilføringsforklaring
{
    /// <param name="spil">Stillingen før kortet.</param>
    /// <param name="kort">Et lovligt kort for den, der har tur.</param>
    /// <returns>Forklaringen, eller null når ingen teknik kan genkendes (og altid for forsvaret).</returns>
    public static string? Forklar(Spilforløb spil, Kort kort)
    {
        if (!spil.ITur.SammeSide(spil.Kontrakt.Spilfører) || !spil.ErLovligt(kort))
        {
            return null;
        }

        return spil.AktueltStik.Count == 0 ? Udspil(spil, kort) : Tillæg(spil, kort);
    }

    private static string? Udspil(Spilforløb spil, Kort kort)
    {
        var hånd = spil.ITur;
        var makker = hånd.Makker();
        var farve = kort.Farve;
        var egne = IFarve(spil, hånd, farve);
        var makkers = IFarve(spil, makker, farve);
        var side = egne.Concat(makkers).ToList();
        var modparten = IFarve(spil, hånd.Næste(), farve).Concat(IFarve(spil, makker.Næste(), farve)).ToList();
        bool sikker = !modparten.Any(k => k.Værdi > kort.Værdi);
        string der = Navn(spil, makker);

        // Knibning: et kort, der ikke er højest, spilles mod en gaffel hos makker.
        if (!sikker && Gaffel(makkers, modparten, kort.Værdi) is { } gaffel)
        {
            bool går = Holder(spil, gaffel.Mangler) == hånd.Næste();
            string start = kort.Værdi >= KortVærdi.Ti
                ? $"Knibning: lad {Tekst(kort)} løbe mod {Tekst(gaffel.Høj)} i {der}"
                : $"Knibning: spil lille mod {Tekst(gaffel.Høj)}-{gaffel.Lav.Værdi.Tekst()} i {der}";

            return $"{start}. (Note: {Placering(spil, gaffel.Mangler)}, så knibningen {(går ? "går" : "går ikke")}.)";
        }

        if (farve == spil.Kontrakt.Trumf && modparten.Count > 0)
        {
            return $"Træk trumf: modparten har {(modparten.Count == 1 ? "en" : $"{modparten.Count}")} tilbage.";
        }

        if (sikker)
        {
            return $"Sikkert stik: {Tekst(kort)} er højest.";
        }

        // Opspil mod en honnør, der endnu ikke er højest.
        if (kort.Værdi < KortVærdi.Ti
            && Første(makkers, k => k.Værdi is >= KortVærdi.Knægt and < KortVærdi.Es && modparten.Any(m => m.Værdi > k.Værdi)) is { } honnør)
        {
            var over = modparten.Where(m => m.Værdi > honnør.Værdi).MaxBy(m => m.Værdi);
            bool foran = Holder(spil, over) == hånd.Næste();

            return $"Opspil mod {Tekst(honnør)} i {der}. (Note: {Placering(spil, over)}, " +
                (foran ? $"foran {Bestemt(honnør.Værdi)}, så den kan blive til et stik.)" : $"bag {Bestemt(honnør.Værdi)}.)");
        }

        // Godspilning: en honnør med en nabo driver de højere kort ud.
        if (kort.Værdi >= KortVærdi.Ti && side.Any(k => k != kort && Naboer(k, kort, modparten)))
        {
            var høj = modparten.MaxBy(m => m.Værdi);
            return $"Godspil: driv {Tekst(høj)} ud med {Tekst(kort)}.";
        }

        if (kort.Værdi < KortVærdi.Ti)
        {
            if (Første(makkers, k => Højest(k, modparten)) is { } over)
            {
                return $"Indkomst: spil over til {Tekst(over)} i {der}.";
            }

            // Kun i en lang farve er der noget at gemme esset til.
            if (Math.Max(egne.Count, makkers.Count) >= 4
                && Første(egne, k => Højest(k, modparten)) is { } top && makkers.All(k => k.Værdi < KortVærdi.Knægt))
            {
                return $"Duk: spil lille fra begge hænder og gem {Tekst(top)}.";
            }
        }

        return null;
    }

    private static string? Tillæg(Spilforløb spil, Kort kort)
    {
        var stik = spil.AktueltStik;
        var hånd = spil.ITur;
        var trumf = spil.Kontrakt.Trumf;
        var udspil = stik[0].Kort.Farve;
        var bedst = Spilforløb.Bedst(trumf, stik);
        bool makkerVinder = bedst.Position.ErMakkerTil(hånd);
        bool vinder = Spilforløb.Slår(kort, bedst.Kort, trumf);

        if (kort.Farve != udspil)
        {
            if (kort.Farve == trumf)
            {
                return vinder ? $"Trumf med {Tekst(kort)} i {Navn(spil, hånd)}." : null;
            }

            return !makkerVinder && trumf is { } t && IFarve(spil, hånd, t).Count > 0
                ? $"Smid taberen {Tekst(kort)} i stedet for at trumfe."
                : null;
        }

        var egne = IFarve(spil, hånd, udspil);
        var makkers = IFarve(spil, hånd.Makker(), udspil);
        var modparten = IFarve(spil, hånd.Næste(), udspil)
            .Concat(IFarve(spil, hånd.Makker().Næste(), udspil))
            .Concat(stik.Where(s => !s.Position.SammeSide(hånd) && s.Kort.Farve == udspil).Select(s => s.Kort))
            .ToList();

        // Afblokering: et højt kort lægges, så makkers længere farve ikke går i stå.
        if (makkerVinder && kort.Værdi >= KortVærdi.Ti && egne[^1] != kort && makkers.Count >= egne.Count)
        {
            return vinder
                ? $"Overtag med {Tekst(kort)}, så udspillet kommer i {Navn(spil, hånd)}."
                : $"Afblokér: læg {Tekst(kort)} under {Tekst(bedst.Kort)}.";
        }

        if (vinder)
        {
            // Knibning: der gemmes et højere kort over et, modparten har.
            if (Gaffel(egne.Where(k => k.Værdi > kort.Værdi).Append(kort).ToList(), modparten, null) is { } gaffel
                && gaffel.Lav == kort)
            {
                bool går = !SkalEndnuSpille(spil, gaffel.Mangler);

                return $"Knibning: læg {Tekst(kort)} og gem {Tekst(gaffel.Høj)}. " +
                    $"(Note: {Placering(spil, gaffel.Mangler)}, så knibningen {(går ? "går" : "går ikke")}.)";
            }

            return stik.Count == 1 && stik[0].Kort.Værdi is >= KortVærdi.Ti and < KortVærdi.Es
                ? $"Dæk {Tekst(stik[0].Kort)} med {Tekst(kort)}."
                : null;
        }

        if (!makkerVinder && Første(egne, k => Højest(k, modparten) && Spilforløb.Slår(k, bedst.Kort, trumf)) is { } gemt)
        {
            return $"Duk: læg lille, gem {Tekst(gemt)} og bevar forbindelsen.";
        }

        return null;
    }

    /// <summary>
    /// En gaffel: to kort på samme hånd med et af modpartens imellem, fx E-D uden kongen.
    /// Med <paramref name="udspillet"/> sat skal det manglende kort også slå udspillet.
    /// </summary>
    private static (Kort Høj, Kort Lav, Kort Mangler)? Gaffel(IReadOnlyList<Kort> hånd, IReadOnlyList<Kort> modparten, KortVærdi? udspillet)
    {
        foreach (var mangler in modparten.OrderByDescending(k => k.Værdi))
        {
            if (mangler.Værdi < KortVærdi.Ti || mangler.Værdi <= udspillet)
            {
                continue;
            }

            var over = hånd.Where(k => k.Værdi > mangler.Værdi).ToList();
            var under = hånd.Where(k => k.Værdi < mangler.Værdi && k.Værdi >= KortVærdi.Ti).ToList();

            if (over.Count > 0 && under.Count > 0)
            {
                return (over.MinBy(k => k.Værdi), under.MaxBy(k => k.Værdi), mangler);
            }
        }

        return null;
    }

    private static bool SkalEndnuSpille(Spilforløb spil, Kort kort)
    {
        var holder = Holder(spil, kort);
        var næste = spil.ITur;

        for (int i = spil.AktueltStik.Count + 1; i < 4; i++)
        {
            næste = næste.Næste();
            if (næste == holder)
            {
                return true;
            }
        }

        return false;
    }

    private static Position? Holder(Spilforløb spil, Kort kort)
    {
        foreach (var position in Positioner.Alle)
        {
            if (spil.Hånd(position).Contains(kort))
            {
                return position;
            }
        }

        return spil.AktueltStik.Where(s => s.Kort == kort).Select(s => (Position?)s.Position).FirstOrDefault();
    }

    private static string Placering(Spilforløb spil, Kort kort)
    {
        string navn = Bestemt(kort.Værdi);
        return $"{navn} sidder hos {Holder(spil, kort)!.Value.Navn().ToLowerInvariant()}";
    }

    private static bool Højest(Kort kort, IReadOnlyList<Kort> modparten) => !modparten.Any(m => m.Værdi > kort.Værdi);

    /// <summary>Ingen af modpartens kort ligger mellem de to.</summary>
    private static bool Naboer(Kort a, Kort b, IReadOnlyList<Kort> modparten) =>
        a.Værdi >= KortVærdi.Ti
        && !modparten.Any(m => m.Værdi > (a.Værdi < b.Værdi ? a.Værdi : b.Værdi) && m.Værdi < (a.Værdi > b.Værdi ? a.Værdi : b.Værdi));

    private static Kort? Første(IEnumerable<Kort> kort, Func<Kort, bool> passer) =>
        kort.Where(passer).Select(k => (Kort?)k).FirstOrDefault();

    /// <summary>Kortene i én farve, højeste først.</summary>
    private static List<Kort> IFarve(Spilforløb spil, Position position, Farve farve) =>
        [.. spil.Hånd(position).Where(k => k.Farve == farve).OrderByDescending(k => k.Værdi)];

    private static string Navn(Spilforløb spil, Position position) =>
        position == spil.Kontrakt.Blind ? "blind" : "hånden";

    private static string Bestemt(KortVærdi værdi) => værdi switch
    {
        KortVærdi.Es => "esset",
        KortVærdi.Konge => "kongen",
        KortVærdi.Dame => "damen",
        KortVærdi.Knægt => "knægten",
        KortVærdi.Ti => "tieren",
        _ => værdi.Tekst(),
    };

    private static string Tekst(Kort kort) => $"{kort.Farve.Symbol()}{kort.Værdi.Tekst()}";
}
