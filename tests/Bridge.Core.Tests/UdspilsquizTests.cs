namespace Bridge.Core.Tests;

public class UdspilsquizTests
{
    /// <summary>Spar er bedst for forsvaret (3 stik), alt andet giver 1. Ligegyldigt hvordan hænderne ligger.</summary>
    private sealed class SparErBedst : IDoubleDummy
    {
        public Task<IReadOnlyList<Kortstik>> LøsAsync(Spilforløb spil) =>
            Task.FromResult<IReadOnlyList<Kortstik>>(
                spil.LovligeKort().Select(k => new Kortstik(k, k.Farve == Farve.Spar ? 13 - spil.Kontrakt.Krævet + 1 : 1)).ToList());

        public Task<IReadOnlyList<int>> StikAsync(Kortgivning givning, IReadOnlyList<(Farve Trumf, Position Spilfører)> opgaver) =>
            throw new NotSupportedException();

        public Task<DdTabel> TabelAsync(Kortgivning givning) => throw new NotSupportedException();

        public Task<Par> ParAsync(DdTabel tabel, Position giver, Zone zone) => throw new NotSupportedException();
    }

    private static (Kortgivning Givning, Auktion Auktion) FørsteSpilMedSydUdspil()
    {
        for (int seed = 1; ; seed++)
        {
            var givning = Kortgiver.Giv(seed, (Position)(seed % 4));
            if (Udspilsquiz.Auktion(givning, Zone.Ingen) is { } auktion)
            {
                return (givning, auktion);
            }
        }
    }

    [Fact]
    public void Der_findes_spil_hvor_syd_spiller_ud()
    {
        var (givning, auktion) = FørsteSpilMedSydUdspil();

        Assert.Equal(Position.Syd, new Spilforløb(givning, auktion).ITur);
    }

    [Fact]
    public async Task Udspillet_vurderes_i_procent_over_fordelinger_der_passer_til_meldingerne()
    {
        var (givning, auktion) = FørsteSpilMedSydUdspil();
        var spil = new Spilforløb(givning, auktion);

        var vurdering = await Procentanalyse.VurderAsync(new SparErBedst(), spil, Zone.Ingen, new Random(3), fordelinger: 10);

        Assert.NotNull(vurdering);
        Assert.True(vurdering.Fordelinger > 0);
        Assert.Equal(spil.LovligeKort().Count, vurdering.Kort.Count);

        if (spil.Hånd(Position.Syd).Any(k => k.Farve == Farve.Spar))
        {
            Assert.Equal(Farve.Spar, vurdering.Bedste.Kort.Farve);
            Assert.Equal(1.0, vurdering.Bedste.Andel);
            Assert.True(Udspilsquiz.ErGodt(vurdering, vurdering.Bedste.Kort));
            Assert.False(Udspilsquiz.ErGodt(vurdering, vurdering.Kort.First(k => k.Kort.Farve != Farve.Spar).Kort));
        }
    }
}
