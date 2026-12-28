namespace Bridge.Core;

/// <summary>Emner at træne meldinger i.</summary>
public enum Meldeemne
{
    Alle,
    Åbning,
    SvarPåUt,
    SvarPåFarve,
    Genmelding,
    Svarersgenmelding,
    Indmelding,
    Konkurrence,
    Slem,
}

/// <summary>Hvilket emne en melding hører til, og om et spil giver en melding i et emne.</summary>
public static class Meldeemner
{
    /// <summary>Emnerne man kan vælge mellem, med "Alle" først.</summary>
    public static IReadOnlyList<Meldeemne> Alle { get; } = Enum.GetValues<Meldeemne>();

    public static string Navn(this Meldeemne emne) => emne switch
    {
        Meldeemne.Alle => "Alle",
        Meldeemne.Åbning => "Åbning",
        Meldeemne.SvarPåUt => "Svar på UT-åbning",
        Meldeemne.SvarPåFarve => "Svar på åbning i farve",
        Meldeemne.Genmelding => "Åbners genmelding",
        Meldeemne.Svarersgenmelding => "Svarers genmelding",
        Meldeemne.Indmelding => "Indmelding",
        Meldeemne.Konkurrence => "Konkurrence",
        Meldeemne.Slem => "Slem",
        _ => emne.ToString(),
    };

    /// <summary>
    /// Emnet for den melding <paramref name="hånd"/> skal afgive nu, ud fra meldefasen og det
    /// systemet ville melde; null for de senere meldinger, der ikke hører til et emne.
    /// </summary>
    public static Meldeemne? Emne(Auktion auktion, Hånd hånd, Zone zone, Melding systemets)
    {
        var fase = new Meldekontekst(auktion, hånd, zone).Fase;

        if (fase is Meldefase.SvarPåEsspørgsmål or Meldefase.EfterEsssvar
            || systemets.ErBud && (systemets.Trin >= 6 || systemets.Trin == 4 && systemets.Farve == Farve.UT))
        {
            return Meldeemne.Slem;
        }

        return fase switch
        {
            Meldefase.Åbning => Meldeemne.Åbning,
            Meldefase.Svar => auktion.Poster.Any(p => p.Melding.ErBud) && auktion.Poster.First(p => p.Melding.ErBud).Melding.Farve == Farve.UT
                ? Meldeemne.SvarPåUt
                : Meldeemne.SvarPåFarve,
            Meldefase.Genmelding => Meldeemne.Genmelding,
            Meldefase.Svarersgenmelding => Meldeemne.Svarersgenmelding,
            Meldefase.Indmelding => Meldeemne.Indmelding,
            Meldefase.SvarPåDobling or Meldefase.SvarEfterIndmelding or Meldefase.EfterEgenNegativDobling
                or Meldefase.SvarPåGenåbning or Meldefase.EfterNegativDobling or Meldefase.EfterCuebid
                or Meldefase.Genåbning => Meldeemne.Konkurrence,
            _ => null,
        };
    }

    /// <summary>
    /// Får <paramref name="elev"/> en melding i <paramref name="emne"/>, når systemet melder alle fire
    /// hænder? Ved åbning og indmelding tæller kun et bud, ikke pas.
    /// </summary>
    public static bool Passer(Kortgivning givning, Zone zone, Meldeemne emne, Position elev)
    {
        if (emne == Meldeemne.Alle)
        {
            return true;
        }

        var auktion = new Auktion(givning.Giver);

        for (int i = 0; i < 40 && !auktion.ErSluttet; i++)
        {
            var hånd = givning[auktion.ITur];
            var forslag = Meldesystem.Foreslå(auktion, hånd, zone);

            if (auktion.ITur == elev
                && Emne(auktion, hånd, zone, forslag.Melding) == emne
                && (forslag.Melding.ErBud || emne is not (Meldeemne.Åbning or Meldeemne.Indmelding)))
            {
                return true;
            }

            auktion.Meld(forslag.Melding);
        }

        return false;
    }
}
