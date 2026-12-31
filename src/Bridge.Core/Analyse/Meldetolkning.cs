using System.Diagnostics;

namespace Bridge.Core;

/// <summary>
/// Hvad en spillers meldinger har vist, set ud fra systemet: point, længder og om hånden er jævn.
/// Bygger kun på meldingerne og de kort, den der kigger, selv kan se — aldrig på den skjulte hånd.
/// </summary>
/// <param name="Hænder">Antal hænder billedet bygger på.</param>
public sealed record Håndbillede(
    int Hænder,
    int PointMin,
    int PointMax,
    IReadOnlyDictionary<Farve, (int Min, int Max)> Længder,
    bool Jævn)
{
    /// <summary>Fx "15–17 HP, jævn fordeling" eller "6+ HP, 3+ ♥".</summary>
    public string Tekst
    {
        get
        {
            var dele = new List<string>
            {
                // Et meget bredt interval har i praksis ingen øvre grænse.
                PointMin == PointMax ? $"{PointMin} HP"
                    : PointMin > 0 && PointMax - PointMin >= 10 ? $"{PointMin}+ HP"
                    : $"{PointMin}–{PointMax} HP",
            };

            if (Jævn)
            {
                dele.Add("jævn fordeling");
            }

            // Først de farver meldingerne har lovet længde i, så de korte; hver gang ♠ ♥ ♦ ♣.
            var rækkefølge = Farver.Kulører.Reverse().ToList();

            foreach (var farve in rækkefølge)
            {
                var (min, max) = Længder[farve];
                if (min >= 3)
                {
                    dele.Add(min == max ? $"{min} {farve.Symbol()}" : $"{min}+ {farve.Symbol()}");
                }
            }

            foreach (var farve in rækkefølge)
            {
                var (min, max) = Længder[farve];
                if (max == 0)
                {
                    dele.Add($"renonce i {farve.Symbol()}");
                }
                else if (min < 3 && max <= 2 && !Jævn)
                {
                    dele.Add($"højst {max} {farve.Symbol()}");
                }
            }

            return string.Join(", ", dele);
        }
    }
}

/// <summary>
/// Finder ud af hvad en spillers meldinger viser ved at trække hænder, som systemet
/// ville have meldt præcis de samme meldinger med. Fra en gyldig hånd byttes ét kort
/// ad gangen med et uset kort; byttet beholdes kun, hvis meldingerne stadig passer.
/// Så vandrer den rundt blandt alle hænder der passer, og billedet bliver det samme,
/// uanset hvilken hånd den starter fra.
/// </summary>
public sealed class Meldetolker
{
    private const int Opvarmning = 30;
    private const int HverNte = 2;
    private const int Højst = 500;

    private readonly List<(Auktion Forløb, Melding Melding)> meldinger = [];
    private readonly Zone zone;
    private readonly Random tilfældig;
    private readonly List<Kort> hånd = [];
    private readonly List<Kort> pulje;
    private readonly IReadOnlyList<Kort>? start;
    private readonly List<int> point = [];
    private readonly Dictionary<Farve, List<int>> længder = Farver.Kulører.ToDictionary(f => f, _ => new List<int>());
    private int jævne;
    private int skridt;
    private bool gyldig;
    private bool startPrøvet;

    /// <param name="auktion">Meldingerne.</param>
    /// <param name="antal">Kun de første så mange meldinger tæller.</param>
    /// <param name="position">Den hvis meldinger tolkes.</param>
    /// <param name="kendte">Kort den der kigger kan se (fx sin egen hånd); de kan ikke ligge hos <paramref name="position"/>.</param>
    /// <param name="start">En hånd at starte fra, fx den rigtige; kun et startpunkt, den præger ikke billedet.</param>
    public Meldetolker(Auktion auktion, int antal, Position position, IEnumerable<Kort> kendte, Zone zone,
        IEnumerable<Kort>? start = null, Random? tilfældig = null)
    {
        this.zone = zone;
        this.tilfældig = tilfældig ?? new Random();

        for (int i = 0; i < Math.Min(antal, auktion.Antal); i++)
        {
            var post = auktion.Poster[i];
            if (post.Position == position)
            {
                var før = new Auktion(auktion.Giver);
                foreach (var p in auktion.Poster.Take(i))
                {
                    før.Meld(p.Melding);
                }

                meldinger.Add((før, post.Melding));
            }
        }

        var sete = kendte.ToHashSet();
        pulje = [.. Kortgiver.Kortspil().Where(k => !sete.Contains(k))];
        this.start = start?.Where(k => !sete.Contains(k)).ToList() is { Count: 13 } s ? s : null;
    }

    /// <summary>Antal hænder billedet bygger på indtil videre.</summary>
    public int Antal => point.Count;

    /// <summary>Er der fundet en hånd, der passer til meldingerne?</summary>
    public bool Gyldig => gyldig;

    /// <summary>Billedet indtil videre; null før der er fundet hænder.</summary>
    public Håndbillede? Billede
    {
        get
        {
            if (point.Count == 0)
            {
                return null;
            }

            var (min, max) = Point();
            return new Håndbillede(
                point.Count,
                min,
                max,
                længder.ToDictionary(l => l.Key, l => (l.Value.Min(), l.Value.Max())),
                jævne == point.Count);
        }
    }

    /// <summary>
    /// En åbning på 1-trinnet i farve har lovet det aftalte interval; de trukne hænder rammer
    /// kun cirka. Senere meldinger kan snævre det ind, men ikke udvide det.
    /// </summary>
    private (int Min, int Max) Point()
    {
        var egne = meldinger.Where(m => !m.Melding.ErPas).ToList();

        if (egne is not [var (før, åbning), ..] || før.Poster.Any(p => !p.Melding.ErPas)
            || åbning is not { ErBud: true, Trin: 1 } || !åbning.Farve.ErKulør())
        {
            return (point.Min(), point.Max());
        }

        var aftalt = Grænser.ÅbningIFarve;
        return egne.Count == 1
            ? (aftalt.Min, aftalt.Max!.Value)
            : (Math.Clamp(point.Min(), aftalt.Min, aftalt.Max!.Value), Math.Clamp(point.Max(), aftalt.Min, aftalt.Max!.Value));
    }

    /// <summary>Arbejder i højst <paramref name="tid"/>.</summary>
    public void Kør(TimeSpan tid)
    {
        var ur = Stopwatch.StartNew();
        while (ur.Elapsed < tid && point.Count < Højst)
        {
            Skridt();
        }
    }

    /// <summary>Tager <paramref name="antal"/> skridt (til tests og faste beregninger).</summary>
    public void Kør(int antal)
    {
        for (int i = 0; i < antal && point.Count < Højst; i++)
        {
            Skridt();
        }
    }

    private void Skridt()
    {
        if (!gyldig)
        {
            FindStart();
            return;
        }

        int i = tilfældig.Next(hånd.Count);
        int j = tilfældig.Next(pulje.Count);
        (hånd[i], pulje[j]) = (pulje[j], hånd[i]);

        if (!Passer())
        {
            (hånd[i], pulje[j]) = (pulje[j], hånd[i]);
        }

        skridt++;
        if (skridt > Opvarmning && skridt % HverNte == 0)
        {
            Noter();
        }
    }

    /// <summary>Først den givne hånd, derefter tilfældige hænder, til én passer.</summary>
    private void FindStart()
    {
        IReadOnlyList<Kort> kandidat;

        if (!startPrøvet && start is not null)
        {
            startPrøvet = true;
            kandidat = start;
        }
        else
        {
            startPrøvet = true;
            var blandet = pulje.Concat(hånd).ToList();
            Kortgiver.Bland(blandet, tilfældig);
            kandidat = blandet.Take(13).ToList();
        }

        var alle = pulje.Concat(hånd).Distinct().ToList();
        hånd.Clear();
        hånd.AddRange(kandidat);
        pulje.Clear();
        pulje.AddRange(alle.Where(k => !kandidat.Contains(k)));

        gyldig = Passer();
    }

    private bool Passer()
    {
        var h = new Hånd(hånd);
        foreach (var (forløb, melding) in meldinger)
        {
            if (Meldesystem.Foreslå(forløb, h, zone).Melding != melding)
            {
                return false;
            }
        }

        return true;
    }

    private void Noter()
    {
        var h = new Hånd(hånd);
        point.Add(h.Honnørpoint);
        foreach (var farve in Farver.Kulører)
        {
            længder[farve].Add(h.Længde(farve));
        }

        jævne += h.ErJævn ? 1 : 0;
    }
}
