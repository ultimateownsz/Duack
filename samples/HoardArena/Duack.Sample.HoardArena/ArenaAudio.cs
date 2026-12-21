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

    /// <summary>The auto-built playlists: one looping single-track playlist per discovered track.</summary>
    public static PlaylistConfig BuildPlaylists(AudioLibrary library) => library.BuildPlaylists();

    /// <summary>Builds the shared arena mix: masters and the sfx duck source for the wave sting.</summary>
    public static AudioConfig BuildConfig() =>
        new AudioConfigBuilder()
            .WithMasterVolume(0.8f)
            .WithMusicMasterVolume(0.7f)
            .WithSfxMasterVolume(0.9f)
            .WithDuckSource(SfxDuckSource, new DuckSourceConfig
            {
                Ratio = 0.4f,
                AttackSeconds = 0.06f,
                HoldSeconds = 0.15f,
                ReleaseSeconds = 0.2f,
            })
            .Build();
}
