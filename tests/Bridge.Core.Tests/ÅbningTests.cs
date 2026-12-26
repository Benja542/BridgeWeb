namespace Bridge.Core.Tests;

public class ÅbningTests
{
    [Theory]
    // 15-17 og jævn er 1UT — også med en firkortsmajor.
    [InlineData("EK32.KD3.D32.B32", "1UT")]
    // 20-21 og jævn er 2UT.
    [InlineData("EK32.EK3.ED3.B32", "2UT")]
    // 22 og opefter er kravåbningen.
    [InlineData("EKD2.EKD.EKD.B32", "2♣")]
    public void Jævne_hænder_åbnes_i_utrumf(string hånd, string forventet)
    {
        Assert.Equal(forventet, Hænder.Melder(hånd).ToString());
    }

    [Theory]
    // Femfarve spar går forud for alt andet.
    [InlineData("EK432.K32.D32.32", "1♠")]
    // Fem-fem: spar først.
    [InlineData("EK432.KD432.3.32", "1♠")]
    // Kun firfarve spar rækker ikke til 1♠ — men hjerter er firfarve.
    [InlineData("EK32.KD32.D432.3", "1♥")]
    // Hverken femfarve spar eller firfarve hjerter: længste minor.
    [InlineData("EK32.K32.DB43.32", "1♦")]
    // Jævn med 12 point er for svag til 1UT, så farven meldes.
    [InlineData("E32.KD32.D32.B32", "1♥")]
    public void Åbninger_på_ét_trin_følger_femfarve_spar_og_firfarve_hjerter(string hånd, string forventet)
    {
        Assert.Equal(forventet, Hænder.Melder(hånd).ToString());
    }

    [Fact]
    public void Reglen_om_20_åbner_med_ti_point_og_fem_fem()
    {
        // 10 point plus fem spar og fem hjerter giver 20.
        Assert.Equal("1♠", Hænder.Melder("EB432.KD432.3.32").ToString());
    }

    [Theory]
    // Sekskortfarve og 5-10 point er en svag to.
    [InlineData("432.EKB432.32.32", "2♥")]
    // Syvfarve spærrer på 3-trinnet.
    [InlineData("32.432.EKB4322.3", "3♦")]
    public void Svage_hænder_med_lange_farver_spærrer(string hånd, string forventet)
    {
        Assert.Equal(forventet, Hænder.Melder(hånd).ToString());
    }

    [Fact]
    public void Svag_to_findes_ikke_i_klør_fordi_to_klør_er_kravåbningen()
    {
        // Sekskortfarve i klør og otte point: der er ingen svag to at melde.
        Assert.Equal("Pas", Hænder.Melder("432.432.3.EKB432").ToString());
    }

    [Fact]
    public void For_få_point_giver_pas()
    {
        Assert.Equal("Pas", Hænder.Melder("K32.D32.B32.4322").ToString());
    }

    [Fact]
    public void Forklaringen_nævner_hvorfor()
    {
        var forklaring = Hænder.Forklaring("EK32.KD3.D32.B32");
        Assert.Contains("15-17", forklaring);
    }
}
