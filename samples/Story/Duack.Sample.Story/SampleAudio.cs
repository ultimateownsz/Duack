using System.Linq;

namespace Duack.Sample.Story;

/// <summary>
/// The demo configuration both samples share — this wiring used to be copy-pasted into the
/// desktop <c>Game1</c> and the web <c>Index.razor</c>. One definition here means the desktop
/// (MonoGame) and web (KNI) heads provably play the same mix, pinned by
/// <c>Duack.Sample.Story.Tests</c> without any engine dependency.
/// </summary>
public static class SampleAudio
{
    /// <summary>Duck-source name the sfx cue path pulses (matches the "sfx" duck source below).</summary>
    public const string SfxDuckSource = "sfx";

    /// <summary>The demo's user bus: the notice cue routes here.</summary>
    public const string AmbienceBus = "ambience";

    /// <summary>
    /// Builds the auto-playlists for a discovered library: one looping single-track playlist per
    /// track (scene music addressed by track name) plus the bag-shuffled <c>music</c> playlist.
    /// The <c>battle</c> track gets the <c>Battle</c> context; every other track gets
    /// <c>Overworld</c>.
    /// </summary>
    public static PlaylistConfig BuildPlaylists(AudioLibrary library) =>
        library.BuildPlaylists(new AudioLibraryPlaylistOptions
        {
            ContextForTrack = name => name == StoryController.BattlePlaylist ? "Battle" : "Overworld",
        });

    /// <summary>
    /// One mixer readback line for the demo HUD: every bus of the resolved table - the fixed
    /// sfx bus through the same machinery as the user ambience bus - with its live effective
    /// gain and duck contribution. Both heads print exactly this string, so the shared
    /// <see cref="BusMixer.Views"/> readback cannot drift between them.
    /// </summary>
    public static string DescribeBuses(BusMixer buses) =>
        string.Join(", ", buses.Views.Select(v => $"{v.Name}: gain={v.EffectiveGain:0.##}, duck={v.DuckRatio:0.##}"));

    /// <summary>Builds the shared demo mix: masters, contexts, crossfade, ducking, mix states.</summary>
    public static AudioConfig BuildConfig() =>
        new AudioConfigBuilder()
            .WithMasterVolume(0.8f)
            .WithMusicMasterVolume(0.8f)
            .WithContext("Overworld", 1f)
            .WithContext("Battle", 0.9f)
            .WithDuckSource(SfxDuckSource, new DuckSourceConfig
            {
                Ratio = 0.3f,
                AttackSeconds = 0.06f,
                HoldSeconds = 0.15f,
                ReleaseSeconds = 0.1f,
            })
            .WithBus(AmbienceBus, 0.55f) // the notice cue rides the ambience bus
            // A listenable window - the acceptance is judged by ear (the worst moment of the
            // crossfade-under-ease) - matching the library's 3.5 s default, still authored
            // explicitly. Consumers set their own value either way.
            .WithCrossfadeSeconds(3.5f)
            // "calm" is the identity baseline - every factor 1, so the field's cues (the notice
            // rides the 0.55 ambience bus) stay audible at their authored loudness; the listening
            // session found a dimmed ambience factor buried the notice cue under its own duck.
            // "combat" is the acceptance story: the music dips to 40% while the sfx open up.
            .WithMixState("calm", s => s.Bus("music", 1f).Bus("sfx", 1f).Bus(AmbienceBus, 1f))
            .WithMixState("combat", s => s.Bus("music", 0.4f).Bus("sfx", 1f).Bus(AmbienceBus, 1f))
            .Build();
}
