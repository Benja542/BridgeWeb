namespace Bridge.Core.Tests;

public class KonventionTests
{
    [Theory]
    // Splinter og åbnerens vurdering.
    [InlineData("KB54.EK32.3.D432", "1S P", "4♦")]
    [InlineData("ED876.K32.432.E2", "1S P 4D P", "4♠")]
    // Udgangsforsøg efter 1M–2M og svaret på det.
    [InlineData("EKB43.K32.EB4.32", "1S P 2S P", "3♥")]
    [InlineData("D52.ED4.K652.543", "1S P 2S P 3C P", "4♠")]
    [InlineData("D52.432.J652.543", "1S P 2S P 3C P", "3♠")]
    // Fjerde farve: svareren spørger, åbneren svarer.
    [InlineData("EKB43.EK2.432.32", "1D P 1S P 2C P", "2♥")]
    // Checkback efter 1UT- og 2UT-genmeldingen.
    [InlineData("EKB43.K32.432.32", "1D P 1S P 1UT P", "2♣")]
    [InlineData("KB432.K32.432.32", "1D P 1S P 2UT P", "3♣")]
    // Udgang over for makkers genmelding.
    [InlineData("KB43.EK2.K432.32", "1H P 1S P 2C P", "4♥")]
    // Tofarvemeldinger.
    [InlineData("KB1043.KB1043.32.2", "1D", "2♦")]
    [InlineData("32.2.KB1043.KB1043", "1H", "2UT")]
    // Svar på makkers indmelding.
    [InlineData("D32.KD4.432.E432", "1D 1S P", "2♦")]
    [InlineData("DB54.32.K432.432", "1D 1S P", "2♠")]
    // Et cuebid fra makker passes ikke.
    [InlineData("32.K432.EB432.32", "1S 2C P 2S P", "3♣")]
    // Over for 2UT er 3UT et stop.
    [InlineData("EKD.EK32.KD32.32", "2UT P 3UT P", "Pas")]
    // Efter Stayman over 2UT passes der ikke på 3♦.
    [InlineData("K432.432.D32.432", "2UT P 3C P 3D P", "3UT")]
    public void Aftalte_meldinger(string hånd, string auktion, string ventet)
    {
        var melding = Hænder.Melder(hånd, auktion.Split(' '));

        Assert.Equal(ventet, melding.ToString());
    }
}
