using System.Diagnostics;

namespace Bridge.Core;

/// <summary>
/// Trækker mulige fordelinger af de kort en spiller ikke kan se. Fordelingerne
/// overholder antallet af kort og de renoncer der er vist, og de foretrækkes
/// efter hvor godt de passer til meldingerne.
/// </summary>
public static class SkjulteHænder
{
    /// <summary>Den der bestemmer kortet: blinds kort vælges af spilføreren.</summary>
    public static Position Seer(Spilforløb spil) =>
        spil.ITur == spil.Kontrakt.Blind ? spil.Kontrakt.Spilfører : spil.ITur;

    /// <summary>De pladser hvis kort den der har tur ikke kan se.</summary>
    public static IReadOnlyList<Position> Skjulte(Spilforløb spil)
    {
        var seer = Seer(spil);
        bool serBlind = seer == spil.Kontrakt.Spilfører || spil.ErBlindAfsløret;

        return [.. Positioner.Alle.Where(p => p != seer && !(serBlind && p == spil.Kontrakt.Blind))];
    }

    /// <summary>
    /// Op til <paramref name="antal"/> fordelinger, de bedst passende først. Der
    /// trækkes højst <paramref name="forsøg"/> kandidater, og efter
    /// <paramref name="tid"/> nøjes der med dem der er fundet, hvis der er mindst otte.
    /// </summary>
    public static IReadOnlyList<Spilforløb> Træk(Spilforløb spil, Zone zone, Random tilfældig, int antal, int forsøg = 300, TimeSpan? tid = null)
    {
        var skjulte = Skjulte(spil);
        var usete = skjulte.SelectMany(spil.Hånd).Order().ToList();
        var renoncer = Renoncer(spil);
        var meldinger = Meldinger(spil, skjulte);

        var fundne = new List<(Dictionary<Position, IReadOnlyList<Kort>> Hænder, int Afvigelser)>();
        int passende = 0;
        var ur = Stopwatch.StartNew();

        for (int i = 0; i < forsøg && passende < antal; i++)
        {
            // Meldingerne gennemspilles for hver kandidat; i browseren tager det tid.
            if (fundne.Count >= 8 && ur.Elapsed > tid)
            {
                break;
            }

            if (Fordel(usete, skjulte, p => spil.Hånd(p).Count, renoncer, tilfældig) is not { } hænder)
            {
                continue;
            }

            int afvigelser = meldinger.Count(m =>
                Meldesystem.Foreslå(m.Forløb, new Hånd(hænder[m.Position].Concat(Spillede(spil, m.Position))), zone).Melding
                    != m.Melding);

            fundne.Add((hænder, afvigelser));
            passende += afvigelser == 0 ? 1 : 0;
        }

        return [.. fundne.OrderBy(f => f.Afvigelser).Take(antal).Select(f => spil.MedHænder(f.Hænder))];
    }

    private static IEnumerable<Kort> Spillede(Spilforløb spil, Position position) =>
        spil.Afsluttede.SelectMany(s => s.Kort).Concat(spil.AktueltStik)
            .Where(k => k.Position == position)
            .Select(k => k.Kort);

    /// <summary>Farver en spiller har vist sig ikke at have flere af.</summary>
    private static HashSet<(Position, Farve)> Renoncer(Spilforløb spil)
    {
        var renoncer = new HashSet<(Position, Farve)>();

        foreach (var stik in spil.Afsluttede.Select(s => s.Kort).Append(spil.AktueltStik))
        {
            foreach (var kort in stik.Where(k => k.Kort.Farve != stik[0].Kort.Farve))
            {
                renoncer.Add((kort.Position, stik[0].Kort.Farve));
            }
        }

        return renoncer;
    }

    /// <summary>De skjulte spilleres meldinger med auktionen som den stod før hver af dem.</summary>
    private static List<(Position Position, Auktion Forløb, Melding Melding)> Meldinger(
        Spilforløb spil, IReadOnlyList<Position> skjulte)
    {
        var resultat = new List<(Position, Auktion, Melding)>();

        if (spil.Auktion is not { } auktion)
        {
            return resultat;
        }

        for (int i = 0; i < auktion.Antal; i++)
        {
            var post = auktion.Poster[i];
            if (!skjulte.Contains(post.Position))
            {
                continue;
            }

            var forløb = new Auktion(auktion.Giver);
            foreach (var før in auktion.Poster.Take(i))
            {
                forløb.Meld(før.Melding);
            }

            resultat.Add((post.Position, forløb, post.Melding));
        }

        return resultat;
    }

    /// <summary>En tilfældig fordeling der overholder antal og renoncer, eller null hvis forsøget gik i stå.</summary>
    private static Dictionary<Position, IReadOnlyList<Kort>>? Fordel(
        List<Kort> usete,
        IReadOnlyList<Position> skjulte,
        Func<Position, int> antal,
        HashSet<(Position, Farve)> renoncer,
        Random tilfældig)
    {
        var blandet = usete.ToList();
        Kortgiver.Bland(blandet, tilfældig);

        var hænder = skjulte.ToDictionary(p => p, _ => new List<Kort>());
        var plads = skjulte.ToDictionary(p => p, antal);

        // Kort der kun kan ligge få steder, placeres først.
        foreach (var kort in blandet.OrderBy(k => skjulte.Count(p => !renoncer.Contains((p, k.Farve)))))
        {
            var mulige = skjulte.Where(p => plads[p] > 0 && !renoncer.Contains((p, kort.Farve))).ToList();
            int sum = mulige.Sum(p => plads[p]);

            if (sum == 0)
            {
                return null;
            }

            int valg = tilfældig.Next(sum);
            var modtager = mulige.First(p => (valg -= plads[p]) < 0);

            hænder[modtager].Add(kort);
            plads[modtager]--;
        }

        return hænder.ToDictionary(h => h.Key, h => (IReadOnlyList<Kort>)h.Value);
    }
}
