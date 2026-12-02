using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Pins the per-track repeat flag (<see cref="PlaylistTrack.Repeat"/>) adopted for issue #53's
/// "intro once, then loop the last track forever" pattern: a flagged track loops on natural
/// completion regardless of the playlist-level mode, <see cref="MusicPlaylistController.Next"/>
/// breaks the loop (a skip is an explicit request to move on), and the flag is ignored while a
/// bag shuffle draws order, because the bag owns order under shuffle.
/// </summary>
public class PerTrackRepeatTests
{
    private static MusicPlaylistController Playing(PlaylistDefinition definition, string name = "battle")
    {
        var controller = new MusicPlaylistController(new PlaylistConfig { Playlists = { [name] = definition } });
        controller.Play(name);
        return controller;
    }

    private static void Complete(MusicPlaylistController controller, int times)
    {
        for (var i = 0; i < times; i++)
            controller.NotifyTrackCompleted();
    }

    private static PlaylistDefinition IntroLoop() => new()
    {
        Tracks =
        {
            new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
            new PlaylistTrack { Name = "battle-loop", Context = "Battle", Repeat = true },
        },
    };

    [Fact]
    public void The_intro_plays_once_then_the_flagged_track_loops_forever()
    {
        var controller = Playing(IntroLoop());

        Assert.Equal("battle-intro", controller.CurrentTrack!.Name);
        Complete(controller, 1);
        Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
        Complete(controller, 25);
        Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
        Assert.True(controller.IsPlaying);
    }

    [Fact]
    public void TrackCompleted_still_carries_the_finished_track_while_a_flagged_loop_runs()
    {
        var controller = Playing(IntroLoop());
        var finished = new List<string>();
        controller.TrackCompleted += track => finished.Add(track.Name);

        Complete(controller, 3);

        Assert.Equal(new[] { "battle-intro", "battle-loop", "battle-loop" }, finished);
        Assert.Equal("battle-loop", controller.CurrentTrack!.Name);
    }

    [Fact]
    public void Next_breaks_a_flagged_loop_and_stops_at_the_playlist_end_under_Off()
    {
        var controller = Playing(IntroLoop());
        Complete(controller, 1);
        controller.Next();

        Assert.Null(controller.CurrentTrack);
        Assert.False(controller.IsPlaying);
    }

    [Fact]
    public void Next_from_a_mid_playlist_flagged_track_moves_to_its_successor()
    {
        var controller = Playing(new PlaylistDefinition
        {
            Tracks =
            {
                new PlaylistTrack { Name = "intro", Context = "Battle" },
                new PlaylistTrack { Name = "loop", Context = "Battle", Repeat = true },
                new PlaylistTrack { Name = "victory", Context = "Battle" },
            },
        });
        Complete(controller, 1);
        controller.Next();

        Assert.Equal("victory", controller.CurrentTrack!.Name);
    }

    [Fact]
    public void The_flag_wins_over_playlist_level_Off()
    {
        var controller = Playing(new PlaylistDefinition
        {
            Repeat = PlaylistRepeatMode.Off,
            Tracks = { new PlaylistTrack { Name = "loop", Context = "Battle", Repeat = true } },
        });

        Complete(controller, 3);

        Assert.Equal("loop", controller.CurrentTrack!.Name);
        Assert.True(controller.IsPlaying);
    }

    [Fact]
    public void The_flag_is_ignored_while_a_bag_shuffle_draws_order()
    {
        var controller = Playing(new PlaylistDefinition
        {
            Repeat = PlaylistRepeatMode.Playlist,
            Shuffle = PlaylistShuffleMode.Bag,
            Tracks =
            {
                new PlaylistTrack { Name = "a", Context = "Battle", Repeat = true },
                new PlaylistTrack { Name = "b", Context = "Battle" },
            },
        }, "shuffled");
        var played = new List<string> { controller.CurrentTrack!.Name };
        for (var i = 0; i < 10; i++)
        {
            controller.NotifyTrackCompleted();
            played.Add(controller.CurrentTrack!.Name);
        }

        for (var i = 1; i < played.Count; i++)
            Assert.NotEqual(played[i - 1], played[i]);
        Assert.True(controller.IsPlaying);
    }

    [Fact]
    public void The_builder_authors_the_flag_so_the_readme_pattern_is_expressible_in_code()
    {
        var playlists = new PlaylistConfigBuilder()
            .WithPlaylist("battle-sequence", p => p
                .Track("battle-intro", "Battle")
                .Track("battle-loop", "Battle", repeat: true)
                .Repeat(PlaylistRepeatMode.Off))
            .Build();

        Assert.True(playlists.TryGet("battle-sequence", out var definition));
        Assert.False(definition.Tracks[0].Repeat);
        Assert.True(definition.Tracks[1].Repeat);
    }
}
