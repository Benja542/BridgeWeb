namespace Bridge.Core.Tests;

public class AnalyseTests
{
    /// <summary>Det højeste lovlige kort giver 3 stik, alle andre 2.</summary>
    private sealed class HøjtErBedst : IDoubleDummy
    {
        public int Kald { get; private set; }

        public Task<IReadOnlyList<Kortstik>> LøsAsync(Spilforløb spil)
        {
            Kald++;
            var lovlige = spil.LovligeKort();
            var højeste = lovlige.MaxBy(k => (k.Værdi, k.Farve));
            return Task.FromResult<IReadOnlyList<Kortstik>>(
                lovlige.Select(k => new Kortstik(k, k == højeste ? 3 : 2)).ToList());
        }

        public Task<IReadOnlyList<int>> StikAsync(
            Kortgivning givning, IReadOnlyList<(Farve Trumf, Position Spilfører)> opgaver) =>
            throw new NotSupportedException();

        public Task<DdTabel> TabelAsync(Kortgivning givning) => throw new NotSupportedException();

        public Task<Par> ParAsync(DdTabel tabel, Position giver, Zone zone) => throw new NotSupportedException();
    }

    private static Auktion Auktion(params Melding[] meldinger)
    {
        var auktion = new Auktion(Position.Syd);

        foreach (var melding in meldinger)
        {
            auktion.Meld(melding);
        }

        return auktion;
    }

    [Fact]
    public async Task Spilanalysen_noterer_hvert_tab_og_springer_tvungne_kort_over()
    {
        var givning = Kortgiver.Giv(1, Position.Syd);
        var auktion = Auktion(Melding.Bud(1, Farve.UT), Melding.Pas, Melding.Pas, Melding.Pas);
        var spil = new Spilforløb(givning, auktion);
        var spillede = new List<Kort>();
        int valg = 0, tab = 0;

        while (!spil.ErFærdigt)
        {
            var lovlige = spil.LovligeKort();
            var lavest = lovlige.MinBy(k => (k.Værdi, k.Farve));
            if (spillede.Count == 0 || lovlige.Count > 1) valg++;
            if (lovlige.Count > 1) tab++;
            spillede.Add(lavest);
            spil.Spil(lavest);
        }

        var dd = new HøjtErBedst();
        var analyse = await Spilanalyse.LavAsync(dd, givning, auktion, spillede);

        Assert.Equal(valg, dd.Kald);
        Assert.Equal(tab, analyse.Fejl.Count);
        Assert.Equal(10, analyse.DdStik);
        Assert.Equal(spil.StikSpilfører, analyse.Stik);
        Assert.All(analyse.Fejl, f => Assert.Equal(1, f.Tab));
    }

    [Fact]
    public void Masker_og_trumfkoder_følger_DDS()
    {
        var givning = Kortgiver.Giv(7, Position.Syd);
        var masker = DdKodning.Masker(p => givning[p].Kort);

        Assert.Equal(16, masker.Length);
        Assert.Equal(52, masker.Sum(m => System.Numerics.BitOperations.PopCount((uint)m)));
        Assert.Equal(0, DdKodning.Trumf(Farve.Spar));
        Assert.Equal(3, DdKodning.Trumf(Farve.Klør));
        Assert.Equal(4, DdKodning.Trumf(Farve.UT));
        Assert.Equal(Farve.Hjerter, DdKodning.Kulør(1));
    }

    [Fact]
    public void Forventet_score_regnes_fra_nord_syd()
    {
        var syd = new Spilkontrakt(4, Farve.Spar, Position.Syd, Dobling.Ingen);
        var øst = syd with { Spilfører = Position.Øst };

        var udfald = Kontraktvurdering.Vurder(syd, [10, 9], Zone.Ingen);

        Assert.Equal(0.5, udfald.Hjemme);
        Assert.Equal((420 - 50) / 2.0, udfald.Forventet);
        Assert.Equal(-udfald.Forventet, Kontraktvurdering.Vurder(øst, [10, 9], Zone.Ingen).Forventet);
    }

    [Fact]
    public void Bedste_trin_vælges_og_kan_begrænses_til_overmeldinger()
    {
        (Farve, Position)[] opgaver = [(Farve.Hjerter, Position.Syd), (Farve.Spar, Position.Syd)];
        IReadOnlyList<int>[] stik = [[10, 10], [8, 8]];

        var bedste = Kontraktvurdering.BedstePrFarve(opgaver, stik, Zone.Ingen);

        Assert.Equal(new Spilkontrakt(4, Farve.Hjerter, Position.Syd, Dobling.Ingen), bedste[0].Kontrakt);
        Assert.Equal(110, bedste[1].Forventet);

        var over = new Spilkontrakt(4, Farve.Hjerter, Position.Øst, Dobling.Ingen);
        var højere = Kontraktvurdering.BedstePrFarve(opgaver, stik, Zone.Ingen, over);

        Assert.All(højere, u => Assert.True(u.Kontrakt.Trin * 5 + (int)u.Kontrakt.Farve > 4 * 5 + (int)Farve.Hjerter));
    }

    [Fact]
    public void Forskellen_mellem_en_kontrakt_og_sig_selv_er_nul()
    {
        var kontrakt = new Spilkontrakt(3, Farve.UT, Position.Nord, Dobling.Ingen);
        var forskel = Kontraktvurdering.Forskel(kontrakt, [9, 8], kontrakt, [9, 8], Zone.Alle);

        Assert.Equal(0, forskel.Middel);
        Assert.Equal(0, forskel.Standardfejl);
    }

    [Fact]
    public void Spilfører_er_den_der_først_meldte_farven_ellers_syd()
    {
        var auktion = Auktion(Melding.Pas, Melding.Pas, Melding.Bud(1, Farve.Spar), Melding.Pas);

        Assert.Equal(Position.Nord, Kontraktvurdering.NaturligSpilfører(auktion, Farve.Spar));
        Assert.Equal(Position.Syd, Kontraktvurdering.NaturligSpilfører(auktion, Farve.UT));
    }

    [Fact]
    public void Trukne_modparter_bevarer_nord_syd_og_passer_til_meldingerne()
    {
        var tilfældig = new Random(1);
        int passende = 0;

        for (int seed = 1; seed <= 30; seed++)
        {
            var givning = Kortgiver.Giv(seed, Position.Syd);
            var auktion = Meldemaskine.Meld(givning, Zone.Ingen).Auktion;
            Assert.True(Modparter.PasserTil(givning, auktion, Zone.Ingen));

            var (ny, passer) = Modparter.Træk(givning, auktion, Zone.Ingen, tilfældig);

            Assert.Equal(givning[Position.Nord].Kort, ny[Position.Nord].Kort);
            Assert.Equal(givning[Position.Syd].Kort, ny[Position.Syd].Kort);
            Assert.Equal(52, Positioner.Alle.SelectMany(p => ny[p].Kort).Distinct().Count());

            if (passer)
            {
                passende++;
                Assert.True(Modparter.PasserTil(ny, auktion, Zone.Ingen));
            }
        }

        Assert.InRange(passende, 20, 30);
    }

    [Fact]
    public async Task Det_optimale_spil_vælger_et_bedste_kort_hver_gang()
    {
        var givning = Kortgiver.Giv(1, Position.Syd);
        var auktion = Auktion(Melding.Bud(1, Farve.UT), Melding.Pas, Melding.Pas, Melding.Pas);
        var dd = new HøjtErBedst();

        var linje = await Optimalspil.LavAsync(dd, givning, auktion, []);

        Assert.Equal(0, linje.Fra);
        Assert.Equal(52, linje.Kort.Count);
        Assert.Equal(52, linje.Kort.Distinct().Count());

        var spil = new Spilforløb(givning, auktion);
        // Udspillet følger reglerne og koster ikke et kald til motoren.
        Assert.Equal(Kortspiller.Vælg(spil), linje.Kort[0]);
        spil.Spil(linje.Kort[0]);
        int valg = 0;

        foreach (var kort in linje.Kort.Skip(1))
        {
            var lovlige = spil.LovligeKort();
            Assert.Equal(lovlige.MaxBy(k => (k.Værdi, k.Farve)), kort);
            valg += lovlige.Count > 1 ? 1 : 0;
            spil.Spil(kort);
        }

        Assert.Equal(valg, dd.Kald);
        Assert.Equal(spil.StikSpilfører, linje.Stik);
    }

    [Fact]
    public async Task Det_optimale_spil_kan_tage_over_midt_i_spillet()
    {
        var givning = Kortgiver.Giv(2, Position.Syd);
        var auktion = Auktion(Melding.Bud(1, Farve.UT), Melding.Pas, Melding.Pas, Melding.Pas);
        var spil = new Spilforløb(givning, auktion);
        var forspil = new List<Kort>();

        for (int i = 0; i < 6; i++)
        {
            var kort = spil.LovligeKort()[0];
            forspil.Add(kort);
            spil.Spil(kort);
        }

        int sidst = 0;
        var linje = await Optimalspil.LavAsync(new HøjtErBedst(), givning, auktion, forspil, n => sidst = n);

        Assert.Equal(6, linje.Fra);
        Assert.Equal(forspil, linje.Kort.Take(6));
        Assert.Equal(52, linje.Kort.Count);
        Assert.Equal(52, sidst);
    }

    [Fact]
    public void Perfekt_spil_vælger_et_af_de_bedste_kort()
    {
        var givning = Kortgiver.Giv(3, Position.Syd);
        var spil = new Spilforløb(givning, Auktion(Melding.Bud(1, Farve.UT), Melding.Pas, Melding.Pas, Melding.Pas));
        var lovlige = spil.LovligeKort();
        var bedst = lovlige[5];

        var valgt = Kortspiller.VælgBedste(spil, lovlige.Select(k => new Kortstik(k, k == bedst ? 7 : 6)).ToList());

        Assert.Equal(bedst, valgt);
        Assert.Equal(
            Kortspiller.Vælg(spil),
            Kortspiller.VælgBedste(spil, lovlige.Select(k => new Kortstik(k, 6)).ToList()));
    }
}
