namespace Bridge.Core.Tests;

public class KortspilTests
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

    private static Auktion Med(params string[] meldinger) => Med(Position.Nord, meldinger);

    /// <summary>Kort skrevet som "SK" (spar konge), "H9", "D2", "CA" — S, H, D, C og A K Q J T 9..2.</summary>
    private static Kort K(string tekst) => new(
        tekst[0] switch
        {
            'S' => Farve.Spar,
            'H' => Farve.Hjerter,
            'D' => Farve.Ruder,
            _ => Farve.Klør,
        },
        tekst[1] switch
        {
            'A' => KortVærdi.Es,
            'K' => KortVærdi.Konge,
            'Q' => KortVærdi.Dame,
            'J' => KortVærdi.Knægt,
            'T' => KortVærdi.Ti,
            var c => (KortVærdi)(c - '0'),
        });

    private static Hånd H(params string[] kort) => new(kort.Select(K));

    private static Kortgivning Givning(Hånd nord, Hånd øst, Hånd syd, Hånd vest) => new(
        new Dictionary<Position, Hånd>
        {
            [Position.Nord] = nord,
            [Position.Øst] = øst,
            [Position.Syd] = syd,
            [Position.Vest] = vest,
        },
        Position.Nord);

    private static readonly Hånd Tom = H();

    /// <summary>Et helt, lovligt spil med alle tretten kort på hver hånd.</summary>
    private static Kortgivning HeltSpil() => Givning(
        Hænder.Fra("EK52.E943.EK2.D3"),
        Hænder.Fra("DB10.KDB10.98.EK54"),
        Hænder.Fra("987.87.DB107.B1092"),
        Hænder.Fra("643.652.6543.876"));

    private static void Spil(Spilforløb spil, params string[] kort)
    {
        foreach (var k in kort)
        {
            spil.Spil(K(k));
        }
    }

    // Kontrakt og spilfører ----------------------------------------------------

    [Theory]
    [InlineData(Position.Nord, "1S,P,P,P", Position.Nord, Position.Øst, Position.Syd)]
    [InlineData(Position.Nord, "1S,P,2S,P,4S,P,P,P", Position.Nord, Position.Øst, Position.Syd)]
    [InlineData(Position.Nord, "1C,P,1H,P,2H,P,4H,P,P,P", Position.Syd, Position.Vest, Position.Nord)]
    [InlineData(Position.Nord, "P,1NT,P,3NT,P,P,P", Position.Øst, Position.Syd, Position.Vest)]
    [InlineData(Position.Vest, "1H,2D,2H,P,P,P", Position.Vest, Position.Nord, Position.Øst)]
    public void Spilføreren_er_den_der_først_meldte_farven(
        Position giver, string meldinger, Position spilfører, Position udspiller, Position blind)
    {
        var kontrakt = Spilkontrakt.Fra(Med(giver, meldinger.Split(',')))!.Value;

        Assert.Equal(spilfører, kontrakt.Spilfører);
        Assert.Equal(udspiller, kontrakt.Udspiller);
        Assert.Equal(blind, kontrakt.Blind);
    }

    [Fact]
    public void Doblingsgraden_og_trumf_aflæses_af_auktionen()
    {
        var kontret = Spilkontrakt.Fra(Med("1S", "X", "P", "P", "P"))!.Value;
        Assert.Equal(Dobling.Kontret, kontret.Dobling);
        Assert.Equal(Farve.Spar, kontret.Trumf);

        var redoblet = Spilkontrakt.Fra(Med("1S", "X", "XX", "P", "P", "P"))!.Value;
        Assert.Equal(Dobling.Redoblet, redoblet.Dobling);

        var utrumf = Spilkontrakt.Fra(Med("3NT", "P", "P", "P"))!.Value;
        Assert.Null(utrumf.Trumf);
        Assert.Equal(9, utrumf.Krævet);
        Assert.Equal("3UT", utrumf.Tekst);

        Assert.Null(Spilkontrakt.Fra(Med("P", "P", "P", "P")));
    }

    [Fact]
    public void Det_rigtige_sæde_spiller_ud_og_blind_vises_først_efter_udspillet()
    {
        var spil = new Spilforløb(HeltSpil(), Med("1S", "P", "P", "P"));

        Assert.Equal(Position.Øst, spil.ITur);
        Assert.False(spil.ErBlindAfsløret);
        Assert.Equal(Position.Syd, spil.Kontrakt.Blind);

        spil.Spil(K("HK"));

        Assert.True(spil.ErBlindAfsløret);
        Assert.Equal(Position.Syd, spil.ITur);
    }

    [Theory]
    [InlineData("1S,P,P,P", Position.Øst)]
    [InlineData("P,1H,P,P,P", Position.Syd)]
    [InlineData("P,P,1D,P,P,P", Position.Vest)]
    [InlineData("P,P,P,1NT,P,P,P", Position.Nord)]
    public void Udspillet_kommer_fra_venstre_for_spilføreren(string meldinger, Position forventet)
    {
        var spil = new Spilforløb(HeltSpil(), Med(meldinger.Split(',')));
        Assert.Equal(forventet, spil.ITur);
    }

    // Lovlige kort ---------------------------------------------------------------

    [Fact]
    public void Man_skal_bekende_farve_når_man_kan()
    {
        var givning = Givning(Tom, H("SQ", "H3"), H("S9", "H8", "H7"), H("S2", "D4"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        spil.Spil(K("SQ"));

        Assert.Equal([K("S9")], spil.LovligeKort());
        Assert.False(spil.ErLovligt(K("H8")));
        Assert.Throws<InvalidOperationException>(() => spil.Spil(K("H8")));
    }

    [Fact]
    public void Uden_farven_må_man_spille_alt()
    {
        var givning = Givning(Tom, H("SQ"), H("H8", "H7", "D2"), Tom);
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        spil.Spil(K("SQ"));

        Assert.Equal(3, spil.LovligeKort().Count);
    }

    [Fact]
    public void Kun_den_der_har_tur_har_lovlige_kort()
    {
        var spil = new Spilforløb(HeltSpil(), Med("1S", "P", "P", "P"));

        Assert.Empty(spil.LovligeKort(Position.Nord));
        Assert.Equal(13, spil.LovligeKort(Position.Øst).Count);
        Assert.Equal(13, spil.LovligeKort().Count);
    }

    // Stikvinder ------------------------------------------------------------------

    [Fact]
    public void Uden_trumf_vinder_det_højeste_kort_i_den_udspillede_farve()
    {
        // Syd kaster en høj ruder, men det er ikke den udspillede farve.
        var givning = Givning(H("SK"), H("SQ"), H("DA"), H("SA"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        spil.Spil(K("SQ"));
        spil.Spil(K("DA"));
        spil.Spil(K("SA"));
        var stik = spil.Spil(K("SK"));

        Assert.NotNull(stik);
        Assert.Equal(Position.Vest, stik.Vinder);
        Assert.Equal(Position.Vest, spil.ITur);
        Assert.Equal(1, spil.StikFor(Position.Øst));
        Assert.Equal(0, spil.StikSpilfører);
        Assert.Equal(1, spil.StikForsvar);
    }

    [Fact]
    public void Trumf_slår_de_andre_farver_og_højeste_trumf_vinder()
    {
        var givning = Givning(H("SK"), H("SQ"), H("H2"), H("SA"));
        var spil = new Spilforløb(givning, Med("4H", "P", "P", "P"));

        Spil(spil, "SQ", "H2", "SA");
        var stik = spil.Spil(K("SK"));

        Assert.Equal(Position.Syd, stik!.Vinder);
        Assert.Equal(Position.Syd, spil.ITur);

        var to = Givning(H("SK"), H("SQ"), H("H2"), H("H3"));
        var spil2 = new Spilforløb(to, Med("4H", "P", "P", "P"));
        Spil(spil2, "SQ", "H2", "H3");

        Assert.Equal(Position.Vest, spil2.Spil(K("SK"))!.Vinder);
    }

    [Fact]
    public void Trumf_i_udspillet_vinder_over_andre_farver()
    {
        var givning = Givning(H("SK"), H("H2"), H("SA"), H("H3"));
        var spil = new Spilforløb(givning, Med("4H", "P", "P", "P"));

        Spil(spil, "H2", "SA", "H3");

        Assert.Equal(Position.Vest, spil.Spil(K("SK"))!.Vinder);
    }

    [Fact]
    public void Næste_udspil_kommer_fra_stikvinderen()
    {
        var givning = Givning(H("SK", "C2"), H("SQ", "C3"), H("S9", "C4"), H("SA", "C5"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        Spil(spil, "SQ", "S9", "SA", "SK");

        Assert.Equal(Position.Vest, spil.ITur);
        Assert.Equal(Position.Vest, spil.SidsteStik!.Vinder);
        Assert.Empty(spil.AktueltStik);
        Assert.Null(spil.Udspilsfarve);
    }

    // Kortspilleren ----------------------------------------------------------------

    private static Kort AiUdspil(Hånd øst, Auktion auktion) =>
        Kortspiller.Vælg(new Spilforløb(Givning(Tom, øst, Tom, Tom), auktion));

    [Fact]
    public void Udspil_makkers_meldte_farve()
    {
        // Vest meldte spar; Øst har også en lang og stærk ruderfarve.
        var auktion = Med("1H", "P", "2H", "2S", "4H", "P", "P", "P");
        var øst = H("S3", "S2", "DK", "DQ", "DJ", "D7", "D5", "C9");

        Assert.Equal(K("S3"), AiUdspil(øst, auktion));
    }

    [Fact]
    public void Udspil_ikke_en_farve_modparten_har_meldt()
    {
        var auktion = Med("1S", "2H", "2S", "P", "4S", "P", "P", "P");
        var øst = H("H3", "H2", "DK", "D9", "D7", "D5", "D3", "C9");

        // Hjerter er makkers farve, men det er ikke makkers — Øst meldte den selv.
        // Vest meldte intet, så udspillet er lavt fra kongen i ruder.
        Assert.Equal(K("D3"), AiUdspil(øst, auktion));
    }

    [Fact]
    public void Udspil_top_af_en_sekvens()
    {
        var øst = H("SK", "SQ", "SJ", "S3", "H9", "H7", "H4", "D2", "C8");
        Assert.Equal(K("SK"), AiUdspil(øst, Med("3NT", "P", "P", "P")));
    }

    [Fact]
    public void Uægte_sekvens_spilles_lavt_mod_utrumf_og_højt_mod_trumf()
    {
        var øst = H("SK", "SQ", "S6", "S4", "S2", "H9", "H7", "D2", "C8");

        Assert.Equal(K("S2"), AiUdspil(øst, Med("3NT", "P", "P", "P")));
        Assert.Equal(K("SK"), AiUdspil(øst, Med("1H", "P", "4H", "P", "P", "P")));
    }

    [Fact]
    public void Toppen_af_ingenting_og_indre_sekvens()
    {
        var ut = Med("3NT", "P", "P", "P");

        Assert.Equal(K("S9"), AiUdspil(H("S9", "S7", "S5", "S3", "H4", "D2"), ut));
        Assert.Equal(K("ST"), AiUdspil(H("SK", "ST", "S9", "S3", "H4", "D2"), ut));
    }

    [Theory]
    // Øst spiller ♣E ud. Vests lille kort kalder, et større afviser.
    [InlineData("C5", true)]
    [InlineData("C9", false)]
    public void Forsvaret_fortsætter_kun_når_makker_kalder(string markering, bool fortsætter)
    {
        var givning = Givning(
            H("SK", "S4", "HK", "H3", "D3", "D2", "C3"),
            H("SA", "S3", "HA", "H2", "DA", "CA", "C2"),
            H("SQ", "S2", "HQ", "H4", "D4", "D5", "C4"),
            H("SJ", "S5", "HJ", "H5", "D6", "C9", "C5"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        spil.Spil(K("CA"));
        spil.Spil(K("C4"));
        spil.Spil(K(markering));
        spil.Spil(K("C3"));

        Assert.Equal(fortsætter, Kortspiller.Vælg(spil).Farve == Farve.Klør);
    }

    [Fact]
    public void Udspil_sekvens_går_foran_længste_farve()
    {
        var øst = H("SK", "S9", "S5", "S3", "S2", "HQ", "HJ", "H3", "C8");
        Assert.Equal(K("HQ"), AiUdspil(øst, Med("3NT", "P", "P", "P")));
    }

    [Fact]
    public void Udspil_lavt_fra_honnør_i_længste_farve_mod_utrumf()
    {
        var øst = H("SK", "S9", "S7", "S5", "S3", "HA", "H4", "D8", "D2");
        Assert.Equal(K("S3"), AiUdspil(øst, Med("3NT", "P", "P", "P")));
    }

    [Fact]
    public void Udspil_mod_farvekontrakt_undgår_es_uden_konge()
    {
        var øst = H("SA", "S8", "S6", "S4", "S2", "DK", "D9", "D7", "D3");
        var uden = Med("1H", "P", "4H", "P", "P", "P");
        var ut = Med("3NT", "P", "P", "P");

        Assert.Equal(K("D3"), AiUdspil(øst, uden));
        Assert.Equal(K("S2"), AiUdspil(øst, ut));
    }

    [Fact]
    public void Anden_hånd_spiller_lavt()
    {
        var givning = Givning(Tom, H("S5", "C2"), H("SA", "S8", "S3"), Tom);
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        spil.Spil(K("S5"));

        Assert.Equal(K("S3"), Kortspiller.Vælg(spil));
    }

    [Fact]
    public void Tredje_hånd_spiller_billigste_sikre_vinder()
    {
        // Syd (blind) har esset og har spillet lavt; Vest har KD og vinder billigst med damen.
        var givning = Givning(H("S9"), H("S5"), H("SA", "S3"), H("SK", "SQ", "S2"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        Spil(spil, "S5", "S3");

        Assert.Equal(K("SQ"), Kortspiller.Vælg(spil));
    }

    [Fact]
    public void Tredje_hånd_spiller_højt_når_ingen_er_sikker()
    {
        var givning = Givning(H("S9"), H("S5"), H("S3"), H("SK", "SQ", "S2"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));

        Spil(spil, "S5", "S3");

        Assert.Equal(K("SK"), Kortspiller.Vælg(spil));
    }

    [Fact]
    public void Fjerde_hånd_vinder_billigst_og_går_ikke_over_makker()
    {
        var givning = Givning(H("SK", "SJ", "S3"), H("S5"), H("S7"), H("S9"));
        var spil = new Spilforløb(givning, Med("3NT", "P", "P", "P"));
        Spil(spil, "S5", "S7", "S9");

        Assert.Equal(K("SJ"), Kortspiller.Vælg(spil));

        var makker = Givning(H("SK", "SJ", "S3"), H("S5"), H("SA"), H("S9"));
        var spil2 = new Spilforløb(makker, Med("3NT", "P", "P", "P"));
        Spil(spil2, "S5", "SA", "S9");

        Assert.Equal(K("S3"), Kortspiller.Vælg(spil2));
    }

    [Fact]
    public void Uden_farven_stikkes_der_med_trumf_når_stikket_ikke_er_makkers()
    {
        var givning = Givning(H("H2"), H("S5", "C2"), H("H3", "D2"), H("S7"));
        var spil = new Spilforløb(givning, Med("4H", "P", "P", "P"));

        spil.Spil(K("S5"));

        Assert.Equal(K("H3"), Kortspiller.Vælg(spil));
    }

    [Fact]
    public void Uden_farven_stikkes_der_ikke_over_makker_men_svageste_farves_laveste_kastes()
    {
        // Nord er blind-spiller for Syd? Nej: Nord er spilfører, Syd blind og har vundet med esset.
        var givning = Givning(
            H("H3", "DK", "D2", "C4", "C3", "C2"),
            H("S5"),
            H("SA"),
            H("S2"));
        var spil = new Spilforløb(givning, Med("4H", "P", "P", "P"));

        Spil(spil, "S5", "SA", "S2");

        Assert.Equal(K("C2"), Kortspiller.Vælg(spil));
    }

    [Fact]
    public void Kortspilleren_er_deterministisk()
    {
        Assert.Equal(Afvikl(7), Afvikl(7));
    }

    // Hele spil -------------------------------------------------------------------

    private static List<Kort> Afvikl(int seed)
    {
        var (spil, _) = NytSpil(seed);
        var spillet = new List<Kort>();

        while (!spil.ErFærdigt)
        {
            var kort = Kortspiller.Vælg(spil);
            spillet.Add(kort);
            spil.Spil(kort);
        }

        return spillet;
    }

    private static (Spilforløb Spil, Auktion? Auktion) NytSpil(int seed)
    {
        var givning = Kortgiver.Giv(seed, Positioner.Alle[seed % 4]);
        var tilfældig = new Random(seed);

        var trin = tilfældig.Next(1, 8);
        var farve = (Farve)tilfældig.Next(0, 5);
        var spilfører = Positioner.Alle[tilfældig.Next(4)];
        var dobling = (Dobling)tilfældig.Next(0, 3);

        if (seed % 2 == 1)
        {
            return (new Spilforløb(givning, new Spilkontrakt(trin, farve, spilfører, dobling)), null);
        }

        // Hver anden gang går spillet via en rigtig auktion, hvor spilføreren åbner.
        var auktion = new Auktion(givning.Giver);

        while (auktion.ITur != spilfører)
        {
            auktion.Meld(Melding.Pas);
        }

        auktion.Meld(Melding.Bud(trin, farve));

        if (dobling != Dobling.Ingen)
        {
            auktion.Meld(Melding.Kontra);
            if (dobling == Dobling.Redoblet)
            {
                auktion.Meld(Melding.Redobling);
            }
        }

        while (!auktion.ErSluttet)
        {
            auktion.Meld(Melding.Pas);
        }

        return (new Spilforløb(givning, auktion), auktion);
    }

    [Fact]
    public void Femhundrede_seedede_spil_spilles_helt_af_uden_ulovlige_kort()
    {
        for (int seed = 1; seed <= 500; seed++)
        {
            var (spil, _) = NytSpil(seed);
            var spillet = new HashSet<Kort>();

            while (!spil.ErFærdigt)
            {
                var kort = Kortspiller.Vælg(spil);

                Assert.True(spil.ErLovligt(kort), $"Spil {seed}: {kort} er ulovligt for {spil.ITur}.");
                Assert.True(spillet.Add(kort), $"Spil {seed}: {kort} blev spillet to gange.");
                spil.Spil(kort);
            }

            Assert.Equal(13, spil.Afsluttede.Count);
            Assert.Equal(52, spillet.Count);
            Assert.Equal(13, spil.StikSpilfører + spil.StikForsvar);
            Assert.All(Positioner.Alle, p => Assert.Empty(spil.Hånd(p)));
            Assert.All(spil.Afsluttede, s => Assert.Equal(4, s.Kort.Count));
        }
    }
}
