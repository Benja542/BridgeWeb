namespace Bridge.Core.Tests;

public class HåndTests
{
    [Fact]
    public void Honnørpoint_tælles_fire_tre_to_en()
    {
        // Fire esser, fire konger, fire damer og en knægt = 16+12+8+1
        var hånd = Hænder.Fra("EKD.EKD.EKD.EKDB");
        Assert.Equal(37, hånd.Honnørpoint);
    }

    [Fact]
    public void En_hånd_uden_billeder_har_nul_point()
    {
        Assert.Equal(0, Hænder.Fra("98765.432.432.32").Honnørpoint);
    }

    [Theory]
    [InlineData("E432.K32.D32.B32", true)]   // 4-3-3-3
    [InlineData("E432.K432.D32.B2", true)]   // 4-4-3-2
    [InlineData("E4322.K32.D32.B2", true)]   // 5-3-3-2
    [InlineData("E43222.K32.D3.B2", false)]  // 6-3-2-2 har to dobbelttoner
    [InlineData("E4322.K322.D32.2", false)]  // 5-4-3-1 har en singleton
    public void Jævn_fordeling_kræver_højst_én_dobbeltton_og_ingen_kort_farve(string tekst, bool forventet)
    {
        Assert.Equal(forventet, Hænder.Fra(tekst).ErJævn);
    }

    [Fact]
    public void Fordelingspoint_tæller_kortheder()
    {
        // 5-4-3-1: en singleton giver to point.
        Assert.Equal(2, Hænder.Fra("E4322.K322.D32.2").Fordelingspoint);

        // 6-4-3-0: en renonce giver tre.
        Assert.Equal(3, Hænder.Fra("E43222.K322.D32.").Fordelingspoint);
    }

    [Fact]
    public void Længste_farve_findes()
    {
        Assert.Equal(Farve.Spar, Hænder.Fra("E4322.K32.D32.B2").LængsteFarve);
    }

    [Theory]
    [InlineData("E32.432.432.4322", true)]   // esset er hold
    [InlineData("K32.432.432.4322", true)]   // konge tredje er hold
    [InlineData("D32.432.432.4322", true)]   // dame tredje er hold
    [InlineData("D2.4322.4322.432", false)]  // dame anden er ikke hold
    [InlineData("4322.432.432.432", true)]   // fire små er hold
    [InlineData("432.4322.432.432", false)]  // tre små er ikke
    public void Hold_kræver_es_konge_dame_eller_fire_små(string tekst, bool forventet)
    {
        Assert.Equal(forventet, Hænder.Fra(tekst).HarHold(Farve.Spar));
    }

    [Fact]
    public void Fordelingen_skrives_med_længste_først()
    {
        Assert.Equal("5-4-3-1", Hænder.Fra("E4322.K322.D32.2").Fordeling);
    }
}
