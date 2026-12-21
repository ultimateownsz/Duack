using System;
using System.Collections.Generic;
using System.Linq;
using Duack.Sample.HoardArena;

namespace Duack.Sample.Tests;

/// <summary>
/// Headless pins for #275's audio accounting: kill cues draw from the authored bag (a full
/// cycle covers every cue exactly once, and no draw repeats the previous cue), and the global
/// voice cap holds under the wave's real burst pressure — holding fire drives far more
/// overlapping plays than the cap, and <see cref="SfxManager.ActiveVoiceCount"/> reaches the
/// cap but never exceeds it. The SFX system runs through the real <see cref="SfxManager"/>
/// over fake engine seams; the drive loop plays exactly what an arena head plays per frame
/// (the shot cue, then each kill cue, then the aged update).
/// </summary>
public class ArenaVoiceLimitTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Kill_cues_draw_from_the_authored_bag_without_immediate_repeats()
    {
        var random = new Random(1234);
        var arena = new ArenaController(random, new[] { "kill-a", "kill-b", "kill-c" });
        var drawn = new List<string>();

        // Seven kills: wave 1 fields 3 enemies, wave 2 fields 4 — six draws make two full
        // bag cycles, the smallest run that pins the cycle-composition property exactly.
        while (drawn.Count < 6)
        {
            if (drawn.Count > 100_000)
                throw new InvalidOperationException("the arena never produced six kills");
            var frame = Step(arena);
            if (frame.KillCues is not null)
                drawn.AddRange(frame.KillCues);
        }

        // Draw-without-replacement: two full cycles put every authored cue in exactly twice.
        Assert.Equal(2, drawn.Count(cue => cue == "kill-a"));
        Assert.Equal(2, drawn.Count(cue => cue == "kill-b"));
        Assert.Equal(2, drawn.Count(cue => cue == "kill-c"));
        Assert.Equal(6, drawn.Count);

        // No draw repeats the previous one (avoidImmediateRepeat), including across refills.
        for (var i = 1; i < drawn.Count; i++)
            Assert.NotEqual(drawn[i - 1], drawn[i]);
    }

    [Fact]
    public void A_kill_defaults_to_the_arena_authored_bag_and_the_frame_carries_it()
    {
        var arena = new ArenaController();
        var frame = DriveUntilKill(arena);

        var killCue = Assert.Single(frame.KillCues!);
        Assert.Contains(killCue, ArenaAudio.KillCues);

        // The kill is one-shot accounting: the next frame carries no kill cues.
        var settled = arena.Update(Dt, default);
        Assert.Null(settled.KillCues);
    }

    [Fact]
    public void The_voice_cap_holds_under_the_wave_burst_and_reaches_the_cap()
    {
        var arena = new ArenaController();
        var sfx = BuildCappedSfx();
        var cap = ArenaAudio.GlobalVoiceCap;
        var maxSeen = 0;

        // Twelve seconds of held fire: three-plus waves of shots and kills, each voice alive
        // for the authored 3 s — far more overlapping demand than the cap of 8 admits.
        for (var i = 0; i < (int)(12f / Dt); i++)
        {
            var frame = arena.Update(Dt, AimAtNearest(arena));
            PlayArenaFrame(sfx, frame);
            sfx.Update(Dt);

            var active = sfx.ActiveVoiceCount;
            Assert.True(active <= cap, $"active voice count {active} exceeded the cap {cap}");
            maxSeen = Math.Max(maxSeen, active);
        }

        // The pressure is real: the cap is reached, not merely never tested.
        Assert.Equal(cap, maxSeen);
    }

    [Fact]
    public void The_voice_cap_counts_aged_voices_down_after_the_burst_stops()
    {
        var arena = new ArenaController();
        var sfx = BuildCappedSfx();

        FillToCap(sfx, arena);

        // Stop firing and keep aging: the authored lifetimes expire every voice, so the
        // counter drains back to zero — the HUD's slot bars empty out.
        for (var i = 0; i < (int)(4f / Dt); i++)
        {
            sfx.Update(Dt);
            Assert.True(sfx.ActiveVoiceCount <= ArenaAudio.GlobalVoiceCap);
        }

        Assert.Equal(0, sfx.ActiveVoiceCount);
    }

    // --- The head drive loop: what both heads play per frame, pinned here ---

    private static void PlayArenaFrame(SfxManager sfx, in ArenaFrame frame)
    {
        if (frame.Sfx is not null)
            sfx.Play(frame.Sfx, frame.Pitch, duck: false);
        if (frame.KillCues is not null)
            foreach (var cue in frame.KillCues)
                sfx.Play(cue, duck: false);
    }

    private static SfxManager BuildCappedSfx()
    {
        var library = new AudioLibraryManifest
        {
            Sfx = { ArenaController.ShootCue, ArenaController.WaveSpawnCue, ArenaAudio.KillCues[0], ArenaAudio.KillCues[1], ArenaAudio.KillCues[2] },
        };
        var music = new MusicManager(
            new SilentMusicBackend(),
            new MusicPlaylistController(new PlaylistConfigBuilder().Build()),
            new MusicConfig());
        return new SfxManager(
            AudioLibrary.FromManifest(library),
            new RecordingSfxBackend(),
            music,
            sfxConfig: ArenaAudio.BuildConfig().Sfx,
            voiceLimits: ArenaAudio.BuildVoiceLimits());
    }

    private static void FillToCap(SfxManager sfx, ArenaController arena)
    {
        for (var i = 0; i < (int)(6f / Dt) && sfx.ActiveVoiceCount < ArenaAudio.GlobalVoiceCap; i++)
        {
            var frame = arena.Update(Dt, AimAtNearest(arena));
            PlayArenaFrame(sfx, frame);
            sfx.Update(Dt);
        }
        Assert.Equal(ArenaAudio.GlobalVoiceCap, sfx.ActiveVoiceCount);
    }

    // --- Arena driving (the same shape as ArenaControllerTests' helpers) ---

    private static ArenaInput AimAtNearest(ArenaController arena)
    {
        if (arena.Enemies.Count == 0)
            return default;
        var target = arena.Enemies.OrderBy(e => e.Y).First();
        return new ArenaInput(Math.Clamp((target.X - arena.PlayerX) / 10f, -1f, 1f), 0, Shoot: true);
    }

    private static ArenaFrame Step(ArenaController arena) => arena.Update(Dt, AimAtNearest(arena));

    private static ArenaFrame DriveUntilKill(ArenaController arena)
    {
        for (var i = 0; i < 4000; i++)
        {
            var frame = Step(arena);
            if (frame.KillCues is not null)
                return frame;
        }
        throw new InvalidOperationException("the arena never produced a kill");
    }

    // --- Engine seams, faked: the sample cores are engine-free, so the tests need no device ---

    private sealed class RecordingSfxBackend : ISfxBackend
    {
        public bool Play(string cueName, float pitch, float volume) => true;

        public void Stop() { }
    }

    private sealed class SilentMusicBackend : IMusicBackend
    {
        public bool SupportsOverlap => true;

        public bool SupportsSeek => false;

        public bool IsPaused => false;

        public bool IsTrackPlaying => false;

        public TimeSpan Position => TimeSpan.Zero;

        public TimeSpan Duration => TimeSpan.Zero;

        public event EventHandler? TrackEnded { add { } remove { } }

        public void PlayTrack(string trackName, float initialVolume, float pitch) { }

        public void SetActiveVolume(float volume) { }

        public void SetOutgoingVolume(float volume) { }

        public void StopOutgoing() { }

        public void Stop() { }

        public void Pause() { }

        public void Resume() { }

        public void Seek(TimeSpan position) { }

        public void Update(float deltaSeconds) { }
    }
}
