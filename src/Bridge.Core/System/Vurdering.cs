namespace Bridge.Core;

/// <summary>Fælles tommelfingerregler som flere af regelmodulerne læner sig op ad.</summary>
public static class Vurdering
{
    /// <summary>Udgang er 4 i major, 5 i minor og 3 utrumf.</summary>
    public static int Udgangstrin(this Farve farve) => farve switch
    {
        Farve.Spar or Farve.Hjerter => 4,
        Farve.Klør or Farve.Ruder => 5,
        _ => 3,
    };

    /// <summary>
    /// Hvor mange kort der skal til for at kunne støtte makkers åbning i det
    /// hele taget. En majoråbning kan støttes med tre kort; minorerne kan være
    /// åbnet på ganske få kort, så der kræves fire.
    /// </summary>
    public static int StøtteKrav(Farve åbningsfarve) => åbningsfarve switch
    {
        Farve.Spar or Farve.Hjerter => 3,
        _ => 4,
    };

    /// <summary>
    /// Ægte støtte — fire kort eller mere. Det er den støtte der skal til for
    /// Stenbergs 2ut og for en hævning til 3-trinnet.
    /// </summary>
    public static bool HarÆgteStøtte(this Hånd hånd, Farve farve) =>
        farve.ErKulør() && hånd.Længde(farve) >= 4;

    /// <summary>
    /// En god farve har mindst to af de tre øverste honnører eller tre af de
    /// fem. Spærremeldinger og indmeldinger kræver en god farve.
    /// </summary>
    public static bool ErGodFarve(this Hånd hånd, Farve farve)
    {
        var kort = hånd.IFarve(farve);

        int top3 = kort.Count(k => k.Værdi >= KortVærdi.Dame);
        int top5 = kort.Count(k => k.Værdi >= KortVærdi.Ti);

        return top3 >= 2 || top5 >= 3;
    }

    /// <summary>
    /// Nøglekort i Blackwood 1430: de fire esser plus trumfkongen.
    /// </summary>
    public static int Nøglekort(this Hånd hånd, Farve trumf)
    {
        int esser = hånd.Antal(KortVærdi.Es);
        bool trumfkonge = trumf.ErKulør()
            && hånd.IFarve(trumf).Any(k => k.Værdi == KortVærdi.Konge);

        return esser + (trumfkonge ? 1 : 0);
    }

    /// <summary>Har hånden trumfdamen?</summary>
    public static bool HarTrumfdame(this Hånd hånd, Farve trumf) =>
        trumf.ErKulør() && hånd.IFarve(trumf).Any(k => k.Værdi == KortVærdi.Dame);

    /// <summary>Den korteste farve — den man viser efter Stenbergs 2ut.</summary>
    public static Farve? Kortfarve(this Hånd hånd, Farve trumf)
    {
        var kortest = Farver.Kulører
            .Where(f => f != trumf)
            .OrderBy(hånd.Længde)
            .First();

        return hånd.Længde(kortest) <= 1 ? kortest : null;
    }

    /// <summary>Har hånden nok i farven til at støtte makkers åbning?</summary>
    public static bool HarStøtte(this Hånd hånd, Farve farve) =>
        farve.ErKulør() && hånd.Længde(farve) >= StøtteKrav(farve);

    /// <summary>Otte trumf tilsammen er en fit.</summary>
    public static bool ErFit(int minLængde, int makkersLovede) => minLængde + makkersLovede >= 8;

    /// <summary>
    /// Regel om 20: med 10-11 point kan man åbne alligevel, hvis point plus
    /// længden af de to længste farver når op på 20.
    /// </summary>
    public static bool OpfylderReglenOm20(this Hånd hånd)
    {
        var toLængste = Farver.Kulører
            .Select(hånd.Længde)
            .OrderByDescending(l => l)
            .Take(2)
            .Sum();

        return hånd.Honnørpoint + toLængste >= Grænser.ReglenOm20Sum;
    }

    /// <summary>
    /// Den major der skal meldes først som svar: den længste, og ved fire-fire
    /// den laveste, så makker kan nå at vise sin egen under vejs.
    /// </summary>
    public static Farve? BedsteMajorAtMelde(this Hånd hånd, int mindstLængde = 4)
    {
        var majorer = Farver.Majorfarver
            .Where(f => hånd.Længde(f) >= mindstLængde)
            .ToList();

        if (majorer.Count == 0)
        {
            return null;
        }

        int længst = majorer.Max(hånd.Længde);
        return majorer.Where(f => hånd.Længde(f) == længst).OrderBy(f => f).First();
    }

    /// <summary>
    /// Den major der overføres til: den længste, og ved fem-fem den højeste, så
    /// spar bliver vist først og hjerter kan meldes bagefter.
    /// </summary>
    public static Farve? LangMajorHøjestFørst(this Hånd hånd, int mindstLængde = 5)
    {
        var majorer = Farver.Majorfarver
            .Where(f => hånd.Længde(f) >= mindstLængde)
            .ToList();

        if (majorer.Count == 0)
        {
            return null;
        }

        int længst = majorer.Max(hånd.Længde);
        return majorer.Where(f => hånd.Længde(f) == længst).OrderByDescending(f => f).First();
    }

    /// <summary>
    /// Den minor der åbnes med: den længste, og ved lige længde ruder når begge
    /// er fire, ellers klør.
    /// </summary>
    public static Farve Åbningsminor(this Hånd hånd)
    {
        int klør = hånd.Længde(Farve.Klør);
        int ruder = hånd.Længde(Farve.Ruder);

        if (ruder > klør)
        {
            return Farve.Ruder;
        }

        if (klør > ruder)
        {
            return Farve.Klør;
        }

        return ruder >= 4 ? Farve.Ruder : Farve.Klør;
    }
}
