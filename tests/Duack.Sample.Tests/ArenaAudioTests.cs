using Duack.Sample.HoardArena;

namespace Duack.Sample.Tests;

/// <summary>
/// Headless pins for the arena's authored mix (#275): the shared sample-portfolio bus
/// vocabulary (the named <c>ambience</c> and <c>ui</c> buses sit alongside the defaults;
/// un-routed cues land on <c>sfx</c>) and the voice-limit config both heads run.
/// </summary>
public class ArenaAudioTests
{
    [Fact]
    public void The_mix_declares_the_shared_portfolio_buses_alongside_the_defaults()
    {
        var config = ArenaAudio.BuildConfig();

        Assert.Equal(0.8f, config.Buses["ambience"].Volume);
        Assert.Equal(0.9f, config.Buses["ui"].Volume);
        // The three pre-registered buses stay in the table the builder starts from.
        Assert.Contains(BusNames.Master, config.Buses.Keys);
        Assert.Contains(BusNames.Music, config.Buses.Keys);
        Assert.Contains(BusNames.Sfx, config.Buses.Keys);
    }

    [Fact]
    public void The_mix_authors_the_global_voice_cap_both_heads_run()
    {
        var config = ArenaAudio.BuildConfig();

        var limits = config.Sfx.VoiceLimits;
        Assert.NotNull(limits);
        Assert.Equal(ArenaAudio.GlobalVoiceCap, limits.GlobalMaxVoices);
        Assert.Equal(ArenaAudio.VoiceSeconds, limits.DefaultVoiceSeconds);
        Assert.Equal(VoiceStealingPolicy.Oldest, limits.DefaultStealingPolicy);
    }
}
