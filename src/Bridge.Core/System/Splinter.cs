namespace Bridge.Core;

/// <summary>
/// Splinter: dobbeltspring i ny farve efter 1♥/1♠ viser fire trumf, højst ét kort
/// i springfarven og udgangsstyrke.
/// </summary>
public static class Splinter
{
    public static Meldingsforslag? Svar(Meldekontekst k, Farve åbning)
    {
        var h = k.Hånd;
        int hp = h.Honnørpoint;

        if (k.Uforstyrret is null || h.Længde(åbning) < 4 || !Grænser.Splinter.Rummer(hp)
            || h.Kortfarve(åbning) is not { } kort || h.IFarve(kort).Any(c => c.Værdi == KortVærdi.Es))
        {
            return null;
        }

        return k.Forslag(kort > åbning ? 3 : 4, kort,
            $"{hp} point, {h.Længde(åbning)} {åbning.Navn()} og højst ét kort i {kort.Navn()}. Splinter: udgangskrav med kortfarven.");
    }

    /// <summary>Åbneren vurderer hvor mange honnørpoint der er spildt over for kortfarven.</summary>
    public static Meldingsforslag? Åbner(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (v.Count != 2 || !Aftaler.ErSplinter(v) || !k.JegÅbnede)
        {
            return null;
        }

        var h = k.Hånd;
        var trumf = v[0].Farve;
        var kort = v[1].Farve;
        int spildt = h.IFarve(kort).Where(c => c.Værdi != KortVærdi.Es).Sum(c => c.Honnørpoint);
        int værdi = h.SamledePoint - spildt;

        if (værdi >= Grænser.SplinterSlem && Slem.KanStandsePåFem(h, trumf)
            && k.Forslag(Slem.Esspørgsmål,
                $"{værdi} brugbare point over for splinter i {kort.Navn()}. Spørg efter esser.") is { } esser)
        {
            return esser;
        }

        return k.Forslag(4, trumf,
            $"{værdi} brugbare point ({spildt} spildt i {kort.Navn()}). Stands i udgangen.");
    }
}
