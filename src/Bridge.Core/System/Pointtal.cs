namespace Bridge.Core;

/// <summary>HP er honnørpoint alene; "point" bruges kun, når fordelingen tæller med.</summary>
internal static class Pointtal
{
    public static string Af(int styrke, Hånd hånd) =>
        styrke == hånd.Honnørpoint ? $"{styrke} HP" : $"{styrke} point med fordeling";
}
