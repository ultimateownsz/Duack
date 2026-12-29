using Duack;

namespace Duack.Sample.Story;

/// <summary>
/// The shared mix-state scenario both story demos ride: a calm field vs a combat area, with the
/// eased transition (<see cref="MixStateManager.TransitionTo"/>) running while the battle-track
/// crossfade plays. Engine-free, so the desktop (MonoGame) and web (KNI) heads provably play the
/// same mix, pinned by <c>Duack.Sample.Story.Tests</c>. The story drives the states (the demos are
/// non-interactive by maintainer ruling): the overworld scenes hold
/// <see cref="SampleAudio"/>'s "calm" state, and the battle entry eases into "combat".
/// </summary>
public sealed class MixStateController
{
    /// <summary>Seconds the eased transition into combat takes (well past the 3.5 s battle crossfade).</summary>
    public const float CombatEaseSeconds = 6f;

    private readonly SfxManager _sfx;
    private readonly MixStateManager _states;

    /// <param name="config">The shared demo mix (see <see cref="SampleAudio.BuildConfig"/>).</param>
    /// <param name="music">The music manager whose bus mixer the music state factors ride on.</param>
    /// <param name="sfx">The SFX manager whose bus mixer the sfx/ambience state factors ride on.</param>
    public MixStateController(AudioConfig config, MusicManager music, SfxManager sfx)
    {
        _sfx = sfx;
        _states = new MixStateManager(config.MixStates, music.Buses, sfx.Buses);
    }

    /// <summary>The state that is settled (last applied or transitioned to), or null before the first.</summary>
    public string? CurrentState => _states.CurrentState;

    /// <summary>True while an eased transition is being realized.</summary>
    public bool IsTransitioning => _states.IsTransitioning;

    /// <summary>
    /// The state being eased toward (null while none is in flight). Note the settled state is
    /// <see cref="CurrentState"/>: it reads null mid-transition by the core's design, so a HUD
    /// wants this readback while <see cref="IsTransitioning"/> is true.
    /// </summary>
    public string? TargetState => _states.ToState;

    /// <summary>Holds the "calm" state (instant — the field's baseline mix).</summary>
    public void ApplyCalm() => _states.ApplyState("calm");

    /// <summary>Eases into the "combat" state over <see cref="CombatEaseSeconds"/>.</summary>
    public void TransitionToCombat() => _states.TransitionTo("combat", CombatEaseSeconds);

    /// <summary>
    /// The scene-to-state mapping both heads call on a scene change: battle scenes ease into
    /// combat (a transition already in flight is not restarted), every other scene holds calm.
    /// </summary>
    public void OnScene(StoryScene scene)
    {
        if (scene is StoryScene.BattleIntro or StoryScene.Battle)
        {
            if (_states.CurrentState != "combat")
                TransitionToCombat();
        }
        else
        {
            ApplyCalm();
        }
    }

    /// <summary>Advances the eased transition; both heads call this once per frame with unscaled dt.</summary>
    public void Update(float deltaSeconds) => _states.Update(deltaSeconds);

    /// <summary>One HUD line for the demo readbacks: the live state plus every bus's view.</summary>
    public string Describe() =>
        $"state={_states.CurrentState ?? "none"}, easing={_states.IsTransitioning}, " +
        $"views: [{SampleAudio.DescribeBuses(_sfx.Buses)}]";
}
