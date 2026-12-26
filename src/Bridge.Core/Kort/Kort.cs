namespace Bridge.Core;

/// <summary>Ét spillekort.</summary>
public readonly record struct Kort(Farve Farve, KortVærdi Værdi) : IComparable<Kort>
{
    public int Honnørpoint => Værdi.Honnørpoint();

    /// <summary>Sorterer på farve først, højeste kort først inden for farven.</summary>
    public int CompareTo(Kort andet)
    {
        int farve = Farve.CompareTo(andet.Farve);
        return farve != 0 ? farve : andet.Værdi.CompareTo(Værdi);
    }

    public override string ToString() => $"{Farve.Symbol()}{Værdi.Tekst()}";
}
