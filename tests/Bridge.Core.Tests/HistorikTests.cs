using Bridge.Core;

namespace Bridge.Core.Tests;

public class HistorikTests
{
    private static Spilpost Post(int seed, int tabtePoint = 0, int? tabteStik = 0) =>
        new(seed, new DateOnly(2026, 12, 29), "1UT af Syd", 90, 1, 2, tabteStik, tabtePoint, false);

    private static Kontraktudfald Udfald(int trin, double forventet, Position spilfører = Position.Syd) =>
        new(new Spilkontrakt(trin, Farve.UT, spilfører, Dobling.Ingen), 0.8, forventet);

    [Fact]
    public void DagensSpilErEnsSammeDagOgSkifterNæsteDag()
    {
        var dato = new DateOnly(2026, 12, 29);

        Assert.Equal(Dagensspil.Seed(dato), Dagensspil.Seed(dato));
        Assert.NotEqual(Dagensspil.Seed(dato), Dagensspil.Seed(dato.AddDays(1)));
        Assert.InRange(Dagensspil.Seed(dato), 1, 999_999);
    }

    [Fact]
    public void KunFørsteForsøgPåEtSpilTæller()
    {
        var spil = new List<Spilpost>();

        Assert.True(Spilhistorik.Tilføj(spil, Post(1, tabtePoint: 500)));
        Assert.False(Spilhistorik.Tilføj(spil, Post(1)));
        Assert.Equal(500, Assert.Single(spil).TabtePoint);
    }

    [Fact]
    public void DeÆldsteSpilFalderUd()
    {
        var spil = new List<Spilpost>();

        for (int i = 1; i <= Spilhistorik.Højst + 1; i++)
        {
            Spilhistorik.Tilføj(spil, Post(i));
        }

        Assert.Equal(Spilhistorik.Højst, spil.Count);
        Assert.Equal(2, spil[0].Seed);
    }

    [Fact]
    public void OversigtenRegnerAndeleOgSnit()
    {
        var oversigt = Spiloversigt.Af([Post(1, tabtePoint: 100, tabteStik: 2), Post(2, tabteStik: null)])!;

        Assert.Equal(0.5, oversigt.RigtigKontrakt);
        Assert.Equal(0.5, oversigt.RigtigeMeldinger);
        Assert.Equal(2, oversigt.TabteStik);
        Assert.Null(Spiloversigt.Af([]));
    }

    [Fact]
    public void EnMeldingDerKosterPointDømmesForkert()
    {
        var dom = Kontraktdom.Bedøm(Udfald(6, 1147), Udfald(1, 234), middel: 913, standardfejl: 60);

        Assert.False(dom.Rigtig);
        Assert.Equal(913, dom.TabtePoint);
    }

    [Fact]
    public void ForskelIndenForUsikkerhedenErRigtig() =>
        Assert.True(Kontraktdom.Bedøm(Udfald(3, 420), Udfald(1, 400), middel: 20, standardfejl: 30).Rigtig);
}
