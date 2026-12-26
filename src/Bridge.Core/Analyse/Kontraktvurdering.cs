namespace Bridge.Core;

/// <summary>En kontrakts udfald over et antal fordelinger.</summary>
/// <param name="Hjemme">Andelen af fordelinger hvor kontrakten vinder.</param>
/// <param name="Forventet">Gennemsnitlig score set fra nord/syd.</param>
public sealed record Kontraktudfald(Spilkontrakt Kontrakt, double Hjemme, double Forventet);

/// <summary>Forventet score for kontrakter, når øst/vests kort er ukendte.</summary>
public static class Kontraktvurdering
{
    private static readonly Farve[] Trumfer = [Farve.Klør, Farve.Ruder, Farve.Hjerter, Farve.Spar, Farve.UT];

    /// <summary>Den der først i nord/syd har meldt farven; ellers syd.</summary>
    public static Position NaturligSpilfører(Auktion auktion, Farve farve) =>
        auktion.Poster
            .Where(p => p.Melding.ErBud && p.Melding.Farve == farve && p.Position.SammeSide(Position.Syd))
            .Select(p => (Position?)p.Position)
            .FirstOrDefault() ?? Position.Syd;

    /// <summary>De fem (trumf, spilfører) nord/syd kan vælge mellem.</summary>
    public static IReadOnlyList<(Farve Trumf, Position Spilfører)> Opgaver(Auktion auktion) =>
        [.. Trumfer.Select(f => (f, NaturligSpilfører(auktion, f)))];

    /// <param name="stik">Spilførerens stik i hver fordeling.</param>
    public static Kontraktudfald Vurder(Spilkontrakt kontrakt, IReadOnlyList<int> stik, Zone zone)
    {
        return new Kontraktudfald(
            kontrakt,
            stik.Count(s => s >= kontrakt.Krævet) / (double)stik.Count,
            stik.Average(s => Point(kontrakt, s, zone)));
    }

    /// <summary>Det bedste trin i hver trumf (udoblet), bedste først.</summary>
    /// <param name="stik">stik[i] hører til opgaver[i] og har ét tal pr. fordeling.</param>
    /// <param name="over">Kun bud der er højere end denne kontrakt.</param>
    public static IReadOnlyList<Kontraktudfald> BedstePrFarve(
        IReadOnlyList<(Farve Trumf, Position Spilfører)> opgaver,
        IReadOnlyList<IReadOnlyList<int>> stik,
        Zone zone,
        Spilkontrakt? over = null) =>
        [.. opgaver
            .Select((o, i) => Enumerable.Range(1, 7)
                .Where(trin => over is not { } k || trin * 5 + (int)o.Trumf > k.Trin * 5 + (int)k.Farve)
                .Select(trin => Vurder(new Spilkontrakt(trin, o.Trumf, o.Spilfører, Dobling.Ingen), stik[i], zone))
                .MaxBy(u => u.Forventet))
            .OfType<Kontraktudfald>()
            .OrderByDescending(u => u.Forventet)];

    /// <summary>
    /// Parret forskel mellem to kontrakters score (a − b) set fra nord/syd, over de
    /// samme fordelinger. b = null er passet ud.
    /// </summary>
    public static (double Middel, double Standardfejl) Forskel(
        Spilkontrakt a, IReadOnlyList<int> stikA, Spilkontrakt? b, IReadOnlyList<int>? stikB, Zone zone)
    {
        var forskelle = stikA
            .Select((s, i) => Point(a, s, zone) - (b is { } k ? Point(k, stikB![i], zone) : 0))
            .ToList();

        double middel = forskelle.Average();
        double varians = forskelle.Count > 1
            ? forskelle.Sum(f => (f - middel) * (f - middel)) / (forskelle.Count - 1)
            : 0;

        return (middel, Math.Sqrt(varians / forskelle.Count));
    }

    private static double Point(Spilkontrakt kontrakt, int stik, Zone zone) =>
        (kontrakt.Spilfører.SammeSide(Position.Syd) ? 1 : -1)
        * Score.Beregn(kontrakt, stik, zone.ErIZonen(kontrakt.Spilfører));
}

/// <summary>Trækker tilfældige øst/vest-hænder til nord/syds kendte kort.</summary>
public static class Modparter
{
    /// <summary>
    /// En ny fordeling med samme nord og syd. Med <paramref name="filtrér"/> søges
    /// en hvor systemet med øst og vests kort ville have meldt det samme som i
    /// <paramref name="auktion"/>. Lykkes det ikke inden <paramref name="forsøg"/>
    /// træk, returneres det sidste med <c>Passer = false</c>.
    /// </summary>
    public static (Kortgivning Givning, bool Passer) Træk(
        Kortgivning givning,
        Auktion auktion,
        Zone zone,
        Random tilfældig,
        bool filtrér = true,
        int forsøg = 200)
    {
        var resten = givning[Position.Øst].Kort.Concat(givning[Position.Vest].Kort).ToList();
        Kortgivning ny;

        do
        {
            Kortgiver.Bland(resten, tilfældig);

            ny = new Kortgivning(
                new Dictionary<Position, Hånd>
                {
                    [Position.Nord] = givning[Position.Nord],
                    [Position.Øst] = new Hånd(resten.GetRange(0, 13)),
                    [Position.Syd] = givning[Position.Syd],
                    [Position.Vest] = new Hånd(resten.GetRange(13, 13)),
                },
                givning.Giver);

            if (!filtrér || PasserTil(ny, auktion, zone))
            {
                return (ny, true);
            }
        }
        while (--forsøg > 0);

        return (ny, false);
    }

    /// <summary>Ville systemet have afgivet øst og vests meldinger med disse hænder?</summary>
    public static bool PasserTil(Kortgivning givning, Auktion auktion, Zone zone)
    {
        var forløb = new Auktion(auktion.Giver);

        foreach (var post in auktion.Poster)
        {
            if (!post.Position.SammeSide(Position.Syd)
                && Meldesystem.Foreslå(forløb, givning[post.Position], zone).Melding != post.Melding)
            {
                return false;
            }

            forløb.Meld(post.Melding);
        }

        return true;
    }
}
