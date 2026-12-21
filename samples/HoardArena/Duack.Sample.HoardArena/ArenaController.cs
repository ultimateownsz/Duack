using System;
using System.Collections.Generic;
using System.Linq;

namespace Duack.Sample.HoardArena;

/// <summary>The arena's two gameplay phases: enemies are alive, or the wave-clear delay is counting.</summary>
public enum ArenaPhase
{
    /// <summary>The wave is on the field and the player is fighting it.</summary>
    WaveActive,

    /// <summary>The last enemy of the wave died; the next wave spawns after an authored delay.</summary>
    WaveClear,
}

/// <summary>Per-frame player input, already translated from keyboard or controller by the head.</summary>
public readonly record struct ArenaInput(float MoveX, float MoveY, bool Shoot);

/// <summary>
/// What one frame did to the world: play <see cref="Sfx"/> at <see cref="Pitch"/> through the
/// standard sfx path, one cue per kill from the authored kill-cue bag (<see cref="KillCues"/>,
/// so cue variation is audible under gameplay), and the one-shot wave-seam facts
/// (<see cref="WaveCleared"/> on the frame the last enemy of the wave dies,
/// <see cref="WaveSpawned"/> on the frame the next wave spawns).
/// The wave seam is an explicit frame field because the gameplay-driven mix states (#171) ride
/// exactly those two events.
/// </summary>
public readonly record struct ArenaFrame(
    string? Sfx = null,
    float Pitch = 0f,
    IReadOnlyList<string>? KillCues = null,
    bool WaveCleared = false,
    bool WaveSpawned = false);

/// <summary>One on-field enemy: position and remaining health.</summary>
public sealed record ArenaEnemy(float X, float Y, int Health);

/// <summary>One live bullet: position (it travels straight up).</summary>
public sealed record ArenaBullet(float X, float Y);

/// <summary>
/// The hoarde arena's gameplay as a pure state machine — no engine types, fully headless and
/// pinned by <c>Duack.Sample.Tests</c>. The controller spawns a wave of homing enemies, the
/// player moves and shoots cooldown-gated bullets, enemies die after <see cref="EnemyMaxHealth"/>
/// hits, and the last kill clears the wave; the next wave spawns after an authored delay.
/// Cue names are constants because they must match the shipped audio files exactly (the
/// existing sample cues, reused per the sample-portfolio audio rule — agents author no audio);
/// a missing file simply does not play, which keeps the simulation decoupled from disk.
/// </summary>
public sealed class ArenaController
{
    /// <summary>The one-shot the gun plays (the shared short hit cue, pitched up by the head's feel pass).</summary>
    public const string ShootCue = "hit";

    /// <summary>The sting a new wave plays as it spawns (the shared battle-start cue).</summary>
    public const string WaveSpawnCue = "battle-start";

    public const float FireCooldownSeconds = 0.2f;
    public const float WaveClearDelaySeconds = 2.5f;
    public const float BulletSpeed = 480f;
    public const float EnemySpeed = 30f;
    public const float PlayerSpeed = 220f;
    public const int EnemyMaxHealth = 2;
    public const int PointsPerKill = 10;

    /// <summary>The logical arena both heads render (heads scale it to the viewport).</summary>
    public const float ArenaWidth = 640f;
    public const float ArenaHeight = 480f;

    public const float PlayerHalf = 16f;
    public const float EnemyRadius = 14f;
    public const float BulletRadius = 4f;
    public const float EnemySpawnY = 60f;
    public const float PlayerSpawnY = ArenaHeight - 80f;

    private readonly List<ArenaEnemy> _enemies = new();
    private readonly List<ArenaBullet> _bullets = new();
    private readonly MarbleBag<string> _killCues;
    private float _playerX = ArenaWidth / 2f;
    private float _playerY = PlayerSpawnY;
    private float _fireCooldown;
    private float _clearCountdown;

    /// <summary>
    /// The kill-cue bag's composition is authored config (<see cref="ArenaAudio.KillCues"/>
    /// by default); the random is injectable so the headless pins draw deterministically.
    /// </summary>
    public ArenaController(Random? random = null, IReadOnlyList<string>? killCues = null)
    {
        _killCues = new MarbleBag<string>(killCues ?? ArenaAudio.KillCues, random, avoidImmediateRepeat: true);
        SpawnWave(1);
    }

    public ArenaPhase Phase { get; private set; } = ArenaPhase.WaveActive;

    /// <summary>The wave on the field (or, during <see cref="ArenaPhase.WaveClear"/>, the wave just cleared).</summary>
    public int Wave { get; private set; }

    public int Score { get; private set; }

    public float PlayerX => _playerX;
    public float PlayerY => _playerY;

    public IReadOnlyList<ArenaEnemy> Enemies => _enemies;
    public IReadOnlyList<ArenaBullet> Bullets => _bullets;

    public int EnemiesRemaining => _enemies.Count;

    /// <summary>Seconds left in the wave-clear delay; 0 while a wave is active.</summary>
    public float WaveClearCountdown => Phase == ArenaPhase.WaveClear ? _clearCountdown : 0f;

    /// <summary>The authored wave curve: wave 1 fields 3 enemies, growing by one per wave.</summary>
    public static int EnemiesPerWave(int wave) => 2 + wave;

    public ArenaFrame Update(float deltaSeconds, in ArenaInput input)
    {
        var frame = new ArenaFrame();

        MovePlayer(deltaSeconds, input);

        // Firing: cooldown-gated, one bullet per shot, straight up from the player.
        _fireCooldown -= deltaSeconds;
        if (input.Shoot && _fireCooldown <= 0f)
        {
            _bullets.Add(new ArenaBullet(_playerX, _playerY - PlayerHalf));
            _fireCooldown = FireCooldownSeconds;
            frame = frame with { Sfx = ShootCue };
        }

        AdvanceBullets(deltaSeconds);

        if (Phase == ArenaPhase.WaveActive)
        {
            AdvanceEnemies(deltaSeconds);
            ResolveBulletHits(ref frame);

            if (_enemies.Count == 0)
            {
                // The last kill clears the wave: the one-shot seam event the later
                // gameplay-driven mix states will hook (#171).
                Phase = ArenaPhase.WaveClear;
                _clearCountdown = WaveClearDelaySeconds;
                frame = frame with { WaveCleared = true };
            }
        }
        else
        {
            _clearCountdown -= deltaSeconds;
            if (_clearCountdown <= 0f)
            {
                SpawnWave(Wave + 1);
                frame = frame with { WaveSpawned = true, Sfx = WaveSpawnCue };
            }
        }

        return frame;
    }

    private void MovePlayer(float deltaSeconds, in ArenaInput input)
    {
        _playerX = Math.Clamp(_playerX + input.MoveX * PlayerSpeed * deltaSeconds, PlayerHalf, ArenaWidth - PlayerHalf);
        _playerY = Math.Clamp(_playerY + input.MoveY * PlayerSpeed * deltaSeconds, PlayerHalf, ArenaHeight - PlayerHalf);
    }

    private void AdvanceBullets(float deltaSeconds)
    {
        for (var i = _bullets.Count - 1; i >= 0; i--)
        {
            var y = _bullets[i].Y - BulletSpeed * deltaSeconds;
            if (y < -BulletRadius)
            {
                _bullets.RemoveAt(i);
                continue;
            }
            _bullets[i] = _bullets[i] with { Y = y };
        }
    }

    private void AdvanceEnemies(float deltaSeconds)
    {
        for (var i = 0; i < _enemies.Count; i++)
        {
            var enemy = _enemies[i];
            var dx = _playerX - enemy.X;
            var dy = _playerY - enemy.Y;
            var distance = MathF.Sqrt(dx * dx + dy * dy);
            if (distance <= 0.001f)
                continue;
            var step = MathF.Min(EnemySpeed * deltaSeconds, distance);
            _enemies[i] = enemy with { X = enemy.X + dx / distance * step, Y = enemy.Y + dy / distance * step };
        }
    }

    private void ResolveBulletHits(ref ArenaFrame frame)
    {
        List<string>? killCues = null;
        for (var bulletIndex = _bullets.Count - 1; bulletIndex >= 0; bulletIndex--)
        {
            var bullet = _bullets[bulletIndex];
            for (var enemyIndex = _enemies.Count - 1; enemyIndex >= 0; enemyIndex--)
            {
                var enemy = _enemies[enemyIndex];
                var dx = bullet.X - enemy.X;
                var dy = bullet.Y - enemy.Y;
                var reach = EnemyRadius + BulletRadius;
                if (dx * dx + dy * dy > reach * reach)
                    continue;

                // One bullet damages one enemy, then is spent.
                _bullets.RemoveAt(bulletIndex);
                if (enemy.Health <= 1)
                {
                    _enemies.RemoveAt(enemyIndex);
                    Score += PointsPerKill;
                    // Every kill draws from the bag, so consecutive kills never sound the
                    // same even when the same shot cadence produces them (#275).
                    if (_killCues.TryDraw(out var killCue))
                        (killCues ??= new List<string>()).Add(killCue);
                }
                else
                {
                    _enemies[enemyIndex] = enemy with { Health = enemy.Health - 1 };
                }
                break;
            }
        }

        if (killCues is not null)
            frame = frame with { KillCues = killCues };
    }

    private void SpawnWave(int wave)
    {
        Wave = wave;
        Phase = ArenaPhase.WaveActive;
        _clearCountdown = 0f;
        _enemies.Clear();

        var count = EnemiesPerWave(wave);
        for (var i = 0; i < count; i++)
        {
            var x = (i + 1) * ArenaWidth / (count + 1);
            _enemies.Add(new ArenaEnemy(x, EnemySpawnY, EnemyMaxHealth));
        }
    }
}
