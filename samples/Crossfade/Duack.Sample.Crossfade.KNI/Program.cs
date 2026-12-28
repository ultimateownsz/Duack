using System;
using System.Net.Http;
using Duack;
using Duack.KNI;
using Duack.Sample.Crossfade;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.Xna.Framework;

// The head is a browser-wasm assembly end to end (Blazor WASM + the KNI web adapter):
// one assembly-level annotation covers the razor-generated component classes that
// cannot carry per-type attributes, and silences CA1416 at every Game1 call site.
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<global::Duack.Sample.Crossfade.Pages.Index>("#app");

// KNI platform services
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

// Game factory for the KNI game loop.
builder.Services.AddSingleton<Func<Game>>(sp => () => new Game1());

var host = builder.Build();
await host.RunAsync();
