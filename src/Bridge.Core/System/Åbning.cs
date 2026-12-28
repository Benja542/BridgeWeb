namespace Bridge.Core;

/// <summary>
/// Åbningsmeldinger i dansk standard med femfarve spar og firfarve hjerter.
/// Rækkefølgen af reglerne er selve systemet: den første der passer, gælder.
/// </summary>
public static class Åbning
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        var hånd = k.Hånd;
        int hp = hånd.Honnørpoint;

        // Kravåbning. Den eneste melding makker ikke må passe på.
        if (Grænser.ToKlør.Rummer(hp))
        {
            return new Meldingsforslag(Melding.Bud(2, Farve.Klør),
                $"{hp} point. 2♣ er kravmelding ({Grænser.ToKlør}) og siger intet om klør — makker skal melde igen.");
        }

        if (hånd.ErJævn && Grænser.ToUt.Rummer(hp))
        {
            return new Meldingsforslag(Melding.Bud(2, Farve.UT),
                $"{hp} point og jævn fordeling ({hånd.Fordeling}). 2UT viser {Grænser.ToUt}.");
        }

        if (hånd.ErJævn && Grænser.EtUt.Rummer(hp))
        {
            return new Meldingsforslag(Melding.Bud(1, Farve.UT),
                $"{hp} point og jævn fordeling ({hånd.Fordeling}). 1UT viser {Grænser.EtUt}.");
        }

        if (Grænser.Åbning.Rummer(hp) || (hp >= Grænser.ReglenOm20Mindst && hånd.OpfylderReglenOm20()))
        {
            // Regel 15 i 4. hånd: ligger hånden omkring åbningsgrænsen, åbnes der kun
            // når point plus antal spar når 15 — ellers er det bedre at passe ud.
            return Grænser.Regel15Område.Rummer(hp) && Regel15Pas(k, hånd, hp) is { } pas
                ? pas
                : Énåbning(hånd, hp);
        }

        // 3. hånd: en let åbning med en god femfarve, fordi makker allerede har passet.
        if (k.Sæde == 3 && Grænser.TredjeHåndLet.Rummer(hp)
            && hånd.FarverMedMindst(5).Where(f => hånd.Længde(f) < 7 && hånd.ErGodFarve(f))
                .Select(f => (Farve?)f).FirstOrDefault() is { } godFarve)
        {
            return new Meldingsforslag(Melding.Bud(1, godFarve),
                $"3. hånd med {hp} point ({Grænser.TredjeHåndLet}) og en god {hånd.Længde(godFarve)}-farve i {godFarve.Navn()}. Let åbning i 1 i farven.");
        }

        if (Grænser.Spærring.Rummer(hp))
        {
            if (Spærreåbning(k, hånd, hp) is { } spærring)
            {
                // Regel 15 gælder også svag to og spærring i 4. hånd.
                return Regel15Pas(k, hånd, hp) ?? spærring;
            }
        }

        return new Meldingsforslag(Melding.Pas,
            hp < Grænser.Åbning.Min
                ? $"Kun {hp} point og ingen lang farve at spærre med. Pas."
                : $"{hp} point, men ingen åbning der passer. Pas.");
    }

    /// <summary>Pas efter regel 15, hvis jeg sidder i 4. hånd og point plus spar ikke rækker; ellers null.</summary>
    private static Meldingsforslag? Regel15Pas(Meldekontekst k, Hånd hånd, int hp)
    {
        int spar = hånd.Længde(Farve.Spar);

        return k.Sæde == 4 && hp + spar < Grænser.Regel15Sum
            ? new Meldingsforslag(Melding.Pas,
                $"4. hånd: {hp} point og {spar} spar giver {hp + spar}, og regel 15 kræver {Grænser.Regel15Sum}. Pas spillet ud.")
            : null;
    }

    private static Meldingsforslag Énåbning(Hånd hånd, int hp)
    {
        string styrke = Grænser.Åbning.Rummer(hp)
            ? $"{hp} point"
            : $"{hp} point, men reglen om 20 er opfyldt";

        // Spar først: 1♠ lover fem.
        if (hånd.Længde(Farve.Spar) >= 5)
        {
            return new Meldingsforslag(Melding.Bud(1, Farve.Spar),
                $"{styrke} og {hånd.Længde(Farve.Spar)} spar. 1♠ lover mindst fem.");
        }

        // Hjerter er firfarve i dette system.
        if (hånd.Længde(Farve.Hjerter) >= 4)
        {
            return new Meldingsforslag(Melding.Bud(1, Farve.Hjerter),
                $"{styrke} og {hånd.Længde(Farve.Hjerter)} hjerter. 1♥ lover mindst fire.");
        }

        var minor = hånd.Åbningsminor();
        return new Meldingsforslag(Melding.Bud(1, minor),
            $"{styrke}, men hverken femfarve spar eller firfarve hjerter. " +
            $"1{minor.Symbol()} med {hånd.Længde(minor)} kort er den bedste åbning.");
    }

    private static Meldingsforslag? Spærreåbning(Meldekontekst k, Hånd hånd, int hp)
    {
        bool izonen = k.ViErIZonen;

        // Otte kort eller mere: spær helt op på fire-trinnet.
        var meget = hånd.LængsteFarve;
        if (hånd.Længde(meget) >= 8)
        {
            return new Meldingsforslag(Melding.Bud(4, meget),
                $"{hånd.Længde(meget)} {meget.Navn()} og kun {hp} point. Spær så højt som muligt.");
        }

        var syv = hånd.LængsteFarve;
        if (hånd.Længde(syv) >= 7 && (!izonen || hånd.ErGodFarve(syv)))
        {
            return new Meldingsforslag(Melding.Bud(3, syv),
                izonen
                    ? $"God syvfarve i {syv.Navn()} og kun {hp} point. I zonen kræver 3{syv.Symbol()} en god farve."
                    : $"Syvfarve i {syv.Navn()} og kun {hp} point. 3{syv.Symbol()} tager plads fra modparten.");
        }

        // Svag to findes ikke i klør — 2♣ er optaget af kravåbningen. Farven
        // skal være god; ellers koster spærringen mere end den gavner.
        var seks = new[] { Farve.Spar, Farve.Hjerter, Farve.Ruder }
            .FirstOrDefault(f => hånd.Længde(f) == 6 && hånd.ErGodFarve(f), Farve.UT);

        var svagTo = izonen ? Grænser.SvagToIZonen : Grænser.Spærring;

        if (seks != Farve.UT && svagTo.Rummer(hp))
        {
            return new Meldingsforslag(Melding.Bud(2, seks),
                $"God sekskortfarve i {seks.Navn()} og {hp} point. Svag to viser netop det: {svagTo} point og seks kort{(izonen ? " i zonen" : "")}.");
        }

        return null;
    }
}
