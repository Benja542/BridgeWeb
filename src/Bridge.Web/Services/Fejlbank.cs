using System.Text.Json;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>Et spil eleven har meldt forkert, og hvornår det skal øves igen.</summary>
/// <param name="Næste">Dato (yyyy-MM-dd) hvor spillet er klar igen.</param>
/// <param name="Gange">Antal gange i træk spillet er meldt rigtigt, når det var klar.</param>
public sealed record Fejlpost(int Seed, string Næste, int Gange);

/// <summary>
/// Spil med forkerte meldinger, gemt i browseren og øvet igen med voksende mellemrum:
/// med det samme, efter 1, 3 og 7 dage. Er det meldt rigtigt alle gange, er det lært.
/// </summary>
public sealed class Fejlbank(IJSRuntime js)
{
    private const string Nøgle = "bridge.fejlbank";
    private static readonly int[] Dage = [0, 1, 3, 7];

    private List<Fejlpost> poster = [];
    private bool indlæst;
    private bool kunIHukommelsen;

    public IReadOnlyList<Fejlpost> Poster => poster;

    /// <summary>Spil der er klar til at blive øvet nu.</summary>
    public int Klar => poster.Count(ErKlar);

    /// <summary>Det spil der har ventet længst af dem der er klar.</summary>
    public Fejlpost? NæsteKlar => poster.Where(ErKlar).OrderBy(p => p.Næste, StringComparer.Ordinal).FirstOrDefault();

    public async Task IndlæsAsync()
    {
        if (indlæst)
        {
            return;
        }

        indlæst = true;
        await HentAsync();
    }

    // Læser banken fra lageret. Kan det ikke læses, beholdes posterne i hukommelsen.
    private async Task HentAsync()
    {
        try
        {
            var gemt = await js.InvokeAsync<string?>("localStorage.getItem", Nøgle);
            var læst = gemt is null ? [] : JsonSerializer.Deserialize<List<Fejlpost?>>(gemt) ?? [];

            // Lageret kan være redigeret: tomme poster springes over, og Gange holdes inden for trinene.
            poster = læst
                .OfType<Fejlpost>()
                .Where(p => p.Næste is not null)
                .Select(p => p with { Gange = Math.Clamp(p.Gange, 0, Dage.Length - 1) })
                .ToList();
        }
        catch (Exception e) when (e is JSException or JsonException or InvalidOperationException)
        {
        }
    }

    /// <summary>
    /// Noterer at spillet er meldt færdigt. Forkert: i banken og klar med det samme. Rigtigt, mens
    /// det var klar: et skridt videre, og efter sidste skridt ud af banken.
    /// </summary>
    public async Task NoterAsync(int seed, bool rigtigt)
    {
        // En anden fane kan have ændret banken. Kunne der ikke gemmes, er hukommelsen den nyeste.
        if (!kunIHukommelsen)
        {
            await HentAsync();
        }

        int i = poster.FindIndex(p => p.Seed == seed);

        if (!rigtigt)
        {
            var ny = new Fejlpost(seed, Dato(0), 0);
            if (i >= 0)
            {
                poster[i] = ny;
            }
            else
            {
                poster.Add(ny);
            }
        }
        else if (i >= 0 && ErKlar(poster[i]))
        {
            int gange = poster[i].Gange + 1;
            if (gange >= Dage.Length)
            {
                poster.RemoveAt(i);
            }
            else
            {
                poster[i] = poster[i] with { Gange = gange, Næste = Dato(Dage[gange]) };
            }
        }
        else
        {
            return;
        }

        await GemAsync();
    }

    public async Task TømAsync()
    {
        poster.Clear();
        await GemAsync();
    }

    private async Task GemAsync()
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Nøgle, JsonSerializer.Serialize(poster));
            kunIHukommelsen = false;
        }
        catch (Exception e) when (e is JSException or InvalidOperationException)
        {
            // Uden lager gælder banken kun, til siden lukkes.
            kunIHukommelsen = true;
        }
    }

    private static bool ErKlar(Fejlpost post) => string.CompareOrdinal(post.Næste, Dato(0)) <= 0;

    private static string Dato(int dageFrem) =>
        DateOnly.FromDateTime(DateTime.Now).AddDays(dageFrem).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
