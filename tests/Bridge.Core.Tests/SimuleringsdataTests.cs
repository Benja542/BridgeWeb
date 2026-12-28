namespace Bridge.Core.Tests;

public class SimuleringsdataTests
{
    [Fact]
    public void En_simulering_i_bidder_giver_det_samme_som_i_et_stræk()
    {
        var samlet = Simulering.Kør(300, new Random(7));

        var opgørelse = new Simuleringsopgørelse(new Random(7));
        foreach (var bid in new[] { 1, 99, 0, 200 })
        {
            opgørelse.Simulér(bid);
        }

        var iBidder = opgørelse.Resultat();

        Assert.Equal(samlet.AntalSpil, iBidder.AntalSpil);
        Assert.Equal(samlet.Åbningsmeldinger, iBidder.Åbningsmeldinger);
        Assert.Equal(samlet.Slutkontrakter, iBidder.Slutkontrakter);
        Assert.Equal(samlet.HonnørpointFordeling, iBidder.HonnørpointFordeling);
        Assert.Equal(samlet.MeldingerPrSpil, iBidder.MeldingerPrSpil);
    }

    [Fact]
    public void Meldinger_pr_spil_tæller_hvert_spil_én_gang()
    {
        var resultat = Simulering.Kør(300, new Random(42));

        Assert.Equal(resultat.AntalSpil, resultat.MeldingerPrSpil.Sum());
        var gennemsnit = resultat.MeldingerPrSpil.Select((antal, meldinger) => (double)antal * meldinger).Sum() / resultat.AntalSpil;
        Assert.Equal(resultat.GennemsnitligtAntalMeldinger, gennemsnit, 9);
    }

    [Fact]
    public void Kan_gemmes_som_json_og_læses_igen()
    {
        var resultat = Simulering.Kør(200, new Random(3));
        var json = Simuleringsdata.Fra(resultat, 3, new DateOnly(2026, 12, 28)).TilJson();

        var læst = Simuleringsdata.FraJson(json);
        var igen = læst.TilResultat();

        Assert.Equal(3, læst.Frø);
        Assert.Equal(new DateOnly(2026, 12, 28), læst.Lavet);
        Assert.Contains("\"Klør\"", json);
        Assert.Equal(resultat.Åbningsmeldinger, igen.Åbningsmeldinger);
        Assert.Equal(resultat.Slutkontrakter, igen.Slutkontrakter);
        Assert.Equal(resultat.HonnørpointFordeling, igen.HonnørpointFordeling);
        Assert.Equal(resultat.MeldingerPrSpil, igen.MeldingerPrSpil);
        Assert.Equal(resultat.AntalPassetUd, igen.AntalPassetUd);
        Assert.Equal(resultat.GennemsnitligtAntalMeldinger, igen.GennemsnitligtAntalMeldinger);
    }

    [Fact]
    public void Den_gemte_simulering_i_appen_kan_læses_og_stemmer()
    {
        var sti = Path.Combine(Roden(), "src", "Bridge.Web", "wwwroot", "data", "simulering.json");
        var data = Simuleringsdata.FraJson(File.ReadAllText(sti));
        var resultat = data.TilResultat();

        Assert.Equal(100_000, data.AntalSpil);
        Assert.Equal(data.AntalSpil, resultat.Slutkontrakter.Sum(t => t.Antal));
        Assert.Equal(data.AntalSpil, resultat.Åbningsmeldinger.Sum(t => t.Antal));
        Assert.Equal(data.AntalSpil, resultat.MeldingerPrSpil.Sum());
        Assert.Equal(4 * data.AntalSpil, resultat.HonnørpointFordeling.Sum());
        Assert.Equal(data.AntalPassetUd, resultat.Slutkontrakter.Where(t => t.Nøgle.ErPassetUd).Sum(t => t.Antal));
    }

    private static string Roden()
    {
        for (var mappe = new DirectoryInfo(AppContext.BaseDirectory); mappe is not null; mappe = mappe.Parent)
        {
            if (File.Exists(Path.Combine(mappe.FullName, "Bridge.sln")))
            {
                return mappe.FullName;
            }
        }

        throw new DirectoryNotFoundException("Fandt ikke Bridge.sln.");
    }
}
