namespace Bridge.Core;

/// <summary>
/// Kontrakten set fra kortspillets side: trin, farve, hvem der er spilfører og
/// om der er doblet. Udledes af meldingerne med <see cref="Fra"/>.
/// </summary>
public readonly record struct Spilkontrakt(int Trin, Farve Farve, Position Spilfører, Dobling Dobling)
{
    /// <summary>Makkeren til spilføreren, som lægger sine kort frem som blind.</summary>
    public Position Blind => Spilfører.Makker();

    /// <summary>Spilleren til venstre for spilføreren, som skal spille ud.</summary>
    public Position Udspiller => Spilfører.Næste();

    /// <summary>Trumffarven, eller null i utrumf.</summary>
    public Farve? Trumf => Farve == Farve.UT ? null : Farve;

    /// <summary>Hvor mange stik spilføreren skal have for at gå hjem.</summary>
    public int Krævet => Trin + 6;

    public bool ErSpilfører(Position position) => position.SammeSide(Spilfører);

    /// <summary>Kontrakten som den skrives, fx "4♥" eller "3UT X".</summary>
    public string Tekst => $"{Trin}{Farve.Symbol()}{Dobling switch
    {
        Dobling.Kontret => " X",
        Dobling.Redoblet => " XX",
        _ => "",
    }}";

    public override string ToString() => $"{Tekst} af {Spilfører.Navn()}";

    /// <summary>
    /// Kontrakten efter en auktion: sidste bud, doblingsgraden til sidst, og
    /// spilfører er den i parret der først meldte farven. Null hvis der ikke er budt.
    /// </summary>
    public static Spilkontrakt? Fra(Auktion auktion)
    {
        if (auktion.SidsteBud is not { } sidste)
        {
            return null;
        }

        var spilfører = auktion.Poster
            .First(p => p.Melding.ErBud
                && p.Melding.Farve == sidste.Melding.Farve
                && p.Position.SammeSide(sidste.Position))
            .Position;

        var dobling = auktion.ErRedoblet
            ? Dobling.Redoblet
            : auktion.ErKontret ? Dobling.Kontret : Dobling.Ingen;

        return new Spilkontrakt(sidste.Melding.Trin, sidste.Melding.Farve, spilfører, dobling);
    }
}
