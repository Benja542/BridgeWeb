namespace Bridge.Core;

/// <summary>
/// Kortenes værdi, lavest først, så to kort kan sammenlignes direkte.
/// Tallene er valgt så de matcher kortets pålydende.
/// </summary>
public enum KortVærdi
{
    To = 2,
    Tre = 3,
    Fire = 4,
    Fem = 5,
    Seks = 6,
    Syv = 7,
    Otte = 8,
    Ni = 9,
    Ti = 10,
    Knægt = 11,
    Dame = 12,
    Konge = 13,
    Es = 14,
}

public static class Kortværdier
{
    public static readonly KortVærdi[] Alle =
    [
        KortVærdi.To, KortVærdi.Tre, KortVærdi.Fire, KortVærdi.Fem, KortVærdi.Seks,
        KortVærdi.Syv, KortVærdi.Otte, KortVærdi.Ni, KortVærdi.Ti, KortVærdi.Knægt,
        KortVærdi.Dame, KortVærdi.Konge, KortVærdi.Es,
    ];

    /// <summary>Honnørpoint: es 4, konge 3, dame 2, knægt 1.</summary>
    public static int Honnørpoint(this KortVærdi værdi) => værdi switch
    {
        KortVærdi.Es => 4,
        KortVærdi.Konge => 3,
        KortVærdi.Dame => 2,
        KortVærdi.Knægt => 1,
        _ => 0,
    };

    /// <summary>Kortet som det skrives på et kort: E, K, D, B, 10, 9 ...</summary>
    public static string Tekst(this KortVærdi værdi) => værdi switch
    {
        KortVærdi.Es => "E",
        KortVærdi.Konge => "K",
        KortVærdi.Dame => "D",
        KortVærdi.Knægt => "B",
        _ => ((int)værdi).ToString(),
    };
}
