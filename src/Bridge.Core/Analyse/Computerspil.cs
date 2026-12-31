namespace Bridge.Core;

/// <summary>
/// Spillet spillet forfra af computeren på alle fire pladser. Ingen af dem ser de skjulte
/// hænder: udspillet følger reglerne, og derefter gætter <see cref="Simuleringsspiller"/>
/// ud fra egen hånd, blind, meldingerne og de spillede kort.
/// </summary>
public static class Computerspil
{
    private const int Fordelinger = 12;

    // Fordelingerne trækkes på brugerfladens tråd (en tredjedel af budgettet), så det holdes kort.
    private static readonly TimeSpan Tidsbudget = TimeSpan.FromSeconds(1.2);

    /// <returns>Spilførerens stik.</returns>
    public static async Task<int> SpilAsync(
        IDoubleDummy dd,
        Kortgivning givning,
        Auktion auktion,
        Zone zone,
        Random tilfældig,
        Action<int>? fremskridt = null,
        CancellationToken token = default)
    {
        var spil = new Spilforløb(givning, auktion);
        var robot = new Simuleringsspiller(dd, tilfældig);

        for (int i = 0; i < 52; i++)
        {
            token.ThrowIfCancellationRequested();

            var kort = i == 0
                ? Kortspiller.Vælg(spil)
                : await robot.VælgAsync(spil, zone, Fordelinger, Tidsbudget, token);

            spil.Spil(kort);
            fremskridt?.Invoke(i + 1);

            // Luft til brugerfladen: det kan køre, mens brugeren spiller.
            await Task.Delay(30, token);
        }

        return spil.StikSpilfører;
    }
}
