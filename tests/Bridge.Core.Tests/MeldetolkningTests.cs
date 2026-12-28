namespace Bridge.Core.Tests;

public class MeldetolkningTests
{
    private static readonly Hånd Syd = Hænder.Fra("987.87.DB107.B1092");

    private static Auktion Med(Position giver, params string[] meldinger)
    {
        var auktion = new Auktion(giver);

        foreach (var melding in meldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return auktion;
    }

    private static Håndbillede Tolk(Auktion auktion, Position position, IEnumerable<Kort>? start = null)
    {
        var tolker = new Meldetolker(auktion, auktion.Antal, position, Syd.Kort, Zone.Ingen, start, new Random(7));
        tolker.Kør(4000);
        return tolker.Billede!;
    }

    [Fact]
    public void En_UT_åbning_viser_det_aftalte_interval_og_jævn_fordeling()
    {
        var billede = Tolk(Med(Position.Nord, "1NT"), Position.Nord);

        Assert.True(billede.Hænder >= 100);
        Assert.True(Grænser.EtUt.Rummer(billede.PointMin));
        Assert.True(Grænser.EtUt.Rummer(billede.PointMax));
        Assert.True(billede.Jævn);
        Assert.StartsWith($"{billede.PointMin}–{billede.PointMax} point, jævn fordeling", billede.Tekst);
    }

    [Fact]
    public void En_spaar_aabning_viser_fem_spar()
    {
        var billede = Tolk(Med(Position.Nord, "1S"), Position.Nord);

        Assert.True(billede.Længder[Farve.Spar].Min >= 5);
        Assert.Contains("+ ♠", billede.Tekst);
    }

    [Fact]
    public void Pas_som_giver_viser_for_lidt_til_at_aabne()
    {
        var billede = Tolk(Med(Position.Nord, "P"), Position.Nord);

        Assert.True(billede.PointMax <= 12);
    }

    [Fact]
    public void Tolkningen_ser_ikke_paa_den_rigtige_haand_kun_paa_meldingerne()
    {
        // Samme meldinger, to forskellige starthænder: samme billede inden for få point.
        var auktion = Med(Position.Nord, "1NT");
        var svag = Hænder.Fra("EK52.E943.EK2.D3").Kort;  // 19 point; passer ikke, tolkeren finder selv en gyldig hånd
        var a = Tolk(auktion, Position.Nord, svag);
        var b = Tolk(auktion, Position.Nord);

        Assert.Equal(a.Jævn, b.Jævn);
        Assert.True(Grænser.EtUt.Rummer(a.PointMin) && Grænser.EtUt.Rummer(a.PointMax));
    }

    [Fact]
    public void Teksten_naevner_kun_det_meldingerne_har_vist()
    {
        var længder = new Dictionary<Farve, (int, int)>
        {
            [Farve.Spar] = (0, 4),
            [Farve.Hjerter] = (3, 5),
            [Farve.Ruder] = (0, 6),
            [Farve.Klør] = (0, 2),
        };

        Assert.Equal("6–9 point, 3+ ♥, højst 2 ♣", new Håndbillede(50, 6, 9, længder, Jævn: false).Tekst);
    }
}
