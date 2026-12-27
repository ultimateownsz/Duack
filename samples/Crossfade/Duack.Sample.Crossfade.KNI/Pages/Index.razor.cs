using System;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Xna.Framework;

namespace Duack.Sample.Crossfade.Pages;

public partial class Index : IDisposable
{
    [Inject] public Func<Game> GameFactory { get; set; } = default!;

    private Game? _game;
    private bool _started;
    private bool _gameRunning;
    private IJSInProcessRuntime? _js;

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        if (firstRender)
        {
            _js = JsRuntime as IJSInProcessRuntime;
            _ = JsRuntime.InvokeAsync<object>("initRenderJS", DotNetObjectReference.Create(this));
        }
    }

    /// <summary>Called from JS when the user clicks "Start" on the boot screen.</summary>
    [JSInvokable]
    public void StartGame()
    {
        if (_gameRunning) return; // already running

        _started = true;

        // Hide the boot-screen overlay now that the user has gestured (audio can play).
        try
        {
            JsRuntime.InvokeVoidAsync("eval", "document.getElementById('boot-screen').style.display = 'none';");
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
                _ = InvokeAsync(StateHasChanged);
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
        // The game (and the audio behind it) ticks at full frame rate; the card
        // does NOT re-render per frame. Diffing the whole card per frame outran
        // Edge's WASM/style budget (Firefox kept up; Edge delivered the meter's
        // width changes late and uneven - the reported flicker), so the card
        // re-renders only when a discrete state changes. Everything continuously
        // moving (the transition meter, the status counters) lives in the
        // TransitionStatus/TransitionMeter children, which refresh from HERE, once
        // per game tick: a small subtree both browsers diff cheaply. A threadpool
        // timer's queued renders starved behind Edge's game ticks and only landed
        // after the fade ended - the follow-up report; the same-dispatch refresh
        // delivers every step the tick produced. The card still re-renders for the
        // volume slider: the pad's stick adjust moves it from outside the page's
        // event handlers.
        _meter?.Refresh();
        _status?.Refresh();

        // The restored-settings tooltip fires once, here: the first tick has run the
        // game's Initialize (which restored the payload), the boot screen is gone, and
        // the pill's claim is already true when the player reads it. Same fixed
        // top-center spot the shared audio hint occupies.
        if (!_settingsTipShown && CrossfadeGame is { SettingsRestored: true })
        {
            _settingsTipShown = true;
            ShowSettingsTip("\u2713 Your audio settings were restored - they persist across reloads.", 6000);
        }

        // Saves use the same top-center tooltip as the restored notice - one place the
        // player learns to look, not a card line competing with the controls.
        var flashing = CrossfadeGame is { ShowSaveFlash: true };
        if (flashing && !_saveFlashShown)
            ShowSettingsTip("\u2713 Saved", 1500);
        _saveFlashShown = flashing;

        if (CrossfadeGame is { } game)
        {
            // The pad's stick adjust moved the volume outside this slider: mark
            // the new value as the one to render, and set the slider's DOM value
            // directly - an interacted range input keeps its own value on Chromium
            // and ignores the attribute write-back, so the thumb would stay behind
            // the label (the reported Edge slider inaccuracy).
            if (Math.Abs(game.MasterVolume - _syncedVolume) > 0.0001f)
            {
                _syncedVolume = game.MasterVolume;
                try { _js?.Invoke<string>("duackSetVolume", game.MasterVolume); } catch { }
            }
            var signature =
                $"{game.IsPlaying}|{game.IsPaused}|{game.CurrentTrackIndex}|" +
                $"{game.HasActiveTrack}|{game.SelectedControl}|{game.CrossfadePresetIndex}|" +
                $"{game.CrossfadeEnabled}|{game.MasterVolume:0.##}|" +
                $"{game.CurrentTrackName}|{game.Tracks.Count}|" +
                $"{game.ShowSaveFlash}|{game.SettingsRestored}";
            if (signature == _renderedState) return;
            _renderedState = signature;
        }
        _ = InvokeAsync(StateHasChanged);
    }

    private string? _renderedState;
    private TransitionMeter? _meter;
    private TransitionStatus? _status;

    private Game1? CrossfadeGame => _game as Game1;

    /// <summary>The volume value the page last rendered into the slider. The slider is an
    /// uncontrolled input: it owns its own value while the user drags (a render-loop
    /// write-back fights the drag and snaps the thumb back), so the page only re-renders
    /// the value when it moved from somewhere else — the gamepad's stick adjust.</summary>
    private float _syncedVolume = 1f;
    private bool _settingsTipShown;
    private bool _saveFlashShown;

    private void ShowSettingsTip(string text, int milliseconds)
    {
        try { _js?.InvokeVoid("duackShowSettingsTip", text, milliseconds); } catch { /* the pill is a nicety */ }
    }

    private void SelectTrack(int index) => CrossfadeGame?.SelectTrack(index);

    private void PreviousTrack() => CrossfadeGame?.PreviousTrack();

    private void NextTrack() => CrossfadeGame?.NextTrack();

    private void TogglePlayPause() => CrossfadeGame?.TogglePlayPause();

    private void StopPlayback() => CrossfadeGame?.StopPlayback();

    private void ToggleCrossfade() => CrossfadeGame?.ToggleCrossfade();

    private void SelectPreset(int index) => CrossfadeGame?.SelectCrossfadePreset(index);

    private void OnVolumeInput(ChangeEventArgs e)
    {
        if (float.TryParse(e.Value?.ToString(), System.Globalization.CultureInfo.InvariantCulture, out var volume))
        {
            _syncedVolume = volume;
            CrossfadeGame?.SetMasterVolume(volume);
        }
    }

    /// <summary>Blazor component teardown: disposing the game tears down the sample's
    /// manager, whatever type the framework holds the game as.</summary>
    public void Dispose() => _game?.Dispose();
}
