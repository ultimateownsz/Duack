using System.Collections.Generic;
using Duack;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's audio config, authored once so all three heads provably run the same mix:
/// "calm" is the identity baseline, "combat" ducks the music bus while the sfx bus stays
/// loud. Fade durations live in <see cref="DungeonTuning"/> beside the thresholds that
/// drive them. The kill cues draw from the authored marble bag under the global voice
/// cap, so the pack's pressure spends its voices instead of stacking unbounded ones (#349).
/// </summary>
public static class DungeonAudio
{
    /// <summary>The global SFX voice cap all three heads run; the HUD draws one slot bar per cap voice.</summary>
    public const int GlobalVoiceCap = 8;

    /// <summary>
    /// The authored lifetime of a capped voice: long enough that the fight's real pressure
    /// (cooldown-gated volleys plus the grenade's pack burst) overlaps well past the cap.
    /// </summary>
    public const float VoiceSeconds = 3f;

    /// <summary>
    /// The kill-cue bag's composition: authored config, drawn per kill without immediate
    /// repeats so consecutive kills never sound the same (#349, the #281 shape). The names
    /// must match the audio content the audio-content box ships exactly; until then every
    /// draw is a missing clip, an audible no-op.
    /// </summary>
    public static readonly IReadOnlyList<string> KillCues = new[] { "hit-1", "hit-2", "hit-3" };

    public static AudioConfig BuildConfig() =>
        new AudioConfigBuilder()
            .WithMixState(DungeonMix.Calm.Name(), s => s
                .Bus(BusNames.Music, 1f)
                .Bus(BusNames.Sfx, 1f))
            .WithMixState(DungeonMix.Combat.Name(), s => s
                .Bus(BusNames.Music, 0.4f)
                .Bus(BusNames.Sfx, 1f))
            .WithVoiceLimit(
                globalMaxVoices: GlobalVoiceCap,
                defaultVoiceSeconds: VoiceSeconds,
                defaultStealingPolicy: VoiceStealingPolicy.Oldest)
            .Build();
}
