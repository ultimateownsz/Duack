using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the coins: a kill drops coins on the field, close coins pull toward the player,
/// touching one banks it in the purse, and the purse resets with the run (#171's
/// shoot-em-up loop: collected resources buy the between-wave upgrades). The coin records
/// are values — a moved coin is a new record — so the pins re-read the field each frame.
/// </summary>
public class DungeonCoinTests
{
    [Fact]
    public void A_kill_drops_coins_on_the_field()
    {
        var game = DungeonTestPlay.NewGame();

        DungeonTestPlay.ShootKillNearest(game);

        Assert.True(game.CoinsOnGround.Count >= DungeonTuning.CoinDropMin,
            "a kill must drop coins on the field");
    }

    [Fact]
    public void Coins_drift_toward_the_player_from_afar()
    {
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.ShootKillNearest(game);
        Assert.NotEmpty(game.CoinsOnGround);

        // Stand well away (past the magnet radius): the coin still closes, slowly — the
        // fight should not be interrupted by coin detours, so the coins come to the player.
        var walked = 0;
        while (NearestCoinDistance(game) > DungeonTuning.CoinMagnetRadius * 2f && walked++ < 3000)
            game.Update(DungeonTestPlay.Dt, FleeFromCoins(game));

        var start = NearestCoinDistance(game);
        var idle = new DungeonInput(0f, 0f, Dash: false);
        for (var i = 0; i < 120; i++)
            game.Update(DungeonTestPlay.Dt, idle);

        Assert.True(NearestCoinDistance(game) < start, "a far coin must drift toward the player");
    }

    [Fact]
    public void The_purse_starts_empty()
    {
        Assert.Equal(0, DungeonTestPlay.NewGame().Coins);
    }

    [Fact]
    public void Coins_pull_toward_the_player_when_close()
    {
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.ShootKillNearest(game);
        Assert.NotEmpty(game.CoinsOnGround);

        // Walk to just inside the nearest coin's magnet radius, then hold still: the coin
        // closes on the player (or banks, which is the pull carried all the way in).
        var walked = 0;
        while (NearestCoinDistance(game) > DungeonTuning.CoinMagnetRadius && game.CoinsOnGround.Count > 0 && walked++ < 3000)
        {
            var coin = game.CoinsOnGround[0];
            game.Update(DungeonTestPlay.Dt, Toward(game, coin.X, coin.Y));
        }
        Assert.True(walked < 3000, "the player must reach the coin's magnet radius");

        var start = NearestCoinDistance(game);
        var banked = game.Coins;
        var idle = new DungeonInput(0f, 0f, Dash: false);
        for (var i = 0; i < 30; i++)
            game.Update(DungeonTestPlay.Dt, idle);

        Assert.True(NearestCoinDistance(game) < start || game.Coins > banked,
            "a close coin must pull toward the player");
    }

    [Fact]
    public void Touching_a_coin_banks_it()
    {
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.ShootKillNearest(game);
        Assert.NotEmpty(game.CoinsOnGround);
        var banked = game.Coins;

        // Walk into the nearest coin: the pull carries it in, the purse grows, and the
        // coin leaves the field. (The purse pays only for the walk-over; the field count
        // is noisy — the live gun banks new kills' coins while the pin walks.)
        var walked = 0;
        while (game.Coins == banked && walked++ < 3000)
        {
            if (game.CoinsOnGround.Count == 0)
                break; // the magnet banked them all while walking
            var coin = game.CoinsOnGround[0];
            game.Update(DungeonTestPlay.Dt, Toward(game, coin.X, coin.Y));
        }

        Assert.True(game.Coins > banked, "walking into a coin must bank it");
    }

    [Fact]
    public void The_purse_resets_with_the_run()
    {
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.ShootKillNearest(game);
        WalkOntoACoin(game);
        Assert.True(game.Coins > 0, "the purse must hold something before the reset pin");

        game.StartRun();

        Assert.Equal(0, game.Coins);
        Assert.Empty(game.CoinsOnGround);
    }

    private static void WalkOntoACoin(DungeonSetup game)
    {
        var banked = game.Coins;
        var walked = 0;
        while (game.Coins == banked && walked++ < 3000)
        {
            if (game.CoinsOnGround.Count == 0)
                break;
            var coin = game.CoinsOnGround[0];
            game.Update(DungeonTestPlay.Dt, Toward(game, coin.X, coin.Y));
        }
        Assert.True(game.Coins > banked, "the player must bank a coin by touching it");
    }

    private static DungeonInput Toward(DungeonSetup game, float x, float y)
    {
        var dx = x - game.PlayerX;
        var dy = y - game.PlayerY;
        var length = MathF.Sqrt(dx * dx + dy * dy);
        return length < 0.001f
            ? new DungeonInput(0f, 0f, Dash: false)
            : new DungeonInput(dx / length, dy / length, Dash: false);
    }

    private static DungeonInput FleeFromCoins(DungeonSetup game)
    {
        if (game.CoinsOnGround.Count == 0)
            return new DungeonInput(0f, 0f, Dash: false);
        var coin = game.CoinsOnGround[0];
        return Toward(game, 2f * game.PlayerX - coin.X, 2f * game.PlayerY - coin.Y);
    }

    private static float NearestCoinDistance(DungeonSetup game)
    {
        var nearest = float.MaxValue;
        foreach (var coin in game.CoinsOnGround)
        {
            var dx = coin.X - game.PlayerX;
            var dy = coin.Y - game.PlayerY;
            nearest = MathF.Min(nearest, MathF.Sqrt(dx * dx + dy * dy));
        }
        return nearest;
    }
}
