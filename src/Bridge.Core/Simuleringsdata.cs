using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Bridge.Core;

/// <summary>
/// En gemt simulering som ren data, så appen kan vise en stor simulering uden
/// at køre den. Laves af værktøjet i tools/GemSimulering med et fast frø, så
/// den samme fil kommer ud igen, så længe meldesystemet er det samme.
/// </summary>
public sealed record Simuleringsdata(
    int AntalSpil,
    int Frø,
    DateOnly Lavet,
    IReadOnlyList<GemtMelding> Åbningsmeldinger,
    IReadOnlyList<GemtKontrakt> Slutkontrakter,
    IReadOnlyList<int> HonnørpointFordeling,
    double GennemsnitligtGiverpoint,
    int AntalÅbninger,
    int AntalPassetUd,
    double GennemsnitligtAntalMeldinger,
    IReadOnlyList<int> MeldingerPrSpil)
{
    public static Simuleringsdata Fra(Simuleringsresultat resultat, int frø, DateOnly lavet) => new(
        resultat.AntalSpil,
        frø,
        lavet,
        resultat.Åbningsmeldinger.Select(t => new GemtMelding(t.Nøgle.Type, t.Nøgle.Trin, t.Nøgle.Farve, t.Antal)).ToList(),
        resultat.Slutkontrakter.Select(t => new GemtKontrakt(
            t.Nøgle.Bud?.Trin ?? 0, t.Nøgle.Bud?.Farve ?? Farve.UT, t.Nøgle.Dobling, t.Nøgle.Spilfører, t.Antal)).ToList(),
        resultat.HonnørpointFordeling,
        resultat.GennemsnitligtGiverpoint,
        resultat.AntalÅbninger,
        resultat.AntalPassetUd,
        resultat.GennemsnitligtAntalMeldinger,
        resultat.MeldingerPrSpil);

    public Simuleringsresultat TilResultat() => new(
        AntalSpil,
        Åbningsmeldinger.Select(m => new Tælling<Melding>(m.TilMelding(), m.Antal)).ToList(),
        Slutkontrakter.Select(k => new Tælling<Slutkontrakt>(k.TilSlutkontrakt(), k.Antal)).ToList(),
        HonnørpointFordeling,
        GennemsnitligtGiverpoint,
        AntalÅbninger,
        AntalPassetUd,
        GennemsnitligtAntalMeldinger,
        MeldingerPrSpil);

    public string TilJson()
    {
        // Æ, ø, å og farvesymbolerne skrives som de er, så filen kan læses.
        var indstillinger = new JsonSerializerOptions(SimuleringsdataJson.Default.Options)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        return JsonSerializer.Serialize(this, (JsonTypeInfo<Simuleringsdata>)indstillinger.GetTypeInfo(typeof(Simuleringsdata)));
    }

    public static Simuleringsdata FraJson(string json) =>
        JsonSerializer.Deserialize(json, SimuleringsdataJson.Default.Simuleringsdata)
        ?? throw new JsonException("Filen indeholder ingen simulering.");
}

/// <summary>En åbningsmelding og hvor mange gange den blev meldt.</summary>
public sealed record GemtMelding(Meldingstype Type, int Trin, Farve Farve, int Antal)
{
    public Melding TilMelding() => Type switch
    {
        Meldingstype.Pas => Melding.Pas,
        Meldingstype.Kontra => Melding.Kontra,
        Meldingstype.Redobling => Melding.Redobling,
        _ => Melding.Bud(Trin, Farve),
    };
}

/// <summary>En slutkontrakt og hvor mange gange den blev spillet. Trin 0 betyder passet ud.</summary>
public sealed record GemtKontrakt(int Trin, Farve Farve, Dobling Dobling, Makkerpar? Spilfører, int Antal)
{
    public Slutkontrakt TilSlutkontrakt() => Trin == 0
        ? Slutkontrakt.PassetUd
        : new Slutkontrakt(Melding.Bud(Trin, Farve), Dobling, Spilfører);
}

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(Simuleringsdata))]
internal sealed partial class SimuleringsdataJson : JsonSerializerContext;
