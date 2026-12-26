namespace Bridge.Core.Tests;

/// <summary>
/// Bygger hænder fra en kort tekst så testene kan læses. Farverne skrives i
/// rækkefølgen spar, hjerter, ruder, klør adskilt af punktum, fx
/// <c>"EK432.KD5.B76.2"</c>. Både danske (E K D B) og engelske (A K Q J)
/// bogstaver forstås, og både T og 10 for tieren.
/// </summary>
public static class Hænder
{
    public static Hånd Fra(string tekst)
    {
        var farver = tekst.Split('.');

        if (farver.Length != 4)
        {
            throw new ArgumentException(
                $"En hånd skrives som fire farver adskilt af punktum — fik '{tekst}'.", nameof(tekst));
        }

        // Teksten går fra spar og nedad; enum'en går fra klør og opad.
        var rækkefølge = new[] { Farve.Spar, Farve.Hjerter, Farve.Ruder, Farve.Klør };
        var kort = new List<Kort>();

        for (int i = 0; i < 4; i++)
        {
            foreach (var værdi in Værdier(farver[i]))
            {
                kort.Add(new Kort(rækkefølge[i], værdi));
            }
        }

        if (kort.Count != 13)
        {
            throw new ArgumentException($"En hånd har tretten kort — '{tekst}' har {kort.Count}.", nameof(tekst));
        }

        return new Hånd(kort);
    }

    private static IEnumerable<KortVærdi> Værdier(string farve)
    {
        for (int i = 0; i < farve.Length; i++)
        {
            // "10" fylder to tegn; "T" er den korte form.
            if (farve[i] == '1' && i + 1 < farve.Length && farve[i + 1] == '0')
            {
                i++;
                yield return KortVærdi.Ti;
                continue;
            }

            yield return char.ToUpperInvariant(farve[i]) switch
            {
                'E' or 'A' => KortVærdi.Es,
                'K' => KortVærdi.Konge,
                'D' or 'Q' => KortVærdi.Dame,
                'B' or 'J' => KortVærdi.Knægt,
                'T' => KortVærdi.Ti,
                '9' => KortVærdi.Ni,
                '8' => KortVærdi.Otte,
                '7' => KortVærdi.Syv,
                '6' => KortVærdi.Seks,
                '5' => KortVærdi.Fem,
                '4' => KortVærdi.Fire,
                '3' => KortVærdi.Tre,
                '2' => KortVærdi.To,
                var andet => throw new ArgumentException($"Ukendt kort '{andet}'."),
            };
        }
    }

    /// <summary>Systemets melding på en hånd i en given meldesituation.</summary>
    public static Melding Melder(string hånd, params string[] forudgåendeMeldinger)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in forudgåendeMeldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return Meldesystem.Foreslå(auktion, Fra(hånd)).Melding;
    }

    /// <summary>Systemets melding med en given zone. Nord er giver, så den der melder, afgør hvem der er i zonen.</summary>
    public static Melding MelderIZone(Zone zone, string hånd, params string[] forudgåendeMeldinger)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in forudgåendeMeldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return Meldesystem.Foreslå(auktion, Fra(hånd), zone).Melding;
    }

    /// <summary>Forklaringen bag systemets melding.</summary>
    public static string Forklaring(string hånd, params string[] forudgåendeMeldinger)
    {
        var auktion = new Auktion(Position.Nord);

        foreach (var melding in forudgåendeMeldinger)
        {
            auktion.Meld(Meldinger.Fra(melding));
        }

        return Meldesystem.Foreslå(auktion, Fra(hånd)).Forklaring;
    }
}

/// <summary>Læser meldinger skrevet kort, fx "1S", "2UT", "P", "X".</summary>
public static class Meldinger
{
    public static Melding Fra(string tekst)
    {
        tekst = tekst.Trim();

        return tekst.ToUpperInvariant() switch
        {
            "P" or "PAS" or "PASS" => Melding.Pas,
            "X" or "KONTRA" or "DBL" => Melding.Kontra,
            "XX" or "REDOBLING" or "RDBL" => Melding.Redobling,
            _ => Bud(tekst),
        };
    }

    private static Melding Bud(string tekst)
    {
        int trin = tekst[0] - '0';
        string farve = tekst[1..].ToUpperInvariant();

        return Melding.Bud(trin, farve switch
        {
            "C" or "K" or "KL" or "♣" => Farve.Klør,
            "D" or "R" or "RU" or "♦" => Farve.Ruder,
            "H" or "HJ" or "♥" => Farve.Hjerter,
            "S" or "SP" or "♠" => Farve.Spar,
            "N" or "NT" or "UT" => Farve.UT,
            _ => throw new ArgumentException($"Ukendt farve '{farve}' i '{tekst}'."),
        });
    }
}
