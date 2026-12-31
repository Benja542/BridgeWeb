using System.Diagnostics;
using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>
/// Hvad meldingerne har vist, set fra en bestemt plads, regnet i små bidder så siden
/// ikke fryser, og husket så den samme tolkning ikke regnes to gange.
/// </summary>
public sealed class Meldetolkninger
{
    private static readonly TimeSpan Bid = TimeSpan.FromMilliseconds(30);
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(1.5);
    private const int NokHænder = 200;

    private readonly Dictionary<string, Task<Håndbillede?>> husket = [];

    /// <summary>
    /// Billedet af <paramref name="position"/>s hånd ud fra de første <paramref name="antal"/> meldinger,
    /// som <paramref name="seer"/> ser det: kun med seerens egne kort som kendte.
    /// </summary>
    public Task<Håndbillede?> BilledeAsync(Kortgivning givning, Auktion auktion, int antal, Position position, Position seer, Zone zone)
    {
        string nøgle = string.Join("|",
            givning[seer].ToString(), auktion.Giver, zone, position, seer,
            string.Join(" ", auktion.Poster.Take(antal).Select(p => p.Melding.ToString())));

        if (!husket.TryGetValue(nøgle, out var opgave))
        {
            if (husket.Count > 300)
            {
                husket.Clear();
            }

            // Tolkeren kopierer meldingerne med det samme, så auktionen må gerne vokse bagefter.
            var tolker = new Meldetolker(auktion, antal, position, givning[seer].Kort, zone, givning[position].Kort);
            opgave = husket[nøgle] = RegnAsync(tolker);
        }

        return opgave;
    }

    /// <summary>
    /// Teksten til melding nummer <paramref name="nr"/>: for brugerens egen melding hvad makker
    /// forstår, ellers hvad spilleren har vist indtil nu, set fra brugerens plads.
    /// </summary>
    public async Task<string?> TekstAsync(Kortgivning givning, Auktion auktion, int nr, Position bruger, Zone zone)
    {
        if (nr >= auktion.Antal)
        {
            return null;
        }

        var hvem = auktion.Poster[nr].Position;
        bool egen = hvem == bruger;
        var billede = await BilledeAsync(givning, auktion, nr + 1, hvem, egen ? bruger.Makker() : bruger, zone);

        var betydning = Meldesystem.Betydning(auktion, nr, givning.Hænder[hvem], zone) is { } b ? b + " " : "";

        if (egen)
        {
            return billede is null
                ? "Makker kan ikke placere din hånd ud fra de meldinger. Følg systemet, så forstår makker dig."
                : $"{betydning}Makker forstår dine meldinger som: {billede.Tekst}.";
        }

        return billede is null
            ? (betydning == "" ? null : betydning.TrimEnd())
            : $"{betydning}{hvem.Navn()} har indtil nu vist: {billede.Tekst}.";
    }

    private static async Task<Håndbillede?> RegnAsync(Meldetolker tolker)
    {
        var ur = Stopwatch.StartNew();

        while (tolker.Antal < NokHænder && ur.Elapsed < Budget)
        {
            tolker.Kør(Bid);

            // Giv browseren lov at tegne og reagere mellem bidderne.
            await Task.Delay(1);
        }

        return tolker.Billede;
    }
}
