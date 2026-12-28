namespace Bridge.Core;

/// <summary>Spil til udspilstræning: systemet melder alle fire, og en bestemt plads skal spille ud.</summary>
public static class Udspilsquiz
{
    /// <summary>
    /// Systemets auktion for spillet, hvis den ender i en kontrakt, hvor <paramref name="udspiller"/>
    /// skal spille ud; ellers null.
    /// </summary>
    public static Auktion? Auktion(Kortgivning givning, Zone zone, Position udspiller = Position.Syd)
    {
        var auktion = Meldemaskine.Meld(givning, zone).Auktion;

        return auktion is { ErSluttet: true, ErPassetUd: false }
            && Spilkontrakt.Fra(auktion) is { } kontrakt
            && kontrakt.Udspiller == udspiller
                ? auktion
                : null;
    }

    /// <summary>Var udspillet lige så godt som det bedste i procent og stik?</summary>
    public static bool ErGodt(Procentvurdering vurdering, Kort udspil) =>
        vurdering.For(udspil) is { } valgt
        && valgt.Andel >= vurdering.Bedste.Andel - 0.03
        && valgt.Stik >= vurdering.Bedste.Stik - 0.15;
}
