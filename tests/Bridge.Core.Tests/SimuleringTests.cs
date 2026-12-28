namespace Bridge.Core.Tests;

public class SimuleringTests
{
    private static Spilforløb Start(int frø)
    {
        for (; ; frø++)
        {
            var givning = Kortgiver.Giv(new Random(frø));
            var auktion = Meldemaskine.Meld(givning).Auktion;
            if (Spilkontrakt.Fra(auktion) is not null)
            {
                return new Spilforløb(givning, auktion);
            }
        }
    }

    [Fact]
    public void Fordelinger_bevarer_det_kendte_og_overholder_renoncer()
    {
        var tilfældig = new Random(1);

        for (int frø = 0; frø < 20; frø++)
        {
            var spil = Start(frø * 100);
            var renoncer = new HashSet<(Position, Farve)>();

            while (!spil.ErFærdigt)
            {
                var seer = SkjulteHænder.Seer(spil);
                var skjulte = SkjulteHænder.Skjulte(spil);

                foreach (var fordeling in SkjulteHænder.Træk(spil, Zone.Ingen, tilfældig, 2, 4))
                {
                    Assert.Equal(spil.Hånd(seer), fordeling.Hånd(seer));
                    Assert.Equal(
                        skjulte.SelectMany(spil.Hånd).Order(),
                        skjulte.SelectMany(fordeling.Hånd).Order());

                    foreach (var p in skjulte)
                    {
                        Assert.Equal(spil.Hånd(p).Count, fordeling.Hånd(p).Count);
                        Assert.DoesNotContain(fordeling.Hånd(p), k => renoncer.Contains((p, k.Farve)));
                    }
                }

                var kort = Kortspiller.Vælg(spil);
                if (spil.Udspilsfarve is { } farve && kort.Farve != farve)
                {
                    renoncer.Add((spil.ITur, farve));
                }

                spil.Spil(kort);
            }
        }
    }

    [Fact]
    public void Kortet_vælges_altid_blandt_de_lovlige()
    {
        var spil = Start(7);

        while (!spil.ErFærdigt)
        {
            var kort = Kortspiller.VælgBlandt(spil, spil.LovligeKort());

            Assert.Contains(kort, spil.LovligeKort());
            spil.Spil(kort);
        }
    }
}
