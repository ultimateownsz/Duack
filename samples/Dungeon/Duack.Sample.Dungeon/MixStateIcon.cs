using System;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The mix-state signal's icon look (#351): warm on combat, cool on calm, the tint
/// interpolating at the transition's progress so an interrupted fade continues from the
/// color on screen instead of snapping (the bus-factor continuity semantic).
/// </summary>
public sealed class MixStateIcon
{
    private IconLook _from;
    private IconLook _to;
    private IconLook _displayed;
    private string? _targetName;
    private bool _started;

    /// <summary>The color the heads render the icon this frame.</summary>
    public IconLook Displayed => _displayed;

    /// <summary>
    /// Advances the icon from the mix-state driver's readback: the settled state names
    /// the endpoint to hold, the eased transition's elapsed/duration drives the progress.
    /// A retarget captures the displayed color as the from-endpoint, so an interrupt
    /// continues from the color on screen.
    /// </summary>
    public void Update(bool isTransitioning, string? currentStateName, string? toStateName, float elapsedSeconds, float durationSeconds)
    {
        var targetName = toStateName ?? currentStateName;
        if (!_started || targetName != _targetName)
        {
            _started = true;
            _from = _displayed;
            _to = LookOf(targetName);
            _targetName = targetName;
        }
        var t = isTransitioning && durationSeconds > 0f ? Math.Clamp(elapsedSeconds / durationSeconds, 0f, 1f) : 1f;
        _displayed = IconLook.Lerp(_from, _to, t);
    }

    private static IconLook LookOf(string? name) => name switch
    {
        "combat" => IconLook.FromRgb(DungeonTuning.VignetteWarmTintRgb),
        _ => IconLook.FromRgb(DungeonTuning.VignetteCoolTintRgb),
    };
}

/// <summary>The icon's interpolated color for one frame, fully opaque.</summary>
public readonly record struct IconLook(float R, float G, float B)
{
    public static IconLook FromRgb(uint rgb) => new(
        ((rgb >> 16) & 0xFF) / 255f,
        ((rgb >> 8) & 0xFF) / 255f,
        (rgb & 0xFF) / 255f);

    public static IconLook Lerp(IconLook a, IconLook b, float t) => new(
        float.Lerp(a.R, b.R, t),
        float.Lerp(a.G, b.G, t),
        float.Lerp(a.B, b.B, t));
}
