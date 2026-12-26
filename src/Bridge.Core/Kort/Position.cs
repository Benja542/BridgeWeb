namespace Bridge.Core;

/// <summary>Pladserne ved bordet, med uret.</summary>
public enum Position
{
    Nord = 0,
    Øst = 1,
    Syd = 2,
    Vest = 3,
}

public static class Positioner
{
    public static readonly Position[] Alle = [Position.Nord, Position.Øst, Position.Syd, Position.Vest];

    /// <summary>Spilleren til venstre — den næste der skal melde.</summary>
    public static Position Næste(this Position position) => (Position)(((int)position + 1) % 4);

    public static Position Makker(this Position position) => (Position)(((int)position + 2) % 4);

    public static bool ErMakkerTil(this Position position, Position anden) =>
        position != anden && ((int)position % 2) == ((int)anden % 2);

    /// <summary>Nord-syd eller øst-vest.</summary>
    public static bool SammeSide(this Position position, Position anden) =>
        ((int)position % 2) == ((int)anden % 2);

    public static string Navn(this Position position) => position switch
    {
        Position.Nord => "Nord",
        Position.Øst => "Øst",
        Position.Syd => "Syd",
        Position.Vest => "Vest",
        _ => "?",
    };
}
