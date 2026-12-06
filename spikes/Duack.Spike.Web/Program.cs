using System;
using System.Net.Http;
using Duack.Spike.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.Xna.Framework;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<global::Duack.Spike.Web.Pages.Index>("#app");

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

builder.Services.AddSingleton<Func<Game>>(sp => () => new Game1(sp.GetRequiredService<IJSRuntime>()));

var host = builder.Build();
await host.RunAsync();
