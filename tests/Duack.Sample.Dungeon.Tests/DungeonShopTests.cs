using System;
using System.Linq;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the between-wave shop (#171's thread): downing a wave's quota pauses the world with
/// the offered choices, a purchase charges the purse and keeps the shop open for more
/// buying, an unaffordable purchase is refused without spending, a maxed choice refuses to
/// grow further, and closing the shop resumes the run.
/// </summary>
public class DungeonShopTests
{
    [Fact]
    public void Downing_the_wave_quota_opens_the_shop()
    {
        var game = DungeonTestPlay.NewGame();

        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");

        Assert.Equal(DungeonTuning.ChoicesOffered, game.PendingChoices.Count);
        Assert.True(game.PendingChoices.Select(c => c.Name).Distinct().Count() == game.PendingChoices.Count,
            "the choices must be distinct upgrades");
    }

    [Fact]
    public void The_shop_pause_is_real()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");

        // Held input moves nothing while the shop is up.
        var held = new DungeonInput(1f, 1f, Dash: true);
        var (px, py) = (game.PlayerX, game.PlayerY);
        game.Update(DungeonTestPlay.Dt, held);
        game.Update(DungeonTestPlay.Dt, held);
        Assert.Equal(px, game.PlayerX);
        Assert.Equal(py, game.PlayerY);
    }

    [Fact]
    public void A_purchase_charges_the_purse_and_keeps_the_shop_open()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");

        var choice = game.PendingChoices[0];
        var cost = DungeonTuning.UpgradeCoinCost(choice.Level);
        var coinsBefore = game.Coins;
        Assert.True(coinsBefore >= cost, "the first wave's earnings must afford a purchase");

        game.ChooseUpgrade(0);

        Assert.Equal(coinsBefore - cost, game.Coins);
        Assert.Equal(1, game.UpgradeLevels[choice.Name]);
        Assert.Equal(DungeonPhase.UpgradeChoice, game.Phase);
    }

    [Fact]
    public void A_bought_choice_cannot_be_bought_again_in_the_same_shop()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");

        var choice = game.PendingChoices[0];
        var cost = DungeonTuning.UpgradeCoinCost(choice.Level);
        var coinsBefore = game.Coins;
        Assert.True(coinsBefore >= cost, "the first wave's earnings must afford a purchase");

        game.ChooseUpgrade(0);
        Assert.Equal(coinsBefore - cost, game.Coins);
        Assert.Equal(1, game.UpgradeLevels[choice.Name]);

        // The per-visit cap: the same card sells once per shop — the second buy is refused
        // without spending, whatever the purse holds.
        game.ChooseUpgrade(0);
        Assert.Equal(1, game.UpgradeLevels[choice.Name]);
        Assert.Equal(coinsBefore - cost, game.Coins);
        Assert.True(game.PendingChoices[0].BoughtThisVisit);
    }

    [Fact]
    public void Closing_the_shop_resumes_play()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");

        game.CloseUpgradeMenu();

        Assert.Equal(DungeonPhase.Running, game.Phase);

        // The world runs again: settle the grind's leftover velocity, then a walk moves the
        // player on X only.
        DungeonTestPlay.PlayIdle(game, 20);
        var (px, py) = (game.PlayerX, game.PlayerY);
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: false));
        Assert.NotEqual(px, game.PlayerX);
        Assert.Equal(py, game.PlayerY);
    }

    [Fact]
    public void An_unaffordable_purchase_is_refused_without_spending()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.BuyUntilBroke(game),
            "the shop must drain the purse on the earnings of the early waves");

        // Nothing left to buy: a purchase attempt spends nothing and levels nothing.
        var choice = game.PendingChoices[0];
        var coinsBefore = game.Coins;
        var levelsBefore = game.UpgradeLevels.ToDictionary(p => p.Key, p => p.Value);

        game.ChooseUpgrade(0);

        Assert.Equal(coinsBefore, game.Coins);
        Assert.Equal(levelsBefore, game.UpgradeLevels);
        Assert.True(game.Coins < DungeonTuning.UpgradeCoinCost(choice.Level) || choice.BoughtThisVisit,
            "the refusal must be the cap or the affordability, not something else");
    }

    [Fact]
    public void A_maxed_choice_refuses_to_grow_further()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.BuyToMax(game, DungeonUpgrades.TwinShot),
            "the grind must max Twin Shot within the guarded frames");

        var choice = game.PendingChoices.Single(c => c.Name == DungeonUpgrades.TwinShot);
        Assert.Equal(DungeonTuning.TwinShotMaxLevel, choice.Level);
        var coinsBefore = game.Coins;

        game.ChooseUpgrade(game.PendingChoices.ToList().IndexOf(choice));

        Assert.Equal(DungeonTuning.TwinShotMaxLevel, choice.Level);
        Assert.Equal(coinsBefore, game.Coins);
    }

    [Fact]
    public void Closing_the_shop_outside_the_menu_is_a_no_op()
    {
        var game = DungeonTestPlay.NewGame();
        game.CloseUpgradeMenu();
        Assert.Equal(DungeonPhase.Running, game.Phase);
    }
}
