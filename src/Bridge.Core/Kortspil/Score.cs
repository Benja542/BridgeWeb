namespace Bridge.Core;

/// <summary>Duplikatscore for ét spillet spil.</summary>
public static class Score
{
    /// <summary>
    /// Point set fra spilførerens side: positive hvis kontrakten er hjemme,
    /// negative hvis den er sat (så går pointene til forsvaret).
    /// </summary>
    public static int Beregn(Spilkontrakt kontrakt, int stik, bool iZonen)
    {
        if (stik is < 0 or > 13)
        {
            throw new ArgumentOutOfRangeException(nameof(stik), stik, "Et spil har 0-13 stik.");
        }

        int faktor = kontrakt.Dobling switch
        {
            Dobling.Kontret => 2,
            Dobling.Redoblet => 4,
            _ => 1,
        };

        return stik >= kontrakt.Krævet
            ? Hjemme(kontrakt, stik - kontrakt.Krævet, faktor, iZonen)
            : -Bet(kontrakt.Krævet - stik, faktor, iZonen);
    }

    private static int Hjemme(Spilkontrakt kontrakt, int overstik, int faktor, bool iZonen)
    {
        int pointPrStik = kontrakt.Farve.ErMinor() ? 20 : 30;
        int grundpoint = kontrakt.Trin * pointPrStik + (kontrakt.Farve == Farve.UT ? 10 : 0);
        int kontraktpoint = grundpoint * faktor;

        int sum = kontraktpoint;

        // Delkontrakt 50, udgang (100 point eller mere i kontraktpoint) 300/500.
        sum += kontraktpoint >= 100 ? (iZonen ? 500 : 300) : 50;

        sum += kontrakt.Trin switch
        {
            6 => iZonen ? 750 : 500,
            7 => iZonen ? 1500 : 1000,
            _ => 0,
        };

        sum += kontrakt.Dobling switch
        {
            Dobling.Kontret => 50,
            Dobling.Redoblet => 100,
            _ => 0,
        };

        sum += overstik * kontrakt.Dobling switch
        {
            Dobling.Kontret => iZonen ? 200 : 100,
            Dobling.Redoblet => iZonen ? 400 : 200,
            _ => pointPrStik,
        };

        return sum;
    }

    private static int Bet(int stik, int faktor, bool iZonen)
    {
        if (faktor == 1)
        {
            return stik * (iZonen ? 100 : 50);
        }

        // Tabellen for doblet; redoblet er det dobbelte.
        int doblet = iZonen
            ? 200 + 300 * (stik - 1)
            : stik <= 3 ? 200 * stik - 100 : 500 + 300 * (stik - 3);

        return doblet * (faktor / 2);
    }
}

/// <summary>Udfaldet af et spillet spil, klar til at blive vist.</summary>
public readonly record struct Spilresultat(Spilkontrakt Kontrakt, int Stik, bool IZonen)
{
    public bool ErHjem => Stik >= Kontrakt.Krævet;

    public int Overstik => Math.Max(0, Stik - Kontrakt.Krævet);

    public int Understik => Math.Max(0, Kontrakt.Krævet - Stik);

    /// <summary>Point set fra spilførerens side (negative når kontrakten er sat).</summary>
    public int Point => Score.Beregn(Kontrakt, Stik, IZonen);

    /// <summary>Den side der får pointene.</summary>
    public string Vinderside => ErHjem == Kontrakt.Spilfører.SammeSide(Position.Nord)
        ? "nord/syd"
        : "øst/vest";

    /// <summary>Fx "4♥ af syd: 10 stik – hjem, +420 til nord/syd".</summary>
    public string Tekst
    {
        get
        {
            string udfald = ErHjem
                ? Overstik == 0 ? "hjem" : $"hjem med {Overstik} overstik"
                : $"{Understik} ned";

            return $"{Kontrakt.Tekst} af {Kontrakt.Spilfører.Navn().ToLowerInvariant()}: "
                + $"{Stik} stik – {udfald}, +{Math.Abs(Point)} til {Vinderside}";
        }
    }
}
