namespace Bridge.Core.Tests;

/// <summary>
/// Kontra: straf efter at modparten er flygtet fra vores strafdobling af UT,
/// strafdobling af slem og teksterne når egen side har meldt slem.
/// </summary>
public class DoblingTests
{
    private static string Melder(string hånd, string forløb) =>
        Hænder.Melder(hånd, forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToString();

    // ---- Efter flugt fra strafdoblet UT: makker til doblingsmanden ----------

    [Theory]
    // Tre kort og 7+ point, eller fire kort uanset styrke.
    [InlineData("ED3.K92.E32.6432", "1S P 1N X 2S", "X")]
    [InlineData("5432.432.432.432", "1S P 1N X 2S", "X")]
    [InlineData("432.432.432.5432", "1N X 2C", "X")]
    [InlineData("K32.K32.5432.432", "1N X 2S", "Pas")]
    [InlineData("KD2.K432.432.432", "1N X 2S", "X")]
    // Ellers pas — også uden point, hvor UT tidligere udløste flugt.
    [InlineData("432.432.65432.32", "1N X 2C", "Pas")]
    [InlineData("32.65432.432.432", "1N X 2S", "Pas")]
    // Har jeg passet 1UT X, og de flygter bagefter.
    [InlineData("432.432.432.5432", "1N X P P 2C P P", "X")]
    public void Makker_til_doblingsmanden_dobler_flugten_til_straf(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Fact]
    public void Forklaringen_siger_at_kontra_af_flugten_er_straf()
    {
        Assert.StartsWith("Makker har strafdoblet 1UT; X af flugten er også straf.",
            Hænder.Forklaring("ED3.K92.E32.6432", "1S", "P", "1UT", "X", "2S"));
    }

    // ---- Doblingsmanden -----------------------------------------------------

    [Theory]
    [InlineData("EK2.E32.K32.D432", "1N X 2C P P", "X")]
    [InlineData("EK32.E32.K32.D43", "1N X 2S P P", "X")]
    [InlineData("EK2.E32.K32.D432", "1N X 2S P P", "Pas")]
    // Makkers kontra af flugten er straf og tages ikke ud.
    [InlineData("EK2.E32.KD432.32", "1N X 2C X P", "Pas")]
    [InlineData("EK32.E32.KD43.32", "1N X 2S X P", "Pas")]
    // Modparten flygter igen: fire kort dobles stadig til straf.
    [InlineData("EK2.E32.KD43.432", "1N X 2C X 2D", "X")]
    public void Doblingsmanden_efter_flugten(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Fact]
    public void Makker_lader_doblingsmandens_kontra_af_flugten_stå()
    {
        Assert.Equal("Pas", Melder("432.K432.D432.32", "1N X 2C P P X P"));
    }

    // ---- Strafdobling af slem -----------------------------------------------

    [Theory]
    [InlineData("B1087654.6.B7.EKB", "7UT", "X")]
    [InlineData("B1087654.6.B7.DKB", "7UT", "Pas")]
    [InlineData("E432.432.432.432", "7S", "X")]
    [InlineData("432.E432.E32.432", "7S", "Pas")]
    [InlineData("E32.E32.432.5432", "6UT", "X")]
    [InlineData("E32.432.432.5432", "6UT", "Pas")]
    [InlineData("E32.E32.432.5432", "6S", "X")]
    [InlineData("E432.432.432.432", "6S", "Pas")]
    [InlineData("432.E32.E32.5432", "6S", "Pas")]
    public void Slem_dobles_kun_på_sikre_stik(string hånd, string slem, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, $"P P {slem}"));
    }

    [Fact]
    public void Forklaringen_nævner_det_sikre_stik()
    {
        Assert.Equal("Es mod 7UT er et sikkert stik — kontrakten går ned. Dobling.",
            Hænder.Forklaring("B1087654.6.B7.EKB", "P", "P", "7UT"));
    }

    [Theory]
    // Seks eller flere kort i en farve tager aldrig makkers kontra af en slem ud.
    [InlineData("2.KDB9742.432.32", "6S X P")]
    [InlineData("KDB9742.2.432.32", "7UT X P")]
    [InlineData("2.32.EKDB942.432", "P P 6S X P")]
    // Heller ikke efter en redobling.
    [InlineData("2.KDB9742.432.32", "6S X XX")]
    public void Makkers_strafdobling_af_slem_lades_stå(string hånd, string forløb)
    {
        Assert.Equal("Pas", Melder(hånd, forløb));
        Assert.Equal("Makker har strafdoblet slemmen. Lad den stå.",
            Hænder.Forklaring(hånd, forløb.Split(' ')));
    }

    [Theory]
    [InlineData("6UT", "Lilleslem er meldt. Lad den stå.")]
    [InlineData("7UT", "Storeslem er meldt. Lad den stå.")]
    public void Egen_slem_lades_stå_med_rigtig_tekst(string slem, string tekst)
    {
        Assert.Equal(tekst, Hænder.Forklaring("KD32.K43.432.K32", "1C", "P", "1D", "P", "1H", "P", slem, "P"));
    }
}
