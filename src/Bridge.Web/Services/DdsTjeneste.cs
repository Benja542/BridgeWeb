using System.Globalization;
using Bridge.Core;
using Microsoft.JSInterop;

namespace Bridge.Web.Services;

/// <summary>Double dummy i browseren: DDS som WebAssembly i en Web Worker.</summary>
public sealed class DdsTjeneste(IJSRuntime js, bool iBaggrunden = false) : IDoubleDummy
{
    private DdsTjeneste? baggrund;

    /// <summary>Samme motorer, men kaldene venter, til der ikke er andet at regne på.</summary>
    public DdsTjeneste Baggrund => baggrund ??= new(js, true);

    private Task<IJSObjectReference>? modul;
    private int fejledeImporter;

    public async Task<IReadOnlyList<Kortstik>> LøsAsync(Spilforløb spil)
    {
        var stik = spil.AktueltStik;
        var først = stik.Count > 0 ? stik[0].Position : spil.ITur;

        var svar = await KaldAsync(new
        {
            op = "loes",
            trumf = DdKodning.Trumf(spil.Kontrakt.Farve),
            foerst = (int)først,
            stik = stik.SelectMany(s => new[] { DdKodning.Trumf(s.Kort.Farve), (int)s.Kort.Værdi }).ToArray(),
            kort = DdKodning.Masker(spil.Hånd),
        });

        return Enumerable.Range(0, svar[0])
            .Select(i => new Kortstik(
                new Kort(DdKodning.Kulør(svar[1 + 3 * i]), (KortVærdi)svar[2 + 3 * i]),
                svar[3 + 3 * i]))
            .ToList();
    }

    public async Task<IReadOnlyList<int>> StikAsync(
        Kortgivning givning, IReadOnlyList<(Farve Trumf, Position Spilfører)> opgaver) =>
        await KaldAsync(new
        {
            op = "stik",
            kort = Masker(givning),
            opgaver = opgaver.SelectMany(o => new[] { DdKodning.Trumf(o.Trumf), (int)o.Spilfører }).ToArray(),
        });

    public async Task<DdTabel> TabelAsync(Kortgivning givning) =>
        new(await KaldAsync(new { op = "tabel", kort = Masker(givning) }));

    public async Task<Par> ParAsync(DdTabel tabel, Position giver, Zone zone)
    {
        int vul = zone switch
        {
            Zone.Alle => 1,
            Zone.NordSyd => 2,
            Zone.ØstVest => 3,
            _ => 0,
        };

        var svar = await KaldAsync(new { op = "par", tabel = tabel.Rå.ToArray(), giver = (int)giver, zone = vul });
        string[] farver = ["UT", "♠", "♥", "♦", "♣"];
        string[] pladser = ["nord", "øst", "syd", "vest", "N/S", "Ø/V"];

        var kontrakter = Enumerable.Range(0, svar[1])
            .Select(i => svar.AsSpan(2 + 5 * i, 5).ToArray())
            .Select(k => k[0] == 0
                ? "pas"
                : $"{k[0]}{farver[k[1]]}{(k[3] > 0 ? " X" : "")} af {pladser[k[2]]}"
                  + (k[3] > 0 ? $" ({k[3]} ned)" : k[4] > 0 ? $" (+{k[4]})" : ""))
            .ToList();

        return new Par(svar[0], kontrakter);
    }

    private static int[] Masker(Kortgivning givning) => DdKodning.Masker(p => givning[p].Kort);

    private async Task<int[]> KaldAsync(object besked)
    {
        var dd = await ModulAsync();

        try
        {
            return await dd.InvokeAsync<int[]>("kald", TimeSpan.FromMinutes(iBaggrunden ? 10 : 2), besked, iBaggrunden);
        }
        catch (OperationCanceledException)
        {
            await dd.InvokeVoidAsync("genstart");
            throw new JSException("Double dummy-motoren svarede ikke.");
        }
    }

    private async Task<IJSObjectReference> ModulAsync()
    {
        // Browseren husker en fejlet import, så et nyt forsøg kræver en ny adresse.
        var hentning = modul ??= js.InvokeAsync<IJSObjectReference>("import", fejledeImporter == 0
            ? "./js/dd.js"
            : string.Create(CultureInfo.InvariantCulture, $"./js/dd.js?forsoeg={fejledeImporter}")).AsTask();

        try
        {
            return await hentning;
        }
        catch (Exception e) when (e is JSException or OperationCanceledException)
        {
            // Flere kald kan vente på samme hentning; kun det første tæller fejlen.
            if (modul == hentning)
            {
                modul = null;
                fejledeImporter++;
            }

            throw new JSException("Double dummy-motoren kunne ikke hentes.");
        }
    }
}
