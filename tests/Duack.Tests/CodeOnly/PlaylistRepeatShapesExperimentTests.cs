using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// EXPERIMENT ONLY (exp/playlist-repeat-shapes, issue #53): pins the two candidate
/// shapes for the intro-once-then-loop-forever pattern side by side so the experiment
/// doc can record which expresses it with less surface and wire cost. These tests
/// ride the experiment branch and are never merged as-is.
/// </summary>
public class PlaylistRepeatShapesExperimentTests
{
    private static MusicPlaylistController Playing(PlaylistConfig config, string playlist)
    {
        var controller = new MusicPlaylistController(config);
        controller.Play(playlist);
        return controller;
    }

    private static void Complete(MusicPlaylistController controller, int times)
    {
        for (var i = 0; i < times; i++)
            controller.NotifyTrackCompleted();
    }

    // ---------- Shape A: per-track PlaylistTrack.Repeat ----------

    public class ShapeA_PerTrackFlag
    {
        [Fact]
        public void Intro_plays_once_then_the_flagged_track_loops_forever()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Tracks =
                {
                    new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
                    new PlaylistTrack { Name = "battle-loop", Context = "Battle", Repeat = true },
                },
            };

            var controller = Playing(config, "battle");

            Assert.Equal("battle-intro", controller.CurrentTrack!.Name);
            Complete(controller, 1);
            Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
            Complete(controller, 25);
            Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
            Assert.True(controller.IsPlaying);
        }

        [Fact]
        public void Next_breaks_a_flagged_track_loop_and_moves_on()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Tracks =
                {
                    new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
                    new PlaylistTrack { Name = "battle-loop", Context = "Battle", Repeat = true },
                },
            };

            var controller = Playing(config, "battle");
            Complete(controller, 1);
            controller.Next();

            // Skipping the flagged loop track from the playlist end stops the
            // playlist (repeat Off), consistent with unflagged manual skips.
            Assert.Null(controller.CurrentTrack);
            Assert.False(controller.IsPlaying);
        }

        [Fact]
        public void Flag_wins_over_playlist_level_Off()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.Off,
                Tracks = { new PlaylistTrack { Name = "loop", Context = "Battle", Repeat = true } },
            };

            var controller = Playing(config, "battle");
            Complete(controller, 3);

            Assert.Equal("loop", controller.CurrentTrack!.Name);
        }

        [Fact]
        public void Flag_is_ignored_while_a_bag_shuffle_draws_order()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.Playlist,
                Shuffle = PlaylistShuffleMode.Bag,
                Tracks =
                {
                    new PlaylistTrack { Name = "a", Context = "Battle", Repeat = true },
                    new PlaylistTrack { Name = "b", Context = "Battle" },
                },
            };

            var controller = Playing(config, "battle");
            var played = new List<string> { controller.CurrentTrack!.Name };
            for (var i = 0; i < 10; i++)
            {
                controller.NotifyTrackCompleted();
                played.Add(controller.CurrentTrack!.Name);
            }

            // The bag owns order under shuffle: the flagged track never immediately
            // repeats itself (no loop formed) and the playlist keeps playing.
            for (var i = 1; i < played.Count; i++)
                Assert.NotEqual(played[i - 1], played[i]);
            Assert.True(controller.IsPlaying);
        }

        [Fact]
        public void The_new_flag_round_trips_through_the_source_generated_playlist_json()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = "battle-loop", Context = "Battle", Repeat = true } },
            };

            var json = PlaylistJson.Serialize(config);
            var parsed = PlaylistJson.Parse(json);

            Assert.True(parsed!.TryGet("battle", out var definition));
            Assert.True(definition.Tracks[0].Repeat);
        }
    }

    // ---------- Shape B: PlaylistRepeatMode.FromIndex + RepeatFromIndex ----------

    public class ShapeB_RepeatFromIndex
    {
        [Fact]
        public void Intro_plays_once_then_the_playlist_loops_from_the_authored_index()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.FromIndex,
                RepeatFromIndex = 1,
                Tracks =
                {
                    new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
                    new PlaylistTrack { Name = "battle-loop", Context = "Battle" },
                },
            };

            var controller = Playing(config, "battle");

            Assert.Equal("battle-intro", controller.CurrentTrack!.Name);
            Complete(controller, 1);
            Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
            Complete(controller, 25);
            Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
            Assert.True(controller.IsPlaying);
        }

        [Fact]
        public void Next_breaks_the_from_index_loop_when_repeat_is_playlist_level()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.FromIndex,
                RepeatFromIndex = 1,
                Tracks =
                {
                    new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
                    new PlaylistTrack { Name = "battle-loop", Context = "Battle" },
                },
            };

            var controller = Playing(config, "battle");
            Complete(controller, 1);
            controller.Next();

            // A manual Next from the loop track wraps the playlist (mode != Off),
            // so it lands on the intro again - the loop re-forms from the index.
            Assert.Equal("battle-intro", controller.CurrentTrack!.Name);
        }

        [Fact]
        public void An_out_of_range_authored_index_is_clamped_not_crashed()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.FromIndex,
                RepeatFromIndex = 99,
                Tracks =
                {
                    new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
                    new PlaylistTrack { Name = "battle-loop", Context = "Battle" },
                },
            };

            var controller = Playing(config, "battle");
            Complete(controller, 2);

            Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
            Assert.True(controller.IsPlaying);
        }

        [Fact]
        public void Under_bag_shuffle_the_cycle_refills_like_playlist_repeat()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.FromIndex,
                RepeatFromIndex = 1,
                Shuffle = PlaylistShuffleMode.Bag,
                Tracks =
                {
                    new PlaylistTrack { Name = "a", Context = "Battle" },
                    new PlaylistTrack { Name = "b", Context = "Battle" },
                },
            };

            var controller = Playing(config, "battle");
            Complete(controller, 2);

            Assert.True(controller.IsPlaying);
        }

        [Fact]
        public void The_new_mode_and_index_round_trip_through_the_source_generated_playlist_json()
        {
            var config = new PlaylistConfig();
            config.Playlists["battle"] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.FromIndex,
                RepeatFromIndex = 1,
                Tracks = { new PlaylistTrack { Name = "battle-loop", Context = "Battle" } },
            };

            var json = PlaylistJson.Serialize(config);
            var parsed = PlaylistJson.Parse(json);

            Assert.True(parsed!.TryGet("battle", out var definition));
            Assert.Equal(PlaylistRepeatMode.FromIndex, definition.Repeat);
            Assert.Equal(1, definition.RepeatFromIndex);
        }
    }
}
