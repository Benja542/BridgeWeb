namespace Bridge.Core.Tests;

public class ScoreTests
{
    private static Spilkontrakt Kontrakt(int trin, Farve farve, Dobling dobling = Dobling.Ingen) =>
        new(trin, farve, Position.Syd, dobling);

    [Theory]
    // Delkontrakt og udgang med farve og utrumf.
    [InlineData(1, Farve.Klør, Dobling.Ingen, 7, false, 70)]
    [InlineData(1, Farve.UT, Dobling.Ingen, 7, false, 90)]
    [InlineData(4, Farve.Hjerter, Dobling.Ingen, 10, false, 420)]
    [InlineData(4, Farve.Hjerter, Dobling.Ingen, 10, true, 620)]
    [InlineData(3, Farve.UT, Dobling.Ingen, 10, false, 430)]
    [InlineData(5, Farve.Klør, Dobling.Ingen, 11, false, 400)]
    // Overstik udoblet efter farve.
    [InlineData(2, Farve.Spar, Dobling.Ingen, 10, false, 170)]
    [InlineData(2, Farve.Ruder, Dobling.Ingen, 10, false, 130)]
    // Slem.
    [InlineData(6, Farve.Spar, Dobling.Ingen, 12, true, 1430)]
    [InlineData(6, Farve.Spar, Dobling.Ingen, 12, false, 980)]
    [InlineData(7, Farve.UT, Dobling.Ingen, 13, false, 1520)]
    [InlineData(7, Farve.UT, Dobling.Ingen, 13, true, 2220)]
    // Doblet og redoblet hjem: insult, udgang pga. dobling, overstik.
    [InlineData(2, Farve.Hjerter, Dobling.Kontret, 8, false, 470)]
    [InlineData(4, Farve.Spar, Dobling.Kontret, 11, false, 690)]
    [InlineData(4, Farve.Spar, Dobling.Kontret, 11, true, 990)]
    [InlineData(1, Farve.Klør, Dobling.Redoblet, 7, false, 230)]
    [InlineData(1, Farve.Spar, Dobling.Redoblet, 7, false, 520)]
    [InlineData(1, Farve.Spar, Dobling.Redoblet, 8, true, 1120)]
    // Bet.
    [InlineData(3, Farve.Spar, Dobling.Ingen, 7, false, -100)]
    [InlineData(3, Farve.Spar, Dobling.Ingen, 7, true, -200)]
    [InlineData(1, Farve.UT, Dobling.Kontret, 5, true, -500)]
    [InlineData(4, Farve.Spar, Dobling.Redoblet, 9, false, -200)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 6, false, -500)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 5, false, -800)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 8, false, -100)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 7, false, -300)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 4, false, -1100)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 8, true, -200)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 7, true, -500)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 6, true, -800)]
    [InlineData(3, Farve.UT, Dobling.Kontret, 5, true, -1100)]
    [InlineData(1, Farve.UT, Dobling.Ingen, 0, false, -350)]
    public void Duplikatscore(int trin, Farve farve, Dobling dobling, int stik, bool iZonen, int forventet)
    {
        Assert.Equal(forventet, Score.Beregn(Kontrakt(trin, farve, dobling), stik, iZonen));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(14)]
    public void Stik_uden_for_nul_til_tretten_afvises(int stik)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Score.Beregn(Kontrakt(1, Farve.UT), stik, false));
    }

    [Fact]
    public void Resultatet_skrives_med_pointene_til_den_rigtige_side()
    {
        var hjem = new Spilresultat(Kontrakt(4, Farve.Hjerter), 10, false);
        Assert.Equal("4♥ af syd: 10 stik – hjem, +420 til nord/syd", hjem.Tekst);

        var overstik = new Spilresultat(Kontrakt(3, Farve.UT), 11, false);
        Assert.Equal("3UT af syd: 11 stik – hjem med 2 overstik, +460 til nord/syd", overstik.Tekst);

        var sat = new Spilresultat(Kontrakt(4, Farve.Hjerter), 8, false);
        Assert.Equal("4♥ af syd: 8 stik – 2 ned, +100 til øst/vest", sat.Tekst);

        var vestSat = new Spilresultat(new Spilkontrakt(3, Farve.UT, Position.Vest, Dobling.Kontret), 8, false);
        Assert.Equal("3UT X af vest: 8 stik – 1 ned, +100 til nord/syd", vestSat.Tekst);

        var vestHjem = new Spilresultat(new Spilkontrakt(1, Farve.Spar, Position.Øst, Dobling.Ingen), 7, false);
        Assert.Equal("1♠ af øst: 7 stik – hjem, +80 til øst/vest", vestHjem.Tekst);
    }
}
