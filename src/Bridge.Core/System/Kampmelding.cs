namespace Bridge.Core;

/// <summary>
/// Kampen om delkontrakten efter undervisningsarkene: har modparten fundet tilpasning,
/// sælger vi ikke ud. Med 8 trumfer konkurreres til 2-trinnet, med 9 til 3 og med 10 til 4.
/// En dobling er her oplysende.
/// </summary>
internal static class Kampmelding
{
    /// <summary>Meld videre i stedet for at passe; null når der ikke er grund til det.</summary>
    public static Meldingsforslag? Vurder(Meldekontekst k)
    {
        if (Deres(k) is not { } bud || k.Auktion.ErKontret || k.Auktion.ErRedoblet || k.Point < 5)
        {
            return null;
        }

        if (Trumffarve(k) is { } fit)
        {
            return k.BilligsteBud(fit.Farve) is { } videre && videre.Trin <= Math.Min(fit.Trumf - 6, 4)
                ? k.Forslag(videre,
                    $"I har mindst {fit.Trumf} trumf i {fit.Farve.Navn()}, så konkurrér til {videre.Trin}-trinnet.")
                : null;
        }

        // Sidste chance på 2-trinnet: meld en lang farve, eller tag makker med på råd.
        if (bud.Trin != 2 || k.Point < 8 || k.Post(1) is not { Melding.ErPas: true }
            || k.Post(2) is not { Melding.ErPas: true })
        {
            return null;
        }

        foreach (var farve in Umeldte(k).Where(f => k.Længde(f) >= 5).OrderByDescending(k.Længde))
        {
            if (k.BilligsteBud(farve) is { Trin: 2 } egen
                && k.Forslag(egen, $"{k.Længde(farve)} {farve.Navn()}. Modparten har tilpasning, så sælg ikke ud på 2-trinnet.") is { } meld)
            {
                return meld;
            }
        }

        return k.Længde(bud.Farve) <= 2 && Umeldte(k).All(f => k.Længde(f) >= 3)
            ? k.Forslag(Melding.Kontra, "Modparten har tilpasning, så sælg ikke ud. Doblingen er oplysende: makker vælger farven.")
            : null;
    }

    /// <summary>Makkers oplysende dobling af deres delkontrakt, når jeg selv har meldt.</summary>
    public static Meldingsforslag? SvarPåDobling(Meldekontekst k)
    {
        var sidste = k.Auktion.Poster.LastOrDefault(p => !p.Melding.ErPas);

        if (!k.JegHarBudt || Deres(k) is not { } bud || sidste.Position != k.Makker
            || sidste.Melding.Type != Meldingstype.Kontra)
        {
            return null;
        }

        if (k.Længde(bud.Farve) >= 4)
        {
            return k.Pas($"Makkers dobling er oplysende, men med {k.Længde(bud.Farve)} {bud.Farve.Navn()} kan du lade den stå som straf.");
        }

        var farve = Trumffarve(k)?.Farve
            ?? Farver.Kulører.Where(f => f != bud.Farve)
                .OrderByDescending(k.Længde)
                .ThenByDescending(f => f.ErMajor())
                .First();

        return k.BilligsteBud(farve) is { } ud
            ? k.Forslag(ud, $"Makkers dobling er oplysende. Vælg {farve.Navn()}.")
            : null;
    }

    /// <summary>Modpartens delkontrakt i en farve, de har støttet hinanden i.</summary>
    private static Melding? Deres(Meldekontekst k)
    {
        if (k.Auktion.SidsteBud is not { } top || top.Position.SammeSide(k.Mig)
            || !top.Melding.Farve.ErKulør() || top.Melding.Trin >= top.Melding.Farve.Udgangstrin()
            || top.Melding.Trin < 2)
        {
            return null;
        }

        bool støttet = k.Modpartens
            .Where(p => p.Melding.ErBud && p.Melding.Farve == top.Melding.Farve)
            .Select(p => p.Position)
            .Distinct()
            .Count() == 2;

        return støttet ? top.Melding : null;
    }

    /// <summary>Den farve vi har flest trumfer i, ud fra det makker har lovet; kun med mindst 8.</summary>
    private static (Farve Farve, int Trumf)? Trumffarve(Meldekontekst k) =>
        Farver.Kulører
            .Where(f => !k.Modpartens.Any(p => p.Melding.ErBud && p.Melding.Farve == f))
            .Select(f => (Farve: f, Trumf: k.Længde(f) + MakkersLængde(k, f)))
            .Where(x => x.Trumf >= 8)
            .OrderByDescending(x => x.Trumf)
            .ThenByDescending(x => x.Farve)
            .Cast<(Farve, int)?>()
            .FirstOrDefault();

    /// <summary>Antal kort makker har lovet i farven med sin første melding af den.</summary>
    private static int MakkersLængde(Meldekontekst k, Farve farve)
    {
        var bud = k.Auktion.Poster.Where(p => p.Melding.ErBud).ToList();
        int første = bud.FindIndex(p => p.Position == k.Makker && p.Melding.Farve == farve);

        if (første < 0)
        {
            return 0;
        }

        // Har jeg meldt farven før, er makkers bud en støtte.
        if (bud.Take(første).Any(p => p.Position == k.Mig && p.Melding.Farve == farve))
        {
            return 3;
        }

        if (første == 0)
        {
            return farve switch { Farve.Spar => 5, Farve.Hjerter => 4, _ => 3 };
        }

        // En indmelding lover fem; et svar lover fire.
        return k.ViÅbnede ? 4 : 5;
    }

    private static IEnumerable<Farve> Umeldte(Meldekontekst k) =>
        Farver.Kulører.Where(f => !k.Auktion.Poster.Any(p => p.Melding.ErBud && p.Melding.Farve == f));
}
