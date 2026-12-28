namespace Bridge.Core;

/// <summary>
/// Svar på makkers oplysningsdobling. Doblingen beder om en farve, så pas er
/// kun en mulighed hvis der intet er at melde — og styrken vises med hvor højt
/// der springes.
/// </summary>
public static class SvarPåDobling
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        int medFordeling = hp + h.Fordelingspoint;
        var deres = DoblesBud(k).Farve;

        // Makker har strafdoblet modpartens UT: lad doblingen stå. Kun en svag
        // hånd med en lang farve flygter.
        if (deres == Farve.UT)
        {
            return EfterStrafdobling(k, hp);
        }

        // Utrumf kræver hold i modpartens farve.
        if (h.HarHold(deres))
        {
            if (Grænser.SvarUdgang.Rummer(hp) && k.Forslag(3, Farve.UT,
                $"{hp} point og godt hold i {deres.Navn()}. 3ut er udgangen.") is { } treUt)
            {
                return treUt;
            }

            if (Grænser.SvarInviterende.Rummer(hp) && k.Forslag(2, Farve.UT,
                $"{hp} point og godt hold i {deres.Navn()}. 2ut inviterer.") is { } toUt)
            {
                return toUt;
            }

            if (Grænser.SvarSvag.Rummer(hp) && k.Forslag(1, Farve.UT,
                $"{hp} point og hold i {deres.Navn()}.") is { } etUt)
            {
                return etUt;
            }
        }

        // Spring til udgang i major med femfarve og udgangsstyrke.
        if (Grænser.SvarUdgang.Rummer(medFordeling) && h.LangMajorHøjestFørst(5) is { } udgangsmajor
            && k.Forslag(4, udgangsmajor,
                $"{medFordeling} point med fordeling og {h.Længde(udgangsmajor)} {udgangsmajor.Navn()}. Meld udgangen.") is { } udgang)
        {
            return udgang;
        }

        // Udgangsstyrke uden femfarve i major og uden hold: et billigt svar ville
        // vise 0-8. Cuebid i den doblede farve er udgangskrav.
        if (!k.ViÅbnede && Grænser.SvarUdgang.Rummer(medFordeling) && !h.HarHold(deres)
            && h.LangMajorHøjestFørst(5) is null
            && k.BilligsteBud(deres) is { Trin: <= 3 } cue
            && k.Forslag(cue,
                $"{medFordeling} point med fordeling uden femfarve i major og uden hold i {deres.Navn()}. Cuebid i modpartens farve er udgangskrav.") is { } cuebid)
        {
            return cuebid;
        }

        var farve = Svarfarve(h, deres, [.. k.Modpartens.Where(p => p.Melding.ErBud).Select(p => p.Melding.Farve)]);
        var billigst = k.BilligsteBud(farve);

        if (billigst is not { } bud)
        {
            return k.Pas($"{hp} point, men der er ikke plads til at svare på doblingen.");
        }

        // Har makkers makker meldt over doblingen, er der ikke længere svarpligt.
        bool fri = k.Auktion.SidsteBud is { } top && top.Melding != DoblesBud(k);
        if (fri && (hp < 6 || (bud.Trin >= 4 && (hp < 9 || h.Længde(farve) < 5))))
        {
            return k.Pas($"{hp} point. Modparten har meldt over doblingen, så jeg må gerne passe.");
        }

        // En dobling på 4-trinnet passes normalt, medmindre hånden har en lang farve.
        if (!fri && DoblesBud(k).Trin >= 4 && h.Længde(farve) < 6 && (h.Længde(farve) < 5 || hp < 9))
        {
            return k.Pas($"{hp} point. Over en melding på {DoblesBud(k).Trin}-trinnet lader jeg doblingen stå.");
        }

        // Spring med 9-12, aldrig forbi udgangen og kun når der er plads under den.
        if (Grænser.DoblingSpring.Rummer(medFordeling) && !fri && bud.Trin + 1 < farve.Udgangstrin() + (farve.ErMajor() ? 1 : 0)
            && bud.Trin <= 2
            && k.Forslag(bud.Trin + 1, farve,
                $"{medFordeling} point og {h.Længde(farve)} {farve.Navn()}. Et spring viser {Grænser.DoblingSpring}.") is { } spring)
        {
            return spring;
        }

        return k.Forslag(bud,
                $"{hp} point og {h.Længde(farve)} {farve.Navn()}. Makkers dobling beder om en farve — meld den billigst.")
            ?? k.Pas($"{hp} point og intet at melde.");
    }

    /// <summary>
    /// Vi har strafdoblet modpartens UT, og de er flygtet: herefter er alle vores
    /// kontraer straf. Null når der ikke er flygtet, eller når de almindelige
    /// regler skal afgøre meldingen.
    /// </summary>
    public static Meldingsforslag? EfterUtFlugt(Meldekontekst k)
    {
        if (k.ViÅbnede)
        {
            return null;
        }

        var poster = k.Auktion.Poster.ToList();
        int straf = Enumerable.Range(0, poster.Count).FirstOrDefault(i =>
            poster[i].Melding.Type == Meldingstype.Kontra && poster[i].Position.SammeSide(k.Mig)
            && poster.Take(i).Last(p => p.Melding.ErBud).Melding.Farve == Farve.UT, -1);
        int sidsteBud = poster.FindLastIndex(p => p.Melding.ErBud);

        // Intet bud efter kontraen: doblingen af UT står stadig.
        if (straf < 0 || sidsteBud < straf)
        {
            return null;
        }

        var doblet = poster.Take(straf).Last(p => p.Melding.ErBud).Melding;
        int dobling = poster.FindLastIndex(p => p.Melding.Type == Meldingstype.Kontra);

        if (dobling > sidsteBud && poster[dobling].Position == k.Makker)
        {
            return k.Pas($"Makker har strafdoblet {doblet}; også doblingen af flugten er straf. Lad den stå.");
        }

        bool doblingsmand = poster[straf].Position == k.Mig;

        if (poster[sidsteBud].Position.SammeSide(k.Mig) || (!doblingsmand && k.JegHarBudt))
        {
            return null;
        }

        var farve = poster[sidsteBud].Melding.Farve;
        int længde = k.Længde(farve);
        int hp = k.Point;

        if ((længde >= 4 || (!doblingsmand && længde >= 3 && hp >= 7))
            && k.Forslag(Melding.Kontra, doblingsmand
                ? $"{længde} {farve.Navn()} efter strafdoblingen af {doblet}. Dobling af flugten er straf."
                : $"Makker har strafdoblet {doblet}; X af flugten er også straf. {hp} point og {længde} {farve.Navn()}.") is { } kontra)
        {
            return kontra;
        }

        // Doblingsmanden har 15+ og følger ellers de almindelige regler.
        return doblingsmand
            ? null
            : k.Pas($"{hp} point. Makker har strafdoblet {doblet} og kan selv handle over flugten.");
    }

    /// <summary>Buddet makker doblede: det sidste bud før makkers kontra.</summary>
    private static Melding DoblesBud(Meldekontekst k)
    {
        var poster = k.Auktion.Poster;
        int dobling = poster.ToList().FindLastIndex(p => p.Position == k.Makker && p.Melding.Type == Meldingstype.Kontra);

        return poster.Take(dobling).Last(p => p.Melding.ErBud).Melding;
    }

    /// <summary>
    /// Makker har strafdoblet UT. Pas er normalt; med 0-4 point og en femfarve
    /// flygtes der til den billigste udgave af den længste farve.
    /// </summary>
    private static Meldingsforslag EfterStrafdobling(Meldekontekst k, int hp)
    {
        var h = k.Hånd;
        var lang = h.LængsteFarve;

        if (Grænser.DoblingFlugt.Rummer(hp) && h.Længde(lang) >= 5 && k.BilligsteBud(lang) is { Trin: <= 3 } flugt
            && k.Forslag(flugt,
                $"Kun {hp} point og {h.Længde(lang)} {lang.Navn()}. Makkers dobling er straf, men her er {flugt} bedre end at lade UT stå doblet.") is { } flugtbud)
        {
            return flugtbud;
        }

        return k.Pas($"{hp} point. Makkers dobling af UT er straf — lad den stå.");
    }

    /// <summary>
    /// Den farve doblingen beder om: den længste umeldte, og ved lige længde en
    /// major frem for en minor.
    /// </summary>
    /// <summary>Længste farve modparten ikke har budt; majorer og højere farver foretrækkes.</summary>
    private static Farve Svarfarve(Hånd hånd, Farve deres, IReadOnlyList<Farve> budte) => Farver.Kulører
        .Where(f => f != deres)
        .OrderBy(f => budte.Contains(f) && hånd.Længde(f) < 5)
        .ThenByDescending(hånd.Længde)
        .ThenByDescending(f => f.ErMajor())
        .ThenByDescending(f => f)
        .First();
}
