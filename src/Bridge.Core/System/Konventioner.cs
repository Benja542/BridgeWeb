namespace Bridge.Core;

/// <summary>
/// De aftalte sekvenser. Spørges før de generelle regler; null betyder at ingen
/// konvention gælder, og så afgør meldefasen.
/// </summary>
public static class Konventioner
{
    public static Meldingsforslag? Vælg(Meldekontekst k)
    {
        if (k.IngenHarÅbnet)
        {
            return null;
        }

        if (!k.ViÅbnede)
        {
            return Tofarver.Fortsæt(k) ?? SvarPåIndmelding.Vælg(k);
        }

        if (k.Uforstyrret is not { } v)
        {
            // En dobling fra modparten ændrer ikke vores eget forløb efter UT og invitationer.
            if (!k.ModpartHarBudt)
            {
                List<Melding> egne =
                [
                    .. k.Auktion.Poster.Where(p => p.Position.SammeSide(k.Mig) && !p.Melding.ErPas).Select(p => p.Melding),
                ];

                if ((UtForløb.Åbner(k, egne) ?? Invitationer.Vælg(k, egne)) is { } videre)
                {
                    return videre;
                }
            }

            return Tofarver.SvarImod(k);
        }

        return Splinter.Åbner(k, v)
            ?? Kontrolmeldinger.Vælg(k, v)
            ?? Udgangsforsøg.Vælg(k, v)
            ?? FjerdeFarve.Vælg(k, v)
            ?? Checkback.Vælg(k, v)
            ?? UtForløb.Åbner(k, v)
            ?? Invitationer.Vælg(k, v);
    }
}
