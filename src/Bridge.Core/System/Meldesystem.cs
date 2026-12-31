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

        // Er der udgangskrav, må der aldrig passes på vores eget bud under udgang.
        if (forslag.Melding.ErPas && auktion.SidsteBud is { } top && top.Position.SammeSide(auktion.ITur)
            && !auktion.ErKontret && !auktion.ErRedoblet && Kravauktion.MåIkkePasse(kontekst, top.Melding)
            && Kravauktion.TilUdgang(kontekst, Kravauktion.SidsteNaturlige(kontekst) ?? top.Melding) is { } krav)
        {
            forslag = krav;
        }

        if (forslag.Melding.ErPas && Kravauktion.SvarPåCuebid(kontekst) is { } cuesvar)
        {
            forslag = cuesvar;
        }

        // Mod modpartens udgang: strafdobl når det giver mening, og sig ellers hvorfor ikke.
        if (forslag.Melding.ErPas && Strafdobling.Vurder(kontekst) is { } straf)
        {
            forslag = straf;
        }

        // Har modparten fundet tilpasning i en delkontrakt, sælger vi ikke ud.
        if (forslag.Melding.ErPas && Kampmelding.Vurder(kontekst) is { } kamp)
        {
            forslag = kamp;
        }

        // Udgang i major kun med otte viste trumfer.
        if (Trumfsikring.Vurder(kontekst, forslag.Melding) is { } sikret)
        {
            forslag = sikret;
        }

        // Sikkerhedsnet. En regel kan i en usædvanlig meldesituation nå frem til
        // et bud der ikke er lovligt; så er pas det eneste rigtige. Forslaget
        // mærkes som tvunget, så fejlen kan opdages i testene.
        if (!auktion.ErLovlig(forslag.Melding))
        {
            return new Meldingsforslag(Melding.Pas,
                "Der er ikke en lovlig melding der passer på hånden her. Pas.",
                Tvunget: true);
        }

        return Forklaringer.Udvid(kontekst, forslag);
    }

    /// <summary>Hvad melding nummer <paramref name="nr"/> betyder for alle ved bordet.</summary>
    public static string? Betydning(Auktion auktion, int nr, Hånd hånd, Zone zone = Zone.Ingen)
    {
        var før = new Auktion(auktion.Giver);

        foreach (var post in auktion.Poster.Take(nr))
        {
            før.Meld(post.Melding);
        }

        return Forklaringer.Offentlig(new Meldekontekst(før, hånd, zone), auktion.Poster[nr].Melding);
    }

    private static Meldingsforslag Vælg(Meldekontekst k) => k.Fase switch
    {
        // Slemdoblinger går forud for alle faser.
        _ when Fortsættelse.StrafAfSlem(k) is { } slemstraf => slemstraf,
        Meldefase.Åbning => Åbning.Vælg(k),
        _ when Strafdobling.LadStå(k) is { } lad => lad,
        _ when Kampmelding.SvarPåDobling(k) is { } svar => svar,
        Meldefase.SvarPåEsspørgsmål => Slem.Svar(k),
        Meldefase.EfterEsssvar => Slem.EfterSvar(k),
        _ when Slem.Kongeforløb(k) is { } konger => konger,
        _ when SvarPåDobling.EfterUtFlugt(k) is { } flugtstraf => flugtstraf,
        _ when Konventioner.Vælg(k) is { } aftalt => aftalt,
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
