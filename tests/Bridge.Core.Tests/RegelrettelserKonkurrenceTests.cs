namespace Bridge.Core.Tests;

/// <summary>
/// Rettelser i konkurrencemeldingerne og 4. hånd. Nord er altid giver, så "1C"
/// er Nords åbning, og den der melder, er den næste.
/// </summary>
public class RegelrettelserKonkurrenceTests
{
    private static string Melder(string hånd, string forløb) =>
        Hænder.Melder(hånd, forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToString();

    // ---- Indmelding uden utilsigtet spring -----------------------------------

    [Theory]
    // God farve der kan meldes på 1-trinnet: billigste trin.
    [InlineData("KQT982.A4.K43.32", "1C", "1♠")]
    // Svag sekskortfarve: ingen indmelding, og især ikke et spring til 2.
    [InlineData("J76432.AK.KQ4.32", "1C", "Pas")]
    [InlineData("32.J76432.AK.KQ4", "1D", "Pas")]
    // Uden spring på 2-trinnet kræves en god farve, også med seks kort.
    [InlineData("32.J76432.AK.KQ4", "1S", "Pas")]
    [InlineData("32.KQJ432.A32.K2", "1S", "2♥")]
    public void Indmelding_sker_på_billigste_trin_med_god_farve(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Simpel hævning på 3-trinnet -----------------------------------------

    [Theory]
    // 6-9 med præcis mindste støtte: billigste hævning, selv om den er på 3-trinnet.
    [InlineData("32.KQ32.Q432.432", "1H 2S", "3♥")]
    [InlineData("432.32.KQ432.Q32", "1D 2S", "3♦")]
    // Det spærrende spring er ét trin over den billigste hævning.
    [InlineData("32.J5432.5432.32", "1H 2S", "4♥")]
    [InlineData("32.32.J65432.432", "1D 2S", "4♦")]
    // Er den billigste hævning på 2-trinnet, springes der til 3.
    [InlineData("32.J5432.5432.32", "1H 1S", "3♥")]
    public void Hævning_efter_indmelding(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Stærk hånd over for makkers oplysningsdobling ------------------------

    [Theory]
    // 13+ uden femfarve i major og uden hold: cuebid.
    [InlineData("AK32.AQ32.K32.32", "1C X P", "2♣")]
    [InlineData("KQ32.432.AQ32.A2", "1H X P", "2♥")]
    // Under 13 meldes farven, og med femfarve i major meldes udgangen.
    [InlineData("Q432.432.5432.32", "1C X P", "1♠")]
    [InlineData("AKQ32.A32.432.32", "1C X P", "4♠")]
    // Med hold meldes utrumf.
    [InlineData("AK32.Q32.K32.KJ2", "1C X P", "3UT")]
    public void Svar_på_oplysningsdobling_med_udgangsstyrke(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Dobleren viser firkortsmajor, ellers hold, ellers længste farve.
    [InlineData("KJ32.AQ32.K432.2", "1C X P 2C P", "2♠")]
    [InlineData("K32.K32.Q432.KJ2", "1C X P 2C P", "2UT")]
    [InlineData("K32.K32.KQ5432.2", "1C X P 2C P", "2♦")]
    public void Dobleren_svarer_på_cuebid(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Udgangskravet: der passes ikke under udgang.
    [InlineData("AK32.AQ32.K32.32", "1C X P 2C P 2S P", "4♠")]
    [InlineData("AK32.AQ32.K32.32", "1C X P 2C P 2UT P", "3UT")]
    [InlineData("AK3.AQ3.K432.432", "1C X P 2C P 2D P", "5♦")]
    [InlineData("AK32.AQ32.K32.32", "1C X P 2C P 4S P", "Pas")]
    public void Cuebidderen_melder_udgang(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Strafdobling kun af 1UT ----------------------------------------------

    [Theory]
    [InlineData("1N", "X")]
    [InlineData("2N", "Pas")]
    [InlineData("1N P 3N", "Pas")]
    [InlineData("4N", "Pas")]
    [InlineData("6N", "Pas")]
    [InlineData("7N", "Pas")]
    public void Kun_modpartens_1UT_strafdobles_på_point(string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder("KQ32.KQ3.KQ2.K32", forløb));
    }

    // ---- Regel 15 ved svag to og spærring i 4. hånd ---------------------------

    [Theory]
    // Svag to i hjerter: 7 point og ingen spar.
    [InlineData(".KQ9872.K432.432", "Pas")]
    // Spærring i ruder: syvfarve, men kun 1 spar.
    [InlineData("2.432.KQJ9872.32", "Pas")]
    // Ottefarve i klør.
    [InlineData("2.32.32.KQJ98732", "Pas")]
    // Point plus spar når 15.
    [InlineData("KQJ972.K32.432.2", "2♠")]
    public void Fjerde_hånd_spærrer_kun_efter_regel_15(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "P P P"));
    }
}
