namespace Bridge.Core;

/// <summary>
/// Farverne i rangorden, lavest først — det er den rækkefølge meldinger
/// overbyder hinanden i. <see cref="UT"/> er ikke en kortfarve, men er med her
/// fordi den kan meldes; kort har altid en af de fire første.
/// </summary>
public enum Farve
{
    Klør = 0,
    Ruder = 1,
    Hjerter = 2,
    Spar = 3,
    UT = 4,
}

public static class Farver
{
    /// <summary>De fire kortfarver, lavest rangerende først.</summary>
    public static readonly Farve[] Kulører = [Farve.Klør, Farve.Ruder, Farve.Hjerter, Farve.Spar];

    /// <summary>Spar og hjerter — de farver der giver 30 point pr. stik.</summary>
    public static readonly Farve[] Majorfarver = [Farve.Hjerter, Farve.Spar];

    /// <summary>Klør og ruder.</summary>
    public static readonly Farve[] Minorfarver = [Farve.Klør, Farve.Ruder];

    public static bool ErMajor(this Farve farve) => farve is Farve.Hjerter or Farve.Spar;

    public static bool ErMinor(this Farve farve) => farve is Farve.Klør or Farve.Ruder;

    public static bool ErKulør(this Farve farve) => farve != Farve.UT;

    public static string Symbol(this Farve farve) => farve switch
    {
        Farve.Klør => "♣",
        Farve.Ruder => "♦",
        Farve.Hjerter => "♥",
        Farve.Spar => "♠",
        Farve.UT => "UT",
        _ => "?",
    };

    /// <summary>Hjerter og ruder er røde.</summary>
    public static bool ErRød(this Farve farve) => farve is Farve.Hjerter or Farve.Ruder;

    public static string Navn(this Farve farve) => farve switch
    {
        Farve.Klør => "klør",
        Farve.Ruder => "ruder",
        Farve.Hjerter => "hjerter",
        Farve.Spar => "spar",
        Farve.UT => "utrumf",
        _ => "?",
    };
}
