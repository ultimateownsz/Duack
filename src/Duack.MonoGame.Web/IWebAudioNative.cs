using System;
using System.Runtime.InteropServices.JavaScript;

namespace Duack.MonoGame.Web;

/// <summary>
/// Synchronous JS interop surface for the WebAudio SFX backend. Tests can substitute a fake
/// to exercise the backend headlessly; the production implementation uses
/// <see cref="JSImportAttribute"/> to call <c>window.DuackAudio.sfx.*</c> directly.
/// </summary>
public interface IWebAudioNative
{
    /// <summary>Initializes the JS-side WebAudio graph; the backend calls this before its first play.</summary>
    void InitAudioContext();
    /// <summary>Fetches and decodes each URL into a JS-side buffer, so its first play needs no network wait.</summary>
    void PreloadBuffers(string[] urls);
    /// <summary>True when the URL was preloaded and is ready to play.</summary>
    bool HasBuffer(string url);
    /// <summary>Plays a one-shot buffer at the given pitch and volume; untracked, so it cannot be stopped or re-mixed later.</summary>
    void PlaySource(string bufferUrl, float pitch, float volume);

    /// <summary>
    /// Plays a one-shot source and returns the JS-side id tracking it, so a single playing voice
    /// can be stopped later (voice stealing); <see cref="WebAudioSfxBackend"/> surfaces this as
    /// its <see cref="ISfxVoiceControlBackend"/> implementation. Returns 0 when the JS side could
    /// not start the source (the backend maps that to a refused play).
    /// </summary>
    long PlaySourceTracked(string bufferUrl, float pitch, float volume);

    /// <summary>
    /// Plays a one-shot source with a pan in [-1, 1] (0 = centered) routed through a panner
    /// node, and returns the JS-side id tracking it (the same id space PlaySourceTracked uses,
    /// which is what keeps one bookkeeping map). Returns 0 when the JS side could not start the
    /// source (refused play).
    /// </summary>
    long PlaySourceTrackedAt(string bufferUrl, float pan, float pitch, float volume);

    /// <summary>
    /// Re-mixes one tracked voice: the volume re-ramped on its gain node, the pan moved on its
    /// panner (both clamped by the backend first). A no-op for unknown or finished ids — the
    /// <see cref="StopSource(long)"/> contract.
    /// </summary>
    void SetVoiceMix(long id, float volume, float pan);

    /// <summary>Stops the playing source with the given id; a no-op for unknown or finished ids.</summary>
    void StopSource(long id);

    /// <summary>Stops every playing source, tracked or not.</summary>
    void StopAll();

    /// <summary>
    /// Sets the volume of the named bus's persistent gain node in the playing chain (clamped to
    /// [0, 1] by the backend before it reaches here), so a live bus volume change moves the
    /// currently playing voices through that node. The chain owns the fixed
    /// <see cref="BusNames.Master"/>/<see cref="BusNames.Sfx"/> nodes by init; other names are
    /// created on demand (leaf nodes under the master node).
    /// </summary>
    void SetBusVolume(string bus, float volume);

    /// <summary>
    /// Warms the browser HTTP cache for the given URLs (fire-and-forget fetches, no audio
    /// decode): the platform music player on BlazorGL fetches its OGGs by URL on first play,
    /// so pre-populating the cache removes the first-track network delay. The player's
    /// one-time OGG decode on playback remains (the platform API offers no preload seam).
    /// </summary>
    void WarmHttpCache(string[] urls);

    /// <summary>
    /// Releases every prefetched/decoded AudioBuffer on the JS side so a disposed backend
    /// leaves no buffer memory behind (<see cref="WebAudioSfxBackend"/> calls it from
    /// <see cref="WebAudioSfxBackend.Dispose"/>).
    /// </summary>
    void ReleaseAllBuffers();
}

/// <summary>Production <see cref="IWebAudioNative"/> using synchronous [JSImport] calls.</summary>
public sealed partial class WebAudioNative : IWebAudioNative
{
    [JSImport("globalThis.DuackAudio.sfx.initAudioContext")]
    private static partial void InitAudioContextImpl();

    [JSImport("globalThis.DuackAudio.sfx.preloadBuffers")]
    private static partial void PreloadBuffersImpl(string[] urls);

    [JSImport("globalThis.DuackAudio.sfx.hasBuffer")]
    private static partial bool HasBufferImpl(string url);

    [JSImport("globalThis.DuackAudio.sfx.playSource")]
    private static partial void PlaySourceImpl(string bufferUrl, float pitch, float volume);

    [JSImport("globalThis.DuackAudio.sfx.playSourceTracked")]
    [return: JSMarshalAs<JSType.Number>]
    private static partial long PlaySourceTrackedImpl(string bufferUrl, float pitch, float volume);

    [JSImport("globalThis.DuackAudio.sfx.playSourceTrackedAt")]
    [return: JSMarshalAs<JSType.Number>]
    private static partial long PlaySourceTrackedAtImpl(string bufferUrl, float pan, float pitch, float volume);

    [JSImport("globalThis.DuackAudio.sfx.setVoiceMix")]
    private static partial void SetVoiceMixImpl([JSMarshalAs<JSType.Number>] long id, float volume, float pan);

    [JSImport("globalThis.DuackAudio.sfx.stopSource")]
    private static partial void StopSourceImpl([JSMarshalAs<JSType.Number>] long id);

    [JSImport("globalThis.DuackAudio.sfx.stopAll")]
    private static partial void StopAllImpl();

    [JSImport("globalThis.DuackAudio.sfx.setBusVolume")]
    private static partial void SetBusVolumeImpl(string bus, float volume);

    [JSImport("globalThis.DuackAudio.sfx.warmHttpCache")]
    private static partial void WarmHttpCacheImpl(string[] urls);

    [JSImport("globalThis.DuackAudio.sfx.releaseAllBuffers")]
    private static partial void ReleaseAllBuffersImpl();

    /// <inheritdoc />
    public void InitAudioContext() => InitAudioContextImpl();
    /// <inheritdoc />
    public void PreloadBuffers(string[] urls) => PreloadBuffersImpl(urls);
    /// <inheritdoc />
    public bool HasBuffer(string url) => HasBufferImpl(url);
    /// <inheritdoc />
    public void PlaySource(string bufferUrl, float pitch, float volume) => PlaySourceImpl(bufferUrl, pitch, volume);
    /// <inheritdoc />
    public long PlaySourceTracked(string bufferUrl, float pitch, float volume) => PlaySourceTrackedImpl(bufferUrl, pitch, volume);
    /// <inheritdoc />
    public long PlaySourceTrackedAt(string bufferUrl, float pan, float pitch, float volume) => PlaySourceTrackedAtImpl(bufferUrl, pan, pitch, volume);
    /// <inheritdoc />
    public void SetVoiceMix(long id, float volume, float pan) => SetVoiceMixImpl(id, volume, pan);
    /// <inheritdoc />
    public void StopSource(long id) => StopSourceImpl(id);
    /// <inheritdoc />
    public void StopAll() => StopAllImpl();
    /// <inheritdoc />
    public void SetBusVolume(string bus, float volume) => SetBusVolumeImpl(bus, volume);
    /// <inheritdoc />
    public void WarmHttpCache(string[] urls) => WarmHttpCacheImpl(urls);
    /// <inheritdoc />
    public void ReleaseAllBuffers() => ReleaseAllBuffersImpl();
}
