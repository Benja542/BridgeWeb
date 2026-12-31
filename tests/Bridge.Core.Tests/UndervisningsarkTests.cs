namespace Bridge.Core.Tests;

/// <summary>Regler hentet fra undervisningsarkene i BillederUndervisning.</summary>
public class UndervisningsarkTests
{
    private static string Melder(string hånd, string forløb)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        var forslag = Meldesystem.Foreslå(auktion, Hænder.Fra(hånd)).Melding;
        return forslag.ErPas ? "Pas" : forslag.Type == Meldingstype.Kontra ? "X" : $"{forslag.Trin}{forslag.Farve.Symbol()}";
    }

    [Theory]
    // Spil 211215: fem spar går forud for tre hjertere.
    [InlineData("Q10952.K76.J32.32", "1H P", "1♠")]
    // Konkurrence efter trumflængde: ni trumfer til 3-trinnet.
    [InlineData("AKJ432.32.A32.32", "1S 2H 2S 3H", "3♠")]
    // Modparten har tilpasning på 2-trinnet: oplysende dobling.
    [InlineData("KQ32.32.KJ32.432", "1H P 2H P P", "X")]
    // Negativ dobling på 3-trinnet kræver 10+.
    [InlineData("KQ32.KQ32.32.432", "1D 3C", "X")]
    // Støtte til indmelding: fire trumf hæver et trin højere.
    [InlineData("K432.32.K432.432", "1D 1S P", "3♠")]
    // Overføring over for makkers 1UT-indmelding, og indmelderen melder farven.
    [InlineData("32.J5432.432.432", "1C 1NT P", "2♦")]
    [InlineData("AK3.K32.A432.K32", "1C 1NT P 2D P", "2♥")]
    // Efter støtte til indmeldingen spørges der om top eller bund, og der svares.
    [InlineData("AKJ32.A32.K32.32", "1C 1S P 2S P", "2UT")]
    [InlineData("Q54.J432.K432.32", "1C 1S P 2S P 2UT P", "3♠")]
    [InlineData("K54.K432.Q432.32", "1C 1S P 2S P 2UT P", "4♠")]
    // Spil 211215: tre hjertere er ikke fit over for fire. Checkback finder 5-3 i spar.
    [InlineData("D10952.K76.B72.86", "1H P 1S P 2UT P", "3♣")]
    [InlineData("E74.DB108.EK.KB43", "1H P 1S P 2UT P 3C P", "3♠")]
    [InlineData("D10952.K76.B72.86", "1H P 1S P 2UT P 3C P 3S P", "4♠")]
    // Kun 7 sikre trumf: 3UT med hold i de umeldte farver, ellers under udgang.
    [InlineData("K32.K432.AJ5.Q72", "1C 1D X P 1S P", "3UT")]
    [InlineData("32.K32.AJ52.KQ72", "1H 1S X 2S P P", "3♥")]
    public void Melding_efter_arkene(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }
}
