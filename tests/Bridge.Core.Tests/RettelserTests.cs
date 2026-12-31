namespace Bridge.Core.Tests;

/// <summary>
/// Rettelser i meldelogikken: 2♣ som udgangskrav, modpartens UT, 4UT efter
/// spærreåbning, åbning med otte kort og 1430-tællingen.
/// </summary>
public class RettelserTests
{
    private static string Melder(string hånd, string forløb) =>
        Hænder.Melder(hånd, forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToString();

    // ---- 2♣: åbnerens anden melding ----------------------------------------

    [Theory]
    // Efter 2♦ viser 2UT 22-24 jævn, 3UT 25-27 jævn.
    [InlineData("EK3.EK4.EDB2.DB2", "2UT")]
    [InlineData("EK3.EK4.EKD2.DB2", "3UT")]
    // Ellers vises længste farve; ruder kan ikke vises på 2-trinnet.
    [InlineData("EKDB95.EK.EK2.D3", "2♠")]
    [InlineData("EK.EK4.EKDB95.32", "3♦")]
    public void Efter_ventesvaret_vises_styrke_eller_længste_farve(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "2C P 2D P"));
    }

    [Theory]
    // Fit (tre kort) i makkers farve hæves.
    [InlineData("EK3.EKD.EK32.KD2", "2C P 2H P", "3♥")]
    [InlineData("EK3.EK.EKD5.EKD2", "2C P 3D P", "4♦")]
    // Uden fit vises UT eller egen farve.
    [InlineData("EK3.EK.EKDB5.D32", "2C P 2H P", "3UT")]
    [InlineData("EKDB95.E.EK32.DB", "2C P 2H P", "2♠")]
    public void Efter_et_positivt_svar_hæves_fit_ellers_vises_egen_farve(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- 2♣: svareren -------------------------------------------------------

    [Theory]
    [InlineData("432.432.D432.D32", "2♦")]
    [InlineData("32.KD974.432.E32", "2♥")]
    // 2♦ er det afventende svar, så en god ruderfarve må på 3-trinnet.
    [InlineData("32.432.KD974.E32", "3♦")]
    [InlineData("E2.432.432.KD974", "3♣")]
    public void Svar_på_kravåbningen(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "2C P"));
    }

    [Theory]
    // 2♣-2♦-2UT: pas med 0-2, ellers udgang.
    [InlineData("432.432.5432.432", "2C P 2D P 2N P", "Pas")]
    [InlineData("K32.432.D432.B32", "2C P 2D P 2N P", "3UT")]
    // Ellers må der aldrig passes under udgang.
    [InlineData("K32.432.D432.B32", "2C P 2D P 2S P", "4♠")]
    [InlineData("32.K432.D432.B32", "2C P 2D P 2S P", "3UT")]
    [InlineData("4322.43.5432.432", "2C P 2D P 2H P", "3UT")]
    [InlineData("432.432.5432.432", "2C P 2D P 2H P", "4♥")]
    [InlineData("K32.K32.D432.D32", "2C P 2H P 3C P", "3UT")]
    public void Svareren_stopper_ikke_under_udgang(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    [InlineData("EK3.EKDB5.EK2.D3", "2C P 2D P 2H P 2N P", "3UT")]
    [InlineData("EK3.EKDB5.EK2.D3", "2C P 2D P 2H P 3H P", "4♥")]
    public void Åbneren_stopper_heller_ikke_under_udgang(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Modpartens UT ------------------------------------------------------

    [Theory]
    // Kontra over 1UT er straf (15+) — ikke oplysning.
    [InlineData("EKD32.E43.D32.K3", "X")]
    [InlineData("KD943.E43.E2.K32", "X")]
    // Balanceret 14 uden femfarve: ingen oplysningsdobling, bare pas.
    [InlineData("K32.KD3.D432.E32", "Pas")]
    // God femfarve med 8-15 på 2-trinnet.
    [InlineData("KD943.432.32.E32", "2♠")]
    // Dårlig femfarve, svag spærrehånd: pas.
    [InlineData("K9432.E32.32.K32", "Pas")]
    [InlineData("KDB9742.43.32.32", "Pas")]
    public void Indmelding_over_1UT(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1N"));
    }

    [Theory]
    [InlineData("K32.K432.D432.32", "Pas")]
    [InlineData("KJ432.432.432.32", "2♠")]
    [InlineData("432.432.32.KJ432", "2♣")]
    [InlineData("432.432.432.KJ32", "Pas")]
    public void Svar_på_strafdobling_af_1UT(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1N X P"));
    }

    // ---- 4UT efter spærreåbning ---------------------------------------------

    [Theory]
    // Åbneren med hjerter som trumf: 1 nøglekort (♥K) = 5♣, 2 med dame = 5♠.
    [InlineData("432.KD8754.43.32", "5♣")]
    [InlineData("E32.KD8754.43.32", "5♠")]
    public void Åbneren_svarer_på_4UT_efter_svag_to(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "2H P 4N P"));
    }

    [Fact]
    public void Svareren_melder_4UT_med_tre_korts_støtte_til_en_svag_to()
    {
        Assert.Equal("4UT", Melder("E54.ED3.EK32.EK2", "2H P"));
    }

    [Fact]
    public void Svareren_finder_trumf_med_tre_kort_og_melder_slem_efter_svaret()
    {
        // Fire esser og makkers ♥K i alt er fem af fem.
        Assert.Equal("6♥", Melder("E54.ED3.EK32.EK2", "2H P 4N P 5C P"));
    }

    // ---- Åbning med otte kort -----------------------------------------------

    [Theory]
    [InlineData("32.2.D2.KDB98765", "4♣")]
    [InlineData("KDB98765.2.D2.43", "4♠")]
    [InlineData("2.KDB98765.D2.43", "4♥")]
    public void Otte_kort_åbnes_i_den_længste_farve(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, ""));
    }

    // ---- 1430 ---------------------------------------------------------------

    [Theory]
    [InlineData("D32.K432.D432.B3", "5♦")]
    [InlineData("K32.D432.D432.B3", "5♣")]
    [InlineData("EK3.D432.D432.B3", "5♥")]
    [InlineData("EKD.K432.D432.B3", "5♠")]
    [InlineData("EK3.E432.D432.B3", "5♦")]
    [InlineData("EK3.E432.E432.B3", "5♣")]
    public void Svar_på_esspørgsmål_efter_1430(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1S P 3S P 4N P"));
    }

    [Theory]
    // Ét nøglekort og 5♣ (1 eller 4): makker har 1 — der mangler to, stop i 5.
    [InlineData("EDB32.KD43.K2.D3", "1S P 3S P 4N P 5C P", "5♠")]
    // To nøglekort og 5♦ (0 eller 3): makker har 0 — stop i 5.
    [InlineData("EK432.D43.K2.D32", "1S P 3S P 4N P 5D P", "5♠")]
    // Tre nøglekort og 5♣ giver fire — lilleslem.
    [InlineData("EK432.E43.K2.D32", "1S P 3S P 4N P 5C P", "6♠")]
    // Fire nøglekort og 5♦: makker kan ikke have tre, så 0 — fire i alt, lilleslem.
    [InlineData("EK432.E43.E2.D32", "1S P 3S P 4N P 5D P", "6♠")]
    // To i alt med dame hos makker: der mangler to, stop i 5♠.
    [InlineData("E5432.KD3.32.D32", "1S P 3S P 4N P 5H P", "5♠")]
    public void Efter_svaret_på_esspørgsmålet_tælles_nøglekortene(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Negativ dobling: senere faser og opsamling ---------------------------------

    private static Meldefase Fase(string hånd, string forløb)
    {
        var auktion = new Auktion(Position.Nord);
        foreach (var melding in forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return new Meldekontekst(auktion, Hænder.Fra(hånd)).Fase;
    }

    [Fact]
    public void Efter_egen_negativ_dobling_og_makkers_pas_er_det_ikke_et_nyt_første_svar()
    {
        Assert.Equal(Meldefase.EfterEgenNegativDobling, Fase("432.32.K432.KJ72", "1H 1S X 2S P P"));
        Assert.Equal("Pas", Melder("432.32.K432.KJ72", "1H 1S X 2S P P"));
    }

    [Theory]
    // Udgangsstyrke efter makkers pas: aldrig pas under udgang.
    [InlineData("K32.32.AJ52.KQ72", "3UT")]
    [InlineData("432.32.AKJ5.KQ72", "3♠")]
    // Kun 7 sikre hjertere og intet sparhold: under udgang.
    [InlineData("32.K32.AJ52.KQ72", "3♥")]
    public void Efter_egen_negativ_dobling_med_udgangsstyrke_og_makkers_pas_meldes_udgang_eller_krav(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1H 1S X 2S P P"));
    }

    [Fact]
    public void Efter_egen_dobling_giver_syv_trumf_udgang_i_3ut()
    {
        Assert.Equal("3UT", Melder("K32.K432.AJ5.Q72", "1C 1D X P 1S P"));
    }

    [Fact]
    public void Passet_svarer_er_ikke_i_første_svarfase()
    {
        const string forløb = "1D 1S P P 2D P";

        Assert.Equal(Meldefase.Senere, Fase("432.K32.Q432.J32", forløb));
        Assert.Equal("Pas", Melder("432.K32.Q432.J32", forløb));
    }

    [Fact]
    public void Svareren_der_ikke_har_passet_er_stadig_i_første_svarfase()
    {
        Assert.Equal(Meldefase.Svar, Fase("432.K32.Q432.J32", "1D P"));
    }

    [Fact]
    public void Udgangsstyrke_uden_fit_farve_eller_hold_dobler_negativt_som_opsamling()
    {
        Assert.Equal("X", Melder("5432.32.AKQ4.AKQ", "1H 1S"));
        // Under 12 point er der ingen opsamling.
        Assert.Equal("Pas", Melder("5432.32.Q984.J94", "1H 1S"));
    }

    [Fact]
    public void Efter_opsamlingsdoblingen_meldes_udgang_eller_krav_aldrig_pas()
    {
        // Fire spar tæller som hold, så udgangen er 3UT.
        Assert.Equal("3UT", Melder("5432.32.AKQ4.AKQ", "1H 1S X 2S P P"));
    }
}
