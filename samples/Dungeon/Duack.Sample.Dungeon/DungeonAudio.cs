using Duack;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's audio config, authored once so both heads provably run the same mix:
/// "calm" is the identity baseline, "combat" ducks the music bus while the sfx bus stays
/// loud. Fade durations live in <see cref="DungeonTuning"/> beside the thresholds that
/// drive them.
/// </summary>
public static class DungeonAudio
{
    public static AudioConfig BuildConfig() =>
        new AudioConfigBuilder()
            .WithMixState(DungeonMix.Calm.Name(), s => s
                .Bus(BusNames.Music, 1f)
                .Bus(BusNames.Sfx, 1f))
            .WithMixState(DungeonMix.Combat.Name(), s => s
                .Bus(BusNames.Music, 0.4f)
                .Bus(BusNames.Sfx, 1f))
            .Build();
}
