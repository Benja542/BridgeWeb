namespace Bridge.Core;

/// <summary>Et lovligt kort og de stik den spillende side får med det, af de resterende.</summary>
public readonly record struct Kortstik(Kort Kort, int Stik);

/// <summary>Spilførerens stik i hver trumf fra hver plads, når alle kort er synlige.</summary>
public sealed class DdTabel
{
    private readonly int[] stik;

    /// <param name="stik">20 tal, indeks = <see cref="DdKodning.Trumf"/> * 4 + position.</param>
    public DdTabel(IReadOnlyList<int> stik)
    {
        if (stik.Count != 20)
        {
            throw new ArgumentException("En double dummy-tabel har 20 tal.", nameof(stik));
        }

        this.stik = [.. stik];
    }

    public int this[Farve trumf, Position spilfører] => stik[DdKodning.Trumf(trumf) * 4 + (int)spilfører];

    public IReadOnlyList<int> Rå => stik;
}

/// <summary>Par: det resultat ingen af siderne kan forbedre, set fra nord/syd.</summary>
public sealed record Par(int PointNordSyd, IReadOnlyList<string> Kontrakter);

/// <summary>
/// Double dummy: udfaldet når alle fire hænder er synlige, og begge sider spiller
/// bedst muligt. Selve beregningen ligger uden for kernen (DDS i browseren).
/// </summary>
public interface IDoubleDummy
{
    /// <summary>Vurderer alle lovlige kort for den der har tur.</summary>
    Task<IReadOnlyList<Kortstik>> LøsAsync(Spilforløb spil);

    /// <summary>Spilførerens stik for hver ønsket (trumf, spilfører), spillet fra start.</summary>
    Task<IReadOnlyList<int>> StikAsync(Kortgivning givning, IReadOnlyList<(Farve Trumf, Position Spilfører)> opgaver);

    Task<DdTabel> TabelAsync(Kortgivning givning);

    Task<Par> ParAsync(DdTabel tabel, Position giver, Zone zone);
}

/// <summary>Oversættelsen til DDS' talkoder.</summary>
public static class DdKodning
{
    /// <summary>0=♠ 1=♥ 2=♦ 3=♣ 4=UT.</summary>
    public static int Trumf(Farve farve) => farve == Farve.UT ? 4 : 3 - (int)farve;

    public static Farve Kulør(int kode) => (Farve)(3 - kode);

    /// <summary>16 bitmasker, indeks = position * 4 + kulør; bit r er sat for værdien r.</summary>
    public static int[] Masker(Func<Position, IEnumerable<Kort>> hånd)
    {
        var masker = new int[16];

        foreach (var position in Positioner.Alle)
        {
            foreach (var kort in hånd(position))
            {
                masker[(int)position * 4 + Trumf(kort.Farve)] |= 1 << (int)kort.Værdi;
            }
        }

        return masker;
    }
}
