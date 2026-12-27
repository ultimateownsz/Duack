using System;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's authored game-feel constants: every number the feel layer moves by, in one
/// place, pinned headlessly by <c>Duack.Sample.Tests</c> (#286). Values follow the deepnight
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
    public const float ShakeOnKill = 6f;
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

    // --- Enemies: simple chasers with enough presence to respond to ---
    public const int EnemyCount = 5;
    public const int EnemyMaxHealth = 2;
    public const float EnemySpeed = 60f;
    public const float EnemyRespawnDelaySeconds = 1.5f;
    public const float EnemySpawnMargin = 30f;
    public const float EnemySpawnMinPlayerDistance = 200f;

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
    public const int WaveEnemyCountStep = 2;
    public const int WaveMaxEnemies = 13;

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

    // --- Survivors loop (#293): points buy upgrades, and upgrade levels carry into the
    //     next run; the menu pauses the world until the player commits. Upgrades must read
    //     as changes (#296): bigger magnitudes, weapon variety, dash itself for sale. ---
    public const int PointsPerKill = 10;
    public const float FirstUpgradeThreshold = 50f;
    public const float UpgradeThresholdStep = 50f;
    public const int ChoicesOffered = 3;
    public const float WalkSpeedGainPerLevel = 0.25f;
    public const int WalkSpeedMaxLevel = 3;
    public const float RapidFireReductionPerLevel = 0.25f;
    public const int RapidFireMaxLevel = 3;
    public const int TwinShotMaxLevel = 2;
    public const float TwinShotSpreadRadians = 0.15f;
    public const int HeavyRoundsMaxLevel = 1;
    public const int DashMaxLevel = 1;
    public const float DeepLungsReductionPerLevel = 0.25f;
    public const int DeepLungsMaxLevel = 2;
    public const int IronSkinHealthPerLevel = 1;
    public const int IronSkinMaxLevel = 2;
}
