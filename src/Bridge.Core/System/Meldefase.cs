namespace Bridge.Core;

/// <summary>Hvor i meldeforløbet den der skal melde befinder sig.</summary>
public enum Meldefase
{
    /// <summary>Ingen har budt endnu.</summary>
    Åbning,

    /// <summary>Makker har spurgt efter esser med 4UT.</summary>
    SvarPåEsspørgsmål,

    /// <summary>Makker har svaret på mit esspørgsmål.</summary>
    EfterEsssvar,

    /// <summary>Makker åbnede, og jeg har ikke budt endnu.</summary>
    Svar,

    /// <summary>Modparten åbnede, og ingen af os har sagt noget.</summary>
    Indmelding,

    /// <summary>Makker har doblet modpartens åbning og beder mig vælge farve.</summary>
    SvarPåDobling,

    /// <summary>Makker åbnede 1 i farve, og modparten har meldt en farve ind på højst 2-trinnet.</summary>
    SvarEfterIndmelding,

    /// <summary>Jeg har doblet negativt, og makker har meldt igen.</summary>
    EfterEgenNegativDobling,

    /// <summary>Makker åbnede, modparten meldte ind, og makker har genåbnet med kontra.</summary>
    SvarPåGenåbning,

    /// <summary>Jeg åbnede, modparten meldte ind, og makker har doblet negativt.</summary>
    EfterNegativDobling,

    /// <summary>Jeg åbnede, modparten meldte ind, og makker har cuebiddet deres farve.</summary>
    EfterCuebid,

    /// <summary>Jeg åbnede, modparten meldte ind, og auktionen ender lavt: pas, pas.</summary>
    Genåbning,

    /// <summary>Jeg åbnede, og makker har svaret.</summary>
    Genmelding,

    /// <summary>Makker åbnede, jeg svarede, og makker har genmeldt.</summary>
    Svarersgenmelding,

    /// <summary>Alt andet: de senere meldinger.</summary>
    Senere,
}
