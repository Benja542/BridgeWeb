namespace Bridge.Core;

/// <summary>
/// Auktioner der åbnes med 2♣ er udgangskrav: parret må ikke stoppe under udgang.
/// Eneste undtagelse er 2♣–2♦–2UT (22-24 jævn), som svareren må passe med 0-2 point.
/// </summary>
public static class Kravauktion
{
    private static readonly Melding[] UtUndtagelsen =
    [
        Melding.Bud(2, Farve.Klør), Melding.Bud(2, Farve.Ruder), Melding.Bud(2, Farve.UT),
    ];

    /// <summary>Åbnede vores side med 2♣?</summary>
    public static bool ErKravauktion(Meldekontekst k) =>
        k.ViÅbnede && k.Auktion.Poster.First(p => p.Melding.ErBud).Melding is { Trin: 2, Farve: Farve.Klør };

    /// <summary>
    /// Må vi ikke passe på <paramref name="bud"/>? Ja i en kravauktion, så længe
    /// buddet er under udgang og vi ikke er i 2♣–2♦–2UT-undtagelsen.
    /// </summary>
    public static bool MåIkkePasse(Meldekontekst k, Melding bud)
    {
        if (!ErKravauktion(k) || !bud.ErBud || bud.Trin >= bud.Farve.Udgangstrin())
        {
            return false;
        }

        var vores = k.Auktion.Poster
            .Where(p => p.Position.SammeSide(k.Mig) && p.Melding.ErBud)
            .Select(p => p.Melding);

        return !vores.SequenceEqual(UtUndtagelsen);
    }

    /// <summary>
    /// Næste melding mod udgangen efter makkers <paramref name="makkers"/>: 4 i major
    /// med fit (tre kort), ellers 3UT, ellers udgang i en farve. Null hvis intet
    /// lovligt bud når udgangen.
    /// </summary>
    public static Meldingsforslag? TilUdgang(Meldekontekst k, Melding makkers)
    {
        var h = k.Hånd;
        var farve = makkers.Farve;

        if (farve.ErKulør() && h.Længde(farve) >= 3)
        {
            if (farve.ErMajor() && k.Forslag(4, farve,
                $"{h.Længde(farve)} {farve.Navn()} er fit. 2♣ er udgangskrav, så meld 4{farve.Symbol()}.") is { } major)
            {
                return major;
            }

            if (farve.ErMinor()
                && k.TreUtFremForMinor(farve, $"Fit i {farve.Navn()}. 2♣ er udgangskrav") is { } minorUt)
            {
                return minorUt;
            }

            if (farve.ErMinor() && k.Forslag(5, farve,
                $"{h.Længde(farve)} {farve.Navn()} er fit. 2♣ er udgangskrav, så meld udgangen.") is { } minor)
            {
                return minor;
            }
        }

        if (k.Forslag(3, Farve.UT, "2♣ er udgangskrav og der er intet fit. 3UT er udgangen.") is { } treUt)
        {
            return treUt;
        }

        foreach (var major in h.FarverMedMindst(5).Where(f => f.ErMajor()))
        {
            if (k.Forslag(4, major,
                $"{h.Længde(major)} {major.Navn()}. 2♣ er udgangskrav, så meld 4{major.Symbol()}.") is { } egen)
            {
                return egen;
            }
        }

        if (farve.ErKulør() && k.Forslag(farve.Udgangstrin(), farve,
            "2♣ er udgangskrav, og 3UT er ikke længere muligt. Meld udgangen i makkers farve.") is { } makkersFarve)
        {
            return makkersFarve;
        }

        var lang = h.LængsteFarve;
        return k.Forslag(lang.Udgangstrin(), lang,
            $"2♣ er udgangskrav. Meld udgangen i den længste farve, {lang.Navn()}.");
    }
}
