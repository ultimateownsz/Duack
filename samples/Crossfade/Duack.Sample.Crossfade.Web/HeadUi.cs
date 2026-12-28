using System;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Duack.Sample.Crossfade;

/// <summary>
/// The page bridge for the MonoGame.Web head's card UI - the role the KNI head's Blazor
/// subtree plays there (Index.razor + the per-tick Refresh calls). No Blazor here: the
/// game pushes state through synchronous [JSImport] DOM helpers and the page's buttons
/// call back through [JSExport] methods, resolved by the page from the host's assembly
/// exports. The same performance rules apply (the crossfade skill's browser-pitfall
/// section): per-frame meter widths ride the direct DOM write, never a render pipeline;
/// the discrete state is signature-diffed and pushed only when it changed.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class HeadUi
{
    private static Game1? _game;

    internal static void Attach(Game1 game) => _game = game;

    internal static void Detach(Game1 game)
    {
        if (_game == game) _game = null;
    }

    // ---- page -> game commands (the card's buttons; the slider queues instead, below) ----

    [JSExport]
    internal static void SelectTrack(int index) => _game?.SelectTrack(index);

    [JSExport]
    internal static void NextTrack() => _game?.NextTrack();

    [JSExport]
    internal static void PreviousTrack() => _game?.PreviousTrack();

    [JSExport]
    internal static void TogglePlayPause() => _game?.TogglePlayPause();

    [JSExport]
    internal static void StopPlayback() => _game?.StopPlayback();

    [JSExport]
    internal static void ToggleCrossfade() => _game?.ToggleCrossfade();

    [JSExport]
    internal static void SelectPreset(int index) => _game?.SelectCrossfadePreset(index);

    [JSExport]
    internal static void SetMasterVolume(float volume) => _game?.SetMasterVolume(volume);

    /// <summary>Diagnostic readback of the game's master volume — the probe surface that
    /// answers "did the command actually land" without touching the page.</summary>
    [JSExport]
    internal static float GetMasterVolume() => _game?.Sample.MasterVolume ?? 1f;

    // ---- game -> page pushes (per tick) ----

    [JSImport("globalThis.__duackTakePendingVolume")]
    private static partial double TakePendingVolumeImpl();

    [JSImport("globalThis.duackSetMeter")]
    private static partial void SetMeterImpl([JSMarshalAs<JSType.Number>] double outPct, [JSMarshalAs<JSType.Number>] double inPct);

    [JSImport("globalThis.duackSetStatus")]
    private static partial void SetStatusImpl([JSMarshalAs<JSType.String>] string text);

    [JSImport("globalThis.duackSetState")]
    private static partial void SetStateImpl([JSMarshalAs<JSType.String>] string json);

    [JSImport("globalThis.duackShowTip")]
    private static partial void ShowTipImpl([JSMarshalAs<JSType.String>] string text, [JSMarshalAs<JSType.Number>] double milliseconds);

    [JSImport("globalThis.duackInit")]
    private static partial void InitImpl([JSMarshalAs<JSType.String>] string tracksJson, [JSMarshalAs<JSType.String>] string presetsJson);

    /// <summary>Hands the page the track names and duration presets (the playlist and
    /// preset buttons are built from these, once, at boot).</summary>
    internal static void Init(Game1 game)
    {
        _game = game;
        var tracks = string.Join(",", game.Tracks.Select(t => JsonString(t)));
        var presets = string.Join(",", game.CrossfadePresets
            .Select(p => p.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        InitImpl($"[{tracks}]", $"[{presets}]");
    }

    /// <summary>The per-tick push: the page's queued volume lands first (the tick is the
    /// single volume authority — the synchronous call path proved unreliable on real
    /// Firefox drags), then meter widths every tick (they ride the direct DOM write, like
    /// the KNI meter's sync interop), the status line and the discrete state only when
    /// their content changed.</summary>
    internal static void Push(Game1 game)
    {
        var pendingVolume = (float)TakePendingVolumeImpl();
        if (pendingVolume >= 0f)
            game.SetMasterVolume(pendingVolume);

        var sample = game.Sample;
        var outPct = sample.IsTransitioning ? (1f - sample.TransitionProgress) * 100f : 0f;
        var inPct = sample.IsTransitioning
            ? sample.TransitionProgress * 100f
            : (sample.IsPlaying || sample.IsPaused) ? 100f : 0f;
        SetMeterImpl(outPct, inPct);

        SetStatusImpl(StatusText(sample));

        var signature =
            $"{sample.CurrentTrackIndex}|{sample.Tracks.Count}|{sample.HasActiveTrack}|" +
            $"{sample.IsPlaying}|{sample.IsPaused}|{sample.CrossfadeEnabled}|" +
            $"{sample.CrossfadePresetIndex}|{sample.MasterVolume:0.##}|" +
            $"{sample.ShowRepeatedBadge}|{sample.SelectedControl}|" +
            $"{sample.IsTransitioning}|{sample.TransitionFromTrack}|{sample.TransitionToTrack}";
        if (signature != _lastSignature)
        {
            _lastSignature = signature;
            var state =
                $"{{\"current\":{sample.CurrentTrackIndex},\"count\":{sample.Tracks.Count}," +
                $"\"hasActive\":{(sample.HasActiveTrack ? "true" : "false")}," +
                $"\"playing\":{(sample.IsPlaying ? "true" : "false")}," +
                $"\"paused\":{(sample.IsPaused ? "true" : "false")}," +
                $"\"xfade\":{(sample.CrossfadeEnabled ? "true" : "false")}," +
                $"\"preset\":{sample.CrossfadePresetIndex}," +
                $"\"vol\":{sample.MasterVolume.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"repeated\":{(sample.ShowRepeatedBadge ? "true" : "false")}," +
                $"\"selected\":{sample.SelectedControl}," +
                $"\"transitioning\":{(sample.IsTransitioning ? "true" : "false")}," +
                $"\"from\":{JsonString(sample.TransitionFromTrack ?? "")}," +
                $"\"to\":{JsonString(sample.TransitionToTrack ?? "")}}}";
            SetStateImpl(state);
        }

        if (game.ShowSaveFlash && !_saveFlashShown)
        {
            ShowTipImpl("\u2713 Saved", 1500);
        }
        _saveFlashShown = game.ShowSaveFlash;
    }

    private static string? _lastSignature;
    private static bool _saveFlashShown;

    internal static void ReportRestored()
    {
        ShowTipImpl("\u2713 Your audio settings were restored - they persist across reloads.", 6000);
    }

    /// <summary>The KNI TransitionStatus line's text, verbatim.</summary>
    private static string StatusText(CrossfadeSample g)
    {
        if (g.IsTransitioning)
        {
            var elapsed = $"{g.TransitionElapsedSeconds:0.0}";
            var total = $"{g.TransitionDurationSeconds:0.0}";
            return g.TransitionFromTrack is not { } from
                ? $"Fading in: {g.TransitionToTrack} ({elapsed}s / {total}s)"
                : from == g.TransitionToTrack
                    ? $"Restarting: {from} ({elapsed}s / {total}s)"
                    : $"Transitioning: {from} \u2192 {g.TransitionToTrack} ({elapsed}s / {total}s)";
        }
        return g.IsPaused ? $"Paused: {g.CurrentTrackName} ({Format(g.Position, g.Duration)})"
            : g.IsPlaying ? $"Now playing: {g.CurrentTrackName} ({Format(g.Position, g.Duration)})"
            : $"Ready to play: {g.CurrentTrackName}";
    }

    private static string Format(TimeSpan elapsed, TimeSpan duration) =>
        duration > TimeSpan.Zero ? $"{elapsed:mm\\:ss} - {duration:mm\\:ss}" : $"{elapsed:mm\\:ss}";

    /// <summary>A JSON string literal WITH its quotes — JsonEncodedText alone escapes
    /// the content but emits no delimiters, and an unquoted value fails JSON.parse.</summary>
    internal static string JsonString(string value) =>
        "\"" + System.Text.Json.JsonEncodedText.Encode(value).ToString() + "\"";
}
