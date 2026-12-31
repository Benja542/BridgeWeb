namespace Bridge.Core;

/// <summary>
/// Udgang i major kræver otte viste trumfer. Er der færre, spilles 3UT med hold i alle de
/// farver, vi ikke selv har meldt, og ellers bliver vi under udgang.
/// </summary>
internal static class Trumfsikring
{
    /// <summary>Et andet forslag, når 4 i major ville blive meldt uden sikkerhed for 8 trumfer.</summary>
    public static Meldingsforslag? Vurder(Meldekontekst k, Melding forslag)
    {
        if (!forslag.ErBud || forslag.Trin != 4 || !forslag.Farve.ErMajor())
        {
            return null;
        }

        var major = forslag.Farve;
        int mine = k.Længde(major);
        int makkers = Lovet(k, major);

        if (mine + makkers >= 8 || MakkerHarStøttet(k, major))
        {
            return null;
        }

        string grund = $"Kun {mine + makkers} trumfer er sikre i {major.Navn()}";
        var umeldte = Farver.Kulører.Where(f => !VoresFarver(k).Contains(f)).ToList();

        if (umeldte.All(k.Hånd.HarHold)
            && k.Forslag(3, Farve.UT, $"{grund}. Med hold i de umeldte farver er 3UT udgangen.") is { } treUt)
        {
            return treUt;
        }

        // Under udgang: lad vores eget bud stå, eller vend billigst tilbage til trumffarven.
        var top = k.Auktion.SidsteBud;
        bool vores = top is { } t && t.Position.SammeSide(k.Mig);

        if (vores && Kravauktion.MåIkkePasse(k, top!.Value.Melding))
        {
            return null;
        }

        if (vores && (top!.Value.Melding.Farve == Farve.UT || top.Value.Melding.Farve == major))
        {
            return k.Pas($"{grund}, og der er ikke hold til 3UT. Bliv under udgang.");
        }

        if (k.BilligsteBud(major) is { Trin: < 4 } del
            && k.Forslag(del, $"{grund}, og der er ikke hold til 3UT. {del.Trin}{major.Symbol()} er under udgang.") is { } under)
        {
            return under;
        }

        return k.Pas($"{grund}, og der er ikke hold til 3UT. Pas.");
    }

    /// <summary>
    /// Har makker støttet min major: en hævning, et cuebid i deres farve eller 2UT over den?
    /// Arkene: støtte lover normalt fire trumfer, og over for 1♠ er tre nok.
    /// </summary>
    private static bool MakkerHarStøttet(Meldekontekst k, Farve major)
    {
        var deres = k.Modpartens.Where(p => p.Melding.ErBud).Select(p => p.Melding.Farve).ToHashSet();
        bool jegHarMeldt = false;

        foreach (var post in k.Auktion.Poster.Where(p => p.Position.SammeSide(k.Mig) && p.Melding.ErBud))
        {
            var melding = post.Melding;

            if (post.Position == k.Mig)
            {
                jegHarMeldt |= melding.Farve == major;
            }
            else if (jegHarMeldt && (melding.Farve == major || deres.Contains(melding.Farve) || melding == Melding.Bud(2, Farve.UT)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>De farver vores side har meldt naturligt.</summary>
    private static HashSet<Farve> VoresFarver(Meldekontekst k)
    {
        var kunstige = k.Uforstyrret is { } v ? Aftaler.Kunstige(v) : new HashSet<int>();
        var deres = k.Modpartens.Where(p => p.Melding.ErBud).Select(p => p.Melding.Farve).ToHashSet();

        return k.Auktion.Poster
            .Where(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas)
            .Select((p, i) => (p.Melding, i))
            .Where(x => x.Melding.ErBud && x.Melding.Farve.ErKulør() && !kunstige.Contains(x.i) && !deres.Contains(x.Melding.Farve))
            .Select(x => x.Melding.Farve)
            .ToHashSet();
    }

    /// <summary>Det antal kort i <paramref name="major"/>, makkers meldinger lover.</summary>
    private static int Lovet(Meldekontekst k, Farve major)
    {
        var alle = k.Auktion.Poster.ToList();
        var vore = alle.Where(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas).ToList();
        var kunstige = k.Uforstyrret is { } v ? Aftaler.Kunstige(v) : new HashSet<int>();
        var førsteBud = alle.FirstOrDefault(p => p.Melding.ErBud);
        bool viÅbnede = førsteBud.Melding.ErBud && førsteBud.Position.SammeSide(k.Mig);
        var deresÅbning = viÅbnede ? (Melding?)null : førsteBud.Melding;
        int lovet = 0;

        for (int i = 0; i < vore.Count; i++)
        {
            var (position, melding) = (vore[i].Position, vore[i].Melding);

            if (position != k.Makker)
            {
                continue;
            }

            var før = vore.Take(i).ToList();
            var åbning = vore[0].Melding;
            bool førsteKald = før.All(p => p.Position != k.Makker);

            if (melding.Type == Meldingstype.Kontra)
            {
                // Oplysende eller negativ dobling lover den umeldte major.
                if (førsteKald && alle.Where(p => p.Melding.ErBud && !p.Position.SammeSide(k.Mig)).All(p => p.Melding.Farve != major))
                {
                    lovet = Math.Max(lovet, før.Count > 0 ? 4 : 3);
                }

                continue;
            }

            if (!melding.ErBud)
            {
                continue;
            }

            // Overføring, Stenberg og splinter viser en anden farve end den meldte.
            if (i == 1 && viÅbnede && åbning.ErBud)
            {
                if (åbning.Farve == Farve.UT && UtKonventioner.ErOverføringTil(melding, åbning.Trin) == major)
                {
                    lovet = Math.Max(lovet, 5);
                    continue;
                }

                if (åbning.Trin == 1 && åbning.Farve == major && k.Uforstyrret is { } u
                    && (melding == Melding.Bud(2, Farve.UT) || Aftaler.ErSplinter(u)))
                {
                    lovet = Math.Max(lovet, 4);
                    continue;
                }
            }

            if (melding.Farve == Farve.UT)
            {
                // Tofarvemeldingen 2UT lover fem i to farver; en åbning eller genmelding i UT er jævn.
                if (førsteKald && før.Count == 0 && deresÅbning is { ErBud: true, Trin: 1 } && melding.Trin == 2)
                {
                    lovet = Math.Max(lovet, 5);
                }
                else if (viÅbnede && vore[0].Position == k.Makker)
                {
                    lovet = Math.Max(lovet, 2);
                }

                continue;
            }

            // Tofarvemelding over deres åbning: cuebid eller 2UT med fem kort i hver.
            if (førsteKald && før.Count == 0 && deresÅbning is { ErBud: true, Trin: 1 } d
                && melding.Trin == 2 && melding.Farve == d.Farve && d.Farve != major)
            {
                lovet = Math.Max(lovet, 5);
                continue;
            }

            if (kunstige.Contains(i))
            {
                continue;
            }

            if (melding.Farve != major)
            {
                // Ny, lavere farve på et nyt trin lover fem i åbningsfarven.
                if (viÅbnede && vore[0].Position == k.Makker && åbning.Farve == major && før.Count > 1
                    && før[^1].Melding is { ErBud: true } svar && melding.Farve < svar.Farve && melding.Trin == svar.Trin + 1)
                {
                    lovet = Math.Max(lovet, 5);
                }

                continue;
            }

            int antal;

            bool jegHarStøttet = før.Any(p => p.Position == k.Mig && p.Melding.ErBud && p.Melding.Farve == major)
                && før.Any(p => p.Position == k.Makker && p.Melding.ErBud && p.Melding.Farve == major);

            // En invitation efter min støtte lover ikke flere trumfer end før.
            if (jegHarStøttet)
            {
                continue;
            }

            if (før.Any(p => p.Position == k.Makker && p.Melding.ErBud && p.Melding.Farve == major))
            {
                antal = 6;
            }
            else if (før.Any(p => p.Position == k.Mig && p.Melding.ErBud && p.Melding.Farve == major))
            {
                antal = 3;
            }
            else if (før.Count == 0 && viÅbnede)
            {
                antal = melding.Trin switch { 1 => major == Farve.Spar ? 5 : 4, 2 => 6, 3 => 7, _ => 8 };
            }
            else if (viÅbnede && åbning == Melding.Bud(2, Farve.Klør) && vore[0].Position == k.Makker)
            {
                antal = 5;
            }
            else if (!viÅbnede && før.Count == 0)
            {
                antal = 5;
            }
            else
            {
                antal = 4;
            }

            lovet = Math.Max(lovet, antal);
        }

        return lovet;
    }
}
