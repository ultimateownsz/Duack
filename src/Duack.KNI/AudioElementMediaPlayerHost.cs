using System;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Duack.KNI;

/// <summary>
/// <see cref="IMediaPlayerHost"/> over the adapter's <c>duack-music.js</c> bridge (one HTML
/// <c>&lt;audio&gt;</c> element, ported from MonsterProjectWeb's production
/// <c>JsMediaPlayerHost</c>/<c>mpw-music.js</c> into the <c>window.DuackAudio.music</c>
/// contract). This is the piece the dogfood report named as the missing framework-free
/// music bridge: the element host over the shared JS bridge, with no Blazor and no FAudio
/// dependency at all, only [JSImport] into the bridge. It sits beside
/// <see cref="KniMediaPlayerHost"/> — the nkast stack stays for hosts that want it; the
/// samples ride this bridge so both web heads share one audio JS layer.
/// <para>
/// The browser reports playback failures asynchronously (the <c>play()</c> promise), so
/// unlike the KNI host nothing here throws: a refused start (autoplay policy before the
/// first gesture) leaves the bridge's <c>wantPlaying</c> retry armed, which goes audible
/// mid-position at the first click/keypress. <see cref="IMediaPlayerHost.IsStopped"/> is
/// wantPlaying-aware in the bridge, so the backend's natural-end detection cannot read an
/// autoplay-blocked track as ended and silently advance the playlist. The element is
/// created lazily by the bridge on first play — no install step. Natural-end detection
/// rides the backend's poll path (<c>Update</c>), the path that already carries it for the
/// KNI head's src-swap gaps; <see cref="StateChanged"/> is declared for the contract and
/// deliberately never raised by this host.
/// </para>
/// </summary>
[SupportedOSPlatform("browser")]
public sealed partial class AudioElementMediaPlayerHost : IMediaPlayerHost
{
    [JSImport("globalThis.DuackAudio.music.play")]
    private static partial void PlayImpl([JSMarshalAs<JSType.String>] string url);

    [JSImport("globalThis.DuackAudio.music.stop")]
    private static partial void StopImpl();

    [JSImport("globalThis.DuackAudio.music.pause")]
    private static partial void PauseImpl();

    [JSImport("globalThis.DuackAudio.music.resume")]
    private static partial void ResumeImpl();

    [JSImport("globalThis.DuackAudio.music.position")]
    [return: JSMarshalAs<JSType.Number>]
    private static partial double PositionImpl();

    [JSImport("globalThis.DuackAudio.music.duration")]
    [return: JSMarshalAs<JSType.Number>]
    private static partial double DurationImpl();

    [JSImport("globalThis.DuackAudio.music.seek")]
    [return: JSMarshalAs<JSType.Boolean>]
    private static partial bool SeekImpl([JSMarshalAs<JSType.Number>] double seconds);

    [JSImport("globalThis.DuackAudio.music.setVolume")]
    private static partial void SetVolumeImpl([JSMarshalAs<JSType.Number>] double volume);

    [JSImport("globalThis.DuackAudio.music.isPlaying")]
    [return: JSMarshalAs<JSType.Boolean>]
    private static partial bool IsPlayingImpl();

    [JSImport("globalThis.DuackAudio.music.isStopped")]
    [return: JSMarshalAs<JSType.Boolean>]
    private static partial bool IsStoppedImpl();

    // Declared for the IMediaPlayerHost contract; deliberately never raised - the backend's
    // poll path carries end detection (see the class remarks).
#pragma warning disable CS0067
    /// <inheritdoc />
    public event EventHandler<EventArgs>? StateChanged;
#pragma warning restore CS0067

    private float _volume = 1f;

    /// <inheritdoc />
    public bool IsStopped => IsStoppedImpl();

    /// <inheritdoc />
    public bool IsPlaying => IsPlayingImpl();

    /// <inheritdoc />
    public float Volume
    {
        get => _volume;
        set { _volume = value; SetVolumeImpl(value); }
    }

    /// <summary>The core never sets repeating (looping is a playlist concern it drives
    /// itself), so this is a plain property with no bridge call.</summary>
    public bool IsRepeating { get; set; }

    /// <inheritdoc />
    public void Play(string relativeUri) => PlayImpl(relativeUri);

    /// <inheritdoc />
    public void Stop() => StopImpl();

    /// <inheritdoc />
    public void Pause() => PauseImpl();

    /// <inheritdoc />
    public void Resume() => ResumeImpl();

    /// <inheritdoc />
    public TimeSpan Position => TimeSpan.FromSeconds(PositionImpl());

    /// <inheritdoc />
    public TimeSpan Duration => TimeSpan.FromSeconds(DurationImpl());

    /// <inheritdoc />
    public bool TrySeek(TimeSpan position) => SeekImpl(position.TotalSeconds);
}
