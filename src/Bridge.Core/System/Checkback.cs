namespace Bridge.Core;

/// <summary>
/// Checkback efter åbnerens UT-genmelding: 2♣ (efter 1UT) eller 3♣ (efter 2UT)
/// spørger efter trekortsstøtte til svarerens major og en umeldt firkortshjerter.
/// </summary>
public static class Checkback
{
    private static bool Relevant(Hånd h, Farve major) =>
        h.Længde(major) >= 5 || (major == Farve.Spar && h.Længde(Farve.Hjerter) >= 4);

    public static Meldingsforslag? Vælg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (v.Count == 3 && k.MakkerÅbnede)
        {
            return Spørg(k, v);
        }

        if (!Aftaler.ErCheckback(v))
        {
            return null;
        }

        return v.Count switch
        {
            4 when k.JegÅbnede => Svar(k, v),
            5 when k.MakkerÅbnede => Placér(k, v),
            6 when k.JegÅbnede => TagImod(k, v),
            _ => null,
        };
    }

    private static Meldingsforslag? Spørg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (v[0] is not { Trin: 1 } åbning || !åbning.Farve.ErKulør() || v[1].Trin != 1 || !v[1].Farve.ErMajor()
            || !Relevant(h, v[1].Farve))
        {
            return null;
        }

        if (v[2] == Melding.Bud(1, Farve.UT) && hp >= Grænser.CheckbackEtUt)
        {
            return k.Forslag(2, Farve.Klør,
                $"{hp} point. Checkback: 2♣ er kunstig og spørger efter trekortsstøtte og firkortsmajor.");
        }

        if (v[2] == Melding.Bud(2, Farve.UT) && hp >= Grænser.CheckbackToUt)
        {
            return k.Forslag(3, Farve.Klør,
                $"{hp} point. Checkback: 3♣ er udgangskrav og spørger efter trekortsstøtte og firkortsmajor.");
        }

        return null;
    }

    private static Meldingsforslag? Svar(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var h = k.Hånd;
        var major = v[1].Farve;
        bool lav = v[3].Trin == 2;
        bool maks = lav && h.Honnørpoint >= Grænser.CheckbackMaksimum;
        int trin = !lav || maks ? 3 : 2;
        string styrke = !lav ? "" : maks ? " og maksimum" : " og minimum";

        if (major == Farve.Spar && h.Længde(Farve.Hjerter) >= 4
            && k.Forslag(trin, Farve.Hjerter, $"Fire hjerter{styrke}.") is { } hjerter)
        {
            return hjerter;
        }

        if (h.Længde(major) >= 3
            && k.Forslag(trin, major, $"Trekortsstøtte i {major.Navn()}{styrke}.") is { } støtte)
        {
            return støtte;
        }

        return maks
            ? k.Forslag(2, Farve.UT, "Ingen støtte, men maksimum.")
            : k.Forslag(lav ? 2 : 3, Farve.Ruder, $"Ingen støtte til majoren{styrke}. Ruder er kunstig.");
    }

    private static Meldingsforslag? Placér(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var major = v[1].Farve;
        var svar = v[4];
        bool efterToUt = v[3].Trin == 3;
        bool maks = !efterToUt && (svar.Trin == 3 || svar.Farve == Farve.UT);
        int makker = efterToUt ? Grænser.GenmeldingToUt.Min : maks ? Grænser.CheckbackMaksimum : 12;

        Farve? fit = svar.Farve == major && h.Længde(major) >= 5 ? major
            : svar.Farve == Farve.Hjerter && h.Længde(Farve.Hjerter) >= 4 ? Farve.Hjerter
            : null;

        bool udgang = hp + makker >= Grænser.PointTilUdgang || efterToUt;

        if (fit is { } f && hp + h.Fordelingspoint + makker >= Grænser.PointTilSlem
            && (Slem.MakkerVilForstå(k, f)
                ? k.Forslag(Slem.Esspørgsmål, $"Slemstyrke og fit i {f.Navn()}. Spørg efter esser.")
                : k.Forslag(6, f, $"Slemstyrke og fit i {f.Navn()}. Meld lilleslem.")) is { } slem)
        {
            return slem;
        }

        if (fit is { } trumf)
        {
            if (udgang && k.Forslag(4, trumf, $"Otte trumf i {trumf.Navn()}. Meld udgangen.") is { } major4)
            {
                return major4;
            }

            if (hp >= 12 && svar.Trin == 2 && k.Forslag(3, trumf, $"{hp} point og fit. Inviter til udgang.") is { } invit)
            {
                return invit;
            }

            return k.Pas($"{hp} point. Fit, men ikke udgang.");
        }

        if (udgang && k.Forslag(3, Farve.UT, $"{hp} point og intet majorfit. 3UT er udgangen.") is { } treUt)
        {
            return treUt;
        }

        if (svar.Trin == 2 && k.Forslag(2, Farve.UT, $"{hp} point og intet majorfit. 2UT inviterer.") is { } toUt)
        {
            return toUt;
        }

        return k.Pas($"{hp} point. Der er ikke udgang.");
    }

    private static Meldingsforslag? TagImod(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        var sidste = v[5];
        int hp = k.Hånd.Honnørpoint;

        if (sidste.Trin >= sidste.Farve.Udgangstrin() || sidste == Slem.Esspørgsmål)
        {
            return null;
        }

        if (hp >= 13)
        {
            var udgang = sidste.Farve == Farve.UT ? Melding.Bud(3, Farve.UT) : Melding.Bud(4, sidste.Farve);
            if (k.Forslag(udgang, $"{hp} point er nok til at tage imod invitationen.") is { } tag)
            {
                return tag;
            }
        }

        return k.Pas($"{hp} point. Afslå invitationen.");
    }
}
