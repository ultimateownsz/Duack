using System;
using System.Collections.Generic;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's gameplay-driven mix states, authored in code and applied through the
/// enum-adapter pattern: the enum is the game's vocabulary, <see cref="DungeonMixNameExtensions.Name"/>
/// maps it mechanically onto the string-keyed state table, and the startup sync check in
/// <see cref="MixStateSetup"/>'s constructor fails loudly when the two drift apart.
/// </summary>
public enum DungeonMix
{
    /// <summary>The baseline: the field is quiet enough that the mix stays full.</summary>
    Calm,

    /// <summary>The pack presses (enemies inside the pressure radius, or one point-blank):
    /// the music bus ducks under the effects.</summary>
    Combat,
}

/// <summary>The mechanical enum-to-state-name mapping the sync check validates against.</summary>
public static class DungeonMixNameExtensions
{
    public static string Name(this DungeonMix mix) => mix.ToString().ToLowerInvariant();
}

/// <summary>
/// The dungeon's mix-state driver: reads the wave pressure around the player and eases the
/// named states against each other. The two thresholds give the hysteresis — combat
/// engages at the enter count, calm releases only when the pack thins past the release
/// count — so a pack hovering between them holds the last state instead of flapping.
/// </summary>
public sealed class MixStateSetup
{
    private readonly MixStateManager _states;
    private bool _combat;
    private int _lastInRadius;
    private int _lastPointBlank;

    /// <param name="config">The audio config whose mix states this driver authors against.</param>
    /// <param name="mixers">Every runtime bus mixer the states drive (music first, then sfx).</param>
    public MixStateSetup(AudioConfig config, params BusMixer[] mixers)
    {
        // Startup sync check (#336): the enum and the authored table must name exactly
        // the same states, in both directions, before any transition fires.
        foreach (var mix in Enum.GetValues<DungeonMix>())
            if (!config.MixStates.ContainsKey(mix.Name()))
                throw new InvalidOperationException($"No authored mix state for {mix}.");
        foreach (var name in config.MixStates.Keys)
            if (!Enum.TryParse(name, ignoreCase: true, out DungeonMix _))
                throw new InvalidOperationException($"Authored state '{name}' has no {nameof(DungeonMix)} member.");

        // The baseline lands settled: the mixers boot at calm's factors, so this is a
        // name-write, not a fade.
        _states = new MixStateManager(config.MixStates, mixers);
        _states.ApplyState(DungeonMix.Calm.Name());
    }

    /// <summary>The settled state's name; null while an ease is in flight (the core's readback
    /// contract) — <see cref="ToState"/> names the target, <see cref="Describe"/> renders the line.</summary>
    public string? CurrentState => _states.CurrentState;

    /// <summary>The state the current transition is easing toward, null when settled.</summary>
    public string? ToState => _states.ToState;

    /// <summary>True while an eased transition is being realized.</summary>
    public bool IsTransitioning => _states.IsTransitioning;

    /// <summary>Seconds the current transition has run (0 when none is active).</summary>
    public float ElapsedSeconds => _states.ElapsedSeconds;

    /// <summary>Total duration of the current transition (0 when none is active).</summary>
    public float DurationSeconds => _states.DurationSeconds;

    /// <summary>
    /// Advances the eased transition, then reads the wave pressure: combat while the pack
    /// presses (the enter count inside the pressure radius, or any chaser point-blank),
    /// calm once it thins past the release count — the two thresholds give the hysteresis.
    /// </summary>
    public void Update(float deltaSeconds, float playerX, float playerY, IReadOnlyList<DungeonEnemy> enemies)
    {
        // The transition clock ticks before the pressure read, so the readback always
        // reflects the mix as it stands this frame.
        _states.Update(deltaSeconds);

        var inRadius = 0;
        var pointBlank = 0;
        var pressSq = DungeonTuning.MixPressureRadius * DungeonTuning.MixPressureRadius;
        var blankSq = DungeonTuning.MixPointBlankRadius * DungeonTuning.MixPointBlankRadius;
        foreach (var enemy in enemies)
        {
            var dx = enemy.X - playerX;
            var dy = enemy.Y - playerY;
            var d2 = dx * dx + dy * dy;
            if (d2 <= pressSq) inRadius++;
            if (d2 <= blankSq) pointBlank++;
        }

        // The Schmitt trigger: from combat, the release requires the pack thinned
        // past the release threshold AND nothing point-blank — a point-blank
        // survivor holds combat on its own (#171's consumer description,
        // maintainer ruling); from calm, combat engages at the enter count or
        // the moment any chaser closes to point-blank.
        var combat = _combat
            ? inRadius > DungeonTuning.MixCalmReleaseCount || pointBlank > 0
            : inRadius >= DungeonTuning.MixCombatEnterCount || pointBlank > 0;
        _lastInRadius = inRadius;
        _lastPointBlank = pointBlank;
        if (combat == _combat) return;
        _states.TransitionTo(
            combat ? DungeonMix.Combat.Name() : DungeonMix.Calm.Name(),
            combat ? DungeonTuning.MixCombatFadeSeconds : DungeonTuning.MixCalmFadeSeconds);
        _combat = combat;
    }

    /// <summary>
    /// The HUD readback line (#336): the state machine verifiable while playtesting,
    /// before any audio file exists. The BMFont atlas carries the ASCII range, so the
    /// punctuation and digits render. Mid-flight <see cref="CurrentState"/> reads null
    /// and <see cref="ToState"/> names the target — the readback shows both.
    /// </summary>
    public string Describe() =>
        $"state={CurrentState ?? "none"}, to={ToState ?? "none"}, easing={(IsTransitioning ? "yes" : "no")}, "
        + $"{ElapsedSeconds:0.##}/{DurationSeconds:0.##}s, press={_lastInRadius}+{_lastPointBlank}";
}
