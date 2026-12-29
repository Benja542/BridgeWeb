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
builder.Services.AddSingleton<Meldetolkninger>();
builder.Services.AddSingleton<Fejlbank>();
builder.Services.AddSingleton<Brugerindstillinger>();
builder.Services.AddSingleton<Historik>();

// Til filer fra appens egen adresse, fx den gemte simulering.
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

var app = builder.Build();

// Indstillingerne skal kendes, før det første spil starter.
await app.Services.GetRequiredService<Brugerindstillinger>().IndlæsAsync();
await app.Services.GetRequiredService<Historik>().IndlæsAsync();
await app.RunAsync();
