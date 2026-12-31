namespace Bridge.Core;

/// <summary>
/// Kortspillet med det bedste kort fra begge sider (double dummy), fra et givet
/// sted i spillet. Udspillet følger dog udspilsreglerne, for det vælges uden at se blind.
/// Mellem lige gode kort vælges det naturlige, så linjen kan læses
/// som almindeligt spil.
/// </summary>
/// <param name="Fra">Antal kort fra det faktiske spil, før det bedste spil tager over.</param>
/// <param name="Kort">Alle 52 kort: de første <paramref name="Fra"/> er de faktisk spillede.</param>
/// <param name="Stik">Spilførerens stik med linjen.</param>
public sealed record Optimalspil(int Fra, IReadOnlyList<Kort> Kort, int Stik)
{
    public static async Task<Optimalspil> LavAsync(
        IDoubleDummy dd,
        Kortgivning givning,
        Auktion auktion,
        IReadOnlyList<Kort> forspil,
        Action<int>? fremskridt = null,
        CancellationToken annuller = default)
    {
        var spil = new Spilforløb(givning, auktion);
        var kort = new List<Kort>(52);

        foreach (var k in forspil)
        {
            spil.Spil(k);
            kort.Add(k);
        }

        while (!spil.ErFærdigt)
        {
            annuller.ThrowIfCancellationRequested();

            var lovlige = spil.LovligeKort();
            var valgt = lovlige.Count == 1 ? lovlige[0]
                : kort.Count == 0 ? Kortspiller.Vælg(spil)
                : await BedsteAsync(dd, spil);

            spil.Spil(valgt);
            kort.Add(valgt);
            fremskridt?.Invoke(kort.Count);
        }

        return new Optimalspil(forspil.Count, kort, spil.StikSpilfører);
    }

    /// <summary>Det bedste kort for den der har tur; mellem lige gode det naturlige.</summary>
    public static async Task<Kort> BedsteAsync(IDoubleDummy dd, Spilforløb spil)
    {
        var værdier = await dd.LøsAsync(spil);
        int bedst = værdier.Max(v => v.Stik);
        return Kortspiller.VælgBlandt(spil, [.. værdier.Where(v => v.Stik == bedst).Select(v => v.Kort)]);
    }
}
