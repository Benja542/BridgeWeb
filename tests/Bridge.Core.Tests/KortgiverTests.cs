namespace Bridge.Core.Tests;

public class KortgiverTests
{
    [Fact]
    public void Samme_seed_giver_samme_spil()
    {
        var a = Kortgiver.Giv(12345, Position.Øst);
        var b = Kortgiver.Giv(12345, Position.Øst);

        Assert.Equal(Position.Øst, a.Giver);

        foreach (var position in Positioner.Alle)
        {
            Assert.Equal(a[position].ToString(), b[position].ToString());
        }
    }

    [Fact]
    public void Forskellige_seeds_giver_forskellige_spil()
    {
        var a = Kortgiver.Giv(1, Position.Nord);
        var b = Kortgiver.Giv(2, Position.Nord);

        Assert.Contains(Positioner.Alle, p => a[p].ToString() != b[p].ToString());
    }

    [Fact]
    public void Seedet_spil_deler_alle_52_kort_ud_én_gang()
    {
        var givning = Kortgiver.Giv(777, Position.Syd);
        var alle = Positioner.Alle.SelectMany(p => givning[p].Kort).Distinct().ToList();

        Assert.Equal(52, alle.Count);
    }
}
