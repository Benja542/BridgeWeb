namespace Bridge.Core;

/// <summary>
/// Fjerde farve: når tre farver er meldt, er svarerens bud i den fjerde
/// kunstigt og rundekrav, med invitation eller bedre. Åbneren viser i rækkefølge støtte til svarerens
/// major, hold i den fjerde farve eller sin fordeling.
/// </summary>
public static class FjerdeFarve
{
    public static Meldingsforslag? Vælg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (v.Count == 3 && k.MakkerÅbnede)
        {
            return Spørg(k, v);
        }

        if (!Aftaler.ErFjerdeFarve(v))
        {
            return null;
        }

        return v.Count switch
        {
            4 when k.JegÅbnede => Svar(k, v),
            5 when k.MakkerÅbnede => Placér(k, v),
            _ => null,
        };
    }

    private static Meldingsforslag? Spørg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var (x, y, z) = (v[0].Farve, v[1].Farve, v[2].Farve);

        if (v[0].Trin != 1 || !x.ErKulør() || !y.ErKulør() || !z.ErKulør()
            || x == y || y == z || x == z || v[2].Trin > 2)
        {
            return null;
        }

        var w = Farver.Kulører.First(f => f != x && f != y && f != z);

        if (k.BilligsteBud(w) is not { } bud || bud == Melding.Bud(1, Farve.Spar)
            || hp + Svarersgenmelding.MakkersStyrke(v[0], v[2]) < Grænser.PointTilUdgang - 2)
        {
            return null;
        }

        // Er trumfen allerede fundet, er der intet at spørge om.
        bool kendtFit = (z.ErMajor() && h.Længde(z) >= 4)
            || (y.ErMajor() && h.Længde(y) >= 6)
            || (x == Farve.Spar && h.Længde(x) >= 3);

        bool femIMajoren = y.ErMajor() && h.Længde(y) >= 5;

        if (kendtFit || (h.HarHold(w) && !femIMajoren))
        {
            return null;
        }

        return k.Forslag(bud,
            $"{hp} HP. Fjerde farve er kunstig og rundekrav: makker viser støtte, hold eller fordeling.");
    }

    private static Meldingsforslag? Svar(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var h = k.Hånd;
        var (x, y, z, w) = (v[0].Farve, v[1].Farve, v[2].Farve, v[3].Farve);

        if (y.ErMajor() && h.Længde(y) >= 3 && k.BilligsteBud(y) is { Trin: <= 4 } støtte)
        {
            return k.Forslag(støtte, $"{h.Længde(y)} {y.Navn()} — støtte til makkers farve.");
        }

        if (h.HarHold(w) && k.BilligsteBud(Farve.UT) is { Trin: <= 3 } ut)
        {
            return k.Forslag(ut, $"Hold i {w.Navn()}.");
        }

        var (farve, tekst) = h.Længde(z) >= 5 ? (z, $"5 {z.Navn()}")
            : h.Længde(x) >= h.Længde(z) ? (x, $"Hverken støtte eller hold i {w.Navn()}; {h.Længde(x)} {x.Navn()}")
            : (z, $"Hverken støtte eller hold i {w.Navn()}; {h.Længde(z)} {z.Navn()}");

        return k.BilligsteBud(farve) is { } bud ? k.Forslag(bud, tekst + ".") : null;
    }

    private static Meldingsforslag? Placér(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var (x, y, z) = (v[0].Farve, v[1].Farve, v[2].Farve);
        var svar = v[4];
        int makker = Svarersgenmelding.MakkersStyrke(v[0], v[2]);

        Farve? fit = svar.Farve == y && y.ErMajor() && h.Længde(y) >= 4 ? y
            : y.ErMajor() && h.Længde(y) >= 6 ? y
            : x.ErMajor() && h.Længde(x) >= (svar.Farve == x ? 2 : 3) ? x
            : z.ErMajor() && h.Længde(z) >= 4 ? z
            : null;

        if (fit is { } f && hp + h.Fordelingspoint + makker >= Grænser.PointTilSlem
            && (Slem.MakkerVilForstå(k, f)
                ? k.Forslag(Slem.Esspørgsmål, $"Slemstyrke og fit i {f.Navn()}. Spørg efter esser.")
                : k.Forslag(6, f, $"Slemstyrke og fit i {f.Navn()}. Meld lilleslem.")) is { } slem)
        {
            return slem;
        }

        // Kun invitationsstyrke: inviter og lad makker bestemme.
        if (hp + makker < Grænser.PointTilUdgang)
        {
            if (svar.Trin >= svar.Farve.Udgangstrin())
            {
                return k.Pas("Udgangen er nået.");
            }

            if (fit is { } inv)
            {
                return Melding.Bud(3, inv) > svar
                    && k.Forslag(3, inv, $"{hp} HP og fit i {inv.Navn()}. 3 i farven inviterer.") is { } tre
                        ? tre
                        : k.Pas($"{hp} HP er kun en invitation.");
            }

            return svar.Farve != Farve.UT && k.Forslag(2, Farve.UT, $"{hp} HP. 2UT inviterer.") is { } toUt
                ? toUt
                : k.Pas($"{hp} HP er kun en invitation.");
        }

        // Med kun fire trumf og hold i den fjerde farve er 3UT bedre end en 4-3-fit.
        if (fit == y && h.Længde(y) == 4 && h.HarHold(v[3].Farve)
            && k.Forslag(3, Farve.UT, $"{hp} HP og hold i {v[3].Farve.Navn()}. 3UT er udgangen.") is { } hellere)
        {
            return hellere;
        }

        if (fit is { } trumf)
        {
            return Melding.Bud(4, trumf) <= svar
                ? k.Pas("Udgangen er nået.")
                : k.Forslag(4, trumf, $"Fit i {trumf.Navn()}. Meld udgangen.");
        }

        if (svar.Farve == Farve.UT && svar.Trin >= 3)
        {
            return k.Pas("Makker har meldt udgangen. Lad den stå.");
        }

        return k.Forslag(3, Farve.UT, $"{hp} HP. Udgangskravet placeres i 3UT.");
    }
}
