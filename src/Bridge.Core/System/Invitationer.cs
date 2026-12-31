namespace Bridge.Core;

/// <summary>Åbnerens tredje melding over for svarerens invitation (2UT eller 3 i en meldt farve).</summary>
public static class Invitationer
{
    public static Meldingsforslag? Vælg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (v.Count != 4 || !k.JegÅbnede || v[0] is not { Trin: 1 } åbning || !åbning.Farve.ErKulør()
            || v[1] == Melding.Bud(2, Farve.UT))
        {
            return null;
        }

        var (svar, genmelding, sidste) = (v[1], v[2], v[3]);
        bool toUt = sidste == Melding.Bud(2, Farve.UT);
        bool treIFarve = sidste.Trin == 3 && sidste.Farve.ErKulør() && genmelding.Trin <= 2
            && (sidste.Farve == åbning.Farve || sidste.Farve == svar.Farve || sidste.Farve == genmelding.Farve)
            && !Aftaler.Kunstige(v).Contains(3);

        if (!toUt && !treIFarve)
        {
            return null;
        }

        var h = k.Hånd;
        bool fit = sidste.Farve.ErKulør()
            && h.Længde(sidste.Farve) >= (sidste.Farve == svar.Farve ? 3 : 4);
        int styrke = fit ? h.SamledePoint : h.Honnørpoint;
        int vist = Svarersgenmelding.MakkersStyrke(åbning, genmelding);

        if (styrke >= vist + 2)
        {
            if (sidste.Farve.ErMajor() && k.Forslag(4, sidste.Farve,
                $"{Pointtal.Af(styrke, h)} er mere end minimum. Tag imod invitationen.") is { } major)
            {
                return major;
            }

            if (k.Forslag(3, Farve.UT, $"{Pointtal.Af(styrke, h)} er mere end minimum. Tag imod invitationen.") is { } treUt)
            {
                return treUt;
            }

            if (sidste.Farve.ErMinor() && k.Forslag(5, sidste.Farve,
                $"{Pointtal.Af(styrke, h)} med fit. Tag imod invitationen.") is { } minor)
            {
                return minor;
            }
        }

        if (toUt && h.Længde(åbning.Farve) >= 6 && k.BilligsteBud(åbning.Farve) is { Trin: 3 } igen)
        {
            return k.Forslag(igen, $"Minimum med {h.Længde(åbning.Farve)} {åbning.Farve.Navn()}. Afslå i farven.");
        }

        return k.Pas($"{Pointtal.Af(styrke, h)} er minimum. Afslå invitationen.");
    }
}
