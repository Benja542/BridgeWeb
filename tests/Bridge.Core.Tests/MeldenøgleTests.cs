namespace Bridge.Core.Tests;

/// <summary>
/// De aftaler fra meldenøglen der ligger ud over den almindelige melding:
/// Stenberg, overføringer, oplysningsdobling, spærresvar og esspørgsmål.
/// </summary>
public class MeldenøgleTests
{
    // ---- Stenbergs 2ut --------------------------------------------------

    [Fact]
    public void Stenberg_meldes_med_udgangskrav_og_ægte_støtte()
    {
        Assert.Equal("2UT", Hænder.Melder("K432.E32.ED2.B32", "1S", "P").ToString());
    }

    [Theory]
    // Singleton vises på 3-trinnet — kortfarven er vigtigere end styrken.
    [InlineData("EKD32.K432.2.D32", "3♦")]
    // Renonce vises på 4-trinnet, når det ikke løfter os over udgangen.
    [InlineData("EKD32.K432..D432", "4♦")]
    // Uden kortfarve viser 3 i majoren en åbning i den gode ende.
    [InlineData("EKD32.KD2.D32.K3", "3♠")]
    // Uden kortfarve og med et minimum meldes udgangen direkte.
    [InlineData("EKD32.432.D32.K3", "4♠")]
    public void Åbner_svarer_på_Stenberg(string hånd, string forventet)
    {
        Assert.Equal(forventet, Hænder.Melder(hånd, "1S", "P", "2UT", "P").ToString());
    }

    // ---- Svar på 1ut ----------------------------------------------------

    [Fact]
    public void To_spar_efter_et_utrumf_viser_fem_fem_i_minorfarverne()
    {
        Assert.Equal("2♠", Hænder.Melder("32.3.D5432.K5432", "1UT", "P").ToString());
    }

    [Fact]
    public void Åbner_vælger_sin_bedste_minor_efter_to_spar()
    {
        Assert.Equal("3♦", Hænder.Melder("EK32.KD3.E432.B2", "1UT", "P", "2S", "P").ToString());
    }

    [Fact]
    public void Atten_point_over_for_femten_sytten_er_lilleslem()
    {
        Assert.Equal("6UT", Hænder.Melder("EK2.EK2.EK32.432", "1UT", "P").ToString());
    }

    // ---- Svar på oplysningsdobling --------------------------------------

    [Theory]
    // 0-8: meld billigste farve, doblingen beder om en.
    [InlineData("K432.432.432.432", "1♠")]
    // 9-11 med firfarve: et spring.
    [InlineData("KD32.E32.432.432", "2♠")]
    // 6-9 med hold i deres farve: 1ut.
    [InlineData("432.432.KD32.B32", "1UT")]
    // 10-12 med godt hold: 2ut.
    [InlineData("432.D32.EKB2.D32", "2UT")]
    public void Makkers_oplysningsdobling_besvares(string hånd, string forventet)
    {
        // Vest åbner 1♦, nord dobler, øst passer — syd skal svare.
        Assert.Equal(forventet, Hænder.Melder(hånd, "P", "1D", "X", "P").ToString());
    }

    // ---- Svar på spærreåbninger -----------------------------------------

    [Fact]
    public void Spærreåbning_hæves_spærrende_med_fire_korts_støtte()
    {
        Assert.Equal("4♥", Hænder.Melder("432.K432.D432.32", "2H", "P").ToString());
    }

    [Fact]
    public void Spærreåbning_hæves_til_udgang_med_femten_point_og_støtte()
    {
        Assert.Equal("4♥", Hænder.Melder("EK2.K32.ED32.B32", "2H", "P").ToString());
    }

    [Fact]
    public void Med_slemstyrke_og_støtte_spørges_der_efter_esser()
    {
        Assert.Equal("4UT", Hænder.Melder("EK2.EK2.EKD2.EK2", "2H", "P").ToString());
    }

    // ---- Esspørgsmål 1430 -----------------------------------------------

    [Theory]
    // Ét nøglekort: et es.
    [InlineData("EDB32.432.432.32", "5♣")]
    // Nul nøglekort.
    [InlineData("DB932.432.432.32", "5♦")]
    // To nøglekort uden trumfdamen: es og trumfkonge.
    [InlineData("KB932.E32.432.32", "5♥")]
    // To nøglekort med trumfdamen.
    [InlineData("KD932.E32.432.32", "5♠")]
    public void Esspørgsmålet_besvares_efter_1430(string hånd, string forventet)
    {
        // Nord åbner 1♠, syd melder Stenberg, nord viser styrke, syd spørger.
        Assert.Equal(forventet, Hænder.Melder(hånd, "1S", "P", "2UT", "P", "3S", "P", "4UT", "P").ToString());
    }

    // ---- Indmeldinger ---------------------------------------------------

    [Fact]
    public void Atten_point_dobler_uanset_fordelingen()
    {
        // Femfarve spar, men for stærk til bare at melde 1♠ ind.
        Assert.Equal("X", Hænder.Melder("EKD32.EK2.EK2.32", "1C").ToString());
    }

    [Fact]
    public void En_dårlig_femfarve_er_ikke_nok_til_en_indmelding()
    {
        // Ti point og fem spar, men uden honnører i farven.
        Assert.Equal("Pas", Hænder.Melder("98432.EK2.D32.32", "1C").ToString());
    }

    [Fact]
    public void Oplysningsdoblingen_går_forud_for_indmeldingen_når_fordelingen_passer()
    {
        // Femfarve spar, to klør, mindst tre i alle umeldte farver og to firfarver.
        // Meldenøglens rækkefølge sætter doblingen først.
        Assert.Equal("X", Hænder.Melder("EKB32.K432.D32.3", "1C").ToString());
    }

    [Fact]
    public void Uden_to_firfarver_meldes_farven_ind()
    {
        Assert.Equal("1♠", Hænder.Melder("EKB32.K32.D32.32", "1C").ToString());
    }

    [Fact]
    public void En_god_femfarve_meldes_ind_på_et_trin_når_der_ikke_kan_dobles()
    {
        // Tre klør, så fordelingen passer ikke til en oplysningsdobling.
        Assert.Equal("1♠", Hænder.Melder("EKB32.K32.32.432", "1C").ToString());
    }
}
