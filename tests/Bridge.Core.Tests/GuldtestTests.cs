namespace Bridge.Core.Tests;

/// <summary>
/// Datadrevne guldtests: hvert tilfælde er en hånd og meldeforløbet indtil nu
/// (Nord melder først, "P" er pas, "X" er kontra) og den melding systemet skal
/// give. Forventningerne følger README og Meldelogik.razor.
/// </summary>
public class GuldtestTests
{
    private static void Kontrollér(string hånd, string forløb, string forventet)
    {
        var meldinger = forløb.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var faktisk = Hænder.Melder(hånd, meldinger);

        Assert.Equal(forventet, faktisk.ToString());
    }

    // ---- Genmelding (åbnerens anden melding) ----------------------------

    [Theory]
    // Ny farve på 1-trinnet.
    [InlineData("KB54.32.EK432.D3", "1D P 1H P", "1♠")]
    // Reversering kræver 16+; med 19 point vises hjerterne på 2-trinnet.
    [InlineData("32.EKD3.EKB54.D3", "1D P 1S P", "2♥")]
    // Med 15 point er en reversering for stærk en melding: 1UT i stedet.
    [InlineData("32.KD43.EKB54.D3", "1D P 1S P", "1UT")]
    // Hævning af makkers major: simpel med minimum, spring med 16 med fordeling.
    [InlineData("KB54.K432.D43.D3", "1H P 1S P", "2♠")]
    [InlineData("KB54.EK32.D43.D3", "1H P 1S P", "3♠")]
    // UT-genmelding: 1UT med minimum, 2UT med 18-19.
    [InlineData("K32.KB5.D32.E432", "1C P 1D P", "1UT")]
    [InlineData("EK5.KB5.D32.EB43", "1C P 1D P", "2UT")]
    // Sekskortfarven genmeldes, med spring ved 16+.
    [InlineData("EKB432.43.KD2.32", "1S P 1UT P", "2♠")]
    [InlineData("EKD432.4.KD32.K2", "1S P 1UT P", "3♠")]
    // Åbneren lader udgangen stå.
    [InlineData("KB54.EK32.D43.D3", "1S P 4S P", "Pas")]
    public void Genmelding_efter_en_åbning_på_et_trin(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    [Theory]
    // Svar på Stenberg: singleton, renonce, god åbning, minimum.
    [InlineData("EKD32.K432.2.D32", "1S P 2UT P", "3♦")]
    [InlineData("EKD32.K432..D432", "1S P 2UT P", "4♦")]
    [InlineData("EKD32.KD2.D32.K3", "1S P 2UT P", "3♠")]
    [InlineData("EKD32.432.D32.K3", "1S P 2UT P", "4♠")]
    public void Genmelding_efter_Stenberg(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    [Theory]
    // Efter Stayman: hjerter før spar, ellers ruder.
    [InlineData("K32.EK32.D32.K32", "1UT P 2C P", "2♥")]
    [InlineData("EK32.K32.D32.K32", "1UT P 2C P", "2♠")]
    [InlineData("K32.K32.D432.EK3", "1UT P 2C P", "2♦")]
    [InlineData("EK32.EK32.D3.K32", "1UT P 2C P", "2♥")]
    // Overføringer accepteres; med toppen og fire kort springes der.
    [InlineData("K32.K32.EK32.D32", "1UT P 2D P", "2♥")]
    [InlineData("K32.EKD2.D32.K32", "1UT P 2D P", "3♥")]
    [InlineData("K32.K32.EK32.D32", "1UT P 2H P", "2♠")]
    // 2♠ er fem-fem i minorerne: den længste minor vælges.
    [InlineData("K32.K32.EK32.D32", "1UT P 2S P", "3♦")]
    // Invitation med 2UT: ja med toppen, nej med bunden.
    [InlineData("K32.KD2.EK32.D32", "1UT P 2UT P", "3UT")]
    [InlineData("K32.K32.EK32.D32", "1UT P 2UT P", "Pas")]
    public void Genmelding_efter_UT_åbning(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- Svarersgenmelding -----------------------------------------------

    [Theory]
    // Udgang i en major med fit og 14 point over for en minimumsgenmelding.
    [InlineData("E432.K32.KD2.D32", "1H P 1S P 2H P", "4♥")]
    // Svag hånd: pas i delkontrakten.
    [InlineData("432.432.D32.D432", "1D P 1S P 2D P", "Pas")]
    // Invitation med ét trin op.
    [InlineData("KB432.K32.D3.D32", "1D P 1S P 2D P", "3♦")]
    // Minor-fit og hold overalt: 3UT er billigere end fem i minor.
    [InlineData("EKDB5.K32.D32.E2", "1D P 1S P 2D P", "3UT")]
    [InlineData("EKD32.K32.D32.E2", "1C P 1S P 2C P", "3UT")]
    // Uden hold i alle farver meldes minorudgangen.
    [InlineData("EKDB5.K32.D32.32", "1D P 1S P 2D P", "5♦")]
    public void Svarerens_anden_melding(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    [Theory]
    // Efter Stayman: fit giver udgang (10+) eller invitation (8-9).
    [InlineData("K32.KD43.D32.D32", "1UT P 2C P 2H P", "4♥")]
    [InlineData("432.KD43.D32.D32", "1UT P 2C P 2H P", "3♥")]
    [InlineData("432.KD43.D32.432", "1UT P 2C P 2H P", "Pas")]
    // Efter overføring: seksfarve er trumf nok, femfarve og 10+ giver 3UT.
    [InlineData("32.KD9432.E32.D3", "1UT P 2D P 2H P", "4♥")]
    [InlineData("32.KD9432.432.32", "1UT P 2D P 2H P", "Pas")]
    [InlineData("32.KD943.E32.D32", "1UT P 2D P 2H P", "3UT")]
    public void Svarerens_anden_melding_efter_Stayman_og_overføring(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- Svar på åbning --------------------------------------------------

    [Theory]
    // 1UT: Stayman, overføringer, invitation, udgang, pas.
    [InlineData("K432.32.K432.D32", "1UT P", "2♣")]
    [InlineData("32.KD943.432.D32", "1UT P", "2♦")]
    [InlineData("KD943.32.432.D32", "1UT P", "2♥")]
    [InlineData("432.K32.K432.D32", "1UT P", "2UT")]
    [InlineData("K32.D32.K432.D32", "1UT P", "3UT")]
    [InlineData("432.432.5432.D32", "1UT P", "Pas")]
    // 2UT: overføring, Stayman, udgang, slem, pas.
    [InlineData("32.KD943.432.D32", "2UT P", "3♦")]
    [InlineData("KD943.32.432.432", "2UT P", "3♥")]
    [InlineData("KD32.43.432.D432", "2UT P", "3♣")]
    [InlineData("432.43.D432.K432", "2UT P", "3UT")]
    [InlineData("E32.KD3.EK32.D32", "2UT P", "6UT")]
    [InlineData("432.432.5432.D32", "2UT P", "Pas")]
    public void Svar_på_UT_åbning(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- 2♣-forløb -------------------------------------------------------

    [Theory]
    [InlineData("EK3.EK4.EDB2.DB2", "2C P 2D P", "2UT")]
    [InlineData("EK3.EK4.EKD2.DB2", "2C P 2D P", "3UT")]
    [InlineData("EK3.EKD.EK32.KD2", "2C P 2H P", "3♥")]
    [InlineData("K32.432.D432.B32", "2C P 2D P 2UT P", "3UT")]
    [InlineData("432.432.5432.432", "2C P 2D P 2UT P", "Pas")]
    [InlineData("K32.432.D432.B32", "2C P 2D P 2S P", "4♠")]
    [InlineData("EK3.EKDB5.EK2.D3", "2C P 2D P 2H P 2UT P", "3UT")]
    public void Forløb_efter_kravåbningen(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- Indmelding ------------------------------------------------------

    [Theory]
    // 1UT-indmelding: jævn 15-17 med hold i modpartens farve.
    [InlineData("K32.KD2.EK32.D32", "1D", "1UT")]
    // Oplysningsdobling: kort i deres farve, støtte i resten.
    [InlineData("EK32.D2.D432.K32", "1H", "X")]
    // 18+ dobles uanset fordeling.
    [InlineData("432.EKD4.KD3.E43", "1S", "X")]
    // God femfarve på 1-trinnet.
    [InlineData("KD943.432.E32.32", "1C", "1♠")]
    // Spærrende spring med syvfarve og få point.
    [InlineData("KDB9742.43.32.32", "1D", "2♠")]
    // 2-trinnet kræver god femfarve og 10+.
    [InlineData("32.KD943.EB2.432", "1S", "2♥")]
    // Svag hånd uden noget at melde.
    [InlineData("432.432.D432.D32", "1S", "Pas")]
    // Over 1UT: straf med 15+, naturlig 2-trinnet med god femfarve, ellers pas.
    [InlineData("EKD32.E43.D32.K3", "1UT", "X")]
    [InlineData("KD943.432.32.E32", "1UT", "2♠")]
    [InlineData("K32.KD3.D432.E32", "1UT", "Pas")]
    public void Indmelding_efter_modpartens_åbning(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- Svar på dobling -------------------------------------------------

    [Theory]
    // Med hold i deres farve: 3UT, 2UT, 1UT efter styrke.
    [InlineData("K432.EK2.K32.D32", "1H X P", "3UT")]
    [InlineData("K432.K32.D432.D3", "1H X P", "2UT")]
    [InlineData("K432.K32.D32.432", "1H X P", "1UT")]
    // Uden hold vælges den længste farve billigst.
    [InlineData("432.432.K432.K32", "1H X P", "2♦")]
    // Efter strafdobling af 1UT: pas, eller flugt med svag hånd og femfarve.
    [InlineData("K32.K432.D432.32", "1UT X P", "Pas")]
    [InlineData("KJ432.432.432.32", "1UT X P", "2♠")]
    public void Svar_på_makkers_dobling(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- Slem ------------------------------------------------------------

    [Theory]
    // Svar på 4UT med spar som trumf: 0/3, 1/4, 2 uden og 2 med damen.
    [InlineData("D32.K432.D432.B3", "1S P 3S P 4UT P", "5♦")]
    [InlineData("K32.D432.D432.B3", "1S P 3S P 4UT P", "5♣")]
    [InlineData("EK3.D432.D432.B3", "1S P 3S P 4UT P", "5♥")]
    [InlineData("EKD.K432.D432.B3", "1S P 3S P 4UT P", "5♠")]
    // Efter svaret: lilleslem med fire nøglekort, stop i 5 når der mangler to.
    [InlineData("EK432.E43.K2.D32", "1S P 3S P 4UT P 5C P", "6♠")]
    [InlineData("EDB32.KD43.K2.D3", "1S P 3S P 4UT P 5C P", "5♠")]
    [InlineData("EK432.D43.K2.D32", "1S P 3S P 4UT P 5D P", "5♠")]
    // 4UT efter en svag to: åbneren svarer med hjerter som trumf.
    [InlineData("432.KD8754.43.32", "2H P 4UT P", "5♣")]
    public void Slemmeldinger(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }

    // ---- Fortsættelse ----------------------------------------------------

    [Theory]
    // Makker har inviteret til udgang og jeg har 18 med fordeling: meld den.
    [InlineData("KB54.EKD2.D43.D3", "1H P 1S P 2S P 3S P", "4♠")]
    [InlineData("KB54.EK32.D43.D3", "1H P 1S P 2S P 3S P", "Pas")]
    // Konkurrer til 2♠ med fit og 9 point, når modparten har meldt ind.
    [InlineData("KD2.D432.432.D32", "1C 1S 2C", "2♠")]
    // Ingen konkurrence uden point.
    [InlineData("K32.D432.432.D32", "1C 1S 2C", "Pas")]
    public void Fortsættelse_senere_i_auktionen(string hånd, string forløb, string forventet)
    {
        Kontrollér(hånd, forløb, forventet);
    }
}
