using System.Text.RegularExpressions;

namespace Bridge.Core;

/// <summary>
/// Udvider forklaringen med det, en spiller skal lære af meldingen: hvorfor der springes,
/// og hvilken regel eller konvention den hører til. Intet tilføjes, som teksten allerede siger.
/// </summary>
internal static class Forklaringer
{
    private static readonly Regex Talinterval = new(@"\d+-\d+");

    public static Meldingsforslag Udvid(Meldekontekst k, Meldingsforslag forslag)
    {
        var tekst = forslag.Forklaring;

        if (Spring(k, forslag.Melding) is { } spring && !tekst.Contains("Springet", StringComparison.Ordinal))
        {
            tekst += " " + spring;
        }

        // En tofarvemelding eller reglen om 20 er allerede sit eget navn.
        if (!tekst.Contains("tofarve", StringComparison.OrdinalIgnoreCase)
            && !tekst.Contains("reglen om 20", StringComparison.OrdinalIgnoreCase)
            && Regel(k, forslag.Melding) is var (navn, nøgleord, om)
            && !tekst.Contains(nøgleord, StringComparison.OrdinalIgnoreCase)
            // Siger teksten allerede et pointinterval, vil rakettens kun forvirre.
            && !(nøgleord == "raket" && Talinterval.IsMatch(tekst)))
        {
            tekst += $" Regel: {navn} – {om}.";
        }

        return forslag with { Forklaring = tekst };
    }

    /// <summary>
    /// Meldingen, som alle ved bordet kan læse den: spring, lovede point og regel.
    /// Intet afhænger af melderens kort, så den må også vises for modparten.
    /// </summary>
    public static string? Offentlig(Meldekontekst k, Melding bud)
    {
        if (!bud.ErBud)
        {
            return null;
        }

        // En åbning på 1-trinnet siger "har indtil nu vist" alt om.
        if (k.IngenHarÅbnet && bud.Trin == 1)
        {
            return null;
        }

        var dele = new List<string>();

        if (!k.IngenHarÅbnet && k.BilligsteBud(bud.Farve) is { } billigst && bud.Trin > billigst.Trin)
        {
            string hvad = k.Uforstyrret is { } u && Aftaler.Kunstige([.. u, bud]).Contains(u.Count) ? "aftalt og kunstigt"
                : bud.Trin >= bud.Farve.Udgangstrin() ? "går direkte til udgang"
                : Vist(k, bud) is var (interval, betydning) ? $"viser {interval} {Enhed(bud, interval)} {betydning}"
                : "viser ekstra værdier";
            dele.Add($"Spring (billigst var {billigst.Tekst}): {hvad}.");
        }

        if (k.Uforstyrret is { Count: 4 } v && Aftaler.ErCheckback([.. v, bud]))
        {
            string svar = bud.Farve == v[1].Farve ? $"trekortsstøtte i {bud.Farve.Navn()}"
                : bud.Farve == Farve.Hjerter ? "fire hjerter"
                : bud.Farve == Farve.UT ? "ingen støtte, men maksimum"
                : "ingen støtte (kunstigt)";
            dele.Add($"Regel: Checkback – svaret viser {svar}.");
        }
        else if (Regel(k, bud) is var (navn, nøgleord, om)
            && !(nøgleord == "raket" && dele.Any(Talinterval.IsMatch)))
        {
            dele.Add($"Regel: {navn} – {om}.");
        }

        if (Udgangsinterval(k, bud) is var (interval2, makker))
        {
            dele.Add($"Viser {interval2} point over for makkers {makker} HP.");
        }

        return dele.Count == 0 ? null : string.Join(" ", dele);
    }

    /// <summary>Et udgangsbud over for makkers UT viser et afgrænset interval: med mere søges slem.</summary>
    private static (Pointinterval, Pointinterval)? Udgangsinterval(Meldekontekst k, Melding bud)
    {
        if (k.Uforstyrret is not { } v || bud.Trin != bud.Farve.Udgangstrin() || !(bud.Farve == Farve.UT || bud.Farve.ErMajor()))
        {
            return null;
        }

        if (v.Count == 1 && bud == Melding.Bud(3, Farve.UT))
        {
            return v[0] == Melding.Bud(1, Farve.UT) ? (Grænser.EtUtUdgang, Grænser.EtUt)
                : v[0] == Melding.Bud(2, Farve.UT) ? (Grænser.ToUtUdgang, Grænser.ToUt)
                : null;
        }

        // Svarer placerer udgangen efter åbnerens 2UT-genmelding, evt. efter Checkback.
        return v.Count is 3 or 5 && v[0].Trin == 1 && v[0].Farve.ErKulør() && v[2] == Melding.Bud(2, Farve.UT)
            ? (Grænser.UdgangOverForToUtGenmelding, Grænser.GenmeldingToUt)
            : null;
    }

    /// <summary>Hvad springet viser i point; null når buddet er det billigste i farven, eller er en åbning.</summary>
    private static string? Spring(Meldekontekst k, Melding bud)
    {
        if (!bud.ErBud || k.IngenHarÅbnet || k.BilligsteBud(bud.Farve) is not { } billigst || bud.Trin <= billigst.Trin)
        {
            return null;
        }

        int hp = k.Hånd.Honnørpoint;
        int fordeling = bud.Farve.ErKulør() ? k.Hånd.Fordelingspoint : 0;
        string egne = fordeling > 0 ? $"{hp} HP + {fordeling} for fordeling = {hp + fordeling} point" : $"{hp} HP";
        string start = $"Springet (billigst var {billigst.Tekst})";

        if (k.Uforstyrret is { } v && Aftaler.Kunstige([.. v, bud]).Contains(v.Count))
        {
            return $"{start} er aftalt og kunstigt. Du har {egne}.";
        }

        if (bud.Trin >= bud.Farve.Udgangstrin())
        {
            string krav = bud.Farve == Farve.UT || bud.Farve.ErMajor()
                ? $", som kræver ca. {Grænser.PointTilUdgang} point tilsammen"
                : "";
            return $"{start} går direkte til udgang{krav}. Du har {egne}.";
        }

        if (Vist(k, bud) is var (spær, om) && spær == Grænser.IndmeldingSpær && spær.Rummer(hp))
        {
            return $"{start} viser {spær} HP {om}. Du har {hp} HP.";
        }

        if (Vist(k, bud) is var (interval, betydning)
            && (interval.Rummer(hp) || interval.Rummer(hp + fordeling)))
        {
            return $"{start} viser {interval} {Enhed(bud, interval)} {betydning}. Du har {egne}.";
        }

        return $"{start} viser mere end det billigste bud ville gøre. Du har {egne}.";
    }

    /// <summary>I UT og ved spærrende indmeldinger tælles kun honnørpoint; ellers tæller fordelingen med.</summary>
    private static string Enhed(Melding bud, Pointinterval interval) =>
        bud.Farve == Farve.UT || interval == Grænser.IndmeldingSpær ? "HP" : "point";

    /// <summary>Det aftalte pointinterval for et spring under udgang.</summary>
    private static (Pointinterval, string)? Vist(Meldekontekst k, Melding bud)
    {
        if (k.Uforstyrret is not { } v)
        {
            // Over for makkers oplysningsdobling viser springet styrke, ikke spærring.
            if (k.Makkers.Any(m => m.Type == Meldingstype.Kontra))
            {
                return (Grænser.DoblingSpring, "over for makkers dobling og inviterer");
            }

            if (k.Makkers.Any(m => !m.ErPas))
            {
                return k.Makkers.Any(m => m.ErBud && m.Farve == bud.Farve)
                    ? (Grænser.IndmeldingSpringHævning, "og lang trumf; det spærrer for modparten")
                    : null;
            }

            return k.ViÅbnede ? null : (Grænser.IndmeldingSpær, "og en lang farve; det spærrer for modparten");
        }

        if (v.Count is not (1 or 2) || v[0] is not { Trin: 1 } åbning || !åbning.Farve.ErKulør())
        {
            return null;
        }

        if (v.Count == 1)
        {
            return bud.Farve == åbning.Farve ? (Grænser.SvarInviterende, "med støtte og inviterer til udgang")
                : bud == Melding.Bud(2, Farve.UT) && åbning.Farve.ErMajor()
                    ? (Grænser.Stenberg, "med fire trumf og er udgangskrav")
                : bud.Farve == Farve.UT ? (Grænser.SvarToUt, "med jævn hånd og inviterer til udgang")
                : null;
        }

        return bud.Farve == Farve.UT ? (Grænser.GenmeldingToUt, "med jævn hånd")
            : bud.Farve == åbning.Farve || bud.Farve == v[1].Farve ? (Grænser.GenmeldingMellem, "og inviterer til udgang")
            : (Grænser.GenmeldingStærk, "og er krav til udgang");
    }

    /// <summary>Reglen bag meldingen: navnet, ordet der viser, at teksten allerede nævner den, og kort hvad den går ud på.</summary>
    private static (string Navn, string Nøgleord, string Om)? Regel(Meldekontekst k, Melding bud)
    {
        if (bud.Type == Meldingstype.Kontra)
        {
            return null;
        }

        if (!bud.ErBud)
        {
            return null;
        }

        if (k.IngenHarÅbnet)
        {
            return Åbningsregel(k, bud);
        }

        var deres = k.Modpartens.Where(p => p.Melding.ErBud).Select(p => p.Melding.Farve).ToList();

        if (bud.Farve.ErKulør() && deres.Contains(bud.Farve))
        {
            return ("Cuebid", "cuebid", "et bud i modpartens farve er kunstigt og viser styrke");
        }

        if (k.Uforstyrret is not { } vores)
        {
            // Kun den første naturlige melding efter deres åbning er en indmelding.
            return k.ViÅbnede || !bud.Farve.ErKulør() || k.Mine.Any(m => !m.ErPas) || k.Makkers.Any(m => !m.ErPas)
                ? null
                : bud.Trin > k.BilligsteBud(bud.Farve)?.Trin
                    ? ("Springindmelding", "spærre", "lang god farve og få point")
                    : ("Simpel indmelding", "indmelding", "god farve og 8-17 HP");
        }

        List<Melding> v = [.. vores, bud];
        int sidste = v.Count - 1;

        if (bud == Slem.Esspørgsmål && !(v[0].Farve == Farve.UT && v.Count == 2))
        {
            return ("Esspørgsmål 1430", "1430", "spørger efter esser og trumfkonge");
        }

        if (v[0].Farve == Farve.UT && v.Count == 2)
        {
            if (UtKonventioner.ErOverføringTil(bud, v[0].Trin) is not null)
            {
                return ("Transfer", "transfer", "du melder farven under din femfarve, så UT-åbneren bliver spilfører");
            }

            if (UtKonventioner.ErStayman(bud, v[0].Trin))
            {
                return ("Stayman", "stayman", "spørger efter firkortsmajor");
            }
        }

        if (v.Count == 2 && v[0].Trin == 1 && v[0].Farve.ErMajor() && bud == Melding.Bud(2, Farve.UT))
        {
            return ("Stenberg", "stenberg", "kunstigt 2UT med fire trumf og 13+ HP");
        }

        if (Aftaler.ErSplinter(v) && sidste == 1)
        {
            return ("Splinter", "splinter", "springet viser fit og højst ét kort i farven");
        }

        if (Aftaler.ErFjerdeFarve(v) && sidste == 3)
        {
            return ("Fjerde farve", "fjerde farve", "kunstig rundekrav");
        }

        if (Aftaler.ErCheckback(v) && sidste == 3)
        {
            return ("Checkback", "checkback", "spørger efter trekortsstøtte og firkortsmajor");
        }

        if (Aftaler.ErUdgangsforsøg(v) && sidste == 2)
        {
            return ("Udgangsforsøg", "udgangsforsøg", "beder om hjælp i den meldte farve");
        }

        if (v[0].Trin != 1 || !v[0].Farve.ErKulør() || Aftaler.Kunstige(v).Contains(sidste))
        {
            return null;
        }

        bool kendt = v.Take(sidste).Any(m => m.Farve == bud.Farve);

        if (kendt || bud.Farve == Farve.UT)
        {
            // Raketten gælder kun naturlige styrkevisninger: ikke udgangsbud eller svar på en konvention.
            if (bud.Trin >= bud.Farve.Udgangstrin() || Aftaler.Kunstige(v).Any())
            {
                return null;
            }

            return ("3-trinsraketten", "raket",
                k.JegÅbnede ? "åbner viser 12-15 / 16-18 / 19-21" : "svarer viser 6-9 / 10-12 / 13-15");
        }

        return sidste switch
        {
            1 when bud.Trin == 2 => ("2-over-1", "2-trinnet", "ny farve på 2-trinnet lover 10+ HP"),
            1 => ("Ny farve", "krav", "svarers nye farve lover 6+ HP og er rundekrav"),
            2 when bud.Trin > v[1].Trin => ("5-4-reglen", "femfarve", "ny farve på et nyt trin lover fem kort i åbningsfarven"),
            _ => null,
        };
    }

    private static (string, string, string)? Åbningsregel(Meldekontekst k, Melding bud) => bud switch
    {
        { Trin: 2, Farve: Farve.Klør } => ("Kravåbning", "krav", "2♣ lover 22+ HP og er udgangskrav"),
        { Trin: 2, Farve: Farve.Ruder or Farve.Hjerter or Farve.Spar } => ("Svag to", "svag to", "seks kort og få point"),
        { Trin: >= 3, Farve: not Farve.UT } => ("Spærreåbning", "spærr", "lang farve, der tager plads fra modparten"),
        { Trin: 1 } when k.Point < Grænser.Åbning.Min && k.Sæde == 3 => ("Let åbning i 3. hånd", "3. hånd", "god femfarve og 10-11 HP"),
        { Trin: 1 } when k.Point < Grænser.Åbning.Min => ("Reglen om 20", "20", "point plus de to længste farver giver mindst 20"),
        _ => null,
    };
}
