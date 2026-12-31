using System;
using System.Collections.Generic;

namespace Duack.Sample.Dungeon;

/// <summary>Where the run stands: playing, picking an upgrade, or picking up the pieces.</summary>
public enum DungeonPhase
{
    /// <summary>The run is live: move, shoot, dash, kill, collect.</summary>
    Running,

    /// <summary>A points threshold was crossed; the world holds while the player chooses an upgrade.</summary>
    UpgradeChoice,

    /// <summary>The player went down; the run is over until the next one starts.</summary>
    RunOver,
}

/// <summary>
/// One offered upgrade: its identity, its pitch, and how far it already is. The offered
/// card carries whether it already sold in this shop visit — a card sells once per visit,
/// and the flag clears when the next shop draws fresh.
/// </summary>
public sealed record DungeonUpgradeChoice(string Name, string Description, int Level, int MaxLevel, bool BoughtThisVisit = false);

/// <summary>
/// The upgrade pool (#296): the starting kit is the gun alone, so every purchase must read
/// as a change — fire rate, spread, damage, mobility, survivability — at magnitudes that
/// show. Dash is itself for sale (buy to unlock), and the dash-dependent upgrade only
/// appears once dash is owned. Names are constants because the pins and the heads must
/// agree on them exactly.
/// </summary>
public static class DungeonUpgrades
{
    public const string SwiftBoots = "Swift Boots";
    public const string RapidFire = "Rapid Fire";
    public const string TwinShot = "Twin Shot";
    public const string HeavyRounds = "Heavy Rounds";
    public const string Dash = "Dash";
    public const string DeepLungs = "Deep Lungs";
    public const string IronSkin = "Iron Skin";
    public const string Grenade = "Grenade";

    /// <summary>The whole pool with its per-upgrade pitch, max level, and prerequisite upgrade, in HUD order.</summary>
    public static readonly IReadOnlyList<(DungeonUpgradeChoice Spec, string? Requires)> Pool = new[]
    {
        (new DungeonUpgradeChoice(SwiftBoots, "Move faster", 0, DungeonTuning.WalkSpeedMaxLevel), (string?)null),
        (new DungeonUpgradeChoice(RapidFire, "Shoot sooner", 0, DungeonTuning.RapidFireMaxLevel), (string?)null),
        (new DungeonUpgradeChoice(TwinShot, "One more bullet", 0, DungeonTuning.TwinShotMaxLevel), (string?)null),
        (new DungeonUpgradeChoice(HeavyRounds, "One shot, one kill", 0, DungeonTuning.HeavyRoundsMaxLevel), (string?)null),
        (new DungeonUpgradeChoice(Dash, "Burst through", 0, DungeonTuning.DashMaxLevel), (string?)null),
        (new DungeonUpgradeChoice(DeepLungs, "Dash again sooner", 0, DungeonTuning.DeepLungsMaxLevel), Dash),
        (new DungeonUpgradeChoice(IronSkin, "One more heart", 0, DungeonTuning.IronSkinMaxLevel), (string?)null),
        (new DungeonUpgradeChoice(Grenade, "Lob a pack-clearing blast", 0, DungeonTuning.GrenadeMaxLevel), (string?)null),
    };

    /// <summary>
    /// Draws the menu's choices: only non-maxed upgrades whose prerequisite is owned are
    /// eligible, at most <see cref="DungeonTuning.ChoicesOffered"/> of them, distinct, in
    /// random order from the injected random. A short pool offers what remains; an
    /// exhausted pool offers nothing, and level-ups stop firing. A non-null
    /// <paramref name="firstOffer"/> leads the draw when it is eligible — the run's first
    /// shop's grenade (#358) — with the rest of the draw random behind it; the default
    /// draw passes none, and every later shop keeps the unchanged random pool.
    /// </summary>
    public static List<string> DrawChoices(IReadOnlyDictionary<string, int> levels, Random random, string? firstOffer = null)
    {
        var available = new List<string>();
        foreach (var (spec, requires) in Pool)
        {
            levels.TryGetValue(spec.Name, out var level);
            if (level >= spec.MaxLevel)
                continue;
            if (requires is not null && (!levels.TryGetValue(requires, out var owned) || owned <= 0))
                continue;
            available.Add(spec.Name);
        }

        var count = Math.Min(DungeonTuning.ChoicesOffered, available.Count);
        var forced = firstOffer is not null && available.Remove(firstOffer);
        var drawCount = forced ? count - 1 : count;
        // Partial Fisher-Yates: the first `drawCount` entries are the draw.
        for (var i = 0; i < drawCount; i++)
        {
            var swap = i + random.Next(available.Count - i);
            (available[i], available[swap]) = (available[swap], available[i]);
        }
        if (!forced)
            return available.GetRange(0, count);
        var draw = available.GetRange(0, drawCount);
        draw.Insert(0, firstOffer!);
        return draw;
    }
}
