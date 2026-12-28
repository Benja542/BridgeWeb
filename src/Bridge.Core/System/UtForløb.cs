namespace Bridge.Core;

/// <summary>UT-åbnerens tredje melding efter Stayman og overføringer.</summary>
public static class UtForløb
{
    public static Meldingsforslag? Åbner(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (v.Count != 4 || !k.JegÅbnede || v[0].Farve != Farve.UT)
        {
            return null;
        }

        int grund = v[0].Trin;
        var mål = UtKonventioner.ErOverføringTil(v[1], grund);
        bool stayman = UtKonventioner.ErStayman(v[1], grund);

        if (mål is null && !stayman)
        {
            return null;
        }

        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var sidste = v[3];
        bool maks = hp >= Grænser.TagUtInvitation(grund);

        // Kvantitativt 4UT: slem med toppen.
        if (sidste == Slem.Esspørgsmål)
        {
            if (hp < Grænser.EtUt.Max + (grund == 2 ? 4 : 0))
            {
                return k.Pas($"{hp} point er ikke toppen. 4UT bliver stående.");
            }

            return mål is { } m && h.Længde(m) >= 3
                ? k.Forslag(6, m, $"{hp} point i toppen og fit. Meld lilleslem.")
                : k.Forslag(6, Farve.UT, $"{hp} point i toppen. Meld lilleslem.");
        }

        // Den major makker har vist: overføringsmålet, eller efter Stayman den han støttede
        // eller den anden end min.
        Farve? major = mål
            ?? (sidste.Farve.ErMajor() ? sidste.Farve : v[2].Farve == Farve.Hjerter ? Farve.Spar : null);
        bool fit = major is { } f && h.Længde(f) >= (mål is null ? 4 : 3);

        if (sidste == Melding.Bud(3, Farve.UT))
        {
            return fit
                ? k.Forslag(4, major!.Value, $"Fit i {major.Value.Navn()}: ret 3UT til udgang i majoren.")
                : k.Pas("Intet majorfit. 3UT bliver stående.");
        }

        if (sidste == Melding.Bud(2, Farve.UT))
        {
            if (maks)
            {
                return fit
                    ? k.Forslag(4, major!.Value, $"{hp} point i toppen og fit. Meld udgangen.")
                    : k.Forslag(3, Farve.UT, $"{hp} point i toppen. Tag imod invitationen.");
            }

            return fit && k.Forslag(3, major!.Value, "Minimum, men fit: spil 3 i majoren.") is { } tre
                ? tre
                : k.Pas($"{hp} point er minimum. Afslå invitationen.");
        }

        if (sidste.Trin == 3 && sidste.Farve.ErMajor() && (sidste.Farve == mål || sidste.Farve == v[2].Farve))
        {
            return maks || (mål is not null && h.Længde(sidste.Farve) >= 3 && hp > Grænser.EtUt.Min)
                ? k.Forslag(4, sidste.Farve, $"{hp} point. Tag imod invitationen.")
                : k.Pas($"{hp} point er minimum. Afslå invitationen.");
        }

        // Makker viste en farve mere (hjerter efterfulgt af spar).
        if (mål == Farve.Hjerter && sidste == Melding.Bud(grund + 1, Farve.Spar))
        {
            if (h.Længde(Farve.Spar) >= 4)
            {
                return k.Forslag(maks || grund == 2 ? 4 : 3, Farve.Spar, "Fit i spar.");
            }

            if (h.Længde(Farve.Hjerter) >= 3)
            {
                return k.Forslag(maks || grund == 2 ? 4 : 3, Farve.Hjerter, "Fit i hjerter.");
            }

            return k.Forslag(maks || grund == 2 ? 3 : 2, Farve.UT, "Intet majorfit.");
        }

        return null;
    }
}
