using System;

namespace Duack.Sample.Crossfade.Core;

/// <summary>
/// The crossfade sample's gamepad focus model, engine-free so the headless sample
/// tests pin it: which control the pad highlights, how the highlight moves, and what
/// activating it means. The game translates hardware input (KNI <c>GamePad</c> edges,
/// stick positions) into these calls and runs the actions back. The indices are the
/// page's visual order: the three track rows, then the right column top-down
/// (previous, play/pause, stop, next, crossfade toggle, volume, the four duration
/// presets).
/// </summary>
public sealed class ControlFocus
{
    public const int Track0 = 0;
    public const int Track1 = 1;
    public const int Track2 = 2;
    public const int Previous = 3;
    public const int PlayPause = 4;
    public const int Stop = 5;
    public const int Next = 6;
    public const int Crossfade = 7;
    public const int Volume = 8;
    public const int FirstPreset = 9;
    public const int Count = 13;

    public ControlFocus(int initial = Track0) => Selected = initial;

    /// <summary>The control the pad's highlight sits on.</summary>
    public int Selected { get; private set; }

    /// <summary>Moves the highlight, clamped to the control range.</summary>
    public void Move(int delta) => Selected = Math.Clamp(Selected + delta, 0, Count - 1);

    /// <summary>
    /// What activating the highlighted control means. A track row answers like the
    /// mouse click on it: the current track (playing or paused) toggles play/pause,
    /// any other row - or a stopped mix - plays that row's track through the crossfade
    /// the toggle selects. The volume row is adjusted with the stick, not activated.
    /// </summary>
    public ControlAction Activate(int currentTrack, bool trackActive) => Selected switch
    {
        < Previous when Selected == currentTrack && trackActive => ControlAction.TogglePlayPause,
        < Previous => ControlAction.PlayTrack,
        Previous => ControlAction.PreviousTrack,
        PlayPause => ControlAction.TogglePlayPause,
        Stop => ControlAction.Stop,
        Next => ControlAction.NextTrack,
        Crossfade => ControlAction.ToggleCrossfade,
        Volume => ControlAction.None,
        _ => ControlAction.SelectPreset,
    };

    /// <summary>The duration preset the highlight sits on, or -1.</summary>
    public int PresetIndex => Selected >= FirstPreset ? Selected - FirstPreset : -1;

    /// <summary>Cycles a preset index with wraparound in both directions.</summary>
    public static int Cycle(int current, int count, int delta) =>
        ((current + delta) % count + count) % count;
}

/// <summary>The commands the focus model hands back; the game runs each one.</summary>
public enum ControlAction
{
    None,
    PlayTrack,
    TogglePlayPause,
    PreviousTrack,
    NextTrack,
    Stop,
    ToggleCrossfade,
    SelectPreset,
}
