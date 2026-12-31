namespace Bridge.Core;

/// <summary>
/// Strafdobling af modpartens udgang efter Richard Pavlicek (rpbridge.net/5b00.htm): med
/// 23+ point på vores side dobles altid, med 18-22 kun når der ventes mindst to ned, og
/// ellers ikke. Gælder ikke efter modpartens spærreåbning, hvor en dobling er til oplysning.
/// Mod 4♥ er doblingen dog oplysende, når de har støttet hinanden, eller doblerens makker
/// kun har passet (undervisningsarkene); makker kan lade den stå som straf.
/// </summary>
internal static class Strafdobling
{
    private const int Udgangspoint = 24;

    /// <summary>Makker har doblet udgangen: lad den stå, eller tag en oplysende dobling ud.</summary>
    public static Meldingsforslag? LadStå(Meldekontekst k)
    {
        var poster = k.Auktion.Poster.ToList();
        int i = poster.FindLastIndex(p => !p.Melding.ErPas);

        if (Udgang(k) is not { } bud || i < 0 || poster[i].Position != k.Makker
            || poster[i].Melding.Type != Meldingstype.Kontra)
        {
            return null;
        }

        if (!ErOplysende(k, bud, i))
        {
            return k.Pas("Makker har strafdoblet. Lad den stå.");
        }

        // Ud af doblingen kun med en lang umeldt farve og højst ét sikkert stik i deres trumf.
        // Har alle farver været meldt, er der intet at tage ud til.
        var lang = Umeldte(k).OrderByDescending(k.Længde).ThenByDescending(f => f.ErMajor()).Cast<Farve?>().FirstOrDefault();
        int længde = lang is { } l ? k.Længde(l) : 0;

        if ((længde >= 6 || (længde == 5 && k.Point >= 9))
            && Trumfstik(k.Hånd, bud.Farve) <= 1
            && k.BilligsteBud(lang!.Value) is { } ud
            && k.Forslag(ud, $"Makkers dobling er oplysende. Meld dine {længde} {lang.Value.Navn()}.") is { } udtag)
        {
            return udtag;
        }

        return k.Pas($"Makkers dobling er oplysende, men lad den stå som straf: du har ingen lang farve, der er bedre end at forsvare {bud}.");
    }

    /// <summary>Dobling eller pas med regnestykket; null når modparten ikke har en udoblet udgang.</summary>
    public static Meldingsforslag? Vurder(Meldekontekst k)
    {
        if (Udgang(k) is not { } bud || k.Auktion.ErKontret || k.Auktion.ErRedoblet)
        {
            return null;
        }

        if (ErOplysende(k, bud, k.Auktion.Poster.Count))
        {
            return Oplys(k, bud);
        }

        int side = k.Hånd.Honnørpoint + MakkersPoint(k);
        int stik = EgneStik(k.Hånd, bud.Farve) + MakkersStik(MakkersPoint(k));
        int tilBet = 8 - bud.Trin;

        // To ned kræver ét stik mere end det, der sætter kontrakten.
        bool dobl = side >= 23 || (side >= 18 && stik >= tilBet + 1);
        string regnestykke = $"I har ca. {side} HP og kan vente {stik} stik; {tilBet} sætter {bud}";

        if (dobl && k.Forslag(Melding.Kontra, $"{regnestykke}. Strafdobl.") is { } kontra)
        {
            return kontra;
        }

        return k.Pas(side < 18
            ? $"{regnestykke}. Pas: en dobling hjælper spilføreren."
            : $"{regnestykke}. Pas: dobl kun, når I venter to ned.");
    }

    /// <summary>Kort i deres farve og tre i alle umeldte med 12+, eller 18+ uanset fordeling.</summary>
    private static Meldingsforslag Oplys(Meldekontekst k, Melding bud)
    {
        int hp = k.Hånd.Honnørpoint;
        bool passer = hp >= 18
            || (hp >= 12 && k.Længde(bud.Farve) <= 2 && Umeldte(k).All(f => k.Længde(f) >= 3)
                && Umeldte(k).Count(f => k.Længde(f) >= 4) >= 2);

        return passer && k.Forslag(Melding.Kontra,
                $"{hp} HP. Oplysningsdobling: makker melder en lang farve eller lader den stå som straf.") is { } kontra
            ? kontra
            : k.Pas($"{hp} HP. Pas: dobling er her oplysende og kræver kort {bud.Farve.Navn()} og støtte til de andre farver, eller 18+.");
    }

    /// <summary>Er en dobling af <paramref name="bud"/> på plads <paramref name="dobling"/> til oplysning?</summary>
    private static bool ErOplysende(Meldekontekst k, Melding bud, int dobling)
    {
        if (bud.Trin != 4 || bud.Farve != Farve.Hjerter)
        {
            return false;
        }

        var poster = k.Auktion.Poster.ToList();
        var dobler = dobling < poster.Count ? poster[dobling].Position : k.Mig;

        bool støttet = poster
            .Where(p => p.Melding.ErBud && !p.Position.SammeSide(dobler) && p.Melding.Farve == bud.Farve)
            .Select(p => p.Position)
            .Distinct()
            .Count() == 2;

        return støttet || poster.Take(dobling)
            .Where(p => p.Position != dobler && p.Position.SammeSide(dobler))
            .All(p => p.Melding.ErPas);
    }

    private static IEnumerable<Farve> Umeldte(Meldekontekst k) =>
        Farver.Kulører.Where(f => !k.Auktion.Poster.Any(p => p.Melding.ErBud && p.Melding.Farve == f));

    /// <summary>Modpartens udgang under slem, når de ikke har spærret sig dertil.</summary>
    private static Melding? Udgang(Meldekontekst k)
    {
        if (k.Auktion.SidsteBud is not { } top
            || top.Position.SammeSide(k.Mig)
            || top.Melding.Trin >= 6
            || top.Melding.Trin < top.Melding.Farve.Udgangstrin())
        {
            return null;
        }

        var åbning = k.Auktion.Poster.First(p => p.Melding.ErBud && p.Position.SammeSide(top.Position));
        return åbning.Melding.Trin <= 2 ? top.Melding : null;
    }

    /// <summary>Det makker har lovet, ellers resten når modparten har point til udgang.</summary>
    private static int MakkersPoint(Meldekontekst k) =>
        k.Makkers.Any(m => !m.ErPas)
            ? Fortsættelse.MakkersLøfte(k)
            : Math.Max(0, 40 - Udgangspoint - k.Hånd.Honnørpoint);

    private static int MakkersStik(int point) => point switch
    {
        < 6 => 0,
        <= 9 => 1,
        <= 12 => 2,
        <= 15 => 3,
        <= 18 => 4,
        _ => 5,
    };

    /// <summary>Esser og dækkede konger i sidefarverne, og de sikre stik i deres trumf.</summary>
    private static int EgneStik(Hånd hånd, Farve trumf) =>
        Trumfstik(hånd, trumf) + Farver.Kulører
            .Where(f => f != trumf)
            .Sum(f =>
            {
                var kort = hånd.IFarve(f).ToList();
                return kort.Count(x => x.Værdi == KortVærdi.Es || (x.Værdi == KortVærdi.Konge && kort.Count > 1));
            });

    /// <summary>Et trumfkort er sikkert, når der er småkort nok til de højere, vi mangler.</summary>
    private static int Trumfstik(Hånd hånd, Farve trumf)
    {
        var kort = hånd.IFarve(trumf).OrderByDescending(x => x.Værdi).ToList();

        return Enumerable.Range(0, kort.Count)
            .Count(i => kort.Count - i - 1 >= (int)KortVærdi.Es - (int)kort[i].Værdi - i);
    }
}
