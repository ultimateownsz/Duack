using System;
using System.Collections.Generic;
using System.Linq;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's game-feel core as a pure state machine — no engine types, fully headless and
/// pinned by <c>Duack.Sample.Tests</c> (#286). One <see cref="Update"/> advances the whole
/// simulation: walk (accel/decel curves), dash (cooldown, i-frames), the camera rig
/// (lookahead + lerp + shake), hit-stop on kills, squash &amp; stretch, particles, and the
/// chaser enemies. Heads translate input into <see cref="DungeonInput"/> and draw the public
/// state as placeholder rectangles; the audio layer rides the frame events later (#171).
/// </summary>
public sealed class DungeonSetup
{
    private readonly Random _random;
    private DungeonCamera _camera = null!;
    private readonly List<DungeonEnemy> _enemies = new();
    private readonly List<BulletInstance> _bullets = new();
    private readonly List<DungeonBullet> _bulletSnapshot = new();
    private readonly List<ParticleInstance> _particles = new();
    private readonly List<DungeonParticle> _particleSnapshot = new();

    private float _playerX = DungeonTuning.WorldWidth / 2f;
    private float _playerY = DungeonTuning.WorldHeight / 2f;
    private float _velX;
    private float _velY;
    private float _facingX = 1f;
    private float _facingY;
    private float _dashDirX = 1f;
    private float _dashDirY;
    private float _dashTimer;
    private float _dashCooldown;
    private float _iFrameTimer;
    private float _respawnCountdown;
    private float _freezeRemaining;
    private float _trailTimer;
    private float _fireCooldown;
    private float _aimX = 1f;
    private float _aimY;

    // Survivors loop (#293): spendable points, the next level-up threshold, the run clock,
    // and the upgrade levels that persist across runs.
    private int _score;
    private float _nextUpgradeThreshold = DungeonTuning.FirstUpgradeThreshold;
    private float _runTimeSeconds;
    private int _waveNumber = 1;
    private float _waveElapsedSeconds;
    private readonly Dictionary<string, int> _upgradeLevels = new();
    private readonly List<DungeonUpgradeChoice> _pendingChoices = new();

    // Squash & stretch as deviations from scale 1 along the world axes, easing back to rest.
    private float _devX;
    private float _devY;

    public DungeonSetup(Random? random = null)
    {
        _random = random ?? new Random();
        _camera = new DungeonCamera(_random, _playerX, _playerY);
        for (var i = 0; i < DungeonTuning.EnemyCount; i++)
            SpawnEnemy();
    }

    public float PlayerX => _playerX;
    public float PlayerY => _playerY;

    /// <summary>The player's current velocity, read back by the pins (units per second).</summary>
    public float PlayerVelX => _velX;
    public float PlayerVelY => _velY;

    public bool PlayerDashing => _dashTimer > 0f;
    public bool PlayerInvulnerable => PlayerDashing || _iFrameTimer > 0f;

    /// <summary>Whether a dash request would fire right now (cooldown paid, no burst running).</summary>
    public bool DashReady => _dashCooldown <= 0f && _dashTimer <= 0f;

    public int PlayerHealth { get; private set; } = DungeonTuning.PlayerMaxHealth;

    /// <summary>Enemies killed during the current run.</summary>
    public int Kills { get; private set; }

    /// <summary>Where the run stands: playing, picking an upgrade, or over (#293).</summary>
    public DungeonPhase Phase { get; private set; } = DungeonPhase.Running;

    /// <summary>Spendable points; a level-up purchase subtracts its threshold (#293).</summary>
    public int Score => _score;

    /// <summary>The score the next level-up needs; rises by the authored step per purchase.</summary>
    public float NextUpgradeThreshold => _nextUpgradeThreshold;

    /// <summary>Seconds the current run has been live; frozen during pauses (#293).</summary>
    public float RunTimeSeconds => _runTimeSeconds;

    /// <summary>The 1-based wave the run is in; rolls over every authored wave length.</summary>
    public int WaveNumber => _waveNumber;

    /// <summary>Seconds the current wave has been live; holds with the run clock during pauses.</summary>
    public float WaveElapsedSeconds => _waveElapsedSeconds;

    /// <summary>The authored total length of each wave.</summary>
    public float WaveLengthSeconds => DungeonTuning.WaveLengthSeconds;

    /// <summary>The field size the current wave's respawns drive toward.</summary>
    public int WaveEnemyCount => DungeonTuning.WaveEnemyCount(_waveNumber);

    /// <summary>The upgrades chosen so far, by name; they carry across runs (#293).</summary>
    public IReadOnlyDictionary<string, int> UpgradeLevels => _upgradeLevels;

    /// <summary>The upgrade menu's current choices; non-empty only while choosing (#293).</summary>
    public IReadOnlyList<DungeonUpgradeChoice> PendingChoices => _pendingChoices;

    // The pool's per-level gains: effective stats are what the simulation moves by (#296).
    public float EffectiveWalkSpeed => DungeonTuning.WalkSpeed * (1f + DungeonTuning.WalkSpeedGainPerLevel * Level(DungeonUpgrades.SwiftBoots));
    public float EffectiveDashCooldown => DungeonTuning.DashCooldownSeconds * (1f - DungeonTuning.DeepLungsReductionPerLevel * Level(DungeonUpgrades.DeepLungs));
    public float EffectiveFireInterval => DungeonTuning.FireIntervalSeconds * (1f - DungeonTuning.RapidFireReductionPerLevel * Level(DungeonUpgrades.RapidFire));
    public int EffectiveBulletDamage => DungeonTuning.BulletDamage + Level(DungeonUpgrades.HeavyRounds);
    public int EffectiveBulletCount => 1 + Level(DungeonUpgrades.TwinShot);
    public bool DashUnlocked => Level(DungeonUpgrades.Dash) > 0;
    public int EffectiveMaxHealth => DungeonTuning.PlayerMaxHealth + DungeonTuning.IronSkinHealthPerLevel * Level(DungeonUpgrades.IronSkin);

    private int Level(string name) => _upgradeLevels.TryGetValue(name, out var level) ? level : 0;

    /// <summary>The chasers on the field.</summary>
    public IReadOnlyList<DungeonEnemy> Enemies => _enemies;

    /// <summary>The live bullets, flying toward the aim.</summary>
    public IReadOnlyList<DungeonBullet> Bullets => _bulletSnapshot;

    /// <summary>The live particles (dash trail, kill and hurt bursts), life as 0..1.</summary>
    public IReadOnlyList<DungeonParticle> Particles => _particleSnapshot;

    /// <summary>Seconds of hit-stop freeze still running; 0 while the world is live.</summary>
    public float FreezeRemaining => _freezeRemaining;

    /// <summary>The squash &amp; stretch pose as world-axis scales (1 is rest).</summary>
    public float PlayerScaleX => 1f + _devX;
    public float PlayerScaleY => 1f + _devY;

    /// <summary>The camera's clamped view center (shake excluded; heads add the shake offset).</summary>
    public float CameraX => _camera.X;
    public float CameraY => _camera.Y;
    public float ShakeX => _camera.ShakeX;
    public float ShakeY => _camera.ShakeY;

    /// <summary>The camera's remaining shake magnitude (the shots' and kills' kick).</summary>
    public float ShakeMagnitude => _camera.ShakeMagnitude;

    /// <summary>The current aim direction (unit vector) — the gun points here (#296).</summary>
    public float AimX => _aimX;
    public float AimY => _aimY;

    public DungeonFrame Update(float deltaSeconds, in DungeonInput input)
    {
        var frame = new DungeonFrame();

        if (Phase == DungeonPhase.RunOver)
            return frame;

        if (Phase == DungeonPhase.UpgradeChoice)
        {
            // The menu holds the world where it stands; only the camera keeps living,
            // so the shake settles behind the choice (#293).
            UpdateCamera(deltaSeconds);
            return frame;
        }

        if (_freezeRemaining > 0f)
        {
            // Hit-stop: the world holds its pose while the freeze burns off; only the
            // camera keeps living, so the shake reads through the stop (#286).
            _freezeRemaining = MathF.Max(0f, _freezeRemaining - deltaSeconds);
            UpdateCamera(deltaSeconds);
            return frame;
        }

        // Running: the run clock counts live seconds only (#293).
        _runTimeSeconds += deltaSeconds;

        // The wave clock rides the run clock: live seconds only, rolling over at the
        // authored wave length.
        _waveElapsedSeconds += deltaSeconds;
        if (_waveElapsedSeconds >= DungeonTuning.WaveLengthSeconds)
            RollWaveOver();

        _dashCooldown = MathF.Max(0f, _dashCooldown - deltaSeconds);
        _iFrameTimer = MathF.Max(0f, _iFrameTimer - deltaSeconds);
        _fireCooldown = MathF.Max(0f, _fireCooldown - deltaSeconds);

        // The dash counts for contact through its final frame: the timer expires during
        // movement, but the burst that reached the enemy is what resolves (#286).
        var dashContact = _dashTimer > 0f;
        HandleDashRequest(in input);
        dashContact |= _dashTimer > 0f;
        MovePlayer(deltaSeconds, input);
        HandleShooting(in input);
        EmitTrail(deltaSeconds);
        MoveBullets(deltaSeconds);
        MoveEnemies(deltaSeconds);
        frame = ResolveBulletHits(frame);
        frame = ResolveContacts(deltaSeconds, dashContact);

        CheckLevelUp();
        DecaySquash(deltaSeconds);
        UpdateParticles(deltaSeconds);
        UpdateCamera(deltaSeconds);
        return frame;
    }

    /// <summary>
    /// The starting gun (#296): held fire releases one volley per authored interval toward
    /// the aim direction (a zero aim keeps the last one); every upgrade level adds a bullet
    /// at the authored spread. Each shot kicks the camera and sparks the muzzle.
    /// </summary>
    private void HandleShooting(in DungeonInput input)
    {
        var aimLength = MathF.Sqrt(input.AimX * input.AimX + input.AimY * input.AimY);
        if (aimLength > 0.001f)
        {
            _aimX = input.AimX / aimLength;
            _aimY = input.AimY / aimLength;
        }

        if (!input.Shoot || _fireCooldown > 0f)
            return;
        _fireCooldown = EffectiveFireInterval;

        var baseAngle = MathF.Atan2(_aimY, _aimX);
        var count = EffectiveBulletCount;
        for (var i = 0; i < count; i++)
        {
            var angle = baseAngle + (i - (count - 1) / 2f) * DungeonTuning.TwinShotSpreadRadians;
            _bullets.Add(new BulletInstance
            {
                X = _playerX,
                Y = _playerY,
                DirX = MathF.Cos(angle),
                DirY = MathF.Sin(angle),
                Damage = EffectiveBulletDamage,
            });
        }
        _camera.AddShake(DungeonTuning.ShotShake);
        MuzzleBurst();
    }

    /// <summary>Small sparks at the gun's mouth, gone in a blink.</summary>
    private void MuzzleBurst()
    {
        var muzzleX = _playerX + _aimX * (DungeonTuning.PlayerHalf + 6f);
        var muzzleY = _playerY + _aimY * (DungeonTuning.PlayerHalf + 6f);
        for (var i = 0; i < DungeonTuning.MuzzleBurstCount; i++)
        {
            var angle = (float)(_random.NextDouble() * MathF.PI * 2f);
            var speed = 30f + (float)_random.NextDouble() * 60f;
            SpawnParticle(muzzleX, muzzleY, MathF.Cos(angle) * speed, MathF.Sin(angle) * speed,
                DungeonTuning.MuzzleParticleLifeSeconds, 3f);
        }
    }

    private void MoveBullets(float deltaSeconds)
    {
        var limit = DungeonTuning.BulletCullMargin;
        for (var i = _bullets.Count - 1; i >= 0; i--)
        {
            var bullet = _bullets[i];
            bullet.X += bullet.DirX * DungeonTuning.BulletSpeed * deltaSeconds;
            bullet.Y += bullet.DirY * DungeonTuning.BulletSpeed * deltaSeconds;
            if (bullet.X < -limit || bullet.X > DungeonTuning.WorldWidth + limit ||
                bullet.Y < -limit || bullet.Y > DungeonTuning.WorldHeight + limit)
                _bullets.RemoveAt(i);
        }

        _bulletSnapshot.Clear();
        foreach (var bullet in _bullets)
            _bulletSnapshot.Add(new DungeonBullet(bullet.X, bullet.Y));
    }

    /// <summary>
    /// Bullet contact: a chaser takes the bullet's damage and dies at zero health — the
    /// same kill juice and points as a dash kill (#296).
    /// </summary>
    private DungeonFrame ResolveBulletHits(DungeonFrame frame)
    {
        for (var bulletIndex = _bullets.Count - 1; bulletIndex >= 0; bulletIndex--)
        {
            var bullet = _bullets[bulletIndex];
            for (var enemyIndex = _enemies.Count - 1; enemyIndex >= 0; enemyIndex--)
            {
                var enemy = _enemies[enemyIndex];
                var dx = bullet.X - enemy.X;
                var dy = bullet.Y - enemy.Y;
                var reach = DungeonTuning.EnemyRadius + DungeonTuning.BulletRadius;
                if (dx * dx + dy * dy > reach * reach)
                    continue;

                // One bullet damages one chaser, then is spent.
                _bullets.RemoveAt(bulletIndex);
                if (enemy.Health <= bullet.Damage)
                {
                    _enemies.RemoveAt(enemyIndex);
                    Kills++;
                    _score += DungeonTuning.PointsPerKill;
                    _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
                    frame = frame with { EnemyKilled = true };
                    _freezeRemaining = DungeonTuning.HitStopSeconds;
                    _camera.AddShake(DungeonTuning.ShakeOnKill);
                    Burst(enemy.X, enemy.Y, DungeonTuning.KillBurstCount, DungeonTuning.KillParticleLifeSeconds,
                        DungeonTuning.KillParticleSize, DungeonTuning.KillParticleMinSpeed, DungeonTuning.KillParticleMaxSpeed);
                }
                else
                {
                    _enemies[enemyIndex] = enemy with { Health = enemy.Health - bullet.Damage };
                }
                break;
            }
        }
        return frame;
    }

    /// <summary>
    /// Wave rollover: the clock carries its overshoot into the next wave (subtracting, not
    /// zeroing, so a long frame cannot lose time) and the field's target size grows by the
    /// authored step, the newcomers spawned right away at the usual safe distance.
    /// </summary>
    private void RollWaveOver()
    {
        _waveElapsedSeconds -= DungeonTuning.WaveLengthSeconds;
        _waveNumber++;
        while (_enemies.Count < WaveEnemyCount)
            SpawnEnemy();
    }

    /// <summary>
    /// A points threshold reached with anything left to buy opens the menu; an exhausted
    /// pool never fires again and the score simply keeps counting (#293).
    /// </summary>
    private void CheckLevelUp()
    {
        if (Phase != DungeonPhase.Running || _score < _nextUpgradeThreshold)
            return;

        var names = DungeonUpgrades.DrawChoices(_upgradeLevels, _random);
        if (names.Count == 0)
            return;

        // The menu supersedes the hit-stop: the freeze already held the kill frame, and a
        // frozen beat after choosing would swallow the player's first input (#293).
        _freezeRemaining = 0f;
        _pendingChoices.Clear();
        foreach (var name in names)
        {
            var poolEntry = DungeonUpgrades.Pool.First(u => u.Spec.Name == name);
            _pendingChoices.Add(poolEntry.Spec with { Level = Level(name) });
        }
        Phase = DungeonPhase.UpgradeChoice;
    }

    /// <summary>
    /// Commits a menu choice: the upgrade's level rises, its effect is live immediately
    /// (effective stats), and play resumes. Invalid slots and calls outside the menu are
    /// ignored (#293).
    /// </summary>
    public void ChooseUpgrade(int slot)
    {
        if (Phase != DungeonPhase.UpgradeChoice || slot < 0 || slot >= _pendingChoices.Count)
            return;

        var choice = _pendingChoices[slot];
        _upgradeLevels[choice.Name] = Level(choice.Name) + 1;
        if (choice.Name == DungeonUpgrades.IronSkin)
            PlayerHealth = Math.Min(PlayerHealth + DungeonTuning.IronSkinHealthPerLevel, EffectiveMaxHealth);
        _score -= (int)_nextUpgradeThreshold;
        _nextUpgradeThreshold += DungeonTuning.UpgradeThresholdStep;
        _pendingChoices.Clear();
        Phase = DungeonPhase.Running;
    }

    /// <summary>
    /// Starts the next run after going down: the world, score, threshold, and run clock
    /// reset, but the upgrade levels carry over — the meta-progression that makes each
    /// short run build on the last (maintainer request, #293).
    /// </summary>
    public void StartRun()
    {
        _playerX = DungeonTuning.WorldWidth / 2f;
        _playerY = DungeonTuning.WorldHeight / 2f;
        _velX = 0f;
        _velY = 0f;
        // A fresh run faces the authored default, gun included: nothing of the last
        // run's posture carries over but the upgrades (#293).
        _facingX = 1f;
        _facingY = 0f;
        _dashDirX = 1f;
        _dashDirY = 0f;
        _aimX = 1f;
        _aimY = 0f;
        _dashTimer = 0f;
        _dashCooldown = 0f;
        _iFrameTimer = 0f;
        _fireCooldown = 0f;
        _freezeRemaining = 0f;
        PlayerHealth = EffectiveMaxHealth;
        Kills = 0;
        _score = 0;
        _nextUpgradeThreshold = DungeonTuning.FirstUpgradeThreshold;
        _runTimeSeconds = 0f;
        _waveNumber = 1;
        _waveElapsedSeconds = 0f;
        _enemies.Clear();
        for (var i = 0; i < DungeonTuning.EnemyCount; i++)
            SpawnEnemy();
        _respawnCountdown = 0f;
        _particles.Clear();
        _pendingChoices.Clear();
        _camera = new DungeonCamera(_random, _playerX, _playerY);
        Phase = DungeonPhase.Running;
    }

    /// <summary>
    /// A dash request starts the authored burst in the held move direction (or the last
    /// facing when none is held); the cooldown gates every re-request (#286).
    /// </summary>
    private void HandleDashRequest(in DungeonInput input)
    {
        if (!input.Dash || !DashUnlocked || _dashCooldown > 0f || _dashTimer > 0f)
            return;

        _dashTimer = DungeonTuning.DashDurationSeconds;
        _dashCooldown = EffectiveDashCooldown;
        _iFrameTimer = DungeonTuning.DashIFrameSeconds;
        // The burst direction is locked at start: holding a new direction mid-dash
        // only steers the walk that follows.
        _dashDirX = _facingX;
        _dashDirY = _facingY;
        _velX = _dashDirX * DungeonTuning.DashSpeed;
        _velY = _dashDirY * DungeonTuning.DashSpeed;
        _trailTimer = 0f;
        _camera.AddShake(DungeonTuning.ShakeOnDash);
        StretchPose(_dashDirX, _dashDirY);
    }

    private void MovePlayer(float deltaSeconds, in DungeonInput input)
    {
        var moveX = input.MoveX;
        var moveY = input.MoveY;
        var moveLength = MathF.Sqrt(moveX * moveX + moveY * moveY);
        if (moveLength > 1f)
        {
            moveX /= moveLength;
            moveY /= moveLength;
        }

        if (moveLength > 0.001f)
        {
            // Facing is the last authored non-zero move direction, so a dash with no
            // input still goes where the player was headed.
            _facingX = moveX / moveLength;
            _facingY = moveY / moveLength;
        }

        var dashWasActive = _dashTimer > 0f;
        if (dashWasActive)
        {
            // The dash overrides the walk curves with its fixed burst velocity, held for
            // the whole authored duration (the end frame still moves at the burst speed).
            _velX = _dashDirX * DungeonTuning.DashSpeed;
            _velY = _dashDirY * DungeonTuning.DashSpeed;
            _dashTimer -= deltaSeconds;
        }
        else if (moveLength > 0.001f)
        {
            _velX = Approach(_velX, moveX * EffectiveWalkSpeed, DungeonTuning.WalkAccel * deltaSeconds);
            _velY = Approach(_velY, moveY * EffectiveWalkSpeed, DungeonTuning.WalkAccel * deltaSeconds);
        }
        else
        {
            var speed = MathF.Sqrt(_velX * _velX + _velY * _velY);
            if (speed > 0.001f)
            {
                var drop = MathF.Min(DungeonTuning.WalkDecel * deltaSeconds, speed);
                _velX -= _velX / speed * drop;
                _velY -= _velY / speed * drop;
            }
        }

        _playerX = Math.Clamp(_playerX + _velX * deltaSeconds, DungeonTuning.PlayerHalf, DungeonTuning.WorldWidth - DungeonTuning.PlayerHalf);
        _playerY = Math.Clamp(_playerY + _velY * deltaSeconds, DungeonTuning.PlayerHalf, DungeonTuning.WorldHeight - DungeonTuning.PlayerHalf);

        if (dashWasActive && _dashTimer <= 0f)
        {
            _dashTimer = 0f;
            _velX = _dashDirX * EffectiveWalkSpeed;
            _velY = _dashDirY * EffectiveWalkSpeed;
            // The burst ends in a squash along the dash axis: the body catches up.
            if (MathF.Abs(_dashDirX) >= MathF.Abs(_dashDirY))
            {
                _devX = -DungeonTuning.DashStopSquash;
                _devY = DungeonTuning.DashStopStretch;
            }
            else
            {
                _devY = -DungeonTuning.DashStopSquash;
                _devX = DungeonTuning.DashStopStretch;
            }
        }
    }

    /// <summary>Moves <paramref name="value"/> toward <paramref name="target"/> by at most <paramref name="maxDelta"/>.</summary>
    private static float Approach(float value, float target, float maxDelta) =>
        Math.Abs(target - value) <= maxDelta ? target : value + MathF.Sign(target - value) * maxDelta;

    private void MoveEnemies(float deltaSeconds)
    {
        for (var i = 0; i < _enemies.Count; i++)
        {
            var enemy = _enemies[i];
            var dx = _playerX - enemy.X;
            var dy = _playerY - enemy.Y;
            var distance = MathF.Sqrt(dx * dx + dy * dy);
            if (distance <= 0.001f)
                continue;
            var step = MathF.Min(DungeonTuning.EnemySpeed * deltaSeconds, distance);
            _enemies[i] = enemy with { X = enemy.X + dx / distance * step, Y = enemy.Y + dy / distance * step };
        }
    }

    /// <summary>
    /// Contact resolution: a dashing player kills chasers it touches; a chaser touching a
    /// vulnerable player hurts it (knockback, i-frames) and, on the third hit, downs it (#286).
    /// </summary>
    private DungeonFrame ResolveContacts(float deltaSeconds, bool dashContact)
    {
        var frame = new DungeonFrame();

        for (var i = _enemies.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies[i];
            var dx = _playerX - enemy.X;
            var dy = _playerY - enemy.Y;
            var reach = DungeonTuning.PlayerHalf + DungeonTuning.EnemyRadius + (dashContact ? DungeonTuning.DashReach : 0f);
            if (dx * dx + dy * dy > reach * reach)
                continue;

            if (dashContact)
            {
                _enemies.RemoveAt(i);
                Kills++;
                _score += DungeonTuning.PointsPerKill;
                // The respawn delay starts at the kill, never before: a fresh chaser
                // arrives EnemyRespawnDelaySeconds later (#286).
                _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
                frame = frame with { EnemyKilled = true };

                // The kill juice: a small freeze, a shake, and the body bursting to particles.
                _freezeRemaining = DungeonTuning.HitStopSeconds;
                _camera.AddShake(DungeonTuning.ShakeOnKill);
                Burst(enemy.X, enemy.Y, DungeonTuning.KillBurstCount, DungeonTuning.KillParticleLifeSeconds,
                    DungeonTuning.KillParticleSize, DungeonTuning.KillParticleMinSpeed, DungeonTuning.KillParticleMaxSpeed);
            }
            else if (!PlayerInvulnerable)
            {
                var length = MathF.Sqrt(dx * dx + dy * dy);
                if (length > 0.001f)
                {
                    _velX = dx / length * DungeonTuning.PlayerHitKnockback;
                    _velY = dy / length * DungeonTuning.PlayerHitKnockback;
                }
                _iFrameTimer = DungeonTuning.PlayerHitIFrameSeconds;
                PlayerHealth--;
                frame = frame with { PlayerHit = true };
                _camera.AddShake(DungeonTuning.ShakeOnPlayerHit);
                _devX = -DungeonTuning.HitSquashPeak;
                _devY = -DungeonTuning.HitSquashPeak;
                Burst(_playerX, _playerY, DungeonTuning.PlayerHitBurstCount, DungeonTuning.PlayerHitParticleLifeSeconds,
                    DungeonTuning.KillParticleSize, DungeonTuning.KillParticleMinSpeed / 2f, DungeonTuning.KillParticleMaxSpeed / 2f);

                if (PlayerHealth <= 0)
                {
                    // Going down ends the run: the survivors loop's StartRun picks up the
                    // next one, carrying the upgrades (#293).
                    frame = frame with { PlayerDown = true };
                    _camera.AddShake(DungeonTuning.ShakeOnPlayerDown);
                    Phase = DungeonPhase.RunOver;
                }
            }
        }

        if (_enemies.Count < WaveEnemyCount)
        {
            _respawnCountdown -= deltaSeconds;
            if (_respawnCountdown <= 0f)
            {
                SpawnEnemy();
                _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
            }
        }

        return frame;
    }

    /// <summary>
    /// Sets the stretch pose along the dominant axis of the given direction: stretched
    /// along it, squashed across it (the deepnight GameFeelDemo dash pose) (#286).
    /// </summary>
    private void StretchPose(float dirX, float dirY)
    {
        if (MathF.Abs(dirX) >= MathF.Abs(dirY))
        {
            _devX = DungeonTuning.DashStretchPeak;
            _devY = -DungeonTuning.DashCrossSquash;
        }
        else
        {
            _devY = DungeonTuning.DashStretchPeak;
            _devX = -DungeonTuning.DashCrossSquash;
        }
    }

    private void DecaySquash(float deltaSeconds)
    {
        var decay = MathF.Exp(-DungeonTuning.SquashDecayRate * deltaSeconds);
        _devX *= decay;
        _devY *= decay;
        if (MathF.Abs(_devX) < 0.0005f)
            _devX = 0f;
        if (MathF.Abs(_devY) < 0.0005f)
            _devY = 0f;
    }

    /// <summary>While dashing, emits a trail particle at the player on the authored interval.</summary>
    private void EmitTrail(float deltaSeconds)
    {
        if (!PlayerDashing)
            return;
        _trailTimer -= deltaSeconds;
        if (_trailTimer > 0f)
            return;
        _trailTimer = DungeonTuning.DashTrailIntervalSeconds;
        SpawnParticle(_playerX, _playerY, 0f, 0f, DungeonTuning.TrailParticleLifeSeconds, DungeonTuning.TrailParticleSize);
    }

    /// <summary>A radial burst of particles around a point, speeds between the authored bounds.</summary>
    private void Burst(float x, float y, int count, float life, float size, float minSpeed, float maxSpeed)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (float)(_random.NextDouble() * MathF.PI * 2f);
            var speed = minSpeed + (float)_random.NextDouble() * (maxSpeed - minSpeed);
            SpawnParticle(x, y, MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, life, size);
        }
    }

    private void SpawnParticle(float x, float y, float velX, float velY, float life, float size)
    {
        if (_particles.Count >= DungeonTuning.MaxParticles)
            _particles.RemoveAt(0);
        _particles.Add(new ParticleInstance { X = x, Y = y, VelX = velX, VelY = velY, Life = life, MaxLife = life, Size = size });
    }

    private void UpdateParticles(float deltaSeconds)
    {
        var drag = MathF.Exp(-DungeonTuning.ParticleDragRate * deltaSeconds);
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            particle.Life -= deltaSeconds;
            if (particle.Life <= 0f)
            {
                _particles.RemoveAt(i);
                continue;
            }
            particle.X += particle.VelX * deltaSeconds;
            particle.Y += particle.VelY * deltaSeconds;
            particle.VelX *= drag;
            particle.VelY *= drag;
        }

        _particleSnapshot.Clear();
        foreach (var particle in _particles)
            _particleSnapshot.Add(new DungeonParticle(particle.X, particle.Y, particle.Life / particle.MaxLife, particle.Size));
    }

    /// <summary>The camera lookahead tracks the player's actual velocity, so it relaxes when still.</summary>
    private void UpdateCamera(float deltaSeconds)
    {
        var dirX = Math.Clamp(_velX / DungeonTuning.WalkSpeed, -1f, 1f);
        var dirY = Math.Clamp(_velY / DungeonTuning.WalkSpeed, -1f, 1f);
        _camera.Update(deltaSeconds, _playerX, _playerY, dirX, dirY);
    }

    /// <summary>Spawns a chaser at a random point kept well away from the player.</summary>
    private void SpawnEnemy()
    {
        var margin = DungeonTuning.EnemySpawnMargin;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var x = margin + (float)_random.NextDouble() * (DungeonTuning.WorldWidth - 2f * margin);
            var y = margin + (float)_random.NextDouble() * (DungeonTuning.WorldHeight - 2f * margin);
            var dx = x - _playerX;
            var dy = y - _playerY;
            if (dx * dx + dy * dy >= DungeonTuning.EnemySpawnMinPlayerDistance * DungeonTuning.EnemySpawnMinPlayerDistance)
            {
                _enemies.Add(new DungeonEnemy(x, y, DungeonTuning.EnemyMaxHealth));
                return;
            }
        }

        // All attempts landed too close: fall back to the farthest corner from the player.
        var cornerX = _playerX < DungeonTuning.WorldWidth / 2f ? DungeonTuning.WorldWidth - margin : margin;
        var cornerY = _playerY < DungeonTuning.WorldHeight / 2f ? DungeonTuning.WorldHeight - margin : margin;
        _enemies.Add(new DungeonEnemy(cornerX, cornerY, DungeonTuning.EnemyMaxHealth));
    }

    /// <summary>Mutable per-particle state; the public snapshot is built once per frame.</summary>
    private sealed class ParticleInstance
    {
        public float X;
        public float Y;
        public float VelX;
        public float VelY;
        public float Life;
        public float MaxLife;
        public float Size;
    }

    /// <summary>Mutable per-bullet state; the public snapshot is built once per frame.</summary>
    private sealed class BulletInstance
    {
        public float X;
        public float Y;
        public float DirX;
        public float DirY;
        public int Damage;
    }
}

/// <summary>One chaser on the field: its position and remaining health.</summary>
public sealed record DungeonEnemy(float X, float Y, int Health);

/// <summary>One live bullet: position only; its flight and damage are internal.</summary>
public sealed record DungeonBullet(float X, float Y);

/// <summary>What one frame did to the world: the one-shot feel events heads react to (#286).</summary>
public readonly record struct DungeonFrame(bool EnemyKilled, bool PlayerHit, bool PlayerDown);
