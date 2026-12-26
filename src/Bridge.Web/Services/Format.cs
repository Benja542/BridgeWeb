using System.Globalization;
using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>
/// Talformatering på dansk. Appen er bygget med <c>InvariantGlobalization</c>, så den
/// ikke skal hente ICU-data ned i browseren; til gengæld skifter vi selv komma og
/// tusindtalsseparator, så tallene ser danske ud.
/// </summary>
public static class Format
{
    /// <summary>Et tal med et fast antal decimaler, fx 1.234,57.</summary>
    public static string Number(double value, int decimals = 2) =>
        Danish(value.ToString("N" + decimals, CultureInfo.InvariantCulture));

    /// <summary>Et heltal med tusindtalsseparator, fx 46.656.</summary>
    public static string Integer(long value) =>
        Danish(value.ToString("N0", CultureInfo.InvariantCulture));

    /// <summary>En andel som procent, fx 43,7 %.</summary>
    public static string Percent(double value, int decimals = 1) =>
        double.IsNaN(value) ? "-" : Number(100 * value, decimals) + " %";

    /// <summary>En bredde eller højde i procent til et style-attribut — altid med punktum.</summary>
    public static string Css(double andel) =>
        (andel * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";

    /// <summary>En slutkontrakt som tekst, fx "4♠ X" — eller "Passet ud".</summary>
    public static string Kontrakt(Slutkontrakt kontrakt)
    {
        if (kontrakt.Bud is not { } bud)
        {
            return "Passet ud";
        }

        string dobling = kontrakt.Dobling switch
        {
            Dobling.Kontret => " X",
            Dobling.Redoblet => " XX",
            _ => "",
        };

        return bud + dobling;
    }

    private const char Placeholder = '\u0001';

    private static string Danish(string invariant) =>
        invariant.Replace(',', Placeholder).Replace('.', ',').Replace(Placeholder, '.');
}

/// <summary>En række i en fordelingstabel: den viste tekst og hvor mange gange den forekom.</summary>
public sealed record Tælling(string Nøgle, int Antal)
{
    public double Andel(int afSpil) => afSpil == 0 ? 0 : (double)Antal / afSpil;
}
