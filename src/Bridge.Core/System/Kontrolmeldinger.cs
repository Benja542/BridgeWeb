namespace Bridge.Core;

/// <summary>
/// Kontrolmeldinger (cuebids) når majoren er aftalt på 3-trinnet og der er
/// slemmulighed: en ny farve viser es, konge, singleton eller renonce dér.
/// Den billigste kontrol meldes først. Har man ikke mere at vise, meldes 4 i
/// majoren; er alle sidefarver kontrolleret, spørges der efter esser.
/// </summary>
public static class Kontrolmeldinger
{
    private static bool HarKontrol(Hånd h, Farve farve) =>
        h.Længde(farve) <= 1 || h.IFarve(farve).Any(c => c.Værdi >= KortVærdi.Konge);

    public static Meldingsforslag? Vælg(Meldekontekst k, IReadOnlyList<Melding> v)
    {
        if (Aftaler.KontrolAftale(v) is not { } aftale)
        {
            return null;
        }

        var trumf = v[aftale].Farve;
        int cuer = Aftaler.Kontrolmeldinger(v).Count();
        int plads = v.Count - aftale - 1;

        // Kun forløbet: aftale, kontrolmeldinger og eventuelt 4 i majoren til sidst.
        bool afsluttet = plads == cuer + 1 && v[^1] == Melding.Bud(4, trumf);
        if (plads != cuer && !afsluttet)
        {
            return null;
        }

        var h = k.Hånd;
        var sider = Farver.Kulører.Where(f => f != trumf).ToList();
        var vist = Aftaler.Kontrolmeldinger(v).Select(i => v[i].Farve).ToHashSet();
        var åbne = sider.Where(f => !vist.Contains(f) && !HarKontrol(h, f)).ToList();
        int tærskel = aftale == 1 ? Grænser.KontrolLimit : v[1].Farve == Farve.UT ? Grænser.KontrolStenberg : Grænser.KontrolSpring;

        // Jeg tog initiativet, hvis den første kontrolmelding var min (lige antal pladser siden).
        bool initiativ = plads % 2 == 0;
        bool stærk = h.SamledePoint >= tærskel;

        if (plads == 0 && !stærk)
        {
            return null;
        }

        if (afsluttet)
        {
            return initiativ && åbne.Count == 0 && h.SamledePoint >= tærskel + 2
                ? Esser(k, trumf)
                : k.Pas("Ingen slem. Udgangen bliver stående.");
        }

        if (åbne.Count == 0 && (initiativ || stærk))
        {
            return Esser(k, trumf);
        }

        var næste = sider
            .Where(f => !vist.Contains(f) && HarKontrol(h, f))
            .Select(f => k.BilligsteBud(f))
            .OfType<Melding>()
            .Where(b => b < Melding.Bud(4, trumf))
            .OrderBy(b => b.Rang)
            .Cast<Melding?>()
            .FirstOrDefault();

        if (næste is { } cue)
        {
            return k.Forslag(cue,
                $"Kontrolmelding: kontrol i {cue.Farve.Navn()} med {trumf.Navn()} som trumf og slemmulighed.");
        }

        return k.Forslag(4, trumf, "Intet mere at vise. Stands i udgangen.");
    }

    private static Meldingsforslag? Esser(Meldekontekst k, Farve trumf) =>
        Slem.KanStandsePåFem(k.Hånd, trumf)
            ? k.Forslag(Slem.Esspørgsmål, $"Alle sidefarver er kontrolleret. Spørg efter esser med {trumf.Navn()} som trumf.")
            : k.Forslag(4, trumf, "Et svar på 4UT kunne skyde forbi 5 i trumf. Stands i udgangen.")
                ?? k.Pas("Udgangen står.");
}
