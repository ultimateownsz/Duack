using System;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's authored game-feel constants: every number the feel layer moves by, in one
/// place, pinned headlessly by <c>Duack.Sample.Dungeon.Tests</c> (#286). Values follow the deepnight
/// GameFeelDemo's technique definitions (lookahead + lerp camera, decayed screen shake,
/// hit-stop, squash &amp; stretch, particle bursts) tuned for a top-down crawler.
/// </summary>
public static class DungeonTuning
{
    // --- World and bodies ---
    public const float WorldWidth = 1280f;
    public const float WorldHeight = 720f;
    public const float PlayerHalf = 12f;
    public const float EnemyRadius = 12f;

    // --- Walk: acceleration and deceleration, never an instant velocity ---
    public const float WalkSpeed = 220f;
    public const float WalkAccel = 1400f;
    public const float WalkDecel = 1800f;

    // --- The gun, the starting weapon (#296): held fire, aim-driven bullets ---
    public const float FireIntervalSeconds = 0.25f;
    public const float BulletSpeed = 520f;
    public const float BulletRadius = 4f;
    public const int BulletDamage = 1;
    public const float ShotShake = 1.2f;
    public const int MuzzleBurstCount = 3;
    public const float MuzzleParticleLifeSeconds = 0.12f;
    public const float BulletCullMargin = 40f;

    // --- Dash (#296: bought as an upgrade, not free): a fixed burst, cooldown-gated,
    //     with brief i-frames that outlast the burst ---
    public const float DashSpeed = 640f;
    public const float DashDurationSeconds = 0.15f;
    public const float DashCooldownSeconds = 0.6f;
    public const float DashIFrameSeconds = 0.25f;
    public const float DashReach = 8f;

    // --- Camera: lookahead in the movement direction, exponential-lerp follow, decayed shake ---
    public const float CameraViewWidth = 640f;
    public const float CameraViewHeight = 360f;
    public const float CameraFollowRate = 8f;
    public const float LookaheadDistance = 72f;
    public const float LookaheadLerpRate = 6f;
    public const float ShakeDecayRate = 12f;
    public const float ShakeOnDash = 3f;
    public const float ShakeOnKill = 3f;
    public const float ShakeOnPlayerHit = 8f;
    public const float ShakeOnPlayerDown = 12f;

    // --- Hit-stop: a small authored freeze on every kill ---
    public const float HitStopSeconds = 0.06f;

    // --- Squash & stretch: deviations from scale 1, easing back exponentially ---
    public const float SquashDecayRate = 12f;
    public const float DashStretchPeak = 0.35f;
    public const float DashCrossSquash = 0.25f;
    public const float DashStopSquash = 0.25f;
    public const float DashStopStretch = 0.15f;
    public const float HitSquashPeak = 0.3f;

    // --- Particles ---
    public const int MaxParticles = 256;
    public const float DashTrailIntervalSeconds = 0.03f;
    public const float TrailParticleLifeSeconds = 0.25f;
    public const float TrailParticleSize = 10f;
    public const int KillBurstCount = 14;
    public const float KillParticleLifeSeconds = 0.45f;
    public const float KillParticleMinSpeed = 60f;
    public const float KillParticleMaxSpeed = 220f;
    public const float KillParticleSize = 5f;
    public const int PlayerHitBurstCount = 10;
    public const float PlayerHitParticleLifeSeconds = 0.35f;
    public const float ParticleDragRate = 4f;

    // --- Enemies: simple chasers with enough presence to respond to — the pack is the
    //     pressure: many on screen, the wave target growing by the authored step and
    //     capped high (survivors-style density: the pack keeps swelling well past the
    //     kill quota, so late waves stay a fight rather than a respawn-wait), so
    //     upgrades cannot outrun the difficulty ceiling. Fresh spawns land just outside
    //     the camera view (past its half-diagonal) and carry the wave's toughness, so
    //     they enter with threat instead of popping in and dying in the open. ---
    public const int EnemyCount = 24;
    public const int EnemyMaxHealth = 2;
    public const float EnemySpeed = 60f;
    public const float EnemyRespawnDelaySeconds = 1.0f;
    public const float EnemySpawnMargin = 30f;
    public const float EnemySpawnMinPlayerDistance = 380f;

    // --- Enemy separation: overlapping chasers push apart, exponentially — the pack reads
    //     as a crowding ring around its target instead of a stack collapsing into one
    //     point (the chase has no stop distance, so un-separated chasers park on the
    //     player and on each other). The radius is two body radii, so neighbours kiss
    //     rather than interpenetrate; the rate keeps the correction soft — under real
    //     pressure the ring compresses, it never snaps apart. ---
    public const float EnemySeparationRadius = 24f;
    public const float EnemySeparationRate = 25f;

    // --- Wave difficulty: each wave's chasers close faster by the authored gain, capped —
    //     the pressure that ends runs while the coins keep the upgrades coming. Fresh
    //     spawns toughen by one hit point every authored wave count, capped. ---
    public const float EnemySpeedGainPerWave = 0.1f;
    public const float EnemySpeedMaxScale = 2.5f;
    public const int WavesPerEnemyHealth = 2;
    public const int EnemyMaxHealthMax = 10;

    // --- The grenade (#345): a multi-level card (#361) - the blast radius grows
    //     per level, authored per level (level 1 starts meaningfully smaller
    //     than the old one-size 110; the values retune after a playtest), the
    //     burst and the #354 ring resolving at the OWNER's current level's
    //     radius; the throw's targeting (#357) and the automatic input-free
    //     cadence are unchanged. ---
    public const float GrenadeThrowDistance = 160f;
    public const float GrenadeFlightSeconds = 0.5f;
    public const float GrenadeCooldownSeconds = 2f;
    public const int GrenadeMaxLevel = 3;
    public const float GrenadeBlastRadiusLevel1 = 60f;
    public const float GrenadeBlastRadiusLevel2 = 85f;
    public const float GrenadeBlastRadiusLevel3 = 110f;

    /// <summary>The blast radius of the grenade at <paramref name="level"/> (1-based),
    /// clamped into the authored range - the owner's current level's radius, the
    /// radius the burst resolves at and the readback carries (#361).</summary>
    public static float GrenadeBlastRadius(int level)
    {
        var clamped = Math.Clamp(level, 1, GrenadeMaxLevel);
        return clamped switch
        {
            1 => GrenadeBlastRadiusLevel1,
            2 => GrenadeBlastRadiusLevel2,
            _ => GrenadeBlastRadiusLevel3,
        };
    }

    // --- The grenade's drawn lob (#351): a quad at each in-flight grenade's position, so
    //     the automatic throw's cadence is visible before audio content lands (the drawn
    //     visual pulled forward from the audio-content box). The lob reads as a lob
    //     (#358): the quad draws at the authored size, and as it approaches its arrival
    //     it flashes — the flash phase rides the readback's remaining fraction
    //     (deterministic, no wall clock), pulsing bright through the authored last
    //     stretch of the flight at the authored pulse count and strength. ---
    public const float GrenadeLobSize = 12f;
    public const float GrenadeLobFlashWindow = 0.35f;
    public const float GrenadeLobFlashPulses = 3f;
    public const float GrenadeLobFlashStrength = 0.65f;

    // --- The lob's AoE ring (#354): while the grenade flies, the heads draw a faint
    //     square ring at the blast radius around the flight's arrival point, so the
    //     burst's reach reads before it lands; the projectile quad stays for the
    //     grenade itself. The ring rides the existing rect path (four thin quads) in
    //     the lob's orange at the authored alpha — alpha only, so the ring tints the
    //     field under it instead of darkening it. ---
    public const float GrenadeRingAlpha = 0.3f;
    public const float GrenadeRingThickness = 2f;

    // --- The wave bar's quota tick (#354): a small vertical notch at the fill's
    //     100%-of-quota edge — the strip's right end, the width the fill's full width
    //     is — so the eye catches the fill's edge reaching the quota instead of reading
    //     it off the count alone; the old 80% Gold flip becomes a ramp that eases the
    //     fill toward Gold across the last stretch before the tick. ---
    public const float WaveBarGoldRampStart = 0.8f;
    public const float WaveBarQuotaTickWidth = 2f;

    /// <summary>The closing speed of wave <paramref name="waveNumber"/>'s chasers (1-based).</summary>
    public static float WaveEnemySpeed(int waveNumber) =>
        EnemySpeed * Math.Min(EnemySpeedMaxScale, 1f + EnemySpeedGainPerWave * Math.Max(0, waveNumber - 1));

    /// <summary>The health of wave <paramref name="waveNumber"/>'s fresh spawns (1-based).</summary>
    public static int WaveEnemyHealth(int waveNumber) =>
        Math.Min(EnemyMaxHealthMax, EnemyMaxHealth + Math.Max(0, waveNumber - 1) / WavesPerEnemyHealth);

    // --- Screen shake: bursts stack, but never past the authored ceiling — a dense pack's
    //     constant kills must settle between beats instead of shaking permanently. ---
    public const float ShakeMagnitudeCap = 10f;

    // --- Coins: a kill scatters between the authored counts; a coin always drifts toward
    //     the player — slowly from afar, fast inside the magnet radius — and touching one
    //     banks it. The drift matches the chasers' closing speed: slower and a wave's
    //     earnings are still in flight when the shop opens, and the first purchase strands.
    //     The purse is the between-wave shop's currency, and the fight should not be
    //     interrupted by coin detours: the coins come to the player. ---
    public const double CoinDropMin = 0.5;
    public const double CoinDropMax = 2;
    public const float CoinDriftSpeed = 60f;
    public const float CoinMagnetRadius = 75f;
    public const float CoinPickupRadius = 16f;
    public const float CoinPullSpeed = 320f;

    // --- The between-wave shop: a choice's cost rises steeply with its level, so the early
    //     picks are the cheap ones and power growth needs several waves of earnings. ---
    public const int UpgradeCoinBaseCost = 15;
    public const int UpgradeCoinCostStep = 10;

    /// <summary>The coin cost of taking an upgrade from <paramref name="level"/> to the next.</summary>
    public static int UpgradeCoinCost(int level) =>
        UpgradeCoinBaseCost + UpgradeCoinCostStep * Math.Max(0, level);

    // --- Player hurt: contact damage, i-frames, knockback, and going down ---
    public const int PlayerMaxHealth = 3;
    public const float PlayerHitIFrameSeconds = 1f;
    public const float PlayerHitKnockback = 280f;
    public const float KnockbackDecayRate = 8f;

    // --- Wave rounds: a wave lasts until its kill quota is downed, then rolls over; each
    //     wave grows the quota and the field's target size by the authored steps (the field
    //     capped), so long runs keep tightening without an unbounded pack. ---
    public const int WaveKillQuota = 15;
    public const int WaveKillQuotaStep = 5;
    public const int WaveEnemyCountStep = 8;
    public const int WaveMaxEnemies = 120;

    /// <summary>The field size wave <paramref name="waveNumber"/> (1-based) drives the respawns toward.</summary>
    public static int WaveEnemyCount(int waveNumber)
    {
        // The multiplication widens before the cap, so an absurd wave number clamps
        // instead of overflowing negative past the minimum.
        var gained = (long)WaveEnemyCountStep * Math.Max(0, waveNumber - 1);
        return (int)Math.Min(WaveMaxEnemies, EnemyCount + gained);
    }

    /// <summary>The kill quota wave <paramref name="waveNumber"/> (1-based) must down before the rollover.</summary>
    public static int WaveQuota(int waveNumber) =>
        WaveKillQuota + WaveKillQuotaStep * Math.Max(0, waveNumber - 1);

    // --- Survivors loop (#293): kills award points (the run-over readout) and drops; the
    //     between-wave shop spends the coins on upgrades. Upgrades must read as changes
    //     (#296): bigger magnitudes, weapon variety, dash itself for sale. ---
    public const int PointsPerKill = 10;
    public const int ChoicesOffered = 3;
    public const float WalkSpeedGainPerLevel = 0.20f;
    public const int WalkSpeedMaxLevel = 3;
    public const float RapidFireReductionPerLevel = 0.15f;
    public const int RapidFireMaxLevel = 3;
    public const int TwinShotMaxLevel = 2;
    public const float TwinShotSpreadRadians = 0.15f;
    public const int HeavyRoundsMaxLevel = 1;
    public const int DashMaxLevel = 1;
    public const float DeepLungsReductionPerLevel = 0.25f;
    public const int DeepLungsMaxLevel = 2;
    public const int IronSkinHealthPerLevel = 1;
    public const int IronSkinMaxLevel = 2;

    // --- Mix states (#336): the combat/calm driver's authored read. The pack counts as
    //     pressure when it stands inside MixPressureRadius of the player; combat engages
    //     at MixCombatEnterCount and only releases below MixCalmReleaseCount - the band
    //     between the two holds the last state, so the driver never flaps at its edge.
    //     The fades ease each flip: into combat fast (the fight starts), back to calm
    //     slow (the release lingers). ---
    public const float MixPressureRadius = 260f;
    public const int MixCombatEnterCount = 5;
    public const int MixCalmReleaseCount = 2;
    public const float MixPointBlankRadius = 48f;
    public const float MixCombatFadeSeconds = 0.4f;
    public const float MixCalmFadeSeconds = 4f;

    // --- The mix-state icon (#351): the state-colored signal the screen-edge band used to
    //     carry (#343), now a compact square in the screen's bottom-right corner — the
    //     empty area under the field, the corner the maintainer named. The icon's colors
    //     are its own — magenta on combat, teal on calm — kept distinct from the dungeon's
    //     health/enemy reds, coin and selection yellows, and player/UI blues; the icon's
    //     size and position offsets (from the view's right and bottom edges) are the
    //     authored geometry, in the HUD's view-space units, scaled with the rest of the HUD. ---
    public const uint MixIconCombatRgb = 0xE04FD1u;
    public const uint MixIconCalmRgb = 0x33D1C2u;
    public const float MixIconSize = 24f;
    public const float MixIconRightOffset = 12f;
    public const float MixIconBottomOffset = 16f;

    // --- The icon's micro-label (#351): the state's name drawn beside the square in the
    //     icon's own color, so the color's meaning is learnable in play without reading
    //     any docs (nobody reads the README first); mid-fade the word names the target —
    //     the direction the color is easing toward. The label rides the existing BMFont
    //     path: the font-scale multiplier and the gap from the square's left edge are
    //     authored here. ---
    public const int MixIconLabelScale = 1;
    public const float MixIconLabelOffset = 6f;

    // --- The VOICES display (#353): the voice cap's readout is the bottom-right cluster's
    //     own row, one row above the mix icon's, cloning the mix row's geometry exactly —
    //     square size, right-edge alignment, label-to-square gap, and vertical centering
    //     come from the mix icon's constants (shared geometry; those stay untouched), so
    //     the only new number is the row's bottom offset: the mix icon's 16 bottom offset
    //     + its 24 size + a 6-unit row gap. The square is a gauge whose fill rises with
    //     the voice pressure (empty at 0/8, full at the cap) and the always-on label
    //     beside it carries the exact numbers — honest while silent, informative under
    //     fire. The slot row is the on-demand part: reaching the threshold (half the cap)
    //     shows it, the hold's expiry after the drop hides it, and it draws directly
    //     above the gauge row. The colors are the row's own (gold = live voices, the dim
    //     gray = free headroom); everything rides the existing BMFont/rect paths. ---
    public const uint VoicesSlotFillRgb = 0xFFD700u;
    public const uint VoicesSlotEmptyRgb = 0x696969u;
    public const int VoicesLabelScale = 1;
    public const float VoicesGaugeBottomOffset = 46f;
    public const int VoicesShowThreshold = 4;
    public const float VoicesHoldSeconds = 1f;
}