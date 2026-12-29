namespace Bridge.Core;

/// <summary>Dommen over kontrakten: var den rigtig, og hvad kostede den i snit, hvis ikke.</summary>
public sealed record Kontraktdom(bool Rigtig, string Tekst, int TabtePoint)
{
    /// <summary>
    /// Vurderer den spillede kontrakt mod den bedste for nord/syd. Forskellen skal være større end
    /// to standardfejl, før kontrakten kaldes forkert. <paramref name="egen"/> er null, når spillet er passet ud.
    /// </summary>
    public static Kontraktdom Bedøm(Kontraktudfald bedst, Kontraktudfald? egen, double middel, double standardfejl)
    {
        bool viSpillede = egen is { } e && e.Kontrakt.Spilfører.SammeSide(Position.Syd);
        double vores = egen?.Forventet ?? 0;
        double margen = 2 * standardfejl;

        if (egen is { } x && x.Kontrakt == bedst.Kontrakt)
        {
            return new(true, "Ja. Det er den bedste kontrakt for jer.", 0);
        }

        if (!viSpillede && (middel <= margen || bedst.Forventet <= vores))
        {
            return new(true, "Ja. Det var rigtigt at lade modparten spille.", 0);
        }

        if (viSpillede && bedst.Forventet < 0 && vores < 0)
        {
            int tabt = (int)Math.Round(-vores);
            return new(false, $"Nej. Ingen af jeres kontrakter gav plus, så det var bedre at passe ({tabt} point).", tabt);
        }

        if (Math.Abs(middel) <= margen)
        {
            return new(true, $"Ja. {bedst.Kontrakt} er omtrent lige så god som jeres.", 0);
        }

        if (middel < 0)
        {
            return new(true, "Ja. Jeres kontrakt er den bedste.", 0);
        }

        int point = (int)Math.Round(middel);
        return new(false,
            $"Nej. {bedst.Kontrakt} går hjem {Math.Round(bedst.Hjemme * 100)} ud af 100 gange og giver i snit {point} point mere.",
            point);
    }
}
