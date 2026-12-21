using System;
using System.Collections.Generic;

namespace Duack.Sample.Dungeon;

/// <summary>Where the run stands: playing, picking an upgrade, or picking up the pieces.</summary>
public enum DungeonPhase
{
    /// <summary>The run is live: move, dash, kill, collect.</summary>
    Running,

    /// <summary>A points threshold was crossed; the world holds while the player chooses an upgrade.</summary>
    UpgradeChoice,

    /// <summary>The player went down; the run is over until the next one starts.</summary>
    RunOver,
}

/// <summary>One offered upgrade: its identity, its pitch, and how far it already is.</summary>
public sealed record DungeonUpgradeChoice(string Name, string Description, int Level, int MaxLevel);

/// <summary>
/// The survivors loop's upgrade pool (#293): simple upgrades, felt not heard while the game
/// runs silent — the audio-identity previews raised in #171's thread are a later-phase idea
/// riding the audio layer, not this pool. Names are constants because the pins and the heads
/// must agree on them exactly.
/// </summary>
public static class DungeonUpgrades
{
    public const string SwiftBoots = "Swift Boots";
    public const string DeepLungs = "Deep Lungs";
    public const string LongReach = "Long Reach";
    public const string IronSkin = "Iron Skin";

    /// <summary>The whole pool with its per-upgrade pitch and max level, in HUD order.</summary>
    public static readonly IReadOnlyList<DungeonUpgradeChoice> Pool = new[]
    {
        new DungeonUpgradeChoice(SwiftBoots, "Move faster", 0, DungeonTuning.WalkSpeedMaxLevel),
        new DungeonUpgradeChoice(DeepLungs, "Dash again sooner", 0, DungeonTuning.DashCooldownMaxLevel),
        new DungeonUpgradeChoice(LongReach, "Dash connects farther", 0, DungeonTuning.DashReachMaxLevel),
        new DungeonUpgradeChoice(IronSkin, "One more heart", 0, DungeonTuning.IronSkinMaxLevel),
    };

    /// <summary>
    /// Draws the menu's choices: only non-maxed upgrades are eligible, at most
    /// <see cref="DungeonTuning.ChoicesOffered"/> of them, distinct, in random order from the
    /// injected random. A short pool offers what remains; an exhausted pool offers nothing,
    /// and level-ups stop firing.
    /// </summary>
    public static List<string> DrawChoices(IReadOnlyDictionary<string, int> levels, Random random)
    {
        var available = new List<string>();
        foreach (var upgrade in Pool)
        {
            levels.TryGetValue(upgrade.Name, out var level);
            if (level < upgrade.MaxLevel)
                available.Add(upgrade.Name);
        }

        var count = Math.Min(DungeonTuning.ChoicesOffered, available.Count);
        // Partial Fisher-Yates: the first `count` entries are the draw.
        for (var i = 0; i < count; i++)
        {
            var swap = i + random.Next(available.Count - i);
            (available[i], available[swap]) = (available[swap], available[i]);
        }
        return available.GetRange(0, count);
    }
}
