namespace Bridge.Core.Tests;

/// <summary>
/// Systemet skal kunne melde et hvilket som helst spil færdigt uden at gå i stå
/// eller sige noget ulovligt. Det testes ved at køre mange tilfældige spil.
/// </summary>
public class MeldemaskineTests
{
    private const int AntalSpil = 3000;

    [Fact]
    public void Alle_spil_bliver_meldt_færdige()
    {
        var tilfældig = new Random(20260810);

        for (int i = 0; i < AntalSpil; i++)
        {
            var givning = Kortgiver.Giv(tilfældig);
            var forløb = Meldemaskine.Meld(givning);

            Assert.True(forløb.Auktion.ErSluttet, $"Spil {i} blev ikke meldt færdigt.");
        }
    }

    [Fact]
    public void Hver_melding_er_lovlig_når_den_afgives()
    {
        var tilfældig = new Random(31415);

        for (int i = 0; i < AntalSpil; i++)
        {
            var givning = Kortgiver.Giv(tilfældig);
            var forløb = Meldemaskine.Meld(givning);

            // Meldingerne spilles om én for én på en tom auktion; hver eneste
            // skal være lovlig på det tidspunkt den blev afgivet.
            var kontrol = new Auktion(givning.Giver);

            foreach (var post in forløb.Auktion.Poster)
            {
                Assert.True(kontrol.ErLovlig(post.Melding),
                    $"Spil {i}: {post.Melding} var ikke lovlig.");
                kontrol.Meld(post.Melding);
            }
        }
    }

    [Fact]
    public void Hver_melding_har_en_begrundelse()
    {
        var tilfældig = new Random(2718);

        for (int i = 0; i < 200; i++)
        {
            var forløb = Meldemaskine.Meld(Kortgiver.Giv(tilfældig));

            Assert.Equal(forløb.Auktion.Antal, forløb.Forklaringer.Count);
            Assert.All(forløb.Forklaringer, f => Assert.False(string.IsNullOrWhiteSpace(f.Forklaring)));
        }
    }

    [Fact]
    public void En_auktion_der_ikke_er_passet_ud_ender_i_en_kontrakt()
    {
        var tilfældig = new Random(161803);

        for (int i = 0; i < AntalSpil; i++)
        {
            var forløb = Meldemaskine.Meld(Kortgiver.Giv(tilfældig));
            var auktion = forløb.Auktion;

            if (auktion.ErPassetUd)
            {
                Assert.Null(auktion.Kontrakt);
            }
            else
            {
                Assert.NotNull(auktion.Kontrakt);
                Assert.InRange(auktion.Kontrakt!.Value.Trin, 1, 7);
            }
        }
    }

    [Fact]
    public void Meldingerne_løber_ikke_løbsk()
    {
        var tilfældig = new Random(577215);
        int længste = 0;

        for (int i = 0; i < AntalSpil; i++)
        {
            var forløb = Meldemaskine.Meld(Kortgiver.Giv(tilfældig));
            længste = Math.Max(længste, forløb.Auktion.Antal);
        }

        // En auktion på over tyve meldinger er et tegn på at to regler
        // overbyder hinanden i ring.
        Assert.True(længste <= 20, $"Den længste auktion blev på {længste} meldinger.");
    }

    [Theory]
    [InlineData(101)]
    [InlineData(202)]
    [InlineData(303)]
    public void Reglerne_foreslår_aldrig_et_ulovligt_bud(int frø)
    {
        var tilfældig = new Random(frø);
        var tvungne = new List<string>();

        for (int i = 0; i < 2000; i++)
        {
            var givning = Kortgiver.Giv(tilfældig);
            var forløb = Meldemaskine.Meld(givning);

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
    public void De_fleste_spil_bliver_ikke_passet_ud()
    {
        // Med fire tilfældige hænder har mindst én næsten altid en åbning.
        var resultat = Simulering.Kør(2000, new Random(11235));

        Assert.InRange(resultat.AndelPassetUd, 0.0, 0.25);
    }

    [Fact]
    public void Honnørpointfordelingen_tæller_alle_fire_hænder()
    {
        var resultat = Simulering.Kør(300, new Random(42));

        Assert.Equal(4 * resultat.AntalSpil, resultat.HonnørpointFordeling.Sum());
        Assert.Equal(resultat.AntalSpil, resultat.Slutkontrakter.Sum(t => t.Antal));
    }

    [Fact]
    public void Slutkontrakter_er_data_og_passet_ud_har_ingen_bud()
    {
        var resultat = Simulering.Kør(300, new Random(42));

        Assert.All(resultat.Slutkontrakter, t =>
            Assert.Equal(t.Nøgle.ErPassetUd, t.Nøgle.Spilfører is null));
        Assert.Equal(resultat.AntalPassetUd,
            resultat.Slutkontrakter.Where(t => t.Nøgle.ErPassetUd).Sum(t => t.Antal));
    }
}
