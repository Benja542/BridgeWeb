namespace Bridge.Core;

/// <summary>Et helt meldeforløb med begrundelsen bag hver enkelt melding.</summary>
public sealed record Meldeforløb(Auktion Auktion, IReadOnlyList<Meldingsforslag> Forklaringer)
{
    /// <summary>Forklaringen bag melding nummer <paramref name="nummer"/>.</summary>
    public string? Forklaring(int nummer) =>
        nummer >= 0 && nummer < Forklaringer.Count ? Forklaringer[nummer].Forklaring : null;

    public Kontrakt? Kontrakt => Auktion.Kontrakt;
}

/// <summary>Lader systemet melde alle fire hænder færdigt.</summary>
public static class Meldemaskine
{
    /// <summary>
    /// Et meldeforløb kan i teorien køre i ring hvis to regler bliver ved med at
    /// overbyde hinanden. Loftet stopper det; i praksis slutter en auktion længe
    /// før.
    /// </summary>
    private const int Loft = 40;

    public static Meldeforløb Meld(Kortgivning givning, Zone zone = Zone.Ingen)
    {
        var auktion = new Auktion(givning.Giver);
        var forklaringer = new List<Meldingsforslag>();

        while (!auktion.ErSluttet && auktion.Antal < Loft)
        {
            var forslag = Meldesystem.Foreslå(auktion, givning[auktion.ITur], zone);
            auktion.Meld(forslag.Melding);
            forklaringer.Add(forslag);
        }

        // Nåede vi loftet, lukkes auktionen med pas.
        while (!auktion.ErSluttet)
        {
            auktion.Meld(Melding.Pas);
            forklaringer.Add(new Meldingsforslag(Melding.Pas, "Meldingerne er kørt fast — pas."));
        }

        return new Meldeforløb(auktion, forklaringer);
    }
}
