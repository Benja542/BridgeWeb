// Simulerer et fast sæt spil og gemmer opgørelsen, som appens simuleringsside viser.
// Kør det igen, når meldesystemet er ændret:
//
//     dotnet run --project tools/GemSimulering -c Release
//
// Valgfrit: antal spil og filnavn, fx `-- 1000 sim.json`.
using System.Diagnostics;
using Bridge.Core;

const int Frø = 2026;

int antal = args.Length > 0 ? int.Parse(args[0]) : 100_000;
string sti = args.Length > 1
    ? args[1]
    : Path.Combine(FindRoden(), "src", "Bridge.Web", "wwwroot", "data", "simulering.json");

var ur = Stopwatch.StartNew();
var opgørelse = new Simuleringsopgørelse(new Random(Frø));

while (opgørelse.AntalSpil < antal)
{
    opgørelse.Simulér(Math.Min(10_000, antal - opgørelse.AntalSpil));
    Console.WriteLine($"{opgørelse.AntalSpil,7:N0} spil  {ur.Elapsed:mm\\:ss}");
}

var data = Simuleringsdata.Fra(opgørelse.Resultat(), Frø, DateOnly.FromDateTime(DateTime.Now));
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(sti))!);
File.WriteAllText(sti, data.TilJson() + Environment.NewLine);
Console.WriteLine($"Gemt i {Path.GetFullPath(sti)}");

static string FindRoden()
{
    for (var mappe = new DirectoryInfo(AppContext.BaseDirectory); mappe is not null; mappe = mappe.Parent)
    {
        if (File.Exists(Path.Combine(mappe.FullName, "Bridge.sln")))
        {
            return mappe.FullName;
        }
    }

    throw new DirectoryNotFoundException("Fandt ikke Bridge.sln over værktøjets mappe.");
}
