namespace Bridge.Core;

/// <summary>
/// Et interval af honnørpoint. Uden øvre grænse læses det som "Min+".
/// </summary>
public readonly record struct Pointinterval(int Min, int? Max = null)
{
    public static Pointinterval Fra(int min) => new(min);

    public bool Rummer(int point) => point >= Min && (Max is not { } max || point <= max);

    /// <summary>Intervallet som i reglerne: "15-17" eller "13+".</summary>
    public override string ToString() => Max is { } max ? $"{Min}-{max}" : $"{Min}+";
}

/// <summary>Hvor stærk en svarer er over for en åbning på 1-trinnet i farve.</summary>
public enum Svarstyrke
{
    ForSvag,
    Svag,
    Inviterende,
    Udgang,
}

/// <summary>Hvor meget åbneren har vist med sin anden melding.</summary>
public enum Genmeldingsstyrke
{
    Minimum,
    Mellem,
    Stærk,
}

/// <summary>
/// Alle pointgrænser i meldesystemet samlet ét sted. Reglerne i System/* og
/// beskrivelsen af dem på Meldelogik-siden læser tallene herfra, så koden og
/// dokumentationen ikke kan komme til at sige hver sin ting.
/// </summary>
public static class Grænser
{
    // ---- Åbning ----------------------------------------------------------

    /// <summary>Åbning på 1-trinnet i farve (eller 1UT/2UT med jævn hånd i intervallet).</summary>
    public static readonly Pointinterval Åbning = Pointinterval.Fra(12);

    /// <summary>Med 10-11 HP åbnes der, hvis regel om 20 er opfyldt.</summary>
    public const int ReglenOm20Mindst = 10;

    /// <summary>Point plus de to længste farver skal give mindst så meget.</summary>
    public const int ReglenOm20Sum = 20;

    /// <summary>Det en åbning på 1-trinnet i farve viser; stærkere hænder åbner 2♣.</summary>
    public static readonly Pointinterval ÅbningIFarve = new(12, 21);

    public static readonly Pointinterval EtUt = new(15, 17);

    public static readonly Pointinterval ToUt = new(20, 21);

    /// <summary>2♣ er kravåbning.</summary>
    public static readonly Pointinterval ToKlør = Pointinterval.Fra(22);

    /// <summary>Svag to og spærreåbninger.</summary>
    public static readonly Pointinterval Spærring = new(5, 10);

    // ---- Svar på en åbning på 1-trinnet i farve ---------------------------

    public static readonly Pointinterval SvarSvag = new(6, 9);

    public static readonly Pointinterval SvarInviterende = new(10, 12);

    public static readonly Pointinterval SvarUdgang = Pointinterval.Fra(13);

    /// <summary>Svareren melder 2UT (jævn, inviterende) med 10-12.</summary>
    public static readonly Pointinterval SvarToUt = new(10, 12);

    /// <summary>Stenbergs 2UT: udgangskrav med ægte støtte i majoren.</summary>
    public static readonly Pointinterval Stenberg = Pointinterval.Fra(13);

    public static Svarstyrke SvarstyrkeFor(int point) => point switch
    {
        _ when SvarUdgang.Rummer(point) => Svarstyrke.Udgang,
        _ when SvarInviterende.Rummer(point) => Svarstyrke.Inviterende,
        _ when SvarSvag.Rummer(point) => Svarstyrke.Svag,
        _ => Svarstyrke.ForSvag,
    };

    // ---- Svar på 1UT (15-17) ----------------------------------------------

    public static readonly Pointinterval EtUtStorslem = Pointinterval.Fra(22);

    public static readonly Pointinterval EtUtLilleslem = Pointinterval.Fra(18);

    /// <summary>Stayman kræver mindst 8.</summary>
    public static readonly Pointinterval EtUtStayman = Pointinterval.Fra(8);

    /// <summary>2UT inviterer.</summary>
    public static readonly Pointinterval EtUtInvitation = new(8, 9);

    /// <summary>4UT er kvantitativ.</summary>
    public static readonly Pointinterval EtUtKvantitativ = new(16, 17);

    /// <summary>3UT. Med flere point er kvantitativ eller slem tjekket først.</summary>
    public static readonly Pointinterval EtUtUdgang = new(10, 15);

    // ---- Svar på 2UT (20-21) ----------------------------------------------

    public static readonly Pointinterval ToUtLilleslem = Pointinterval.Fra(13);

    /// <summary>3UT og Stayman. Med færre end 4 point passes der.</summary>
    public static readonly Pointinterval ToUtUdgang = new(4, 12);

    // ---- Svar på 2♣ --------------------------------------------------------

    /// <summary>Positivt svar med en god femfarve; 2♦ er afventende og lover intet.</summary>
    public static readonly Pointinterval PositivtSvar = Pointinterval.Fra(8);

    // ---- Svar på svag to og spærreåbning -----------------------------------

    /// <summary>Slemforsøg med 4UT, hvis der også er støtte.</summary>
    public static readonly Pointinterval SpærSlem = Pointinterval.Fra(20);

    /// <summary>Udgang i majoren eller 3UT.</summary>
    public static readonly Pointinterval SpærUdgang = new(15, 19);

    /// <summary>Spærrende hævning.</summary>
    public static readonly Pointinterval SpærHævning = new(0, 12);

    // ---- Åbnerens genmelding ----------------------------------------------

    public static readonly Pointinterval GenmeldingMinimum = new(12, 15);

    public static readonly Pointinterval GenmeldingMellem = new(16, 18);

    public static readonly Pointinterval GenmeldingStærk = Pointinterval.Fra(19);

    /// <summary>2UT efter en åbning på 1-trinnet.</summary>
    public static readonly Pointinterval GenmeldingToUt = new(18, 19);

    /// <summary>Svarerens udgangsbud over for 2UT-genmeldingen; med mere søges slem.</summary>
    public static readonly Pointinterval UdgangOverForToUtGenmelding = new(8, 13);

    public static Genmeldingsstyrke GenmeldingsstyrkeFor(int point) => point switch
    {
        _ when GenmeldingStærk.Rummer(point) => Genmeldingsstyrke.Stærk,
        _ when GenmeldingMellem.Rummer(point) => Genmeldingsstyrke.Mellem,
        _ => Genmeldingsstyrke.Minimum,
    };

    /// <summary>Åbneren tager imod svarerens invitation med så mange point (med fordeling).</summary>
    public const int TagInvitation = 14;

    /// <summary>Fra så mange point (med fordeling) foretrækkes 3UT frem for elleve stik i en minor.</summary>
    public const int MinorTilTreUt = 18;

    /// <summary>Åbneren melder udgang i en fundet farve fra så mange point (med fordeling).</summary>
    public const int FortsætTilUdgang = 17;

    /// <summary>Åbnerens point i toppen af UT-åbningen, der tager imod en invitation.</summary>
    public static int TagUtInvitation(int utTrin) => utTrin == 1 ? 16 : 21;

    /// <summary>Efter 2♣–2♦: 2UT.</summary>
    public static readonly Pointinterval ToKlørToUt = new(22, 24);

    /// <summary>Efter 2♣–2♦: 3UT.</summary>
    public static readonly Pointinterval ToKlørTreUt = new(25, 27);

    /// <summary>Svareren må kun stoppe under udgang efter 2♣–2♦–2UT, og kun med så få point.</summary>
    public static readonly Pointinterval ToKlørSvarerPas = new(0, 2);

    /// <summary>Åbner med dette og ingen kortfarve viser en åbning i den gode ende efter Stenberg.</summary>
    public const int StenbergStærk = 15;

    // ---- Svarerens genmelding ---------------------------------------------

    /// <summary>Svareren melder udgang i en fundet farve, eller 3UT efter Stayman, med så meget.</summary>
    public static readonly Pointinterval PlacérUdgang = Pointinterval.Fra(10);

    public static readonly Pointinterval PlacérInvitation = new(8, 9);

    /// <summary>Omtrent 25 point hos de to hænder tilsammen rækker til udgang.</summary>
    public const int PointTilUdgang = 25;

    /// <summary>Omtrent 33 point rækker til lilleslem.</summary>
    public const int PointTilSlem = 33;

    /// <summary>Hvad svareren mindst regner med at makker har efter en svag to eller en spærreåbning.</summary>
    public const int SpærÅbnerMindst = 5;

    // ---- Senere meldinger --------------------------------------------------

    /// <summary>Konkurrer om kontrakten med fit og mindst så meget.</summary>
    public static readonly Pointinterval Konkurrence = Pointinterval.Fra(8);

    // ---- Indmelding ---------------------------------------------------------

    public static readonly Pointinterval IndmeldingOplysning = Pointinterval.Fra(12);

    /// <summary>Så stærk en hånd dobles først, uanset fordelingen.</summary>
    public static readonly Pointinterval IndmeldingStærk = Pointinterval.Fra(18);

    public static readonly Pointinterval IndmeldingEtTrin = new(8, 17);

    public static readonly Pointinterval IndmeldingSpær = new(6, 9);

    public static readonly Pointinterval IndmeldingToTrin = new(10, 17);

    /// <summary>Over modpartens UT: kontra er straf.</summary>
    public static readonly Pointinterval UtStraf = Pointinterval.Fra(15);

    /// <summary>Over modpartens UT: naturlig indmelding på 2-trinnet.</summary>
    public static readonly Pointinterval UtIndmelding = new(8, 15);

    /// <summary>Indmelderen spørger med 2UT, om makkers støtte er i toppen eller bunden.</summary>
    public static readonly Pointinterval IndmeldingSpørg = new(16, 18);

    /// <summary>Fra så mange point (med fordeling) er makkers støtte til indmeldingen i toppen.</summary>
    public const int IndmeldingStøtteTop = 8;

    // ---- Svar på makkers dobling -------------------------------------------

    /// <summary>Spring i farven efter en oplysningsdobling (med fordeling).</summary>
    public static readonly Pointinterval DoblingSpring = new(9, 12);

    /// <summary>Efter makkers strafdobling flygtes der kun med så få point og en femfarve.</summary>
    public static readonly Pointinterval DoblingFlugt = new(0, 4);

    // ---- Zone og sæde ------------------------------------------------------

    /// <summary>Svag to i zonen: 7-10 og en god farve. Uden for zonen gælder <see cref="Spærring"/>.</summary>
    public static readonly Pointinterval SvagToIZonen = new(7, 10);

    /// <summary>Spærrende spring-indmelding i zonen: 7-10 og en god farve.</summary>
    public static readonly Pointinterval IndmeldingSpærIZonen = new(7, 10);

    /// <summary>Indmelding på 2-trinnet i zonen koster mere og kræver 11+.</summary>
    public static readonly Pointinterval IndmeldingToTrinIZonen = new(11, 17);

    /// <summary>Let åbning i 3. hånd med en god femfarve.</summary>
    public static readonly Pointinterval TredjeHåndLet = new(10, 11);

    /// <summary>I 4. hånd er det kun hænder omkring åbningsgrænsen, regel 15 gælder for.</summary>
    public static readonly Pointinterval Regel15Område = new(10, 13);

    /// <summary>Regel 15: point plus antal spar skal give mindst så meget for at åbne i 4. hånd.</summary>
    public const int Regel15Sum = 15;

    // ---- Svar efter makkers åbning og modpartens farveindmelding -----------

    /// <summary>Negativ dobling efter indmelding på 1-trinnet.</summary>
    public static readonly Pointinterval NegativDoblingEtTrin = Pointinterval.Fra(6);

    /// <summary>Negativ dobling som opsamling uden anden passende melding: styrke, næste melding afklarer.</summary>
    public static readonly Pointinterval NegativDoblingOpsamling = Pointinterval.Fra(12);

    /// <summary>Negativ dobling efter indmelding på 2-trinnet.</summary>
    public static readonly Pointinterval NegativDoblingToTrin = Pointinterval.Fra(8);

    public static readonly Pointinterval NegativDoblingTreTrin = Pointinterval.Fra(10);

    public static readonly Pointinterval NegativDoblingFireTrin = Pointinterval.Fra(12);

    /// <summary>Ny farve på 1-trinnet over indmeldingen (krav en runde).</summary>
    public static readonly Pointinterval IndmeldingNyFarveEtTrin = Pointinterval.Fra(6);

    /// <summary>Ny farve på 2-trinnet over indmeldingen (femfarve).</summary>
    public static readonly Pointinterval IndmeldingNyFarveToTrin = Pointinterval.Fra(6);

    /// <summary>Den sidste umeldte major på 2-trinnet koster mere.</summary>
    public static readonly Pointinterval IndmeldingSidsteMajor = Pointinterval.Fra(10);

    /// <summary>Ny farve billigst muligt på 3-trinnet: udgangskrav.</summary>
    public static readonly Pointinterval IndmeldingNyFarveTreTrin = Pointinterval.Fra(13);

    /// <summary>Simpel hævning over indmeldingen.</summary>
    public static readonly Pointinterval IndmeldingHævning = new(6, 9);

    /// <summary>Cuebid i deres farve: limit eller mere med støtte.</summary>
    public static readonly Pointinterval IndmeldingCuebid = Pointinterval.Fra(10);

    /// <summary>Spærrende springhævning over indmeldingen (fire kort eller mere i makkers farve).</summary>
    public static readonly Pointinterval IndmeldingSpringHævning = new(0, 9);

    public static readonly Pointinterval IndmeldingEtUt = new(8, 10);

    public static readonly Pointinterval IndmeldingToUt = new(11, 12);

    public static readonly Pointinterval IndmeldingTreUt = new(13, 15);

    /// <summary>Åbneren springer i den umeldte major efter negativ dobling med så mange point.</summary>
    public static readonly Pointinterval NegativDoblingSpring = Pointinterval.Fra(16);

    /// <summary>Efter cuebid melder svareren udgang over åbnerens minimumsgenmelding med så mange point.</summary>
    public const int CuebidUdgang = 12;

    // ---- Konventioner --------------------------------------------------------

    /// <summary>Splinter: fire trumf og en kortfarve. Med flere point bruges Stenberg.</summary>
    public static readonly Pointinterval Splinter = new(10, 13);

    /// <summary>Åbnerens brugbare point over for splinter der giver et slemforsøg.</summary>
    public const int SplinterSlem = 18;

    /// <summary>Udgangsforsøg efter 1M–2M (point med fordeling).</summary>
    public static readonly Pointinterval Udgangsforsøg = new(16, 18);

    /// <summary>Checkback efter 1UT-genmelding: invitation eller bedre.</summary>
    public const int CheckbackEtUt = 11;

    /// <summary>Checkback efter 2UT-genmelding: udgangskrav.</summary>
    public const int CheckbackToUt = 6;

    /// <summary>Åbnerens maksimum efter 1UT-genmeldingen.</summary>
    public const int CheckbackMaksimum = 14;

    /// <summary>Slemforsøg med kontrolmeldinger efter en limithævning (point med fordeling).</summary>
    public const int KontrolLimit = 19;

    /// <summary>Slemforsøg efter åbnerens springhævning.</summary>
    public const int KontrolSpring = 16;

    /// <summary>Slemforsøg efter en stærk åbning over for Stenberg.</summary>
    public const int KontrolStenberg = 17;

    /// <summary>Kongespørgsmål når begge hænder tilsammen har mindst så meget.</summary>
    public const int Kongespørg = 35;

    /// <summary>Tofarvemelding over modpartens åbning (mindst 5-5).</summary>
    public static readonly Pointinterval Tofarve = Pointinterval.Fra(8);

    public static readonly Pointinterval TofarveIZonen = Pointinterval.Fra(10);

    // ---- Genåbning -----------------------------------------------------------

    /// <summary>Genåbning med kontra: højst så mange kort i deres farve.</summary>
    public const int GenåbningKortIDeres = 2;

    public static readonly Pointinterval GenåbningKontra = Pointinterval.Fra(12);

    /// <summary>Genåbning med UT (jævn, med hold).</summary>
    public static readonly Pointinterval GenåbningUt = Pointinterval.Fra(18);

    /// <summary>Svareren passer genåbningskontraen (straf) med så mange point ...</summary>
    public static readonly Pointinterval GenåbningStraf = Pointinterval.Fra(8);

    /// <summary>... og så mange kort i deres farve.</summary>
    public const int GenåbningStrafLængde = 5;
}
