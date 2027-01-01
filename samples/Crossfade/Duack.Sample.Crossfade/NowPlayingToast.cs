using System;

namespace Duack.Sample.Crossfade;

/// <summary>
/// The now-playing toast's visibility and content, engine-free so the headless sample
/// tests pin it and all three heads draw the same thing. A track change is an event with
/// no world position, so its announcement lives in a corner toast: the crossfade itself
/// announces the change audibly, the toast names what is now playing. The model is fed
/// the manager's current-track readback each frame (null when nothing plays): a new name
/// shows the toast for the authored hold and then fades it out, a steady readback is not
/// a new event, a change landing mid-fade re-arms the toast with the new name, and a stop
/// lets a toast already on screen finish its course - it reports the change that happened,
/// the status line owns the state.
/// </summary>
public sealed class NowPlayingToast
{
    /// <summary>How long the toast holds fully visible after a track change.</summary>
    public const float HoldSeconds = 3f;

    /// <summary>How long the fade-out after the hold takes.</summary>
    public const float FadeSeconds = 0.5f;

    /// <summary>The toast's inset from the screen's left edge. Bottom-left is the corner
    /// nothing else in this sample claims: the transport cluster sits center/right, the
    /// story sample's caption owns top-right, the settings pill top-center.</summary>
    public const int MarginX = 16;

    /// <summary>The toast's inset from the screen's bottom edge: high enough to clear the
    /// web head's one-line host-status strip that runs along the bottom of its page, a
    /// height the desktop and KNI heads' free corners read the same way.</summary>
    public const int MarginBottom = 40;

    /// <summary>The toast text's inset inside the panel.</summary>
    public const int PaddingX = 12;
    public const int PaddingY = 7;

    /// <summary>Whether the heads draw the toast this frame.</summary>
    public bool Visible { get; private set; }

    /// <summary>The toast's text: what is now playing, named.</summary>
    public string Text { get; private set; } = "";

    /// <summary>The draw opacity: 1 through the hold, then down to 0 across the fade.</summary>
    public float Alpha { get; private set; }

    private string? _announced;
    private float _holdRemaining;

    /// <summary>
    /// Advances the toast from the frame's track readback: a new non-empty name announces
    /// (and re-arms mid-fade), the same name lets the current showing run, an empty one
    /// only re-arms the next start.
    /// </summary>
    public void Update(string? currentTrackName, float deltaSeconds)
    {
        if (string.IsNullOrEmpty(currentTrackName))
        {
            // Nothing plays: the next start announces again, the same track included.
            _announced = null;
        }
        else if (currentTrackName != _announced)
        {
            _announced = currentTrackName;
            Text = "Now playing: " + currentTrackName;
            Visible = true;
            Alpha = 1f;
            _holdRemaining = HoldSeconds;
            return;
        }

        if (!Visible)
            return;

        _holdRemaining -= deltaSeconds;
        if (_holdRemaining > 0f)
            return;

        Alpha = Math.Max(0f, 1f + _holdRemaining / FadeSeconds);
        if (Alpha <= 0f)
            Visible = false;
    }
}
