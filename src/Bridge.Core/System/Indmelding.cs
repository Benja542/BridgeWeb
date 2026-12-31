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

        // 0. Fem-fem: tofarvemelding.
        if (Tofarver.Indmeld(k, deresBud) is { } tofarve)
        {
            return tofarve;
        }

        // 1. Jævn hånd med hold i deres farve.
        if (h.ErJævn && Grænser.EtUt.Rummer(hp) && h.HarHold(deres)
            && k.Forslag(1, Farve.UT,
                $"{hp} HP, jævn fordeling og hold i {deres.Navn()}. 1UT-indmelding viser {Grænser.EtUt}.") is { } ut)
        {
            return ut;
        }

        // Har jeg allerede doblet, er hånden vist. Kun med 18+ dobles der igen på lavt niveau.
        bool harDoblet = k.Mine.Contains(Melding.Kontra);
        if (harDoblet && (deresBud.Trin > 2 || !Grænser.IndmeldingStærk.Rummer(hp)))
        {
            return k.Pas($"{hp} HP. Jeg har allerede vist hånden med min dobling.");
        }

        // 2. Oplysningsdobling: kort i deres farve og støtte i alle de andre.
        // Der loves altid to firfarver; har modparten vist to farver, er det de to sidste.
        if (deresBud.Trin < 5 && Grænser.IndmeldingOplysning.Rummer(hp) && h.Længde(deres) <= 2
            && Farver.Kulører.Where(f => !DeresFarve(k, f))
                .All(f => h.Længde(f) >= (Farver.Kulører.Count(x => DeresFarve(k, x)) >= 2 ? 4 : 3))
            && Farver.Kulører.Count(f => !DeresFarve(k, f) && h.Længde(f) >= 4) >= 2
            && k.Forslag(Melding.Kontra,
                $"{hp} HP, kun {h.Længde(deres)} {deres.Navn()} og mindst tre i hver af de andre farver. " +
                "Oplysningsdobling beder makker vælge farve.") is { } oplysning)
        {
            return oplysning;
        }

        // 3. Med 18+ dobles der uanset fordeling; farven vises bagefter.
        if (deresBud.Trin < 5 && Grænser.IndmeldingStærk.Rummer(hp)
            && k.Forslag(Melding.Kontra,
                $"{hp} HP. Så stærk en hånd dobles først, uanset fordelingen — ellers bliver den aldrig fortalt.") is { } stærk)
        {
            return stærk;
        }

        // 4. Naturlig indmelding på 1-trinnet med en god femfarve.
        if (Grænser.IndmeldingEtTrin.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5).Where(f => !DeresFarve(k, f)))
            {
                if (h.ErGodFarve(farve) && k.KanMelde(1, farve) && k.Forslag(1, farve,
                    $"{hp} HP og en god {h.Længde(farve)}-farve i {farve.Navn()}. En indmelding på 1-trinnet viser {Grænser.IndmeldingEtTrin}.") is { } etTrin)
                {
                    return etTrin;
                }
            }
        }

        // 5. Spærreindmelding: lang god farve, men for få point til at melde ind normalt.
        var spærInterval = k.ViErIZonen ? Grænser.IndmeldingSpærIZonen : Grænser.IndmeldingSpær;
        if (spærInterval.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(6).Where(f => !DeresFarve(k, f)))
            {
                if (h.ErGodFarve(farve) && k.BilligsteBud(farve) is { } billigst
                    && billigst.Trin + 1 <= (h.Længde(farve) >= 7 ? 4 : 3)
                    && k.Forslag(billigst.Trin + 1, farve,
                        $"En god {h.Længde(farve)}-farve i {farve.Navn()} og kun {hp} HP. Et spring tager plads fra modparten.") is { } spær)
                {
                    return spær;
                }
            }
        }

        // 6. Indmelding på 2-trinnet koster mere og kræver derfor mere. Uden spring:
        // kan farven meldes på 1-trinnet, ville 2 i farven blive læst som spærrende.
        var toTrinInterval = k.ViErIZonen ? Grænser.IndmeldingToTrinIZonen : Grænser.IndmeldingToTrin;
        if (toTrinInterval.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5).Where(f => !DeresFarve(k, f)))
            {
                // 2-trinnet kræver seks kort eller en meget stærk femfarve.
                bool lang = h.Længde(farve) >= 6 || h.IFarve(farve).Count(x => x.Værdi >= KortVærdi.Ti) >= 3;

                if (lang && h.ErGodFarve(farve) && k.BilligsteBud(farve) is { Trin: 2 } billigst
                    && k.Forslag(billigst,
                    $"{hp} HP og {h.Længde(farve)} {farve.Navn()}. En indmelding på 2-trinnet viser {toTrinInterval}{(k.ViErIZonen ? " i zonen" : "")}.") is { } toTrin)
                {
                    return toTrin;
                }
            }
        }

        return k.Pas(hp < Grænser.IndmeldingEtTrin.Min
            ? $"Kun {hp} HP. Der er ikke grundlag for at blande sig."
            : $"{hp} HP, men hverken en god femfarve at melde eller fordelingen til en oplysningsdobling.");
    }

    /// <summary>Har modparten budt farven? Så kan den ikke meldes naturligt — makker læser den som cuebid.</summary>
    private static bool DeresFarve(Meldekontekst k, Farve farve) =>
        k.Modpartens.Any(p => p.Melding.ErBud && p.Melding.Farve == farve);

    /// <summary>
    /// Indmelding over modpartens UT. Over 1UT er kontra straf (15+); højere UT
    /// dobles ikke på point (slem følger reglen om sikre stik). En naturlig
    /// indmelding kræver en god femfarve på 2-trinnet med 8-15 HP. Ingen
    /// oplysningsdobling og ingen spærring.
    /// </summary>
    private static Meldingsforslag OverUt(Meldekontekst k)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        bool overEtUt = k.ModpartensSidsteBud is { Trin: 1 };

        if (overEtUt && Grænser.UtStraf.Rummer(hp) && k.Forslag(Melding.Kontra,
            $"{hp} HP over for modpartens UT. Dobling er straf og viser {Grænser.UtStraf}.") is { } straf)
        {
            return straf;
        }

        if (Grænser.UtIndmelding.Rummer(hp))
        {
            foreach (var farve in h.FarverMedMindst(5).Where(f => !DeresFarve(k, f)))
            {
                if (h.ErGodFarve(farve) && k.Forslag(2, farve,
                    $"{hp} HP og en god {h.Længde(farve)}-farve i {farve.Navn()}. Over UT viser en indmelding på 2-trinnet {Grænser.UtIndmelding}.") is { } naturlig)
                {
                    return naturlig;
                }
            }
        }

        return k.Pas(hp < Grænser.UtIndmelding.Min
            ? $"Kun {hp} HP. Der er ikke grundlag for at blande sig over UT."
            : overEtUt
                ? $"{hp} HP, men ingen god femfarve. Over UT er dobling straf, så pas."
                : $"{hp} HP. Kun modpartens 1UT strafdobles på point, så pas.");
    }
}
