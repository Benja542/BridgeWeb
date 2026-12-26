namespace Bridge.Core;

/// <summary>
/// Systemets bud på hvad der skal meldes, sammen med begrundelsen. Forklaringen
/// er det der gør systemet til noget man kan lære af, så den følger altid med.
/// </summary>
/// <param name="Tvunget">
/// Sandt når reglerne foreslog et ulovligt bud, og sikkerhedsnettet i stedet
/// tvang et pas igennem. Det er en fejl i reglerne, og testene tæller dem.
/// </param>
public sealed record Meldingsforslag(Melding Melding, string Forklaring, bool Tvunget = false)
{
    public override string ToString() => $"{Melding} — {Forklaring}";
}
