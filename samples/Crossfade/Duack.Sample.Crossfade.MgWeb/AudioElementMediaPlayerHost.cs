using System;
using System.Runtime.InteropServices.JavaScript;
using Duack.KNI;

namespace Duack.Sample.Crossfade;

/// <summary>
/// <see cref="IMediaPlayerHost"/> over the head's <c>duack-music.js</c> bridge (one HTML
/// <c>&lt;audio&gt;</c> element, the dogfood prototype hardened into the
/// <c>window.DuackAudio.music</c> contract). This is the piece the dogfood report named
/// as the missing framework-free music bridge: KNI's music rides the platform
/// MediaPlayer, so every non-KNI adapter has to bring its own host - this one has no
/// KNI, no Blazor and no FAudio dependency at all, only [JSImport] into the bridge.
/// <para>
/// The browser reports playback failures asynchronously (the <c>play()</c> promise), so
/// unlike the KNI host nothing here throws: a refused start (autoplay policy before the
/// first gesture) leaves the bridge's <c>wantPlaying</c> retry armed, which goes audible
/// mid-position at the first click/keypress. Natural-end detection rides the backend's
/// poll path (<c>Update</c>), which is the path that already carries it for the KNI head's
/// src-swap gaps; <see cref="StateChanged"/> is declared for the contract and deliberately
/// never raised by this host - wiring JS element events into managed callbacks needs the
/// host's export plumbing, which the poll makes unnecessary for this spike.
/// </para>
/// </summary>
public sealed partial class AudioElementMediaPlayerHost : IMediaPlayerHost
{
    [JSImport("globalThis.DuackAudio.music.init")]
    private static partial void InitImpl();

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

    [JSImport("globalThis.DuackAudio.music.setLooping")]
    private static partial void SetLoopingImpl([JSMarshalAs<JSType.Boolean>] bool looping);

    [JSImport("globalThis.DuackAudio.music.isPlaying")]
    [return: JSMarshalAs<JSType.Boolean>]
    private static partial bool IsPlayingImpl();

    // Declared for the IMediaPlayerHost contract; deliberately never raised - the backend's
    // poll path carries end detection (see the class remarks).
#pragma warning disable CS0067
    /// <inheritdoc />
    public event EventHandler<EventArgs>? StateChanged;
#pragma warning restore CS0067

    /// <summary>Installs the bridge's audio element. Call once at boot, after the user
    /// gesture that unlocked audio (the head's Start click).</summary>
    public void Initialize() => InitImpl();

    private float _volume = 1f;

    /// <inheritdoc />
    public bool IsStopped => !IsPlayingImpl();

    /// <inheritdoc />
    public bool IsPlaying => IsPlayingImpl();

    /// <inheritdoc />
    public float Volume
    {
        get => _volume;
        set { _volume = value; SetVolumeImpl(value); }
    }

    /// <inheritdoc />
    public bool IsRepeating
    {
        get => false;
        set => SetLoopingImpl(value);
    }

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
