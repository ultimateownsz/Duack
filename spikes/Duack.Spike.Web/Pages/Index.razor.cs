using System;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Xna.Framework;

namespace Duack.Spike.Web.Pages;

public partial class Index
{
    [Inject] public Func<Game> GameFactory { get; set; } = default!;

    private Game? _game;
    private bool _started;
    private bool _gameRunning;

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        if (firstRender)
        {
            JsRuntime.InvokeAsync<object>("initRenderJS", DotNetObjectReference.Create(this));
        }
    }

    /// <summary>Called from JS when the user clicks "Start" on the boot screen.</summary>
    [JSInvokable]
    public void StartGame()
    {
        if (_gameRunning) return;

        _started = true;

        try
        {
            JsRuntime.InvokeVoidAsync("eval", "document.getElementById('boot-screen').style.display = 'none';");
        }
        catch { /* boot screen may already be hidden */ }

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
                Console.WriteLine($"[spike] Failed to create/run game: {ex.Message}");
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
