using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Headless pins for #349's global voice cap: the shared authored config carries the cap
/// (global 8, the authored 3 s one-shot lifetime, oldest-voice stealing), and ~12 s of held
/// fire through the real <see cref="SfxManager"/> over fake clips — the exact drive loop both
/// heads run (age the limiter, then play the frame's drawn cues) — drives the active-voice
/// count to the cap, never past it, and the authored lifetimes drain it back to zero. With no
/// audio content landed the heads' libraries are empty and a missing clip is an audible
/// no-op, so this pin registers the authored cue names over fake clips to exercise the real
/// limiting path.
/// </summary>
public class DungeonVoiceLimitTests
{
    private const float Dt = DungeonTestPlay.Dt;

    [Fact]
    public void The_config_authors_the_global_voice_cap_both_heads_run()
    {
        var config = DungeonAudio.BuildConfig();

        var limits = config.Sfx.VoiceLimits;
        Assert.NotNull(limits);
        Assert.Equal(DungeonAudio.GlobalVoiceCap, limits.GlobalMaxVoices);
        Assert.Equal(DungeonAudio.VoiceSeconds, limits.DefaultVoiceSeconds);
        Assert.Equal(VoiceStealingPolicy.Oldest, limits.DefaultStealingPolicy);
    }

    [Fact]
    public void Twelve_seconds_of_held_fire_reaches_the_cap_and_never_exceeds_it()
    {
        var game = NewFiringGame();
        var sfx = BuildCappedSfx();
        var cap = DungeonAudio.GlobalVoiceCap;
        var maxSeen = 0;

        // Twelve seconds of held fire: bullet kills plus the grenade's automatic bursts,
        // each voice alive for the authored 3 s — far more overlapping demand than the
        // cap of 8 admits.
        for (var i = 0; i < (int)(12f / Dt); i++)
        {
            DriveOneFrame(game, sfx);

            var active = sfx.ActiveVoiceCount;
            Assert.True(active <= cap, $"active voice count {active} exceeded the cap {cap}");
            maxSeen = Math.Max(maxSeen, active);
        }

        // The pressure is real: the cap is reached, not merely never tested.
        Assert.Equal(cap, maxSeen);
    }

    [Fact]
    public void Voices_drain_to_zero_after_the_fire_stops()
    {
        var game = NewFiringGame();
        var sfx = BuildCappedSfx();

        FillToCap(game, sfx);

        // Stop playing and keep aging: the authored lifetimes expire every voice, so the
        // counter drains back to zero — the HUD's slot bars empty out.
        for (var i = 0; i < (int)(5f / Dt); i++)
        {
            sfx.Update(Dt);
            Assert.True(sfx.ActiveVoiceCount <= DungeonAudio.GlobalVoiceCap);
        }

        Assert.Equal(0, sfx.ActiveVoiceCount);
    }

    // --- The head drive loop: what the heads play per frame, pinned here ---

    /// <summary>
    /// A firing run with the grenade owned: bullet kills plus the automatic bursts supply
    /// the wave pressure the pin drives through the cap (the grenade is the cap's on-demand
    /// showcase). The first lob faces the pack's bulk, so a burst lands early.
    /// </summary>
    private static DungeonSetup NewFiringGame()
    {
        var game = DungeonTestPlay.NewGame(1234);
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);
        var (faceX, faceY) = PackDirection(game);
        game.Update(Dt, new DungeonInput(faceX, faceY));
        return game;
    }

    private static DungeonFrame DriveOneFrame(DungeonSetup game, SfxManager sfx)
    {
        if (game.Phase == DungeonPhase.UpgradeChoice)
            game.CloseUpgradeMenu();
        if (game.Phase == DungeonPhase.RunOver)
        {
            game.StartRun();
            return default;
        }

        var frame = game.Update(Dt, DungeonTestPlay.PlayOneFrameForTrace(game));
        // The heads' order: age the limiter on unscaled time, then play the frame's drawn
        // cues — a burst may demand more voices than the cap admits in one frame; the
        // limiter steals the oldest, so the count never passes it.
        sfx.Update(Dt);
        if (frame.KillCues is not null)
            foreach (var cue in frame.KillCues)
                sfx.Play(cue, duck: false);
        return frame;
    }

    private static void FillToCap(DungeonSetup game, SfxManager sfx)
    {
        for (var i = 0; i < (int)(12f / Dt) && sfx.ActiveVoiceCount < DungeonAudio.GlobalVoiceCap; i++)
            DriveOneFrame(game, sfx);
        Assert.Equal(DungeonAudio.GlobalVoiceCap, sfx.ActiveVoiceCount);
    }

    /// <summary>The pack's bulk direction from the player; the fallback faces +X.</summary>
    private static (float X, float Y) PackDirection(DungeonSetup game)
    {
        var sumX = 0f;
        var sumY = 0f;
        foreach (var enemy in game.Enemies)
        {
            sumX += enemy.X - game.PlayerX;
            sumY += enemy.Y - game.PlayerY;
        }
        var length = MathF.Sqrt(sumX * sumX + sumY * sumY);
        return length > 0.001f ? (sumX / length, sumY / length) : (1f, 0f);
    }

    private static SfxManager BuildCappedSfx()
    {
        var library = AudioLibrary.FromFiles(
            new[] { $"SFX/{DungeonAudio.KillCues[0]}.wav", $"SFX/{DungeonAudio.KillCues[1]}.wav", $"SFX/{DungeonAudio.KillCues[2]}.wav" });
        var music = new MusicManager(
            new SilentMusicBackend(),
            new MusicPlaylistController(new PlaylistConfigBuilder().Build()),
            new MusicConfig());
        // No explicit voice limits: the limiter arms itself from the authored config, the
        // same path all three heads ride.
        return new SfxManager(library, new FakeSfxBackend(), music, sfxConfig: DungeonAudio.BuildConfig().Sfx);
    }

    // --- Engine seams, faked: the sample cores are engine-free, so the tests need no device ---

    private sealed class FakeSfxBackend : ISfxBackend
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
