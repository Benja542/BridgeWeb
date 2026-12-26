namespace Bridge.Core;

/// <summary>En melding sammen med hvem der afgav den.</summary>
public readonly record struct Meldingspost(Position Position, Melding Melding);

/// <summary>
/// Meldeforløbet. Holder styr på hvis tur det er, hvad der lovligt kan meldes,
/// hvornår meldingerne er slut, og hvilken kontrakt der endte med at stå.
/// </summary>
public sealed class Auktion
{
    private readonly List<Meldingspost> poster = [];

    public Auktion(Position giver = Position.Nord)
    {
        Giver = giver;
    }

    /// <summary>Den der melder først.</summary>
    public Position Giver { get; }

    public IReadOnlyList<Meldingspost> Poster => poster;

    public int Antal => poster.Count;

    /// <summary>Hvem der skal melde nu. Meningsløs når meldingerne er slut.</summary>
    public Position ITur => (Position)(((int)Giver + poster.Count) % 4);

    /// <summary>Sidste egentlige bud, hvis der er afgivet et.</summary>
    public Meldingspost? SidsteBud
    {
        get
        {
            for (int i = poster.Count - 1; i >= 0; i--)
            {
                if (poster[i].Melding.ErBud)
                {
                    return poster[i];
                }
            }

            return null;
        }
    }

    /// <summary>Sidste melding der ikke var pas.</summary>
    public Meldingspost? SidsteRigtigeMelding
    {
        get
        {
            for (int i = poster.Count - 1; i >= 0; i--)
            {
                if (!poster[i].Melding.ErPas)
                {
                    return poster[i];
                }
            }

            return null;
        }
    }

    public bool ErKontret => SidsteRigtigeMelding?.Melding.Type == Meldingstype.Kontra;

    public bool ErRedoblet => SidsteRigtigeMelding?.Melding.Type == Meldingstype.Redobling;

    /// <summary>
    /// Meldingerne er slut efter tre pas i træk oven på et bud — eller efter fire
    /// pas fra start, hvor spillet er passet ud.
    /// </summary>
    public bool ErSluttet
    {
        get
        {
            if (SidsteBud is null)
            {
                return poster.Count >= 4;
            }

            return poster.Count >= 4 && poster.TakeLast(3).All(p => p.Melding.ErPas);
        }
    }

    /// <summary>Alle fire passede — der bliver ikke spillet.</summary>
    public bool ErPassetUd => ErSluttet && SidsteBud is null;

    public bool ErLovlig(Melding melding)
    {
        if (ErSluttet)
        {
            return false;
        }

        switch (melding.Type)
        {
            case Meldingstype.Pas:
                return true;

            case Meldingstype.Bud:
                return SidsteBud is not { } sidste || melding > sidste.Melding;

            case Meldingstype.Kontra:
                // Der kontres kun et bud fra modparten, og kun hvis det ikke
                // allerede er kontret.
                return SidsteRigtigeMelding is { } rigtig
                    && rigtig.Melding.ErBud
                    && !rigtig.Position.SammeSide(ITur);

            case Meldingstype.Redobling:
                return SidsteRigtigeMelding is { } kontra
                    && kontra.Melding.Type == Meldingstype.Kontra
                    && !kontra.Position.SammeSide(ITur);

            default:
                return false;
        }
    }

    public IEnumerable<Melding> LovligeMeldinger()
    {
        if (ErSluttet)
        {
            yield break;
        }

        yield return Melding.Pas;

        if (ErLovlig(Melding.Kontra))
        {
            yield return Melding.Kontra;
        }

        if (ErLovlig(Melding.Redobling))
        {
            yield return Melding.Redobling;
        }

        foreach (var bud in Melding.AlleBud().Where(ErLovlig))
        {
            yield return bud;
        }
    }

    public void Meld(Melding melding)
    {
        if (!ErLovlig(melding))
        {
            throw new InvalidOperationException($"{melding} er ikke en lovlig melding her.");
        }

        poster.Add(new Meldingspost(ITur, melding));
    }

    /// <summary>Meldingerne fra én spiller, i rækkefølge.</summary>
    public IEnumerable<Melding> Fra(Position position) =>
        poster.Where(p => p.Position == position).Select(p => p.Melding);

    /// <summary>Har spilleren afgivet mindst ét bud?</summary>
    public bool HarBudt(Position position) => Fra(position).Any(m => m.ErBud);

    /// <summary>
    /// Den side der åbnede meldingerne — den første der afgav et bud. Null hvis
    /// ingen har åbnet endnu.
    /// </summary>
    public Position? Åbner => poster.FirstOrDefault(p => p.Melding.ErBud) is { Melding.ErBud: true } post
        ? post.Position
        : null;

    /// <summary>Meldingerne fordelt på runder, så de kan sættes i et skema.</summary>
    public IEnumerable<IReadOnlyList<Meldingspost?>> Runder()
    {
        var række = new List<Meldingspost?>();

        // Første runde starter hos giver; pladserne før giver står tomme.
        for (int i = 0; i < (int)Giver; i++)
        {
            række.Add(null);
        }

        foreach (var post in poster)
        {
            række.Add(post);
            if (række.Count == 4)
            {
                yield return række;
                række = [];
            }
        }

        if (række.Count > 0)
        {
            while (række.Count < 4)
            {
                række.Add(null);
            }

            yield return række;
        }
    }

    /// <summary>Kontrakten når meldingerne er slut. Null hvis der ikke er budt.</summary>
    public Kontrakt? Kontrakt
    {
        get
        {
            if (SidsteBud is not { } sidste)
            {
                return null;
            }

            // Spilfører er den af de to makkere der først nævnte farven.
            var spilfører = poster
                .First(p => p.Melding.ErBud
                    && p.Melding.Farve == sidste.Melding.Farve
                    && p.Position.SammeSide(sidste.Position))
                .Position;

            var dobling = ErRedoblet
                ? Dobling.Redoblet
                : ErKontret ? Dobling.Kontret : Dobling.Ingen;

            return new Kontrakt(sidste.Melding.Trin, sidste.Melding.Farve, spilfører, dobling);
        }
    }

    public Auktion Kopi()
    {
        var kopi = new Auktion(Giver);
        kopi.poster.AddRange(poster);
        return kopi;
    }
}

public enum Dobling
{
    Ingen,
    Kontret,
    Redoblet,
}

public readonly record struct Kontrakt(int Trin, Farve Farve, Position Spilfører, Dobling Dobling)
{
    public override string ToString()
    {
        string dobling = Dobling switch
        {
            Dobling.Kontret => " X",
            Dobling.Redoblet => " XX",
            _ => "",
        };

        return $"{Trin}{Farve.Symbol()}{dobling} af {Spilfører.Navn()}";
    }
}
