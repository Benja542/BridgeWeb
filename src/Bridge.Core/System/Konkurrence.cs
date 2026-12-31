namespace Bridge.Core;

/// <summary>Fælles hjælpere til meldinger i konkurrence: åbning, farveindmelding og det der følger.</summary>
public static class Konkurrence
{
    /// <summary>
    /// Er <paramref name="indmelding"/> en farveindmelding til og med 4♥ over
    /// den åbning på 1-trinnet i farve, som <paramref name="åbning"/> er?
    /// </summary>
    public static bool ErIndmeldingEfterMinÅbning(Meldingspost? indmelding, Meldingspost? åbning, Meldekontekst k)
    {
        if (indmelding is not { } i || åbning is not { } å)
        {
            return false;
        }

        var ind = i.Melding;
        var åb = å.Melding;

        return ind.ErBud && ind <= Melding.Bud(4, Farve.Hjerter) && ind.Farve.ErKulør()
            && åb is { ErBud: true, Trin: 1 } && åb.Farve.ErKulør()
            && k.Åbner == å.Position
            && !i.Position.SammeSide(å.Position)
            && k.Auktion.Poster.First(p => p.Melding.ErBud).Melding == åb;
    }

    /// <summary>
    /// Er 2UT-svaret på åbningen på 1-trinnet i farve naturligt? Det er det efter
    /// en farveindmelding på højst 2-trinnet; ellers er det Stenberg.
    /// </summary>
    public static bool ErNaturligtToUtSvar(Meldekontekst k)
    {
        var fraÅbning = k.Auktion.Poster.SkipWhile(p => !p.Melding.ErBud).Take(3).Select(p => p.Melding).ToList();

        return fraÅbning is [{ Trin: 1 } åbning, { ErBud: true, Trin: <= 2 } indmelding, var svar]
            && åbning.Farve.ErKulør() && indmelding.Farve.ErKulør()
            && svar == Melding.Bud(2, Farve.UT);
    }

    /// <summary>Er mit første bud et bud i en farve modparten har meldt før det?</summary>
    public static bool ErCuebid(Meldekontekst k, Melding mitSvar)
    {
        if (!mitSvar.ErBud || !mitSvar.Farve.ErKulør())
        {
            return false;
        }

        foreach (var post in k.Auktion.Poster)
        {
            if (post.Melding == mitSvar && post.Position == k.Mig)
            {
                return false;
            }

            if (post.Melding.ErBud && !post.Position.SammeSide(k.Mig) && post.Melding.Farve == mitSvar.Farve)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>De majorer hverken åbningen eller indmeldingen har meldt.</summary>
    public static IReadOnlyList<Farve> UmeldteMajorer(Farve åbning, Farve indmelding) =>
        Farver.Majorfarver.Where(f => f != åbning && f != indmelding).OrderByDescending(f => f).ToList();

    /// <summary>
    /// Hvor mange kort der skal til for at hæve makkers åbning efter en indmelding:
    /// tre til 1♠, fire til 1♥ og fem til en minor.
    /// </summary>
    public static int MindsteStøtte(Farve åbning) => åbning switch
    {
        Farve.Spar => 3,
        Farve.Hjerter => 4,
        _ => 5,
    };

    /// <summary>Mindste antal honnørpoint makker har vist med det han har meldt, ud fra åbningen og svaret.</summary>
    public static int MakkersMinimum(Meldekontekst k)
    {
        if (k.MakkerÅbnede && k.MakkersFørsteBud is { } åbning)
        {
            if (åbning.Farve == Farve.UT)
            {
                return åbning.Trin == 1 ? Grænser.EtUt.Min : Grænser.ToUt.Min;
            }

            if (åbning is { Trin: 2, Farve: Farve.Klør })
            {
                return Grænser.ToKlør.Min;
            }

            return åbning.Trin >= 2 ? Grænser.Spærring.Min : Grænser.Åbning.Min;
        }

        if (k.MakkersFørsteBud is { } svar)
        {
            if (svar is { Trin: 2, Farve: Farve.UT } && k.MitFørsteBud is { Trin: 1 } min && min.Farve.ErMajor())
            {
                return ErNaturligtToUtSvar(k) ? Grænser.IndmeldingToUt.Min : Grænser.Stenberg.Min;
            }

            return svar.Trin >= 2 ? Grænser.SvarInviterende.Min : Grænser.SvarSvag.Min;
        }

        return 0;
    }
}
