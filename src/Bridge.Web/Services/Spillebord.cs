using Bridge.Core;

namespace Bridge.Web.Services;

/// <summary>
/// Det spil der ligger på bordet lige nu, meldt færdigt af systemet. Bordet
/// starter tomt — der deles først kort ud når brugeren beder om det. Spillet
/// bestemmes af et nummer (seed) og en giver, så det kan deles og gentages.
/// Meldingerne afsløres én ad gangen, eller alle på én gang.
/// </summary>
public sealed class Spillebord
{
    private const int StørsteSeed = 999_999;

    private Auktion? vistAuktion;

    public Kortgivning? Givning { get; private set; }

    public Meldeforløb? Forløb { get; private set; }

    /// <summary>Spilnummeret, så det samme spil kan gives igen.</summary>
    public int? Seed { get; private set; }

    /// <summary>Hvem brugeren vil have som giver; <c>null</c> er tilfældig.</summary>
    public Position? GiverValg { get; set; }

    /// <summary>Hvor mange af forløbets meldinger der er afsløret.</summary>
    public int Vist { get; private set; }

    public int AntalGivneSpil { get; private set; }

    public bool HarKort => Givning is not null;

    /// <summary>Den auktion der er afsløret indtil nu.</summary>
    public Auktion? Auktion => vistAuktion;

    public Kontrakt? Kontrakt => Forløb is not null && ErFærdigmeldt ? Forløb.Kontrakt : null;

    public int Antal => Forløb?.Auktion.Antal ?? 0;

    public bool ErFærdigmeldt => Forløb is not null && Vist >= Antal;

    public static string Bogstav(Position position) => position switch
    {
        Position.Nord => "N",
        Position.Øst => "Ø",
        Position.Syd => "S",
        _ => "V",
    };

    public static Position? LæsBogstav(string? tekst) => tekst?.Trim().ToUpperInvariant() switch
    {
        "N" => Position.Nord,
        "Ø" or "O" => Position.Øst,
        "S" => Position.Syd,
        "V" => Position.Vest,
        _ => null,
    };

    public static string ZoneKode(Zone zone) => zone switch
    {
        Zone.NordSyd => "ns",
        Zone.ØstVest => "øv",
        Zone.Alle => "alle",
        _ => "ingen",
    };

    public static Zone? LæsZone(string? tekst) => tekst?.Trim().ToLowerInvariant() switch
    {
        "ingen" => Zone.Ingen,
        "ns" => Zone.NordSyd,
        "øv" or "ov" => Zone.ØstVest,
        "alle" => Zone.Alle,
        _ => null,
    };

    /// <summary>Læser et spilnummer fra adressen; <c>null</c> hvis det ikke er et helt tal fra 1 og op.</summary>
    public static int? LæsSeed(string? tekst) =>
        int.TryParse(tekst?.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var seed)
        && seed is >= 1 and <= StørsteSeed
            ? seed
            : null;

    public static int NytSeed() => Random.Shared.Next(1, StørsteSeed + 1);

    /// <summary>Zonen på spillets bridgemappe: det en mappe uden særligt valg har.</summary>
    public static Zone MappensZone(int seed) => Zoner.ForMappe(Zoner.Mappenummer(seed));

    /// <summary>Zonen brugeren vil have; <c>null</c> følger bridgemappen.</summary>
    public Zone? ZoneValg { get; set; }

    /// <summary>Zonen for spillet på bordet.</summary>
    public Zone Zone { get; private set; }

    /// <summary>Bridgemappens nummer (1-16) for spillet på bordet.</summary>
    public int? Mappe => Seed is { } seed ? Zoner.Mappenummer(seed) : null;

    public void GivNyeKort()
    {
        int seed = NytSeed();
        Giv(seed, GiverValg ?? Zoner.GiverForMappe(Zoner.Mappenummer(seed)), ZoneValg);
    }

    /// <summary>Giver præcis det samme spil igen: samme seed, giver og zone.</summary>
    public void GentagSpil()
    {
        if (Seed is { } seed && Givning is { } givning)
        {
            Giv(seed, givning.Giver, Zone);
            AntalGivneSpil--;
        }
    }

    /// <summary>Giver spillet med en anden zone; meldingerne begynder forfra.</summary>
    public void SkiftZone(Zone zone)
    {
        if (Seed is { } seed && Givning is { } givning)
        {
            Giv(seed, givning.Giver, zone);
            AntalGivneSpil--;
        }
    }

    /// <summary>Giver spillet; uden zone bruges bridgemappens.</summary>
    public void Giv(int seed, Position giver, Zone? zone = null)
    {
        var givning = Kortgiver.Giv(seed, giver);

        Seed = seed;
        Zone = zone ?? MappensZone(seed);
        Givning = givning;
        Forløb = Meldemaskine.Meld(givning, Zone);
        Vist = 0;
        AntalGivneSpil++;
        BygVistAuktion();
    }

    /// <summary>Melder én melding mere, med begrundelse.</summary>
    public void NæsteMelding()
    {
        if (Forløb is not null && Vist < Antal)
        {
            Vist++;
            BygVistAuktion();
        }
    }

    public void MeldResten()
    {
        if (Forløb is not null)
        {
            Vist = Antal;
            BygVistAuktion();
        }
    }

    public void RydBordet()
    {
        Givning = null;
        Forløb = null;
        Seed = null;
        Vist = 0;
        vistAuktion = null;
    }

    private void BygVistAuktion()
    {
        var auktion = new Auktion(Givning!.Giver);

        for (int i = 0; i < Vist; i++)
        {
            auktion.Meld(Forløb!.Auktion.Poster[i].Melding);
        }

        vistAuktion = auktion;
    }
}
