namespace Bridge.Core.Tests;

public class UdspilsforklaringTests
{
    // Øst: ♠DB10 ♥KDB10 ♦98 ♣EK54. Reglernes udspil mod 1♠ er ♣E (den længste sekvens med højest top).
    private static Kortgivning Givning() => new(
        new Dictionary<Position, Hånd>
        {
            [Position.Nord] = Hænder.Fra("EK52.E943.EK2.D3"),
            [Position.Øst] = Hænder.Fra("DB10.KDB10.98.EK54"),
            [Position.Syd] = Hænder.Fra("987.87.DB107.B1092"),
            [Position.Vest] = Hænder.Fra("643.652.6543.876"),
        },
        Position.Nord);

    private static Spilforløb Spil(params string[] meldinger)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in meldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return new Spilforløb(Givning(), auktion);
    }

    [Fact]
    public void Et_udspil_der_kun_er_bedre_med_åbne_kort_står_i_en_note()
    {
        var note = Udspilsforklaring.Note(
            Spil("1S", "P", "P", "P"),
            [new Kortstik(KlørEs, 5), new Kortstik(HjerterKonge, 6)]);

        Assert.StartsWith("Note: med åbne kort giver ♥K et stik mere end ♣E", note);
    }

    [Fact]
    public void Det_siges_hvorfor_reglernes_kort_er_bedre()
    {
        var tekst = Udspilsforklaring.Forklar(Spil("1S", "P", "P", "P"), HjerterKonge, Udspilsvalg.Bruger, serHånden: true);

        Assert.EndsWith("Reglen siger ♣E: en sekvens rejser stik uden risiko.", tekst);
    }

    private static readonly Kort KlørEs = new(Farve.Klør, KortVærdi.Es);
    private static readonly Kort HjerterKonge = new(Farve.Hjerter, KortVærdi.Konge);
    private static readonly Kort RuderNi = new(Farve.Ruder, KortVærdi.Ni);

    [Fact]
    public void Reglernes_udspil_forklares_ud_fra_hånden()
    {
        var tekst = Udspilsforklaring.Forklar(Spil("1S", "P", "P", "P"), KlørEs, Udspilsvalg.Bedste, serHånden: true);

        Assert.Equal("Øst spiller ♣E ud: top af sekvensen E-K. Efter reglerne.", tekst);
    }

    [Fact]
    public void Et_bedre_udspil_end_reglernes_nævner_reglernes_kort_når_hånden_er_synlig()
    {
        var tekst = Udspilsforklaring.Forklar(Spil("1S", "P", "P", "P"), HjerterKonge, Udspilsvalg.Bedste, serHånden: true);

        Assert.Contains("Reglen siger ♣E:", tekst);
    }

    [Fact]
    public void Uden_at_se_hånden_forklares_kun_hvad_kortet_normalt_viser()
    {
        var tekst = Udspilsforklaring.Forklar(Spil("1S", "P", "P", "P"), RuderNi, Udspilsvalg.Bedste, serHånden: false);

        Assert.StartsWith("Øst spiller ♦9 ud: et højt småkort viser ingen honnør", tekst);
        Assert.Contains("ser alle kort og afviger fra reglerne", tekst);
        Assert.DoesNotContain("♣", tekst);
    }

    [Fact]
    public void Udspil_i_makkers_meldte_farve_nævnes()
    {
        // Vest har meldt ruder; nord spiller 3♠, og øst spiller ud.
        var tekst = Udspilsforklaring.Forklar(Spil("1S", "P", "2S", "3D", "3S", "P", "P", "P"), RuderNi, Udspilsvalg.Bedste, serHånden: true);

        Assert.Equal("Øst spiller ♦9 ud i makkers meldte farve: højt fra to kort. Efter reglerne.", tekst);
    }

    [Fact]
    public void Brugerens_eget_udspil_sammenlignes_med_reglerne()
    {
        // Øst spiller 1♥, syd spiller ud: reglerne vælger ♦D (top af sekvensen D-B).
        var tekst = Udspilsforklaring.Forklar(Spil("P", "1H", "P", "P", "P"), new Kort(Farve.Klør, KortVærdi.To), Udspilsvalg.Bruger, serHånden: true);

        Assert.Equal("Du spiller ♣2 ud: lavest fra den længste farve (fire kort). Reglen siger ♦D: en sekvens rejser stik uden risiko.", tekst);
    }

    [Fact]
    public void Trumfudspil_og_lavest_fra_tre_kort()
    {
        // Syd spiller 1♦, vest spiller ud.
        var spil = Spil("P", "P", "1D", "P", "P", "P");

        Assert.StartsWith("Vest spiller ♦6 ud: trumfudspil",
            Udspilsforklaring.Forklar(spil, new Kort(Farve.Ruder, KortVærdi.Seks), Udspilsvalg.Bedste, serHånden: true));
        Assert.StartsWith("Vest spiller ♠3 ud: lavest fra tre kort.",
            Udspilsforklaring.Forklar(spil, new Kort(Farve.Spar, KortVærdi.Tre), Udspilsvalg.Bedste, serHånden: true));
    }

    [Fact]
    public void Forklaringen_kræver_stillingen_før_udspillet()
    {
        var spil = Spil("1S", "P", "P", "P");
        spil.Spil(KlørEs);

        Assert.Throws<ArgumentException>(() => Udspilsforklaring.Forklar(spil, KlørEs, Udspilsvalg.Bedste, serHånden: true));
    }
}
