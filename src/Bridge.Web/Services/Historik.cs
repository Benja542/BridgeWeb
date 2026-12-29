using System.Text.Json;
using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>De afsluttede spil, gemt i browseren.</summary>
public sealed class Historik(IJSRuntime js)
{
    private const string Nøgle = "bridge.historik";

    private readonly List<Spilpost> spil = [];

    public event Action? Ændret;

    /// <summary>Ældste først.</summary>
    public IReadOnlyList<Spilpost> Spil => spil;

    public async Task IndlæsAsync()
    {
        try
        {
            var gemt = await js.InvokeAsync<string?>("localStorage.getItem", Nøgle);

            if (gemt is not null && JsonSerializer.Deserialize<List<Spilpost>>(gemt) is { } liste)
            {
                spil.Clear();
                spil.AddRange(liste);
            }
        }
        catch (Exception e) when (e is JSException or InvalidOperationException or JsonException)
        {
            // Uden lager, eller med ulæselige data, begynder historikken forfra.
        }
    }

    public async Task TilføjAsync(Spilpost post)
    {
        if (!Spilhistorik.Tilføj(spil, post))
        {
            return;
        }

        Ændret?.Invoke();
        await GemAsync();
    }

    public async Task RydAsync()
    {
        spil.Clear();
        Ændret?.Invoke();
        await GemAsync();
    }

    private async Task GemAsync()
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Nøgle, JsonSerializer.Serialize(spil));
        }
        catch (Exception e) when (e is JSException or InvalidOperationException)
        {
            // Uden lager gælder historikken kun, til siden lukkes.
        }
    }
}
