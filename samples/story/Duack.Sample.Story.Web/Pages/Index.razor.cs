using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Xna.Framework;

namespace Duack.Sample.Story.Web.Pages;

public partial class Index
{
    [Inject] public Func<Game> GameFactory { get; set; } = default!;
    [Inject] public HttpClient Http { get; set; } = default!;

    private Game? _game;
    private bool _started;
    private bool _gameRunning;
    private Task? _prefetch;

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        if (firstRender)
        {
            // Warm the raw-asset cache while the boot screen shows its Start button: the
            // fetches overlap the user's reading time and are awaited before Run.
            _prefetch = RawAssetAdapters.PrefetchAsync(Http);
            _ = JsRuntime.InvokeAsync<object>("initRenderJS", DotNetObjectReference.Create(this));
        }
    }

    /// <summary>Called from JS when the user clicks "Start" on the boot screen.</summary>
    [JSInvokable]
    public async Task StartGame()
    {
        if (_gameRunning) return; // already running

        _started = true;

        // Every raw-asset fetch is finished here, before the first draw frame.
        if (_prefetch is not null)
            await _prefetch;

        // Hide the boot-screen overlay now that the user has gestured (audio can play).
        try
        {
            _ = JsRuntime.InvokeVoidAsync("eval", "document.getElementById('boot-screen').style.display = 'none';");
        }
        catch { /* ignore - boot screen may already be hidden */ }

        // Create and run the game now that audio is unlocked by the user gesture.
        if (_game == null)
        {
            try
            {
                _game = GameFactory();
                _game.Run();
                _gameRunning = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Duack] Failed to create/run game: {ex.Message}");
                _game = null;
                _gameRunning = false;
                throw;
            }
        }
    }

    /// <summary>Called from JS once per animation frame.</summary>
    [JSInvokable]
    public void TickDotNet()
    {
        if (!_started) return;
        _game?.Tick();
    }
}
