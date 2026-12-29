using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>
/// Det lille stykke visning der ikke hører hjemme i spillogikken. Symboler og
/// navne ligger i <see cref="Farve"/> og <see cref="KortVærdi"/>; her er kun
/// farvelægningen.
/// </summary>
public static class Kortvisning
{
    /// <summary>
    /// Rød eller sort, plus en klasse pr. farve, så CSS kan give hver farve sin
    /// egen tone (firfarvede kort: ruder og klør skiller sig ud fra hjerter og spar).
    /// </summary>
    public static string CssKlasse(Farve farve) => (farve.ErRød() ? "roed " : "sort ") + farve switch
    {
        Farve.Spar => "farve-spar",
        Farve.Hjerter => "farve-hjerter",
        Farve.Ruder => "farve-ruder",
        Farve.Klør => "farve-kloer",
        _ => "farve-ut",
    };

    /// <summary>Kortet læst op for skærmlæsere, fx "spar es".</summary>
    public static string Kortnavn(Kort kort) => $"{kort.Farve.Navn()} {Værdinavn(kort.Værdi)}";

    private static string Værdinavn(KortVærdi værdi) => værdi switch
    {
        KortVærdi.Es => "es",
        KortVærdi.Konge => "konge",
        KortVærdi.Dame => "dame",
        KortVærdi.Knægt => "knægt",
        KortVærdi.Ti => "ti",
        KortVærdi.Ni => "ni",
        KortVærdi.Otte => "otte",
        KortVærdi.Syv => "syv",
        KortVærdi.Seks => "seks",
        KortVærdi.Fem => "fem",
        KortVærdi.Fire => "fire",
        KortVærdi.Tre => "tre",
        _ => "to",
    };

    /// <summary>Farverne som de vises på en hånd: spar øverst, klør nederst.</summary>
    public static readonly Farve[] Visningsrækkefølge =
        [Farve.Spar, Farve.Hjerter, Farve.Ruder, Farve.Klør];

    /// <summary>Som <see cref="Visningsrækkefølge"/>, men med trumffarven yderst: længst til venstre eller højre.</summary>
    public static IEnumerable<Farve> Rækkefølge(Farve? trumf, bool forrest = false) => trumf is { } t
        ? forrest
            ? Visningsrækkefølge.Where(f => f != t).Prepend(t)
            : Visningsrækkefølge.Where(f => f != t).Append(t)
        : Visningsrækkefølge;

    /// <summary>Trinene og farverne i et meldeskema.</summary>
    public static readonly Farve[] Meldefarver =
        [Farve.Klør, Farve.Ruder, Farve.Hjerter, Farve.Spar, Farve.UT];
}
