using System;
using System.Collections.Generic;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Headless pins for #349's kill-cue composition: every kill draws from the authored marble
/// bag (a full cycle covers every authored cue exactly once, and no draw repeats the previous
/// one, including across refills), the drawn cues ride the frame as one-shot accounting, and
/// the grenade burst draws its pack's worth of cues in the single frame it kills — the
/// showcase moment those drawn cues ride straight through the capped manager.
/// </summary>
public class DungeonCueBagTests
{
    private const float Dt = DungeonTestPlay.Dt;

    [Fact]
    public void Two_full_bag_cycles_cover_every_authored_cue_exactly_twice_with_no_immediate_repeat()
    {
        var game = DungeonTestPlay.NewGame(1234);
        var drawn = new List<string>();

        // The authored bag fields three cues, so six draws make two full cycles — the
        // smallest run that pins the cycle-composition property exactly.
        var frames = 0;
        while (drawn.Count < DungeonAudio.KillCues.Count * 2)
        {
            if (frames++ > 60_000)
                throw new InvalidOperationException("the dungeon never produced six kill-cue draws");
            var frame = Step(game);
            if (frame.KillCues is not null)
                drawn.AddRange(frame.KillCues);
        }

        // Draw-without-replacement: two full cycles put every authored cue in exactly twice.
        foreach (var cue in DungeonAudio.KillCues)
            Assert.Equal(2, drawn.Count(drawnCue => drawnCue == cue));
        Assert.Equal(DungeonAudio.KillCues.Count * 2, drawn.Count);

        // No draw repeats the previous one (avoidImmediateRepeat), including across refills.
        for (var i = 1; i < drawn.Count; i++)
            Assert.NotEqual(drawn[i - 1], drawn[i]);
    }

    [Fact]
    public void A_kill_draws_from_the_authored_bag_and_the_frame_carries_it_once()
    {
        var game = DungeonTestPlay.NewGame(1234);
        var frame = DriveUntilKillCue(game);

        var drawn = Assert.Single(frame.KillCues!);
        Assert.Contains(drawn, DungeonAudio.KillCues);

        // The kill is one-shot accounting: the next frame carries no kill cues.
        var settled = game.Update(Dt, new DungeonInput(0f, 0f));
        Assert.Null(settled.KillCues);
    }

    [Fact]
    public void The_grenade_burst_draws_multiple_kill_cues_in_one_frame_through_the_capped_manager()
    {
        var failures = new List<string>();
        for (var seed = 1234; seed < 1246; seed++)
        {
            var game = DungeonTestPlay.NewGame(seed);
            game.AutoFire = false;
            DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

            // The capped manager a head runs: the limiter arms itself from the authored
            // config, so the burst's drawn cues play straight through the cap.
            var sfx = BuildCappedSfx();

            // Face the pack's bulk: the lob flies along the facing, so the blast lands in
            // the converging column instead of on empty field.
            var (faceX, faceY) = PackDirection(game);
            game.Update(Dt, new DungeonInput(faceX, faceY));

            var killsBefore = game.Kills;
            for (var i = 0; i < (int)(8f / Dt); i++)
            {
                if (game.Phase == DungeonPhase.RunOver)
                    break;
                if (game.Phase == DungeonPhase.UpgradeChoice)
                    game.CloseUpgradeMenu();
                var frame = game.Update(Dt, new DungeonInput(0f, 0f));
                if (frame.KillCues is not null)
                    foreach (var cue in frame.KillCues)
                        sfx.Play(cue, duck: false);
                sfx.Update(Dt);

                var delta = game.Kills - killsBefore;
                killsBefore = game.Kills;
                if (delta < 2)
                    continue;

                // The showcase moment: one frame draws the burst's pack's worth of cues,
                // and the capped manager holds them without ever passing the cap.
                var drawn = frame.KillCues!;
                Assert.Equal(delta, drawn.Count);
                var cap = DungeonAudio.GlobalVoiceCap;
                Assert.InRange(sfx.ActiveVoiceCount, Math.Min(delta, cap), cap);

                // The bag's no-immediate-repeat rule holds across the frame's own draws.
                for (var cueIndex = 1; cueIndex < drawn.Count; cueIndex++)
                    Assert.NotEqual(drawn[cueIndex - 1], drawn[cueIndex]);
                return;
            }
            failures.Add($"seed {seed}: no multi-kill burst within 8 s");
        }
        throw new InvalidOperationException(string.Join("; ", failures));
    }

    [Fact]
    public void A_bullet_kills_flag_and_cue_survive_the_contact_resolution_sharing_its_frame()
    {
        var game = DungeonTestPlay.NewGame(1234);

        // A frame whose only kill is a bullet kill is the mixed-frame case the contact
        // resolution's fresh frame used to discard: the flag and the drawn cue both resolve
        // before the contacts run, and the returned frame must carry both (#349).
        for (var i = 0; i < 60_000; i++)
        {
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                game.CloseUpgradeMenu();
                continue;
            }
            if (game.Phase == DungeonPhase.RunOver)
            {
                game.StartRun();
                continue;
            }
            var dashing = game.PlayerDashing;
            var killsBefore = game.Kills;
            var frame = game.Update(Dt, DungeonTestPlay.PlayOneFrameForTrace(game));
            // No dash contact this frame means no dash kill shares it: the flag's truth is
            // the bullet kill's alone (a dash that started or ran this frame would have set
            // it inside the contacts regardless).
            if (frame.EnemyKilled && !dashing && !game.PlayerDashing)
            {
                Assert.True(game.Kills > killsBefore, "the flag must ride a real kill");
                Assert.NotNull(frame.KillCues);
                Assert.Single(frame.KillCues);
                return;
            }
        }
        throw new InvalidOperationException("the dungeon never produced a bullet-only kill frame");
    }

    // --- The drive loop: what the heads play per frame, pinned here ---

    private static DungeonFrame Step(DungeonSetup game)
    {
        if (game.Phase == DungeonPhase.UpgradeChoice)
            game.CloseUpgradeMenu();
        if (game.Phase == DungeonPhase.RunOver)
        {
            // The grind outlives one life (the survivors loop's own contract); the run
            // resets but the bag keeps its draw state, so the drawn count still climbs.
            game.StartRun();
            return default;
        }
        return game.Update(Dt, DungeonTestPlay.PlayOneFrameForTrace(game));
    }

    private static DungeonFrame DriveUntilKillCue(DungeonSetup game)
    {
        for (var i = 0; i < 60_000; i++)
        {
            var frame = Step(game);
            if (frame.KillCues is not null)
                return frame;
        }
        throw new InvalidOperationException("the dungeon never produced a kill-cue draw");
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
