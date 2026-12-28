namespace Bridge.Core;

/// <summary>
/// De senere melderunder. Her er hånden allerede beskrevet én gang, så reglen er
/// forsigtighed: meld kun videre når der er noget nyt at fortælle.
/// </summary>
public static class Fortsættelse
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        var top = k.Auktion.SidsteBud;

        if (top is null)
        {
            return k.Pas("Ingen har meldt noget at bygge videre på.");
        }

        var bud = top.Value.Melding;

        // Buddet er vores eget.
        if (top.Value.Position.SammeSide(k.Mig))
        {
            // 2♣ er udgangskrav: der må ikke passes under udgang.
            if (Kravauktion.MåIkkePasse(k, bud) && Kravauktion.TilUdgang(k, bud) is { } krav)
            {
                return krav;
            }

            if (bud.Trin >= bud.Farve.Udgangstrin())
            {
                return k.Pas(bud.Trin switch
                {
                    6 => "Lilleslem er meldt. Lad den stå.",
                    7 => "Storeslem er meldt. Lad den stå.",
                    _ => "Udgangen er meldt. Lad den stå.",
                });
            }

            // Kun makkers farve hæves, og kun når de viste point tilsammen rækker.
            if (top.Value.Position == k.Makker && bud.Farve.ErKulør() && h.Længde(bud.Farve) >= 3
                && hp + h.Fordelingspoint >= Grænser.FortsætTilUdgang
                && hp + h.Fordelingspoint + MakkersLøfte(k) >= Grænser.PointTilUdgang)
            {
                // Med en minorfit og hold overalt er ni stik i utrumf lettere
                // end elleve i farven.
                if (bud.Farve.ErMinor()
                    && k.TreUtFremForMinor(bud.Farve, $"{hp} point") is { } treUt)
                {
                    return treUt;
                }

                if (k.Forslag(bud.Farve.Udgangstrin(), bud.Farve,
                    $"{hp + h.Fordelingspoint} point med fordeling og {h.Længde(bud.Farve)} {bud.Farve.Navn()}. Der er udgang.") is { } udgang)
                {
                    return udgang;
                }
            }

            return k.Pas($"{hp} point, og hånden er allerede beskrevet. Lad makker bestemme.");
        }

        // Modparten har buddet. Konkurrer kun med fit og lidt at have det i.
        if (k.MakkersSidsteBud is { } makkers
            && makkers.Farve.ErKulør()
            && h.Længde(makkers.Farve) >= 3
            && Grænser.Konkurrence.Rummer(hp)
            && k.BilligsteBud(makkers.Farve) is { Trin: <= 3 } konkurrence
            && k.Forslag(konkurrence,
                $"{h.Længde(makkers.Farve)} {makkers.Farve.Navn()} og {hp} point. Konkurrer om kontrakten.") is { } forslag)
        {
            return forslag;
        }

        return k.Pas($"{hp} point. Modparten har buddet, og der er ikke nok til at gå videre.");
    }

    /// <summary>
    /// Strafdobling af modpartens slem på sikre stik. Har makker allerede doblet,
    /// lades den stå. Null når modparten ikke har buddet på 6- eller 7-trinnet,
    /// eller stikkene mangler.
    /// </summary>
    public static Meldingsforslag? StrafAfSlem(Meldekontekst k)
    {
        if (k.Auktion.SidsteBud is not { } top || top.Position.SammeSide(k.Mig) || top.Melding.Trin < 6)
        {
            return null;
        }

        var poster = k.Auktion.Poster.ToList();

        if (poster.FindLastIndex(p => p.Position == k.Makker && p.Melding.Type == Meldingstype.Kontra)
            > poster.FindLastIndex(p => p.Melding.ErBud))
        {
            return k.Pas("Makker har strafdoblet slemmen. Lad den stå.");
        }

        var bud = top.Melding;
        int esser = k.Hånd.Antal(KortVærdi.Es);
        bool trumfEs = k.Hånd.IFarve(bud.Farve).Any(kort => kort.Værdi == KortVærdi.Es);

        string? stik = (bud.Trin, bud.Farve) switch
        {
            (7, Farve.UT) when esser >= 1 => "Es mod 7UT er et sikkert stik",
            (7, _) when trumfEs => $"Trumf-esset mod {bud} er et sikkert stik",
            (6, Farve.UT) when esser >= 2 => "To esser mod 6UT er to sikre stik",
            (6, _) when trumfEs && esser >= 2 => $"Trumf-esset og et es mere mod {bud} er to sikre stik",
            _ => null,
        };

        return stik is null ? null : k.Forslag(Melding.Kontra, $"{stik} — kontrakten går ned. Dobling.");
    }

    /// <summary>Hvor mange point makker mindst har lovet, også i konkurrenceforløb.</summary>
    private static int MakkersLøfte(Meldekontekst k)
    {
        if (k.ViÅbnede)
        {
            return Konkurrence.MakkersMinimum(k);
        }

        // Makker har svaret på min oplysningsdobling: et billigt svar lover intet.
        if (k.Mine.Contains(Melding.Kontra))
        {
            return 0;
        }

        return k.Makkers.Contains(Melding.Kontra) ? Grænser.IndmeldingOplysning.Min : Grænser.IndmeldingEtTrin.Min;
    }
}
