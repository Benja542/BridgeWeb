namespace Bridge.Core.Tests;

public class AuktionTests
{
    private static Auktion Med(params string[] meldinger)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in meldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return auktion;
    }

    [Fact]
    public void Fire_pas_slutter_meldingerne_uden_kontrakt()
    {
        var auktion = Med("P", "P", "P", "P");

        Assert.True(auktion.ErSluttet);
        Assert.True(auktion.ErPassetUd);
        Assert.Null(auktion.Kontrakt);
    }

    [Fact]
    public void Tre_pas_efter_et_bud_slutter_meldingerne()
    {
        var auktion = Med("1S", "P", "P");
        Assert.False(auktion.ErSluttet);

        auktion.Meld(Melding.Pas);
        Assert.True(auktion.ErSluttet);
        Assert.Equal("1♠ af Nord", auktion.Kontrakt!.Value.ToString());
    }

    [Fact]
    public void Pas_i_første_omgang_forhindrer_ikke_at_der_meldes_bagefter()
    {
        var auktion = Med("P", "P", "1S", "P", "P", "P");

        Assert.True(auktion.ErSluttet);
        Assert.Equal(Position.Syd, auktion.Kontrakt!.Value.Spilfører);
    }

    [Fact]
    public void Et_bud_skal_være_højere_end_det_forrige()
    {
        var auktion = Med("1S");

        Assert.False(auktion.ErLovlig(Melding.Bud(1, Farve.Hjerter)));
        Assert.False(auktion.ErLovlig(Melding.Bud(1, Farve.Spar)));
        Assert.True(auktion.ErLovlig(Melding.Bud(1, Farve.UT)));
        Assert.True(auktion.ErLovlig(Melding.Bud(2, Farve.Klør)));
    }

    [Fact]
    public void Der_kontres_kun_modpartens_bud()
    {
        var auktion = Med("1S");

        // Øst kan kontre nords bud.
        Assert.True(auktion.ErLovlig(Melding.Kontra));

        auktion.Meld(Melding.Pas);

        // Syd er nords makker og kan ikke kontre sin egen side.
        Assert.False(auktion.ErLovlig(Melding.Kontra));
    }

    [Fact]
    public void Der_redobles_kun_efter_modpartens_kontra()
    {
        var auktion = Med("1S", "X");

        Assert.True(auktion.ErLovlig(Melding.Redobling));
        Assert.False(auktion.ErLovlig(Melding.Kontra));
    }

    [Fact]
    public void Kontrakten_føres_af_den_der_først_nævnte_farven()
    {
        // Nord melder spar først, syd hæver — nord er spilfører.
        var auktion = Med("1S", "P", "4S", "P", "P", "P");

        Assert.Equal(Position.Nord, auktion.Kontrakt!.Value.Spilfører);
        Assert.Equal(4, auktion.Kontrakt.Value.Trin);
        Assert.Equal(Farve.Spar, auktion.Kontrakt.Value.Farve);
    }

    [Fact]
    public void Kontra_følger_med_i_kontrakten()
    {
        var auktion = Med("1S", "X", "P", "P", "P");

        Assert.Equal(Dobling.Kontret, auktion.Kontrakt!.Value.Dobling);
    }

    [Fact]
    public void Meldinger_fordeles_på_runder_med_giver_først()
    {
        var auktion = new Auktion(Position.Øst);
        auktion.Meld(Melding.Bud(1, Farve.Klør));

        var første = auktion.Runder().First();

        Assert.Null(første[0]);                       // Nord meldte ikke, øst var giver
        Assert.Equal(Position.Øst, første[1]!.Value.Position);
    }

    [Fact]
    public void Der_kan_ikke_meldes_efter_at_meldingerne_er_slut()
    {
        var auktion = Med("1S", "P", "P", "P");

        Assert.False(auktion.ErLovlig(Melding.Pas));
        Assert.Throws<InvalidOperationException>(() => auktion.Meld(Melding.Pas));
    }

    [Fact]
    public void Bud_rangerer_som_i_bridge()
    {
        Assert.True(Melding.Bud(1, Farve.UT) > Melding.Bud(1, Farve.Spar));
        Assert.True(Melding.Bud(2, Farve.Klør) > Melding.Bud(1, Farve.UT));
        Assert.True(Melding.Bud(1, Farve.Hjerter) > Melding.Bud(1, Farve.Ruder));
    }
}
