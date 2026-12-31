namespace Bridge.Core.Tests;

public class StrafdoblingTests
{
    private static Meldingsforslag Forslag(string hånd, params string[] meldinger)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in meldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return Meldesystem.Foreslå(auktion, Hænder.Fra(hånd));
    }

    [Fact]
    public void Med_få_point_passes_med_regnestykket()
    {
        var forslag = Forslag("K3.E9532.98.9752", "P", "1H", "P", "2H", "P", "4H", "P", "P");

        Assert.Equal(Melding.Pas, forslag.Melding);
        Assert.Contains("oplysende", forslag.Forklaring);
    }

    [Fact]
    public void Atten_point_oplysningsdobler()
    {
        var forslag = Forslag("E32.KDB10.EK2.K32", "1H", "P", "2H", "P", "4H");

        Assert.Equal(Melding.Kontra, forslag.Melding);
    }

    [Fact]
    public void Uden_lang_farve_står_den_oplysende_dobling_som_straf()
    {
        var forslag = Forslag("432.432.5432.432", "1H", "P", "2H", "P", "4H", "X", "P");

        Assert.Equal(Melding.Pas, forslag.Melding);
        Assert.Contains("lad den stå som straf", forslag.Forklaring);
    }

    [Fact]
    public void Lang_farve_tager_den_oplysende_dobling_ud()
    {
        var forslag = Forslag("KD10952.43.543.32", "1H", "P", "2H", "P", "4H", "X", "P");

        Assert.Equal(Meldinger.Fra("4S"), forslag.Melding);
    }
}
