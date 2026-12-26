namespace Bridge.Core;

/// <summary>
/// Stayman og overføringer efter 1UT og 2UT. Konventionerne er ens på de to
/// niveauer — de ligger bare ét trin højere efter 2UT — så både svarerens
/// meldinger, åbnerens svar og svarerens opfølgning bruger de samme hjælpere,
/// med UT-åbningens trin som grundtrin (1 eller 2).
/// </summary>
public static class UtKonventioner
{
    /// <summary>Trinnet svarerens konventionelle meldinger ligger på: 2 efter 1UT, 3 efter 2UT.</summary>
    public static int Svartrin(int grundtrin) => grundtrin + 1;

    /// <summary>Overføringsfarven: ruder viser hjerter, hjerter viser spar.</summary>
    public static Farve Overføringsfarve(Farve major) =>
        major == Farve.Hjerter ? Farve.Ruder : Farve.Hjerter;

    /// <summary>Den major en overføring peger på.</summary>
    public static Farve Overføringsmål(Farve overføringsfarve) =>
        overføringsfarve == Farve.Ruder ? Farve.Hjerter : Farve.Spar;

    /// <summary>Er <paramref name="melding"/> Stayman efter en UT-åbning på <paramref name="grundtrin"/>?</summary>
    public static bool ErStayman(Melding melding, int grundtrin) =>
        melding is { Farve: Farve.Klør } && melding.Trin == Svartrin(grundtrin);

    /// <summary>Den major <paramref name="melding"/> overfører til, hvis det er en overføring.</summary>
    public static Farve? ErOverføringTil(Melding melding, int grundtrin) =>
        melding.Trin == Svartrin(grundtrin) && melding.Farve is Farve.Ruder or Farve.Hjerter
            ? Overføringsmål(melding.Farve)
            : null;

    // ---- Svareren ---------------------------------------------------------

    /// <summary>Overføring med en femkortsmajor, uanset styrke.</summary>
    public static Meldingsforslag? Overføring(Meldekontekst k, int grundtrin)
    {
        var h = k.Hånd;

        if (h.LangMajorHøjestFørst(5) is not { } lang)
        {
            return null;
        }

        int trin = Svartrin(grundtrin);
        var farve = Overføringsfarve(lang);

        return k.Forslag(trin, farve,
            $"{h.Længde(lang)} {lang.Navn()}. {trin}{farve.Symbol()} er overføring — makker melder {trin}{lang.Symbol()}.");
    }

    /// <summary>Stayman: spørger efter makkers firkortsmajor.</summary>
    public static Meldingsforslag? Stayman(Meldekontekst k, int grundtrin, Farve fire)
    {
        int trin = Svartrin(grundtrin);

        return k.Forslag(trin, Farve.Klør,
            $"{k.Hånd.Honnørpoint} point og fire {fire.Navn()}. {trin}♣ er Stayman og spørger efter makkers firkortsmajor.");
    }

    // ---- Åbneren ----------------------------------------------------------

    /// <summary>Svaret på Stayman: den major jeg har, ellers ruder.</summary>
    public static Meldingsforslag? SvarPåStayman(Meldekontekst k, int grundtrin)
    {
        var h = k.Hånd;
        int trin = Svartrin(grundtrin);

        foreach (var major in new[] { Farve.Hjerter, Farve.Spar })
        {
            if (h.Længde(major) >= 4
                && k.Forslag(trin, major, $"Fire {major.Navn()}. Svaret på Stayman er den major jeg har.") is { } svar)
            {
                return svar;
            }
        }

        return k.Forslag(trin, Farve.Ruder, "Ingen firkortsmajor. Ruder er det negative svar på Stayman.");
    }

    /// <summary>
    /// Accept af overføringen til <paramref name="mål"/>. Med toppen af åbningen
    /// og fire kort i majoren springes der.
    /// </summary>
    public static Meldingsforslag? AcceptOverføring(Meldekontekst k, int grundtrin, Farve mål)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;
        int trin = Svartrin(grundtrin);

        if (hp >= Grænser.SpringAccept(grundtrin) && h.Længde(mål) >= 4
            && k.Forslag(trin + 1, mål,
                $"Overføringen accepteres med et spring: {hp} point i toppen af åbningen og {h.Længde(mål)} {mål.Navn()}.") is { } spring)
        {
            return spring;
        }

        return k.Forslag(trin, mål, $"Overføring accepteret — makker har mindst fem {mål.Navn()}.");
    }
}
