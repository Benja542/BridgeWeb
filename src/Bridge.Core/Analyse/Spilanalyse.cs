namespace Bridge.Core;

/// <summary>Et kort der kostede stik i forhold til det bedste i stillingen.</summary>
/// <param name="Nummer">Kortets nummer i spillet, 0-51.</param>
public sealed record Kortvurdering(int Nummer, Position Position, Kort Kort, int Tab, IReadOnlyList<Kort> Bedste)
{
    /// <summary>Stikket 1-13.</summary>
    public int Stik => Nummer / 4 + 1;
}

/// <summary>
/// Kortspillet målt mod double dummy. Der gælder
/// <c>Stik = DdStik + forsvarets tab − spilførersidens tab</c>.
/// </summary>
/// <param name="DdStik">Spilførerens stik ved perfekt spil fra begge sider.</param>
/// <param name="Stik">De stik spilføreren faktisk fik.</param>
public sealed record Spilanalyse(int DdStik, int Stik, IReadOnlyList<Kortvurdering> Fejl)
{
    public static async Task<Spilanalyse> LavAsync(
        IDoubleDummy dd,
        Kortgivning givning,
        Auktion auktion,
        IReadOnlyList<Kort> spillede,
        Action<int>? fremskridt = null,
        CancellationToken annuller = default)
    {
        var spil = new Spilforløb(givning, auktion);
        var fejl = new List<Kortvurdering>();
        int ddStik = 0;

        for (int i = 0; i < spillede.Count; i++)
        {
            annuller.ThrowIfCancellationRequested();

            var kort = spillede[i];

            // Et tvunget kort kan ikke koste noget.
            if (i == 0 || spil.LovligeKort().Count > 1)
            {
                var værdier = await dd.LøsAsync(spil);
                int bedst = værdier.Max(v => v.Stik);
                int tab = bedst - værdier.First(v => v.Kort == kort).Stik;

                if (i == 0)
                {
                    ddStik = 13 - bedst; // udspilleren er i forsvaret
                }

                if (tab > 0)
                {
                    fejl.Add(new Kortvurdering(i, spil.ITur, kort, tab,
                        [.. værdier.Where(v => v.Stik == bedst).Select(v => v.Kort).Order()]));
                }
            }

            spil.Spil(kort);
            fremskridt?.Invoke(i + 1);
        }

        return new Spilanalyse(ddStik, spil.StikSpilfører, fejl);
    }
}
