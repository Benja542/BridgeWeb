namespace Bridge.Core;

/// <summary>
/// Dansk standard med femfarve spar og firfarve hjerter. Indgangen til hele
/// meldelogikken: giv en auktion og en hånd, få den melding systemet vil afgive
/// og begrundelsen for den.
/// </summary>
public static class Meldesystem
{
    public const string Navn = "Dansk standard — femfarve spar, firfarve hjerter";

    public static Meldingsforslag Foreslå(Auktion auktion, Hånd hånd, Zone zone = Zone.Ingen)
    {
        if (auktion.ErSluttet)
        {
            throw new InvalidOperationException("Meldingerne er slut — der skal ikke meldes mere.");
        }

        var kontekst = new Meldekontekst(auktion, hånd, zone);
        var forslag = Vælg(kontekst);

        // Sikkerhedsnet. En regel kan i en usædvanlig meldesituation nå frem til
        // et bud der ikke er lovligt; så er pas det eneste rigtige. Forslaget
        // mærkes som tvunget, så fejlen kan opdages i testene.
        if (!auktion.ErLovlig(forslag.Melding))
        {
            return new Meldingsforslag(Melding.Pas,
                "Der er ikke en lovlig melding der passer på hånden her. Pas.",
                Tvunget: true);
        }

        return forslag;
    }

    private static Meldingsforslag Vælg(Meldekontekst k) => k.Fase switch
    {
        Meldefase.Åbning => Åbning.Vælg(k),
        Meldefase.SvarPåEsspørgsmål => Slem.Svar(k),
        Meldefase.EfterEsssvar => Slem.EfterSvar(k),
        Meldefase.SvarPåDobling => SvarPåDobling.Vælg(k),
        Meldefase.Indmelding => Indmelding.Vælg(k),
        Meldefase.Svar => Svar.Vælg(k),
        Meldefase.SvarEfterIndmelding => SvarEfterIndmelding.Vælg(k),
        Meldefase.EfterEgenNegativDobling => SvarEfterIndmelding.EfterEgenDobling(k),
        Meldefase.SvarPåGenåbning => ÅbnerEfterIndmelding.SvarPåGenåbning(k),
        Meldefase.EfterNegativDobling => ÅbnerEfterIndmelding.EfterNegativDobling(k),
        Meldefase.EfterCuebid => ÅbnerEfterIndmelding.EfterCuebid(k),
        Meldefase.Genåbning => ÅbnerEfterIndmelding.Genåbning(k),
        Meldefase.Genmelding => Genmelding.Vælg(k),
        Meldefase.Svarersgenmelding => Svarersgenmelding.Vælg(k),
        _ => Fortsættelse.Vælg(k),
    };
}
