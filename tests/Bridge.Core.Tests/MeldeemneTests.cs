namespace Bridge.Core.Tests;

public class MeldeemneTests
{
    private static Auktion Med(Position giver, params string[] meldinger)
    {
        var auktion = new Auktion(giver);

        foreach (var melding in meldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return auktion;
    }

    private static readonly Hånd Syd = Hænder.Fra("K52.D943.E92.K73");

    private static Meldeemne? Emne(Auktion auktion) =>
        Meldeemner.Emne(auktion, Syd, Zone.Ingen, Meldesystem.Foreslå(auktion, Syd, Zone.Ingen).Melding);

    [Fact]
    public void Faserne_giver_emnerne()
    {
        Assert.Equal(Meldeemne.Åbning, Emne(Med(Position.Syd)));
        Assert.Equal(Meldeemne.SvarPåUt, Emne(Med(Position.Nord, "1NT", "P")));
        Assert.Equal(Meldeemne.SvarPåFarve, Emne(Med(Position.Nord, "1H", "P")));
        Assert.Equal(Meldeemne.Indmelding, Emne(Med(Position.Øst, "1C")));
        Assert.Equal(Meldeemne.Konkurrence, Emne(Med(Position.Nord, "1H", "2C")));
    }

    [Theory]
    [InlineData(Meldeemne.Åbning)]
    [InlineData(Meldeemne.SvarPåUt)]
    [InlineData(Meldeemne.SvarPåFarve)]
    [InlineData(Meldeemne.Indmelding)]
    [InlineData(Meldeemne.Konkurrence)]
    [InlineData(Meldeemne.Slem)]
    public void Der_findes_spil_til_hvert_emne(Meldeemne emne)
    {
        bool fundet = Enumerable.Range(1, 4000).Any(seed =>
        {
            var giver = (Position)(seed % 4);
            return Meldeemner.Passer(Kortgiver.Giv(seed, giver), Zone.Ingen, emne, Position.Syd);
        });

        Assert.True(fundet);
    }

    [Fact]
    public void Alle_passer_altid()
    {
        Assert.True(Meldeemner.Passer(Kortgiver.Giv(1, Position.Nord), Zone.Ingen, Meldeemne.Alle, Position.Syd));
    }
}
