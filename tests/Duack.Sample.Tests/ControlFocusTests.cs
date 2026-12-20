using Duack.Sample.Crossfade;
using Duack.Sample.Crossfade.Core;
using Xunit;

namespace Duack.Sample.Tests;

public class ControlFocusTests
{
    [Fact]
    public void Move_ClampsAtBothEnds()
    {
        var top = new ControlFocus(ControlFocus.Track0);
        top.Move(-1);
        Assert.Equal(ControlFocus.Track0, top.Selected);

        var bottom = new ControlFocus(ControlFocus.Count - 1);
        bottom.Move(1);
        Assert.Equal(ControlFocus.Count - 1, bottom.Selected);
    }

    [Fact]
    public void Move_MovesInEitherAxisDirection()
    {
        var focus = new ControlFocus(ControlFocus.Track0);
        focus.Move(1);
        Assert.Equal(ControlFocus.Track1, focus.Selected);
        focus.Move(-1);
        Assert.Equal(ControlFocus.Track0, focus.Selected);
    }

    [Fact]
    public void Activate_OnTheCurrentPlayingTrack_TogglesPlayPause()
    {
        var focus = new ControlFocus(ControlFocus.Track1);
        var action = focus.Activate(currentTrack: ControlFocus.Track1, trackActive: true);
        Assert.Equal(ControlAction.TogglePlayPause, action);
    }

    [Fact]
    public void Activate_OnAnotherTrack_PlaysItLikeTheMouseClick()
    {
        var focus = new ControlFocus(ControlFocus.Track2);
        var action = focus.Activate(currentTrack: ControlFocus.Track1, trackActive: true);
        Assert.Equal(ControlAction.PlayTrack, action);
    }

    [Fact]
    public void Activate_OnTheCurrentTrackWhenStopped_PlaysIt()
    {
        var focus = new ControlFocus(ControlFocus.Track1);
        var action = focus.Activate(currentTrack: ControlFocus.Track1, trackActive: false);
        Assert.Equal(ControlAction.PlayTrack, action);
    }

    [Fact]
    public void Activate_OnTheTransportRows_RunsTheirActions()
    {
        Assert.Equal(ControlAction.PreviousTrack, new ControlFocus(ControlFocus.Previous).Activate(0, false));
        Assert.Equal(ControlAction.TogglePlayPause, new ControlFocus(ControlFocus.PlayPause).Activate(0, false));
        Assert.Equal(ControlAction.Stop, new ControlFocus(ControlFocus.Stop).Activate(0, false));
        Assert.Equal(ControlAction.NextTrack, new ControlFocus(ControlFocus.Next).Activate(0, false));
        Assert.Equal(ControlAction.ToggleCrossfade, new ControlFocus(ControlFocus.Crossfade).Activate(0, false));
    }

    [Fact]
    public void Activate_OnTheVolumeRow_DoesNothing()
    {
        var focus = new ControlFocus(ControlFocus.Volume);
        Assert.Equal(ControlAction.None, focus.Activate(0, false));
    }

    [Fact]
    public void ThePresetRows_MapToTheirPresetIndex()
    {
        var focus = new ControlFocus(ControlFocus.FirstPreset + 2);
        Assert.Equal(2, focus.PresetIndex);
        Assert.Equal(ControlAction.SelectPreset, focus.Activate(0, false));
    }

    [Fact]
    public void Cycle_WrapsBothWays()
    {
        Assert.Equal(3, ControlFocus.Cycle(current: 0, count: 4, delta: -1));
        Assert.Equal(0, ControlFocus.Cycle(current: 3, count: 4, delta: 1));
    }
}
