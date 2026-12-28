namespace Bridge.Core;

/// <summary>
/// Udgangsforsøg efter 1M–2M: en ny farve viser en farve hvor åbneren mangler
/// hjælp. Svareren melder udgang med hjælp eller maksimum, ellers 3 i majoren.
/// </summary>
public static class Udgangsforsøg
{
    public static Meldingsforslag? Vælg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (v.Count < 2 || v[0] is not { Trin: 1 } åbning || !åbning.Farve.ErMajor()
            || v[1] != Melding.Bud(2, åbning.Farve))
        {
            return null;
        }

        var trumf = åbning.Farve;

        return v.Count switch
        {
            2 when k.JegÅbnede => Forsøg(k, trumf),
            3 when k.MakkerÅbnede && (Aftaler.ErUdgangsforsøg(v) || v[2] == Melding.Bud(3, trumf)) =>
                Svar(k, trumf, v[2].Farve),
            4 when k.JegÅbnede && v[3].Farve == trumf =>
                k.Pas("Makker har svaret på udgangsforsøget. Lad kontrakten stå."),
            _ => null,
        };
    }

    private static Meldingsforslag? Forsøg(Meldekontekst k, Farve trumf)
    {
        var h = k.Hånd;
        int samlet = h.SamledePoint;

        if (!Grænser.Udgangsforsøg.Rummer(samlet))
        {
            return null;
        }

        // Forsøgsfarven: mindst tre kort og de færreste honnørpoint.
        var svag = Farver.Kulører
            .Where(f => f != trumf && h.Længde(f) >= 3 && h.IFarve(f).Sum(c => c.Honnørpoint) <= 4)
            .OrderBy(f => h.IFarve(f).Sum(c => c.Honnørpoint))
            .ThenByDescending(h.Længde)
            .Select(f => k.BilligsteBud(f))
            .FirstOrDefault(b => b is { } bud && bud < Melding.Bud(3, trumf));

        if (svag is { } forsøg)
        {
            return k.Forslag(forsøg,
                $"{samlet} point med fordeling. Udgangsforsøg: {forsøg.Farve.Navn()} er farven hvor jeg mangler hjælp.");
        }

        return k.Forslag(3, trumf, $"{samlet} point med fordeling. 3{trumf.Symbol()} inviterer til udgang.");
    }

    private static Meldingsforslag? Svar(Meldekontekst k, Farve trumf, Farve forsøg)
    {
        var h = k.Hånd;
        int samlet = h.SamledePoint;

        bool generel = forsøg == trumf;
        bool hjælp = !generel
            && (h.Længde(forsøg) <= 1 || h.IFarve(forsøg).Any(c => c.Værdi >= KortVærdi.Konge)
                || h.IFarve(forsøg).Count(c => c.Værdi >= KortVærdi.Knægt) >= 2);

        if ((samlet >= 9 || (samlet >= 7 && hjælp) || (generel && samlet >= 8))
            && k.Forslag(4, trumf,
                $"{samlet} point med fordeling{(hjælp ? $" og hjælp i {forsøg.Navn()}" : "")}. Tag imod og meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        if (!generel && k.Forslag(3, trumf,
            $"{samlet} point med fordeling{(hjælp ? "" : $" uden hjælp i {forsøg.Navn()}")}. Afslå forsøget.") is { } nej)
        {
            return nej;
        }

        return k.Pas($"{samlet} point med fordeling. Afslå invitationen.");
    }
}
