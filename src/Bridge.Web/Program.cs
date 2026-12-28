using Bridge.Core;
using Bridge.Web;
using Bridge.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Det aktuelle spil deles på tværs af siderne, så man kan skifte til simuleringen
// og tilbage uden at kortene på bordet forsvinder.
builder.Services.AddSingleton<Spillebord>();
builder.Services.AddSingleton<Øvesession>();
builder.Services.AddSingleton<Kortspilsession>();
// Træning har sit eget kortspil, så et spil på Bordet ikke afbryder det.
builder.Services.AddKeyedSingleton<Kortspilsession>(Øvesession.Kortspilnøgle);
builder.Services.AddSingleton<IDoubleDummy, DdsTjeneste>();
builder.Services.AddSingleton<Partisession>();

// Til filer fra appens egen adresse, fx den gemte simulering.
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

await builder.Build().RunAsync();
