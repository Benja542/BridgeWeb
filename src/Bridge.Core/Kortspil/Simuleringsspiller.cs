using System.Diagnostics;

namespace Bridge.Core;

/// <summary>
/// Computerspiller der ikke kigger i de skjulte hænder: den trækker fordelinger
/// som passer til meldingerne og spillet indtil nu, løser hver af dem double dummy
/// og vælger det kort der i gennemsnit giver den bedste score. Mellem lige gode
/// kort afgør spillereglerne i <see cref="Kortspiller"/> (udspil og markeringer).
/// </summary>
public sealed class Simuleringsspiller(IDoubleDummy dd, Random? tilfældig = null)
{
    /// <summary>Så mange fordelinger løses samtidig; motoren fordeler dem på sine workere.</summary>
    public const int Samtidige = 4;

    private readonly Random tilfældig = tilfældig ?? new Random();

    public async Task<Kort> VælgAsync(
        Spilforløb spil,
        Zone zone,
        int fordelinger = 30,
        TimeSpan? tidsbudget = null,
        CancellationToken token = default)
    {
        var lovlige = spil.LovligeKort();
        if (lovlige.Count == 1)
        {
            return lovlige[0];
        }

        // Ligeværdige kort giver samme stik: så er der intet at regne på.
        if (Ligeværdige(spil, lovlige))
        {
            return Kortspiller.VælgBlandt(spil, lovlige);
        }

        var budget = tidsbudget ?? TimeSpan.FromSeconds(1.2);
        var ur = Stopwatch.StartNew();
        var kontrakt = spil.Kontrakt;
        bool spilfører = spil.ITur.SammeSide(kontrakt.Spilfører);
        bool iZonen = zone.ErIZonen(kontrakt.Spilfører);
        int tilbage = 13 - spil.Afsluttede.Count;

        var score = lovlige.ToDictionary(k => k, _ => 0.0);
        var stik = lovlige.ToDictionary(k => k, _ => 0.0);
        int løst = 0;

        foreach (var hold in SkjulteHænder.Træk(spil, zone, tilfældig, fordelinger, tid: budget / 3).Chunk(Samtidige))
        {
            // Mindst otte fordelinger, derefter kun så mange der er tid til.
            if (løst >= 8 && ur.Elapsed > budget)
            {
                break;
            }

            var svar = await Task.WhenAll(hold.Select(dd.LøsAsync));
            token.ThrowIfCancellationRequested();

            foreach (var værdier in svar)
            {
                foreach (var (kort, mine) in værdier)
                {
                    if (score.ContainsKey(kort))
                    {
                        int spilførers = spil.StikSpilfører + (spilfører ? mine : tilbage - mine);
                        int point = Score.Beregn(kontrakt, spilførers, iZonen);
                        score[kort] += spilfører ? point : -point;
                        stik[kort] += mine;
                    }
                }

                løst++;
            }
        }

        if (løst == 0)
        {
            return Kortspiller.Vælg(spil);
        }

        // Først bedste score; er flere lige gode (fx alle går hjem), flest stik.
        double bedsteScore = score.Values.Max();
        var kandidater = lovlige.Where(k => score[k] >= bedsteScore - (0.5 * løst)).ToList();
        double flestStik = kandidater.Max(k => stik[k]);
        kandidater = [.. kandidater.Where(k => stik[k] >= flestStik - (0.05 * løst))];

        return Kortspiller.VælgBlandt(spil, kandidater);
    }

    /// <summary>Samme farve, og ingen andre har et kort imellem, heller ikke i det igangværende stik.</summary>
    private static bool Ligeværdige(Spilforløb spil, IReadOnlyList<Kort> lovlige)
    {
        var farve = lovlige[0].Farve;
        if (lovlige.Any(k => k.Farve != farve))
        {
            return false;
        }

        var lavest = lovlige.Min(k => k.Værdi);
        var højest = lovlige.Max(k => k.Værdi);

        return !Positioner.Alle.Where(p => p != spil.ITur)
            .SelectMany(spil.Hånd)
            .Concat(spil.AktueltStik.Select(s => s.Kort))
            .Any(k => k.Farve == farve && k.Værdi > lavest && k.Værdi < højest);
    }
}
