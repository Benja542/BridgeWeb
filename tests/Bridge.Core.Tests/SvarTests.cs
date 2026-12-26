namespace Bridge.Core.Tests;

public class SvarTests
{
    [Theory]
    // 6-9 med trekortsstøtte er en simpel hævning.
    [InlineData("K32.432.D432.B32", "2♠")]
    // 10-12 med ægte firkortsstøtte inviterer.
    [InlineData("K432.E32.D32.B32", "3♠")]
    // 13+ med ægte støtte er Stenbergs 2ut — udgangskrav.
    [InlineData("K432.E32.ED2.B32", "2UT")]
    // Femkortsstøtte og en skæv hånd med få point hæver spærrende til udgang.
    [InlineData("K5432.E322.32.32", "4♠")]
    public void Hævninger_efter_en_majoråbning_følger_støtte_og_styrke(string hånd, string forventet)
    {
        Assert.Equal(forventet, Hænder.Melder(hånd, "1S", "P").ToString());
    }

    [Fact]
    public void Med_kun_trekortsstøtte_og_udgangsstyrke_vises_en_ny_farve_først()
    {
        // 14 point, men kun tre spar: vis ruderfarven i stedet for at hæve.
        Assert.Equal("2♦", Hænder.Melder("K32.E32.ED32.B32", "1S", "P").ToString());
    }

    [Fact]
    public void Trekortsstøtte_i_hjerter_rækker_til_en_simpel_hævning()
    {
        Assert.Equal("2♥", Hænder.Melder("432.K32.D432.B32", "1H", "P").ToString());
    }

    [Fact]
    public void Fire_hjerter_er_også_fit_når_åbningen_var_en_hjerter()
    {
        Assert.Equal("2♥", Hænder.Melder("32.K432.D432.B32", "1H", "P").ToString());
    }

    [Fact]
    public void Ny_major_vises_på_ét_trin()
    {
        Assert.Equal("1♠", Hænder.Melder("K432.32.D432.B32", "1H", "P").ToString());
    }

    [Fact]
    public void Uden_noget_at_melde_bliver_det_et_utrumf()
    {
        // Fire hjerter, men de kan ikke meldes over 1♠ uden at gå på 2-trinnet.
        Assert.Equal("1UT", Hænder.Melder("32.K432.D432.B32", "1S", "P").ToString());
    }

    [Fact]
    public void For_få_point_giver_pas()
    {
        Assert.Equal("Pas", Hænder.Melder("432.432.D432.B32", "1S", "P").ToString());
    }

    [Theory]
    // Femkortsmajor overføres, uanset hvor svag hånden er.
    [InlineData("K5432.432.D32.32", "2♥")]
    // Firkortsmajor og 8+ spørger med Stayman.
    [InlineData("EK2.D432.B432.32", "2♣")]
    // Jævn med 10 og ingen major: meld udgangen.
    [InlineData("K32.D32.B432.E32", "3UT")]
    // Jævn med 8-9: inviter.
    [InlineData("K32.D32.E432.432", "2UT")]
    // For lidt til alt: lad 1UT stå.
    [InlineData("432.432.B432.432", "Pas")]
    public void Svar_på_et_utrumf(string hånd, string forventet)
    {
        Assert.Equal(forventet, Hænder.Melder(hånd, "1UT", "P").ToString());
    }

    [Fact]
    public void Overføring_går_til_den_længste_major()
    {
        // Fem spar og fem hjerter: overfør til spar, den højeste.
        Assert.Equal("2♥", Hænder.Melder("K5432.D5432.32.3", "1UT", "P").ToString());
    }

    [Fact]
    public void Kravåbningen_besvares_afventende_med_en_svag_hånd()
    {
        Assert.Equal("2♦", Hænder.Melder("432.432.D432.B32", "2C", "P").ToString());
    }

    [Fact]
    public void Svag_to_hæves_spærrende_med_støtte_og_få_point()
    {
        Assert.Equal("3♥", Hænder.Melder("432.K32.D432.432", "2H", "P").ToString());
    }
}
