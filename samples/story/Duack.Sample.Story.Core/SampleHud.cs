namespace Duack.Sample.Story.Core;

/// <summary>
/// The sample's user-facing strings, kept next to the engine-free core so the committed HUD
/// font's coverage is pinned against exactly these characters by the test suite: a missing
/// glyph fails here, not as a blank on screen. The demo is a non-interactive showcase
/// (maintainer ruling, Nov 25), so the strings state what is happening, never what to press.
/// </summary>
public static class SampleHud
{
    /// <summary>The dialog box's lines, one per <see cref="StoryController"/> dialog step.</summary>
    public static readonly string[] DialogLines =
    [
        "The old road is closed, traveler.",
        "Then the mountain pass is the only way.",
        "Then we hold the line - together.",
    ];

    /// <summary>A short caption naming the scene, shown on every screen of both heads.</summary>
    public static string Caption(StoryScene scene) => scene switch
    {
        StoryScene.Walk => "OVERWORLD",
        StoryScene.Notice => "NOTICED",
        StoryScene.Dialog => "DIALOG",
        StoryScene.BattleIntro => "BATTLE STARTS",
        StoryScene.Battle => "BATTLE",
        _ => "",
    };
}
