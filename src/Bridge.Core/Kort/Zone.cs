namespace Bridge.Core;

/// <summary>Hvilke makkerpar der er i zonen.</summary>
public enum Zone
{
    Ingen = 0,
    NordSyd = 1,
    ØstVest = 2,
    Alle = 3,
}

public static class Zoner
{
    public static readonly Zone[] Alle = [Zone.Ingen, Zone.NordSyd, Zone.ØstVest, Zone.Alle];

    // Standardrotationen for spil 1-16, som den står på bridgemapperne.
    private static readonly Zone[] Rotation =
    [
        Zone.Ingen, Zone.NordSyd, Zone.ØstVest, Zone.Alle,
        Zone.NordSyd, Zone.ØstVest, Zone.Alle, Zone.Ingen,
        Zone.ØstVest, Zone.Alle, Zone.Ingen, Zone.NordSyd,
        Zone.Alle, Zone.Ingen, Zone.NordSyd, Zone.ØstVest,
    ];

    public static bool ErIZonen(this Zone zone, Position position) => zone switch
    {
        Zone.Alle => true,
        Zone.NordSyd => position is Position.Nord or Position.Syd,
        Zone.ØstVest => position is Position.Øst or Position.Vest,
        _ => false,
    };

    /// <summary>Spilnummeret 1-16 på bridgemappen, som et seed svarer til.</summary>
    public static int Mappenummer(int seed) => ((seed % 16) + 16) % 16 + 1;

    /// <summary>Zonen på bridgemappe 1-16.</summary>
    public static Zone ForMappe(int mappenummer) => Rotation[(mappenummer - 1) % 16];

    /// <summary>Giveren på bridgemappe 1-16: nord på 1, øst på 2, syd på 3, vest på 4 og så videre.</summary>
    public static Position GiverForMappe(int mappenummer) => (Position)((mappenummer - 1) % 4);

    public static string Navn(this Zone zone) => zone switch
    {
        Zone.Ingen => "Ingen i zonen",
        Zone.NordSyd => "Nord-syd i zonen",
        Zone.ØstVest => "Øst-vest i zonen",
        Zone.Alle => "Alle i zonen",
        _ => "?",
    };
}
