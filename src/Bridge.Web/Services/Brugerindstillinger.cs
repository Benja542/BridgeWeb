using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>Hvordan modparten (øst/vest) spiller kortene.</summary>
public enum Modspil
{
    /// <summary>Ser alle kort og spiller altid det bedste kort double dummy.</summary>
    Perfekt,

    /// <summary>Ser kun sine egne kort og blind og gætter resten ud fra meldingerne, ligesom makker.</summary>
    Realistisk,
}

/// <summary>Brugerens indstillinger, gemt i browseren. Temaet styres af js/tema.js.</summary>
public sealed class Brugerindstillinger(IJSRuntime js)
{
    private const string Modspilsnøgle = "bridge.modspil";

    public Modspil Modspil { get; private set; } = Modspil.Perfekt;

    /// <summary>Henter de gemte indstillinger; kaldes én gang, før appen starter.</summary>
    public async Task IndlæsAsync()
    {
        try
        {
            var gemt = await js.InvokeAsync<string?>("localStorage.getItem", Modspilsnøgle);
            Modspil = gemt == "realistisk" ? Modspil.Realistisk : Modspil.Perfekt;
        }
        catch (Exception e) when (e is JSException or InvalidOperationException)
        {
            // Uden lager bruges standarden.
        }
    }

    public async Task SætModspilAsync(Modspil modspil)
    {
        Modspil = modspil;

        try
        {
            if (modspil == Modspil.Perfekt)
            {
                await js.InvokeVoidAsync("localStorage.removeItem", Modspilsnøgle);
            }
            else
            {
                await js.InvokeVoidAsync("localStorage.setItem", Modspilsnøgle, "realistisk");
            }
        }
        catch (Exception e) when (e is JSException or InvalidOperationException)
        {
            // Uden lager gælder valget kun, til siden lukkes.
        }
    }
}
