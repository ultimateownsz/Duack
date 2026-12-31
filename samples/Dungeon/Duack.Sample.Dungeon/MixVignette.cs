using System;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The screen-edge signal riding the mix-state driver's readback (#343): warm on combat,
/// cool on calm, interpolating tint and alpha at the transition's progress so an
/// interrupted fade continues from the alpha on screen instead of snapping.
/// </summary>
public sealed class MixVignette
{
    private VignetteLook _from;
    private VignetteLook _to;
    private VignetteLook _displayed;
    private string? _targetName;
    private bool _started;

    /// <summary>The tint and alpha the heads render this frame.</summary>
    public VignetteLook Displayed => _displayed;

    /// <summary>
    /// Advances the vignette from the mix-state driver's readback: the settled state names
    /// the endpoint to hold, the eased transition's elapsed/duration drives the progress.
    /// A retarget captures the displayed look as the from-endpoint, so an interrupt
    /// continues from the alpha on screen.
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
        _displayed = VignetteLook.Lerp(_from, _to, t);
    }

    private static VignetteLook LookOf(string? name) => name switch
    {
        "combat" => VignetteLook.FromRgb(DungeonTuning.VignetteWarmTintRgb, DungeonTuning.VignetteCombatAlpha),
        _ => VignetteLook.FromRgb(DungeonTuning.VignetteCoolTintRgb, DungeonTuning.VignetteCalmAlpha),
    };
}

/// <summary>The vignette's interpolated tint and alpha for one frame.</summary>
public readonly record struct VignetteLook(float R, float G, float B, float A)
{
    public static VignetteLook FromRgb(uint rgb, float alpha) => new(
        ((rgb >> 16) & 0xFF) / 255f,
        ((rgb >> 8) & 0xFF) / 255f,
        (rgb & 0xFF) / 255f,
        alpha);

    public static VignetteLook Lerp(VignetteLook a, VignetteLook b, float t) => new(
        float.Lerp(a.R, b.R, t),
        float.Lerp(a.G, b.G, t),
        float.Lerp(a.B, b.B, t),
        float.Lerp(a.A, b.A, t));
}
