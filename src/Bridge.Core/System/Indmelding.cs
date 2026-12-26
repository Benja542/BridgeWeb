namespace Bridge.Core;

/// <summary>
/// Indmeldinger: hvad man gør når modparten har åbnet og ens egen side endnu
/// ikke har sagt noget. Reglerne står i prioriteret rækkefølge — den første der
/// passer, gælder.
/// </summary>
public static class Indmelding
{
    public static Meldingsforslag Vælg(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        if (k.ModpartensSidsteBud is not { } deresBud)
        {
            return k.Pas("Modparten har ikke budt, så der er intet at melde ind over.");
        }

        var deres = deresBud.Farve;

        // UT er ikke en farve: der er intet at have kort i og intet hold at teste.
        if (deres == Farve.UT)
        {
            return OverUt(k);
        }

        // 1. Jævn hånd med hold i deres farve.
        if (h.ErJævn && Grænser.EtUt.Rummer(hp) && h.HarHold(deres)
            && k.Forslag(1, Farve.UT,
                $"{hp} point, jævn fordeling og hold i {deres.Navn()}. 1UT-indmelding viser {Grænser.EtUt}.") is { } ut)
        {
            return ut;
        }

        // 2. Oplysningsdobling: kort i deres farve og støtte i alle de andre.
        if (Grænser.IndmeldingOplysning.Rummer(hp) && h.Længde(deres) <= 2
            && Farver.Kulører.Where(f => f != deres).All(f => h.Længde(f) >= 3)
            && k.Forslag(Melding.Kontra,
                $"{hp} point, kun {h.Længde(deres)} {deres.Navn()} og mindst tre i hver af de andre farver. " +
                "Oplysningsdobling beder makker vælge farve.") is { } oplysning)
        {
            return oplysning;
        }

        // 3. Med 18+ dobles der uanset fordeling; farven vises bagefter.
        if (Grænser.IndmeldingStærk.Rummer(hp)
            && k.Forslag(Melding.Kontra,
                $"{hp} point. Så stærk en hånd dobles først, uanset fordelingen — ellers bliver den aldrig fortalt.") is { } stærk)
        {
            return stærk;
        }

        // 4. Naturlig indmelding på 1-trinnet med en god femfarve.
        if (Grænser.IndmeldingEtTrin.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5))
            {
                if (h.ErGodFarve(farve) && k.KanMelde(1, farve) && k.Forslag(1, farve,
                    $"{hp} point og en god {h.Længde(farve)}-farve i {farve.Navn()}. En indmelding på 1-trinnet viser {Grænser.IndmeldingEtTrin}.") is { } etTrin)
                {
                    return etTrin;
                }
            }
        }

        // 5. Spærreindmelding: lang god farve, men for få point til at melde ind normalt.
        var spærInterval = k.ViErIZonen ? Grænser.IndmeldingSpærIZonen : Grænser.IndmeldingSpær;
        if (spærInterval.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(6))
            {
                if (h.ErGodFarve(farve) && k.BilligsteBud(farve) is { } billigst && billigst.Trin < 7
                    && k.Forslag(billigst.Trin + 1, farve,
                        $"En god {h.Længde(farve)}-farve i {farve.Navn()} og kun {hp} point. Et spring tager plads fra modparten.") is { } spær)
                {
                    return spær;
                }
            }
        }

        // 6. Indmelding på 2-trinnet koster mere og kræver derfor mere.
        var toTrinInterval = k.ViErIZonen ? Grænser.IndmeldingToTrinIZonen : Grænser.IndmeldingToTrin;
        if (toTrinInterval.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5))
            {
                bool nok = h.Længde(farve) >= 6 || h.ErGodFarve(farve);

                if (nok && k.Forslag(2, farve,
                    $"{hp} point og {h.Længde(farve)} {farve.Navn()}. En indmelding på 2-trinnet viser {toTrinInterval}{(k.ViErIZonen ? " i zonen" : "")}.") is { } toTrin)
                {
                    return toTrin;
                }
            }
        }

        return k.Pas(hp < Grænser.IndmeldingEtTrin.Min
            ? $"Kun {hp} point. Der er ikke grundlag for at blande sig."
            : $"{hp} point, men hverken en god femfarve at melde eller fordelingen til en oplysningsdobling.");
    }

    /// <summary>
    /// Indmelding over modpartens UT-åbning. Kontra er straf (15+), og en
    /// naturlig indmelding kræver en god femfarve på 2-trinnet med 8-15 point.
    /// Ingen oplysningsdobling og ingen spærring.
    /// </summary>
    private static Meldingsforslag OverUt(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (Grænser.UtStraf.Rummer(hp) && k.Forslag(Melding.Kontra,
            $"{hp} point over for modpartens UT. Kontra er strafdobling og viser {Grænser.UtStraf}.") is { } straf)
        {
            return straf;
        }

        if (Grænser.UtIndmelding.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5))
            {
                if (h.ErGodFarve(farve) && k.Forslag(2, farve,
                    $"{hp} point og en god {h.Længde(farve)}-farve i {farve.Navn()}. Over UT viser en indmelding på 2-trinnet {Grænser.UtIndmelding}.") is { } naturlig)
                {
                    return naturlig;
                }
            }
        }

        return k.Pas(hp < Grænser.UtIndmelding.Min
            ? $"Kun {hp} point. Der er ikke grundlag for at blande sig over UT."
            : $"{hp} point, men ingen god femfarve. Over UT er kontra straf, så pas.");
    }
}
