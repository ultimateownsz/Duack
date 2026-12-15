using System;
using Duack.Spike.Ldtk.Web.Pages;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<Index>("#app");

builder.Services.AddSingleton<Func<Game>>(sp => () =>
{
    return new Duack.Spike.Ldtk.LdtkSpikeGame(
        "Content/maps/dungeon.ldtk",
        resolver: path =>
        {
            // TitleContainer resolves under wwwroot on the KNI web head; every
            // request is logged so the console shows exactly which external
            // resources the LDtk parser pulled (levels, tilesets, textures).
            return Microsoft.Xna.Framework.TitleContainer.OpenStream(path);
        });
});

await builder.Build().RunAsync();
