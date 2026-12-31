namespace Bridge.Core.Tests;

public class SpilføringsforklaringTests
{
    // Syd spiller 1UT, vest spiller ud. Blind (nord) har ♠E-D og ♥K, øst-vest har ♠K hos vest og ♥E hos vest.
    private static Spilforløb Spil()
    {
        var givning = new Kortgivning(
            new Dictionary<Position, Hånd>
            {
                [Position.Nord] = Hænder.Fra("ED2.K32.5432.432"),
                [Position.Øst] = Hænder.Fra("876.654.KDB.DB109"),
                [Position.Syd] = Hænder.Fra("543.DB109.E76.EK5"),
                [Position.Vest] = Hænder.Fra("KB109.E87.1098.876"),
            },
            Position.Syd);

        var auktion = new Auktion(Position.Syd);

        foreach (var melding in new[] { "1UT", "P", "P", "P" })
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return new Spilforløb(givning, auktion);
    }

    /// <summary>Vest spiller ♣8 ud, og syd vinder stikket med esset.</summary>
    private static Spilforløb SydInde()
    {
        var spil = Spil();
        spil.Spil(K(Farve.Klør, KortVærdi.Otte));
        spil.Spil(K(Farve.Klør, KortVærdi.To));
        spil.Spil(K(Farve.Klør, KortVærdi.Ni));
        spil.Spil(K(Farve.Klør, KortVærdi.Es));
        return spil;
    }

    private static Kort K(Farve farve, KortVærdi værdi) => new(farve, værdi);

    [Fact]
    public void Lille_op_mod_en_gaffel_er_en_knibning()
    {
        var tekst = Spilføringsforklaring.Forklar(SydInde(), K(Farve.Spar, KortVærdi.Tre));

        Assert.Equal("Knibning: spil lille mod ♠E-D i blind. (Note: kongen sidder hos vest, så knibningen går.)", tekst);
    }

    [Fact]
    public void Damen_i_tredje_hånd_er_en_knibning()
    {
        var spil = SydInde();
        spil.Spil(K(Farve.Spar, KortVærdi.Tre));
        spil.Spil(K(Farve.Spar, KortVærdi.Ni));

        var tekst = Spilføringsforklaring.Forklar(spil, K(Farve.Spar, KortVærdi.Dame));

        Assert.Equal("Knibning: læg ♠D og gem ♠E. (Note: kongen sidder hos vest, så knibningen går.)", tekst);
    }

    [Fact]
    public void Honnør_med_naboer_godspiller_farven()
    {
        var tekst = Spilføringsforklaring.Forklar(SydInde(), K(Farve.Hjerter, KortVærdi.Dame));

        Assert.Equal("Godspil: driv ♥E ud med ♥D.", tekst);
    }

    [Fact]
    public void Lille_mod_kongen_er_et_opspil()
    {
        var spil = SydInde();
        // I en kort farve er der ikke noget stik at lade gå.
        Assert.Null(Spilføringsforklaring.Forklar(spil, K(Farve.Klør, KortVærdi.Fem)));

        var hjerter = Spilføringsforklaring.Forklar(spil, K(Farve.Hjerter, KortVærdi.Ni));

        Assert.StartsWith("Opspil mod ♥K i blind. (Note: esset sidder hos vest, foran kongen", hjerter);
    }

    [Fact]
    public void Forsvaret_får_ingen_forklaring()
    {
        Assert.Null(Spilføringsforklaring.Forklar(Spil(), K(Farve.Klør, KortVærdi.Otte)));
    }
}
