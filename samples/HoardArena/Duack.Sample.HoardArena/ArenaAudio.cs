using System.Collections.Generic;
using System.Linq;

namespace Duack.Sample.HoardArena;

/// <summary>
/// The demo configuration both heads share, so the desktop (MonoGame) and web (KNI) heads
/// provably play the same mix — pinned by <c>Duack.Sample.Tests</c> without any engine
/// dependency. The arena reuses the existing sample cues (the portfolio's audio rule:
/// agents author no audio); the shots ride the standard <c>sfx</c> path without ducking
/// (a machine-gun duck pulse would pump the music), while the wave-spawn sting ducks.
/// </summary>
public static class ArenaAudio
{
    /// <summary>Duck-source name the wave-spawn sting pulses (declared below).</summary>
    public const string SfxDuckSource = "sfx";

    /// <summary>The single looping arena track, addressed by its auto-built playlist name.</summary>
    public const string ArenaPlaylist = "battle";

    /// <summary>The global SFX voice cap both heads run; the HUD draws one slot bar per cap voice.</summary>
    public const int GlobalVoiceCap = 8;

    /// <summary>
    /// The authored lifetime of a capped voice: long enough that the wave's real burst
    /// (cooldown-gated shots plus kill stings) overlaps well past the cap and pressures it.
    /// </summary>
    public const float VoiceSeconds = 3f;

    /// <summary>
    /// The kill-cue bag's composition: authored config, drawn per kill without immediate
    /// repeats so cue variation is audible under gameplay (#275). The variants are the shared
    /// sample cues (the portfolio's audio rule: agents author no audio).
    /// </summary>
    public static readonly IReadOnlyList<string> KillCues = new[] { "hit-1", "hit-2", "hit-3" };

    /// <summary>
    /// The voice limits both heads run through <see cref="SfxManager"/> (aged by
    /// <see cref="SfxManager.Update"/> with unscaled time, as with the fades).
    /// </summary>
    public static VoiceLimitConfig BuildVoiceLimits() => new()
    {
        GlobalMaxVoices = GlobalVoiceCap,
        DefaultVoiceSeconds = VoiceSeconds,
        DefaultStealingPolicy = VoiceStealingPolicy.Oldest,
    };

    /// <summary>The auto-built playlists: one looping single-track playlist per discovered track.</summary>
    public static PlaylistConfig BuildPlaylists(AudioLibrary library) => library.BuildPlaylists();

    /// <summary>Builds the shared arena mix: masters, the portfolio's shared bus vocabulary,
    /// the sfx duck source for the wave sting, and the global voice cap.</summary>
    public static AudioConfig BuildConfig() =>
        new AudioConfigBuilder()
            .WithMasterVolume(0.8f)
            .WithMusicMasterVolume(0.7f)
            .WithSfxMasterVolume(0.9f)
            // The sample-portfolio bus vocabulary: plays routed to "ambience" are world
            // audio, plays routed to "ui" are interface; every un-routed play — all of this
            // arena's cues — lands on the fixed sfx bus.
            .WithBus("ambience", 0.8f)
            .WithBus("ui", 0.9f)
            .WithDuckSource(SfxDuckSource, new DuckSourceConfig
            {
                Ratio = 0.4f,
                AttackSeconds = 0.06f,
                HoldSeconds = 0.15f,
                ReleaseSeconds = 0.2f,
            })
            .WithVoiceLimit(
                globalMaxVoices: GlobalVoiceCap,
                defaultVoiceSeconds: VoiceSeconds,
                defaultStealingPolicy: VoiceStealingPolicy.Oldest)
            .Build();
}
