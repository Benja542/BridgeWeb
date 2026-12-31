namespace Bridge.Core;

/// <summary>Et korts udfald over de prøvede fordelinger.</summary>
/// <param name="Andel">Andelen af fordelinger hvor siden når sit mål: kontrakten hjem for spilføreren, ned for forsvaret.</param>
/// <param name="Stik">Gennemsnitligt antal stik til siden fra nu af.</param>
public sealed record Kortprocent(Kort Kort, double Andel, double Stik);

/// <summary>Alle lovlige kort i en stilling, vurderet over et antal fordelinger.</summary>
public sealed record Procentvurdering(int Fordelinger, IReadOnlyList<Kortprocent> Kort)
{
    public Kortprocent? For(Kort kort) => Kort.FirstOrDefault(k => k.Kort == kort);

    /// <summary>Kortet der oftest når målet; ved lige andel det der giver flest stik.</summary>
    public Kortprocent Bedste => Kort.OrderByDescending(k => k.Andel).ThenByDescending(k => k.Stik).First();
}

/// <summary>
/// Vurderer kort i procent i stedet for double dummy: den der har tur ser kun sine egne
/// kort og blind, så der trækkes fordelinger af resten, der passer til meldingerne og
/// spillet indtil nu, og hver af dem løses double dummy. En rigtigt spillet knibning,
/// der sidder forkert, er så ikke en fejl, hvis den var det bedste i procent.
/// </summary>
public static class Procentanalyse
{
    public static async Task<Procentvurdering?> VurderAsync(
        IDoubleDummy dd,
        Spilforløb spil,
        Zone zone,
        Random tilfældig,
        int fordelinger = 30,
        TimeSpan? tid = null,
        CancellationToken token = default)
    {
        var lovlige = spil.LovligeKort();
        if (lovlige.Count == 0)
        {
            return null;
        }

        var kontrakt = spil.Kontrakt;
        bool spilfører = spil.ITur.SammeSide(kontrakt.Spilfører);
        int tilbage = 13 - spil.Afsluttede.Count;

        var mål = lovlige.ToDictionary(k => k, _ => 0);
        var stik = lovlige.ToDictionary(k => k, _ => 0.0);
        int løst = 0;

        foreach (var hold in SkjulteHænder.Træk(spil, zone, tilfældig, fordelinger, forsøg: 600, tid: tid ?? TimeSpan.FromSeconds(0.8))
            .Chunk(Simuleringsspiller.Samtidige))
        {
            var svar = await Task.WhenAll(hold.Select(dd.LøsAsync));
            token.ThrowIfCancellationRequested();

            foreach (var værdier in svar)
            {
                foreach (var (kort, mine) in værdier)
                {
                    if (!mål.ContainsKey(kort))
                    {
                        continue;
                    }

                    int spilførers = spil.StikSpilfører + (spilfører ? mine : tilbage - mine);
                    if (spilførers >= kontrakt.Krævet == spilfører)
                    {
                        mål[kort]++;
                    }

                    stik[kort] += mine;
                }

                løst++;
            }
        }

        return løst == 0
            ? null
            : new Procentvurdering(løst, [.. lovlige.Select(k => new Kortprocent(k, mål[k] / (double)løst, stik[k] / løst))]);
    }
}
