namespace Bridge.Core.Tests;

/// <summary>
/// Rettelser hvor koden ikke meldte som beskrivelsen: kongespørgsmålet, 4UT uden
/// plads til at standse, 2UT efter indmelding, 1♦ over 1♣, støttesvar, hævning i
/// konkurrence og hævning af spærreåbninger.
/// </summary>
public class RegelrettelserSvarTests
{
    private static string Melder(string hånd, string forløb) =>
        Hænder.Melder(hånd, forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToString();

    // ---- 5UT: kongespørgsmålet ----------------------------------------------

    [Theory]
    // Alle nøglekort, trumfdamen og 35+: spørg efter konger.
    [InlineData("EKD.EKD.EKD2.KD3", "2S P 4UT P 5C P", "5UT")]
    // Svareren viser sin billigste sidekonge, ellers 6 i trumf.
    [InlineData("EB9876.432.K32.2", "2S P 4UT P 5C P 5UT P", "6♦")]
    [InlineData("EB9876.K32.432.2", "2S P 4UT P 5C P 5UT P", "6♥")]
    [InlineData("EB9876.432.432.2", "2S P 4UT P 5C P 5UT P", "6♠")]
    // Med nok sidekonger meldes storeslem, ellers lilleslem.
    [InlineData("EKD.EKD.EKD2.KD3", "2S P 4UT P 5C P 5UT P 6D P", "7♠")]
    [InlineData("EKD.EKD.EKD2.KD3", "2S P 4UT P 5C P 5UT P 6S P", "7♠")]
    [InlineData("EKD.EKD.EDB2.EDB", "2S P 4UT P 5C P 5UT P 6S P", "Pas")]
    public void Kongeforløbet_køres_til_ende(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- 4UT kun når 5 i trumf kan nås --------------------------------------

    [Theory]
    [InlineData("E32.E32.E432.432", Farve.Klør, false)]
    [InlineData("E32.E32.E432.K32", Farve.Klør, true)]
    [InlineData("E32.E32.5432.432", Farve.Ruder, true)]
    [InlineData("E32.432.5432.432", Farve.Ruder, false)]
    [InlineData("E32.432.5432.432", Farve.Hjerter, false)]
    [InlineData("E32.D32.5432.432", Farve.Hjerter, true)]
    [InlineData("432.432.5432.432", Farve.Spar, true)]
    public void Der_spørges_kun_når_alle_lave_svar_kan_standses_på_fem(string hånd, Farve trumf, bool forventet)
    {
        Assert.Equal(forventet, Slem.KanStandsePåFem(Hænder.Fra(hånd), trumf));
    }

    [Theory]
    // Klør som trumf og tre nøglekort: 5♦ ville skyde forbi.
    [InlineData("EK2.EKD.EKD32.32", "3C P", "5♣")]
    // Hjerter som trumf, ét nøglekort og ingen dame: 5♠ ville skyde forbi.
    [InlineData("KDB.KB2.KDB.KDB2", "2H P", "4♥")]
    public void Uden_plads_til_at_standse_meldes_udgangen(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- 2UT efter modpartens melding ---------------------------------------

    [Theory]
    // Efter farveindmelding er 2UT naturligt: pas med minimum, 3UT med mere.
    [InlineData("EKB32.D32.K32.32", "1S 2C 2UT P", "Pas")]
    [InlineData("EKB32.KD2.KB2.32", "1S 2C 2UT P", "3UT")]
    // Svareren læser heller ikke sit eget naturlige 2UT som Stenberg.
    [InlineData("32.E432.K32.KD32", "1S 2C 2UT P 3UT P", "Pas")]
    // Efter dobling har 2UT fortsat Stenbergs betydning.
    [InlineData("EKB32.D32.K32.32", "1S X 2UT P", "4♠")]
    public void To_utrumf_besvares_efter_svarerens_betydning(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- 1♦ over 1♣ ---------------------------------------------------------

    [Theory]
    [InlineData("32.432.KD432.K32", "1♦")]
    [InlineData("32.E32.ED432.432", "1♦")]
    // Majoren går forud.
    [InlineData("K432.32.KD32.432", "1♠")]
    public void Ruder_vises_på_1_trinnet_over_klør(string hånd, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, "1C P"));
    }

    // ---- Tre korts majorstøtte ----------------------------------------------

    [Theory]
    // 8 point, men 10+ med fordeling og ingen ny farve at melde.
    [InlineData("K32.KD432..65432", "1S P", "2♠")]
    // Over for 1♥ går fire spar eller flere forud for tre hjertere.
    [InlineData("KD432.K32..65432", "1H P", "1♠")]
    [InlineData("K32.K32.5432.432", "1H P", "2♥")]
    public void Seks_til_ni_point_med_tre_trumf_hæver(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Minorstøtte --------------------------------------------------------

    [Theory]
    // 10 jævn: ikke 2♣, som kun viser 6-9, men 2UT (10-12).
    [InlineData("K32.E32.432.K432", "1C P", "2UT")]
    // 10-12 skæv inviterer.
    [InlineData("32.432.E2.KB5432", "1C P", "3♣")]
    // 13+ jævn med hold i alle farver.
    [InlineData("K32.K32.E32.E432", "1C P", "3UT")]
    // 13+ uden 3UT-melding: ny farve, helst den anden minor.
    [InlineData("EK3.432.EK3.5432", "1C P", "1♦")]
    [InlineData("E32.2.E32.KB5432", "1C P", "1♦")]
    [InlineData("E32.2.KB5432.E32", "1D P", "2♣")]
    public void Med_10_eller_flere_hæves_der_ikke_til_2_i_minor(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Åbneren efter makkers hævning i konkurrence ------------------------

    [Theory]
    // 3♥ over 2♠ er den billigste hævning (6-9): videre med ekstra styrke, ellers pas.
    [InlineData("32.EKB32.KD2.432", "1H 2S 3H P", "Pas")]
    [InlineData("32.EKB32.EK2.432", "1H 2S 3H P", "4♥")]
    // Over 1♠ er 3♥ et spring og dermed spærrende.
    [InlineData("32.EKB32.EK2.432", "1H 1S 3H P", "Pas")]
    public void Kun_en_hævning_over_den_billigste_er_spærrende(string hånd, string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder(hånd, forløb));
    }

    // ---- Spærreåbninger -----------------------------------------------------

    [Theory]
    [InlineData("3H P", "4♥")]
    [InlineData("4D P", "5♦")]
    [InlineData("4H P", "Pas")]
    [InlineData("4S P", "Pas")]
    [InlineData("5D P", "Pas")]
    public void Spærrende_hævning_går_aldrig_over_udgangen(string forløb, string forventet)
    {
        Assert.Equal(forventet, Melder("K32.K32.D432.432", forløb));
    }
}
