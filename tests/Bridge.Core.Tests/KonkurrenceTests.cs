namespace Bridge.Core.Tests;

/// <summary>
/// Zone og sæde, 3. og 4. hånd, negativ dobling, svar efter indmelding, cuebid,
/// åbnerens genmelding, genåbning og 1430-tvetydigheden. Nord er altid giver, så
/// "1C 1H" er Nords åbning og Østs indmelding, og den der melder, er den næste.
/// </summary>
public class KonkurrenceTests
{
    private static string Melder(string hånd, string forløb, Zone zone = Zone.Ingen) =>
        Hænder.MelderIZone(zone, hånd, forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToString();

    // ---- Zone -----------------------------------------------------------------

    [Fact]
    public void Sædet_tælles_fra_giveren()
    {
        var auktion = new Auktion(Position.Nord);
        Assert.Equal(1, new Meldekontekst(auktion, Hænder.Fra("KQJ92.A43.432.32")).Sæde);

        auktion.Meld(Melding.Pas);
        auktion.Meld(Melding.Pas);
        Assert.Equal(3, new Meldekontekst(auktion, Hænder.Fra("KQJ92.A43.432.32")).Sæde);
    }

    [Fact]
    public void Zonen_hører_til_den_der_melder_og_til_makker()
    {
        var auktion = new Auktion(Position.Nord);
        var nordSyd = new Meldekontekst(auktion, Hænder.Fra("KQJ92.A43.432.32"), Zone.NordSyd);

        Assert.True(nordSyd.ViErIZonen);
        Assert.False(nordSyd.DeErIZonen);
    }

    [Theory]
    // Fem point og en god sekskortfarve: svag to uden for zonen, men ikke i zonen (7-10).
    [InlineData("KDT972.84.843.52", Zone.Ingen, "2♠")]
    [InlineData("KDT972.84.843.52", Zone.ØstVest, "2♠")]
    [InlineData("KDT972.84.843.52", Zone.NordSyd, "Pas")]
    [InlineData("KDT972.84.843.52", Zone.Alle, "Pas")]
    // Syv point er inde i begge intervaller.
    [InlineData("KDT972.84.Q43.52", Zone.Alle, "2♠")]
    public void Svag_to_i_zonen_kræver_syv_til_ti_point(string hånd, Zone zone, string forventet)
    {
        // Nord er giver og melder først.
        Assert.Equal(forventet, Melder(hånd, "", zone));
    }

    [Theory]
    // Syvfarve uden honnører: 3-åbning uden for zonen, pas i zonen.
    [InlineData("T987542.K4.K43.2", Zone.Ingen, "3♠")]
    [InlineData("T987542.K4.K43.2", Zone.ØstVest, "3♠")]
    [InlineData("T987542.K4.K43.2", Zone.Alle, "Pas")]
    // En god syvfarve spærrer også i zonen.
    [InlineData("KQT9542.84.843.2", Zone.Alle, "3♠")]
    public void Spærring_på_3_trinnet_kræver_god_farve_i_zonen(string hånd, Zone zone, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "", zone));
    }

    [Theory]
    // Øst melder ind over Nords 1♣ med seks point og en god sekskortfarve: spring uden for zonen.
    [InlineData("KDT982.84.J43.52", Zone.Ingen, "2♠")]
    [InlineData("KDT982.84.J43.52", Zone.NordSyd, "2♠")]
    [InlineData("KDT982.84.J43.52", Zone.ØstVest, "Pas")]
    // Syv point og en god farve spærrer i zonen.
    [InlineData("KDT982.84.J43.5J", Zone.Alle, "2♠")]
    public void Spærrende_springindmelding_kræver_syv_til_ti_point_i_zonen(string hånd, Zone zone, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1C", zone));
    }

    [Theory]
    // Indmelding på 2-trinnet: 10-17 uden for zonen, 11+ i zonen.
    [InlineData("432.KQJ94.A32.32", Zone.Ingen, "2♥")]
    [InlineData("432.KQJ94.A32.32", Zone.NordSyd, "2♥")]
    [InlineData("432.KQJ94.A32.32", Zone.ØstVest, "Pas")]
    [InlineData("432.KQJ94.A32.K2", Zone.ØstVest, "2♥")]
    public void Indmelding_på_2_trinnet_kræver_elleve_i_zonen(string hånd, Zone zone, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1S", zone));
    }

    // ---- 3. og 4. hånd -----------------------------------------------------------

    [Theory]
    // Ti point og en god femfarve: pas i 1. og 2. hånd, 1♠ i 3. hånd.
    [InlineData("KQJ92.A43.432.32", "", "Pas")]
    [InlineData("KQJ92.A43.432.32", "P", "Pas")]
    [InlineData("KQJ92.A43.432.32", "P P", "1♠")]
    // Uden god femfarve er en let åbning ikke på tale.
    [InlineData("K9432.A43.432.J2", "P P", "Pas")]
    public void Tredje_hånd_åbner_let_med_god_femfarve(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // 12 point og to spar giver kun 14: pas ud i 4. hånd, men åbn i 1. hånd.
    [InlineData("Q2.AKJ4.Q432.432", "", "1♥")]
    [InlineData("Q2.AKJ4.Q432.432", "P P P", "Pas")]
    // Tre spar giver 15.
    [InlineData("Q32.AKJ4.Q43.432", "P P P", "1♥")]
    // 14 point ligger over grænsen og åbnes uanset.
    [InlineData("Q2.AKJ4.K432.J32", "P P P", "1♥")]
    public void Fjerde_hånd_følger_regel_15(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Negativ dobling ---------------------------------------------------------

    [Theory]
    // 1m-(1♥)-X: fire spar.
    [InlineData("KJ43.32.Q432.Q32", "1C 1H", "X")]
    // 1m-(1♠)-X: fire hjerter.
    [InlineData("32.KJ43.Q432.K32", "1D 1S", "X")]
    // 1m-(1♦): fire-fire i majorerne.
    [InlineData("KJ43.Q432.32.K32", "1C 1D", "X")]
    // Begge majors meldt: de to minorfarver.
    [InlineData("32.432.KJ43.KQ32", "1H 1S", "X")]
    [InlineData("32.43.KJ43.KQ432", "1S 2H", "X")]
    // 1♥-(2♦): fire spar.
    [InlineData("KJ43.32.Q432.Q32", "1H 2D", "X")]
    public void Negativ_dobling_viser_de_umeldte_farver(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Syv point rækker på 1-trinnet, men ikke på 2-trinnet (8+).
    [InlineData("KJ43.32.Q432.J32", "1C 1H", "X")]
    [InlineData("KJ43.32.Q432.J32", "1C 2H", "Pas")]
    [InlineData("KJ43.32.Q432.Q32", "1C 2H", "X")]
    // Seks point er for lidt, og 1♠ ville love fem.
    [InlineData("KJ43.32.5432.Q32", "1C 1H", "Pas")]
    // Fem spar melder 1♠ frem for at doble.
    [InlineData("KQ932.32.432.J32", "1D 1H", "1♠")]
    public void Negativ_dobling_har_pointkrav_og_fem_spar_melder_naturligt(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Svar efter indmelding ---------------------------------------------------

    [Theory]
    // Ny farve på 2-trinnet: 10+ og fem kort.
    [InlineData("32.43.AKJ43.K432", "1H 1S", "2♦")]
    // Simpel hævning: tre spar til 1♠, fire hjerter til 1♥, fem kort til en minor.
    [InlineData("KJ2.432.432.Q432", "1S 2D", "2♠")]
    [InlineData("432.KJ43.432.Q32", "1H 1S", "2♥")]
    [InlineData("432.KJ43.432.Q32", "1H 2C", "2♥")]
    [InlineData("432.Q32.43.KJ432", "1C 1D", "2♣")]
    // Tre hjerter er ikke nok til 1♥.
    [InlineData("432.KJ3.4322.Q32", "1H 2C", "Pas")]
    public void Hævning_og_ny_farve_efter_indmelding(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Cuebid i deres farve: 10+ med støtte.
    [InlineData("32.AKJ4.Q432.Q32", "1H 1S", "2♠")]
    [InlineData("432.32.K43.AKJ43", "1C 1H", "2♥")]
    [InlineData("KJ2.432.AK32.Q32", "1S 2D", "3♦")]
    public void Cuebid_viser_limit_med_støtte(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Spring i støtte: spærrende med fire eller flere og 0-9.
    [InlineData("J432.432.32.5432", "1S 2D", "3♠")]
    [InlineData("32.Q9432.K32.432", "1H 1S", "3♥")]
    public void Spring_i_støtte_er_spærrende(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    [InlineData("K32.Q32.AJ32.432", "1D 1H", "1UT")]
    [InlineData("K32.KJ2.AJ32.432", "1D 1H", "2UT")]
    [InlineData("K32.KQ2.AJ32.J32", "1D 1H", "3UT")]
    // Uden hold i deres farve passes.
    [InlineData("K32.432.AKJ2.432", "1D 1H", "Pas")]
    public void Utrumf_efter_indmelding_kræver_hold(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Åbnerens genmelding -------------------------------------------------------

    [Theory]
    // Den umeldte major med fire kort; spring med 16+.
    [InlineData("KJ43.A2.K32.Q432", "1C 1H X P", "1♠")]
    [InlineData("AKJ4.A2.K32.Q432", "1C 1H X P", "2♠")]
    [InlineData("32.KJ43.AK32.Q32", "1D 1S X P", "2♥")]
    // Ellers utrumf med hold, ...
    [InlineData("K32.K32.Q4.AQ432", "1C 1H X P", "1UT")]
    // ... så egen sekskortfarve, ...
    [InlineData("K32.43.A2.AQ9432", "1C 1H X P", "2♣")]
    // ... så billigste firkortsfarve.
    [InlineData("432.32.AKQ4.AJ43", "1C 1H X P", "2♣")]
    public void Åbner_svarer_på_negativ_dobling(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Minimum: billigste udgave af egen farve. Ekstra: udgang.
    [InlineData("432.AQ932.Q32.32", "1H 1S 2S P", "3♥")]
    [InlineData("AK2.AKJ32.Q32.32", "1H 1S 2S P", "4♥")]
    [InlineData("432.32.AQ32.KJ32", "1C 1H 2H P", "3♣")]
    public void Åbner_svarer_på_cuebid(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Fact]
    public void Svarer_melder_udgang_med_tolv_efter_cuebid_og_åbners_minimum()
    {
        // 1♥ (1♠) 2♠ (P) 3♥ (P): svareren med 12 melder udgang, med 10 passes.
        Assert.Equal("4♥", Melder("32.AKJ4.Q432.Q32", "1H 1S 2S P 3H P"));
        Assert.Equal("Pas", Melder("32.KJ43.AQ32.532", "1H 1S 2S P 3H P"));
    }

    [Theory]
    // Spærrende spring over indmelding er ikke en invitation: pas uden ekstra styrke.
    [InlineData("AKQ32.32.K32.Q32", "1S 2D 3S P", "Pas")]
    [InlineData("AKQ32.A2.K32.AQ2", "1S 2D 3S P", "4♠")]
    public void Åbner_lader_et_spærrende_spring_stå(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Fact]
    public void Åbner_melder_normalt_efter_svarerens_nye_farve_over_indmelding()
    {
        // 1♦ (1♥) 1♠: åbneren med fire spar hæver, som uden indmelding.
        Assert.Equal("2♠", Melder("KJ43.32.AQ432.32", "1D 1H 1S P"));
    }

    // ---- Genåbning ---------------------------------------------------------------

    [Theory]
    // Kontra med højst to i deres farve og 12+.
    [InlineData("KJ43.2.AK32.Q432", "1C 1H P P", "X")]
    // Sekskortfarve genmeldes.
    [InlineData("K2.K43.A2.AQ9432", "1C 1H P P", "2♣")]
    // 18+ jævn med hold: utrumf.
    [InlineData("AK2.AK3.KQ32.K32", "1C 1H P P", "1UT")]
    // Ellers pas.
    [InlineData("KJ43.432.AK3.Q32", "1C 1H P P", "Pas")]
    // Højere end 2-trinnet er ikke en genåbning.
    [InlineData("KJ43.2.AK32.Q432", "1C 3H P P", "Pas")]
    public void Åbneren_genåbner_når_auktionen_slutter_lavt(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    [Theory]
    // Pas (straf) med fem i deres farve og 8+.
    [InlineData("32.KQJ43.Q32.432", "1C 1H P P X P", "Pas")]
    // Ellers som svar på en oplysningsdobling: billigste farve.
    [InlineData("432.32.KQ32.5432", "1C 1H P P X P", "2♦")]
    public void Svareren_svarer_på_genåbningskontra(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- 1430 med point ---------------------------------------------------------------

    [Fact]
    public void Det_lave_tal_vælges_når_det_er_muligt()
    {
        // 0 nøglekort og 8 point: modparten har 20 tilbage, og fem nøglekort kræver kun 19.
        var hånd = Hænder.Fra("QJ32.Q32.J32.Q32");

        Assert.Equal(0, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Ruder), hånd, Farve.Spar, 12));
        Assert.Equal(1, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Klør), hånd, Farve.Spar, 12));
    }

    [Fact]
    public void Det_høje_tal_vælges_når_det_lave_er_umuligt()
    {
        // 0 nøglekort og 11 point: kun 17 point tilbage, men fem nøglekort kræver 19.
        var hånd = Hænder.Fra("QJ32.QJ2.QJ3.Q32");

        Assert.Equal(3, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Ruder), hånd, Farve.Spar, 12));
    }

    [Fact]
    public void Det_høje_tal_for_5_klør_vælges_med_mange_point_og_trumfkonge()
    {
        // Trumfkongen og 20 point: tre nøglekort mangler hos modparten (12 point), men der er kun 8 tilbage.
        var hånd = Hænder.Fra("KQ32.KQ2.KQ3.KQ2");

        Assert.Equal(4, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Klør), hånd, Farve.Spar, 12));
    }

    [Fact]
    public void Det_høje_tal_vælges_ikke_hvis_det_giver_over_fem_nøglekort()
    {
        // To esser og trumfkongen: 3 + 4 er syv nøglekort, så det høje tal er umuligt.
        var hånd = Hænder.Fra("KQ32.AQ2.AQ3.QJ2");

        Assert.Equal(1, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Klør), hånd, Farve.Spar, 12));
    }

    [Fact]
    public void Svar_med_5_hjerter_og_5_spar_er_to_når_jeg_selv_har_nøglekort()
    {
        // Med et nøglekort selv kan makker ikke have fem.
        var hånd = Hænder.Fra("KQ32.KQ2.KQ3.KQ2");

        Assert.Equal(2, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Hjerter)));
        Assert.Equal(2, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Hjerter), hånd, Farve.Spar, 12));
        Assert.Equal(2, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Spar), hånd, Farve.Spar, 12));
    }

    [Fact]
    public void Svar_med_5_hjerter_og_5_spar_er_fem_når_to_er_umuligt()
    {
        // 0 nøglekort og 11 point, makker viser mindst 20: kun 9 point tilbage, men tre nøglekort hos modparten kræver 11.
        var hånd = Hænder.Fra("QJ32.QJ2.QJ3.Q32");

        Assert.Equal(5, Slem.MakkersNøglekort(Melding.Bud(5, Farve.Spar), hånd, Farve.Hjerter, 20));
    }

    [Fact]
    public void Fem_nøglekort_besvares_som_to_med_trumfdamen_i_5_spar()
    {
        var hånd = Hænder.Fra("EKD32.E32.E32.E2");

        Assert.Equal(5, hånd.Nøglekort(Farve.Spar));
        Assert.Equal("5♠", Melder("EKD32.E32.E32.E2", "1S P 3S P 4N P"));
        Assert.Equal("5♥", Melder("EK432.E32.E32.E2", "1S P 3S P 4N P"));
    }

    // ---- Standardrotationen i maskinen -------------------------------------------------

    [Theory]
    [InlineData(404)]
    [InlineData(505)]
    [InlineData(606)]
    public void Reglerne_foreslår_aldrig_et_ulovligt_bud_med_zonerne_fra_standardrotationen(int frø)
    {
        var tilfældig = new Random(frø);
        var tvungne = new List<string>();

        for (int i = 0; i < 2000; i++)
        {
            int mappe = i % 16 + 1;
            var givning = Kortgiver.Giv(tilfældig, Zoner.GiverForMappe(mappe));
            var forløb = Meldemaskine.Meld(givning, Zoner.ForMappe(mappe));

            for (int n = 0; n < forløb.Forklaringer.Count; n++)
            {
                if (forløb.Forklaringer[n].Tvunget)
                {
                    var før = string.Join(" ", forløb.Auktion.Poster.Take(n).Select(p => p.Melding));
                    tvungne.Add($"Spil {i}, melding {n + 1} efter [{før}]: {givning[forløb.Auktion.Poster[n].Position]}");
                }
            }
        }

        Assert.True(tvungne.Count == 0,
            $"{tvungne.Count} tvungne pas. Første: {string.Join(" | ", tvungne.Take(5))}");
    }

    [Fact]
    public void Hver_melding_er_lovlig_og_har_en_begrundelse_med_zonerne()
    {
        var tilfældig = new Random(8080);

        for (int i = 0; i < 1000; i++)
        {
            int mappe = i % 16 + 1;
            var givning = Kortgiver.Giv(tilfældig, Zoner.GiverForMappe(mappe));
            var forløb = Meldemaskine.Meld(givning, Zoner.ForMappe(mappe));

            Assert.True(forløb.Auktion.ErSluttet);
            Assert.Equal(forløb.Auktion.Antal, forløb.Forklaringer.Count);
            Assert.All(forløb.Forklaringer, f => Assert.False(string.IsNullOrWhiteSpace(f.Forklaring)));
        }
    }
}
