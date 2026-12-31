using System;
using System.Collections.Generic;
using System.Linq;
using Duack;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's game-feel core as a pure state machine — no engine types, fully headless and
/// pinned by <c>Duack.Sample.Dungeon.Tests</c> (#286). One <see cref="Update"/> advances the whole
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
    private readonly List<DungeonGrenade> _grenadeSnapshot = new();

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

    // Survivors loop (#293): the run score, the run clock, the current run's upgrade
    // levels, and the coin purse the between-wave shop spends.
    private int _score;
    private float _runTimeSeconds;
    private int _waveNumber = 1;
    private int _waveStartKills;
    private int _coins;
    private readonly List<CoinInstance> _coinsOnGround = new();
    private readonly List<DungeonCoin> _coinSnapshot = new();
    private readonly Dictionary<string, int> _upgradeLevels = new();
    private readonly List<DungeonUpgradeChoice> _pendingChoices = new();

    // The grenade (#345): one lob in the air at a time; the cooldown is the gate, not ammo.
    private GrenadeFlightInstance? _grenade;
    private float _grenadeCooldownRemaining;

    // The kill-cue bag (#349): every kill draws its cue from the authored composition, so
    // consecutive kills never sound the same even under an identical shot cadence. The bag
    // shuffles on its own seeded random, never the simulation's: a cue draw must not
    // perturb the seeded simulation the headless pins reproduce.
    private const int KillCueBagSeed = 340_913;
    private readonly MarbleBag<string> _killCues =
        new(DungeonAudio.KillCues, new Random(KillCueBagSeed), avoidImmediateRepeat: true);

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

    /// <summary>Points from kills; the run-over readout.</summary>
    public int Score => _score;

    /// <summary>The coins banked this run; the between-wave shop's currency.</summary>
    public int Coins => _coins;

    /// <summary>The coins lying on the field, waiting to be picked up.</summary>
    public IReadOnlyList<DungeonCoin> CoinsOnGround => _coinSnapshot;

    /// <summary>
    /// The automatic gun: on (the default), it aims itself at the nearest chaser and fires
    /// on its authored interval without held fire; a fed aim overrides the auto-aim. Off,
    /// only held fire shoots — the manual mode (#171's shoot-em-up loop).
    /// </summary>
    public bool AutoFire { get; set; } = true;

    /// <summary>Seconds the current run has been live; frozen during pauses (#293).</summary>
    public float RunTimeSeconds => _runTimeSeconds;

    /// <summary>The 1-based wave the run is in; rolls over when the wave's kill quota is downed.</summary>
    public int WaveNumber => _waveNumber;

    /// <summary>Enemies downed during the current wave, against <see cref="WaveKillQuota"/>.</summary>
    public int WaveKills => Kills - _waveStartKills;

    /// <summary>The kill quota the current wave must down before the rollover.</summary>
    public int WaveKillQuota => DungeonTuning.WaveQuota(_waveNumber);

    /// <summary>The field size the current wave's respawns drive toward.</summary>
    public int WaveEnemyCount => DungeonTuning.WaveEnemyCount(_waveNumber);

    /// <summary>The upgrades chosen so far in the current run, by name.</summary>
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

    /// <summary>Chasers close faster with each wave — the pressure that makes runs end.</summary>
    public float EffectiveEnemySpeed => DungeonTuning.WaveEnemySpeed(_waveNumber);

    private int Level(string name) => _upgradeLevels.TryGetValue(name, out var level) ? level : 0;

    /// <summary>The chasers on the field.</summary>
    public IReadOnlyList<DungeonEnemy> Enemies => _enemies;

    /// <summary>The live bullets, flying toward the aim.</summary>
    public IReadOnlyList<DungeonBullet> Bullets => _bulletSnapshot;

    /// <summary>The live particles (dash trail, kill and hurt bursts), life as 0..1.</summary>
    public IReadOnlyList<DungeonParticle> Particles => _particleSnapshot;

    /// <summary>Seconds of hit-stop freeze still running; 0 while the world is live.</summary>
    public float FreezeRemaining => _freezeRemaining;

    /// <summary>Seconds until the grenade's next throw is allowed (#345).</summary>
    public float GrenadeCooldownRemaining => _grenadeCooldownRemaining;

    /// <summary>The lob in flight this frame, if any; empty once the lane is clear (#345).</summary>
    public IReadOnlyList<DungeonGrenade> GrenadesInFlight => _grenadeSnapshot;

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

        _dashCooldown = MathF.Max(0f, _dashCooldown - deltaSeconds);
        _iFrameTimer = MathF.Max(0f, _iFrameTimer - deltaSeconds);
        _fireCooldown = MathF.Max(0f, _fireCooldown - deltaSeconds);
        _grenadeCooldownRemaining = MathF.Max(0f, _grenadeCooldownRemaining - deltaSeconds);

        // The dash counts for contact through its final frame: the timer expires during
        // movement, but the burst that reached the enemy is what resolves (#286).
        var dashContact = _dashTimer > 0f;
        HandleDashRequest(in input);
        dashContact |= _dashTimer > 0f;
        MovePlayer(deltaSeconds, input);
        HandleShooting(in input);
        HandleGrenadeThrow();
        EmitTrail(deltaSeconds);
        MoveBullets(deltaSeconds);
        frame = MoveGrenade(deltaSeconds, frame);
        MoveEnemies(deltaSeconds);
        frame = ResolveBulletHits(frame);
        frame = ResolveContacts(frame, deltaSeconds, dashContact);

        // The wave rolls over once the quota is downed: kills are the only way the wave
        // progresses, so the check rides the kill resolution.
        if (WaveKills >= WaveKillQuota)
            RollWaveOver();

        UpdateCoins(deltaSeconds);
        DecaySquash(deltaSeconds);
        UpdateParticles(deltaSeconds);
        UpdateCamera(deltaSeconds);
        return frame;
    }

    /// <summary>
    /// The gun: a fed aim overrides the auto-aim; with no aim fed and auto-fire on, the gun
    /// aims itself at the nearest chaser. Auto-fire releases one volley per authored
    /// interval on its own; held fire still triggers the same volley (the heads keep their
    /// manual triggers), and with auto-fire off only held fire shoots (#296, #171's loop).
    /// Every shot kicks the camera and sparks the muzzle.
    /// </summary>
    private void HandleShooting(in DungeonInput input)
    {
        var aimLength = MathF.Sqrt(input.AimX * input.AimX + input.AimY * input.AimY);
        if (aimLength > 0.001f)
        {
            _aimX = input.AimX / aimLength;
            _aimY = input.AimY / aimLength;
        }
        else if (AutoFire && _enemies.Count > 0)
        {
            var nearest = _enemies[0];
            var best = float.MaxValue;
            foreach (var candidate in _enemies)
            {
                var cdx = candidate.X - _playerX;
                var cdy = candidate.Y - _playerY;
                var d = cdx * cdx + cdy * cdy;
                if (d < best)
                {
                    best = d;
                    nearest = candidate;
                }
            }

            var ndx = nearest.X - _playerX;
            var ndy = nearest.Y - _playerY;
            var length = MathF.Sqrt(best);
            if (length > 0.001f)
            {
                _aimX = ndx / length;
                _aimY = ndy / length;
            }
        }

        if ((!input.Shoot && !AutoFire) || _fireCooldown > 0f)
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
    /// The grenade (#345): the throw is automatic — owning the card is the demand, the
    /// cooldown the only gate, no throw input exists — so while the card is owned, the
    /// lane is clear, and the cooldown has burned off, the lob launches itself from the
    /// player. It flies to the chaser nearest the player at throw time (#357) — the pack
    /// the kiting loop runs from, not the last walk direction — with the facing only as
    /// the empty-field fallback, and the arrival point clamps into the map bounds so no
    /// lob ever detonates off-map. The flight holds its authored airtime; the per-throw
    /// speed is the distance the lob must cover. The clear-lane check keeps one lob in
    /// the air at a time structurally, not by the tuning accident that the cooldown
    /// outlasts the flight.
    /// </summary>
    private void HandleGrenadeThrow()
    {
        if (_grenade is not null || _grenadeCooldownRemaining > 0f || Level(DungeonUpgrades.Grenade) <= 0)
            return;
        _grenadeCooldownRemaining = DungeonTuning.GrenadeCooldownSeconds;

        // The lob targets the pack (#357): the enemy nearest the player at throw time —
        // in a kiting loop that is the pack trailing the runner, which the old
        // walk-direction throw flew away from. No enemies: the fallback rides the facing
        // at the authored throw distance.
        var targetX = _playerX + _facingX * DungeonTuning.GrenadeThrowDistance;
        var targetY = _playerY + _facingY * DungeonTuning.GrenadeThrowDistance;
        var nearestSquared = float.MaxValue;
        foreach (var enemy in _enemies)
        {
            var dx = enemy.X - _playerX;
            var dy = enemy.Y - _playerY;
            var squared = dx * dx + dy * dy;
            if (squared < nearestSquared)
            {
                nearestSquared = squared;
                targetX = enemy.X;
                targetY = enemy.Y;
            }
        }

        // The arrival clamps into the map bounds (#357): no lob detonates off-map, the
        // fallback's overshoot at an edge least of all.
        targetX = Math.Clamp(targetX, 0f, DungeonTuning.WorldWidth);
        targetY = Math.Clamp(targetY, 0f, DungeonTuning.WorldHeight);

        var toX = targetX - _playerX;
        var toY = targetY - _playerY;
        var distance = MathF.Sqrt(toX * toX + toY * toY);
        var dirX = _facingX;
        var dirY = _facingY;
        if (distance > 0.001f)
        {
            dirX = toX / distance;
            dirY = toY / distance;
        }

        _grenade = new GrenadeFlightInstance
        {
            X = _playerX,
            Y = _playerY,
            DirX = dirX,
            DirY = dirY,
            Speed = distance / DungeonTuning.GrenadeFlightSeconds,
            BlastRadius = DungeonTuning.GrenadeBlastRadius(Level(DungeonUpgrades.Grenade)),
            Remaining = DungeonTuning.GrenadeFlightSeconds,
        };
    }

    /// <summary>
    /// Advances the lobbed grenade one frame and detonates on arrival: every chaser
    /// whose center stands inside the blast radius of the arrival point dies at once,
    /// each with the full authored kill bundle (points, coins, the respawn delay,
    /// hit-stop, particles, shake).
    /// </summary>
    private DungeonFrame MoveGrenade(float deltaSeconds, DungeonFrame frame)
    {
        // The lane's readback is rebuilt every frame from the live state, so it empties
        // the moment the lob is gone; built only while a lob flew, it would keep the last
        // arrival visible forever (#345).
        _grenadeSnapshot.Clear();
        if (_grenade is null)
            return frame;
        var speed = _grenade.Speed;
        _grenade.X += _grenade.DirX * speed * deltaSeconds;
        _grenade.Y += _grenade.DirY * speed * deltaSeconds;
        _grenade.Remaining -= deltaSeconds;
        // The arrival point rides the readback (#354): constant speed and direction make
        // the extrapolation exact — position plus the remaining flight's travel — so the
        // heads' AoE ring marks a fixed point the lob actually reaches, computed by the
        // sim that owns the geometry rather than re-derived per head.
        var arrivalX = _grenade.X + _grenade.DirX * speed * MathF.Max(0f, _grenade.Remaining);
        var arrivalY = _grenade.Y + _grenade.DirY * speed * MathF.Max(0f, _grenade.Remaining);
        _grenadeSnapshot.Add(new DungeonGrenade(_grenade.X, _grenade.Y, arrivalX, arrivalY,
            Math.Clamp(_grenade.Remaining / DungeonTuning.GrenadeFlightSeconds, 0f, 1f),
            _grenade.BlastRadius));
        if (_grenade.Remaining > 0f)
            return frame;

        var x = _grenade.X;
        var y = _grenade.Y;
        // The blast radius rides the flight too (#361): the owner's level's value,
        // committed at throw - captured before the lane clears, the loop reads it.
        var blastRadius = _grenade.BlastRadius;
        _grenade = null;
        // The lob is gone the frame it lands: the readback reflects live state, always,
        // so no dead lob outlives its burst — through the freeze frames least of all
        // (a hit-stop holds the world but not a corpse in the lane) (#345).
        _grenadeSnapshot.Clear();
        List<string>? burstCues = null;
        for (var i = _enemies.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies[i];
            var dx = x - enemy.X;
            var dy = y - enemy.Y;
            if (dx * dx + dy * dy > blastRadius * blastRadius)
                continue;
            _enemies.RemoveAt(i);
            Kills++;
            _score += DungeonTuning.PointsPerKill;
            DropCoins(enemy.X, enemy.Y);
            // The respawn delay starts at the kill, never before: a fresh chaser
            // arrives EnemyRespawnDelaySeconds later (#286).
            _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
            frame = frame with { EnemyKilled = true };
            // The burst draws its pack's worth of cues in the one frame it kills — the
            // voice cap's on-demand showcase (#349).
            if (_killCues.TryDraw(out var killCue))
                (burstCues ??= new List<string>()).Add(killCue);

            // The kill juice: a small freeze, a shake, and the body bursting to particles.
            _freezeRemaining = DungeonTuning.HitStopSeconds;
            _camera.AddShake(DungeonTuning.ShakeOnKill);
            Burst(enemy.X, enemy.Y, DungeonTuning.KillBurstCount, DungeonTuning.KillParticleLifeSeconds,
                DungeonTuning.KillParticleSize, DungeonTuning.KillParticleMinSpeed, DungeonTuning.KillParticleMaxSpeed);
        }

        if (burstCues is not null)
            frame = frame with { KillCues = burstCues };
        return frame;
    }

    /// <summary>Mutable per-grenade state; the public snapshot is built once per frame.</summary>
    private sealed class GrenadeFlightInstance
    {
        public float X;
        public float Y;
        public float DirX;
        public float DirY;
        public float Speed;
        public float BlastRadius;
        public float Remaining;
    }

    /// <summary>
    /// Bullet contact: a chaser takes the bullet's damage and dies at zero health — the
    /// same kill juice and points as a dash kill (#296).
    /// </summary>
    private DungeonFrame ResolveBulletHits(DungeonFrame frame)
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
                    DropCoins(enemy.X, enemy.Y);
                    _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
                    frame = frame with { EnemyKilled = true };
                    // Every kill draws from the bag, so consecutive kills never sound the
                    // same even when the same shot cadence produces them (#349).
                    if (_killCues.TryDraw(out var killCue))
                        (killCues ??= new List<string>()).Add(killCue);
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

        if (killCues is not null)
            frame = frame with { KillCues = killCues };
        return frame;
    }

    /// <summary>
    /// Wave rollover: the next wave's quota counts from here and the field's target size
    /// grows by the authored step, the newcomers spawned right away at the usual safe
    /// distance. Then the between-wave shop opens — downing the quota is when the player
    /// spends what the wave dropped; an exhausted pool rolls on without a pause (#171's
    /// loop).
    /// </summary>
    private void RollWaveOver()
    {
        // The run's first shop opens at the first wave's rollover: the grenade leads its
        // offer (#358) — the first upgrade the player can make — and every later shop
        // draws the unchanged random pool.
        var firstShop = _waveNumber == 1;
        _waveStartKills = Kills;
        _waveNumber++;

        // The rollover is the payday: coins dropped far from the player cannot cross the
        // field inside a wave's kill pace, and the shop's pause would freeze them
        // mid-flight — so the wave's scattered coins bank as the shop opens, and the
        // between-wave shop always prices against the wave's full earnings.
        _coins += _coinsOnGround.Count;
        _coinsOnGround.Clear();

        while (_enemies.Count < WaveEnemyCount)
            SpawnEnemy();

        // The shop supersedes the hit-stop: the freeze already held the kill frame, and a
        // frozen beat after the shop would swallow the player's first input.
        _freezeRemaining = 0f;
        _pendingChoices.Clear();
        foreach (var name in DungeonUpgrades.DrawChoices(_upgradeLevels, _random,
                     firstShop ? DungeonUpgrades.Grenade : null))
        {
            var poolEntry = DungeonUpgrades.Pool.First(u => u.Spec.Name == name);
            _pendingChoices.Add(poolEntry.Spec with { Level = Level(name) });
        }
        if (_pendingChoices.Count > 0)
            Phase = DungeonPhase.UpgradeChoice;
    }

    /// <summary>
    /// Buys the shop's choice at the slot: the coin cost of its next level comes off the
    /// purse, the level rises, and its effect is live immediately (effective stats). A
    /// card sells once per shop visit; the shop stays open for more buying until it is
    /// closed. Unaffordable, maxed, already-bought, invalid-slot and outside-the-shop
    /// calls are ignored (#293, #171's thread).
    /// </summary>
    public void ChooseUpgrade(int slot)
    {
        if (Phase != DungeonPhase.UpgradeChoice || slot < 0 || slot >= _pendingChoices.Count)
            return;

        var choice = _pendingChoices[slot];
        if (choice.BoughtThisVisit || choice.Level >= choice.MaxLevel)
            return;
        var cost = DungeonTuning.UpgradeCoinCost(choice.Level);
        if (_coins < cost)
            return;

        _coins -= cost;
        _upgradeLevels[choice.Name] = Level(choice.Name) + 1;
        if (choice.Name == DungeonUpgrades.IronSkin)
            PlayerHealth = Math.Min(PlayerHealth + DungeonTuning.IronSkinHealthPerLevel, EffectiveMaxHealth);
        _pendingChoices[slot] = choice with { Level = choice.Level + 1, BoughtThisVisit = true };
    }

    /// <summary>Closes the between-wave shop and resumes the run; outside the shop a no-op.</summary>
    public void CloseUpgradeMenu()
    {
        if (Phase != DungeonPhase.UpgradeChoice)
            return;
        _pendingChoices.Clear();
        Phase = DungeonPhase.Running;
    }

    /// <summary>
    /// Headless-pin seam: parks the player, sets the facing, and replaces the field, so
    /// the pins can stage the exact geometries a real grind cannot stage deterministically —
    /// a pack trailing a kiting runner, an empty field at a map edge, an owner at a chosen
    /// grenade level (#357, #361). The staging also clears the flight lane, the stray
    /// shots, and the respawn pump's countdown, so a staged scenario plays out on its
    /// own; when the grenade card is owned, the next live frame throws. Test
    /// infrastructure: the heads never call it.
    /// </summary>
    public void StageScenario(float playerX, float playerY, float facingX, float facingY,
        IReadOnlyList<DungeonEnemy> enemies, int? grenadeLevel = null)
    {
        _playerX = Math.Clamp(playerX, DungeonTuning.PlayerHalf, DungeonTuning.WorldWidth - DungeonTuning.PlayerHalf);
        _playerY = Math.Clamp(playerY, DungeonTuning.PlayerHalf, DungeonTuning.WorldHeight - DungeonTuning.PlayerHalf);
        _velX = 0f;
        _velY = 0f;
        var facingLength = MathF.Sqrt(facingX * facingX + facingY * facingY);
        if (facingLength > 0.001f)
        {
            _facingX = facingX / facingLength;
            _facingY = facingY / facingLength;
        }
        else
        {
            _facingX = 1f;
            _facingY = 0f;
        }

        _bullets.Clear();
        _bulletSnapshot.Clear();
        _grenade = null;
        _grenadeSnapshot.Clear();
        _grenadeCooldownRemaining = 0f;
        _freezeRemaining = 0f;
        _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
        _enemies.Clear();
        foreach (var enemy in enemies)
            _enemies.Add(enemy);
        if (grenadeLevel.HasValue)
            _upgradeLevels[DungeonUpgrades.Grenade] = Math.Clamp(grenadeLevel.Value, 0, DungeonTuning.GrenadeMaxLevel);
    }

    /// <summary>
    /// Starts the next run after going down: the world, score, coin purse, run clock, and
    /// upgrade levels all reset — every run starts from the starting gun, and the upgrades
    /// must be re-earned.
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
        _runTimeSeconds = 0f;
        _waveNumber = 1;
        _waveStartKills = 0;
        _coins = 0;
        _coinsOnGround.Clear();
        _coinSnapshot.Clear();
        _upgradeLevels.Clear();
        _enemies.Clear();
        for (var i = 0; i < DungeonTuning.EnemyCount; i++)
            SpawnEnemy();
        _respawnCountdown = 0f;
        _particles.Clear();
        _particleSnapshot.Clear();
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
            var step = MathF.Min(EffectiveEnemySpeed * deltaSeconds, distance);
            _enemies[i] = enemy with { X = enemy.X + dx / distance * step, Y = enemy.Y + dy / distance * step };
        }

        SeparateEnemies(deltaSeconds);
    }

    /// <summary>
    /// Overlapping chasers push apart, exponentially — the pack reads as a crowding ring
    /// around its target instead of a stack collapsing into one point. A soft correction
    /// (the overlap's fraction, never the whole of it, per frame): under real pressure the
    /// ring compresses, it never snaps apart.
    /// </summary>
    private void SeparateEnemies(float deltaSeconds)
    {
        var radius = DungeonTuning.EnemySeparationRadius;
        var radiusSquared = radius * radius;
        var factor = 1f - MathF.Exp(-DungeonTuning.EnemySeparationRate * deltaSeconds);

        for (var i = 0; i < _enemies.Count; i++)
            for (var j = i + 1; j < _enemies.Count; j++)
            {
                var a = _enemies[i];
                var b = _enemies[j];
                var dx = b.X - a.X;
                var dy = b.Y - a.Y;
                var distanceSquared = dx * dx + dy * dy;
                if (distanceSquared >= radiusSquared)
                    continue;

                // Two chasers on the same spot have no delta to push along: a stable
                // pseudo-angle from the pair's indices picks the direction instead.
                float dirX, dirY;
                var distance = MathF.Sqrt(distanceSquared);
                if (distance <= 0.001f)
                {
                    var angle = i * 0.7f + j * 1.3f;
                    dirX = MathF.Cos(angle);
                    dirY = MathF.Sin(angle);
                    distance = 1f;
                }
                else
                {
                    dirX = dx / distance;
                    dirY = dy / distance;
                }

                var push = (radius - distance) * factor * 0.5f;
                _enemies[i] = a with { X = a.X - dirX * push, Y = a.Y - dirY * push };
                _enemies[j] = b with { X = b.X + dirX * push, Y = b.Y + dirY * push };
            }
    }

    /// <summary>A kill scatters its coins at the body's position, in a small random spread.
    /// The drop count is an integer, so the fractional authored minimum rounds up: a kill
    /// never drops nothing (a zero-drop halved the economy and stranded the first purchase).</summary>
    private void DropCoins(float x, float y)
    {
        var count = _random.Next((int)Math.Ceiling(DungeonTuning.CoinDropMin), (int)DungeonTuning.CoinDropMax + 1);
        for (var i = 0; i < count; i++)
        {
            var angle = (float)(_random.NextDouble() * MathF.PI * 2f);
            var distance = 4f + (float)_random.NextDouble() * 8f;
            _coinsOnGround.Add(new CoinInstance
            {
                X = x + MathF.Cos(angle) * distance,
                Y = y + MathF.Sin(angle) * distance,
            });
        }
    }

    /// <summary>
    /// Coin pickup: a coin always drifts toward the player — the slow authored drift from
    /// afar, the fast magnet pull inside the radius — and inside the pickup radius it
    /// banks. The fight is never interrupted by a coin detour: the coins come to the
    /// player.
    /// </summary>
    private void UpdateCoins(float deltaSeconds)
    {
        for (var i = _coinsOnGround.Count - 1; i >= 0; i--)
        {
            var coin = _coinsOnGround[i];
            var dx = _playerX - coin.X;
            var dy = _playerY - coin.Y;
            var distance = MathF.Sqrt(dx * dx + dy * dy);
            if (distance <= DungeonTuning.CoinPickupRadius)
            {
                _coinsOnGround.RemoveAt(i);
                _coins++;
                continue;
            }
            if (distance < 0.001f)
                continue;
            var speed = distance <= DungeonTuning.CoinMagnetRadius
                ? DungeonTuning.CoinPullSpeed
                : DungeonTuning.CoinDriftSpeed;
            var step = Math.Min(speed * deltaSeconds, distance);
            coin.X += dx / distance * step;
            coin.Y += dy / distance * step;
            _coinsOnGround[i] = coin;
        }

        _coinSnapshot.Clear();
        foreach (var coin in _coinsOnGround)
            _coinSnapshot.Add(new DungeonCoin(coin.X, coin.Y));
    }

    /// <summary>
    /// Contact resolution: a dashing player kills chasers it touches; a chaser touching a
    /// vulnerable player hurts it (knockback, i-frames) and, on the third hit, downs it (#286).
    /// </summary>
    private DungeonFrame ResolveContacts(DungeonFrame frame, float deltaSeconds, bool dashContact)
    {
        // The incoming frame rides through untouched: a frame where bullets and the burst
        // already drew their cues must deliver all of them, not just the contacts' (#349).
        List<string>? killCues = null;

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
                DropCoins(enemy.X, enemy.Y);
                // The respawn delay starts at the kill, never before: a fresh chaser
                // arrives EnemyRespawnDelaySeconds later (#286).
                _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
                frame = frame with { EnemyKilled = true };
                // A dash through a crowd kills several at once: each kill draws its own
                // cue, so the burst reads as a varied volley, not a stack (#349).
                if (_killCues.TryDraw(out var killCue))
                    (killCues ??= new List<string>()).Add(killCue);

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

        if (killCues is not null)
            frame = frame with { KillCues = killCues };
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

    /// <summary>
    /// Spawns a chaser at a random point kept well away from the player — past the camera
    /// view's half-diagonal, so a fresh chaser enters from off-screen instead of popping in
    /// and dying in the open — carrying the current wave's toughness.
    /// </summary>
    private void SpawnEnemy()
    {
        var margin = DungeonTuning.EnemySpawnMargin;
        var health = DungeonTuning.WaveEnemyHealth(_waveNumber);
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var x = margin + (float)_random.NextDouble() * (DungeonTuning.WorldWidth - 2f * margin);
            var y = margin + (float)_random.NextDouble() * (DungeonTuning.WorldHeight - 2f * margin);
            var dx = x - _playerX;
            var dy = y - _playerY;
            if (dx * dx + dy * dy >= DungeonTuning.EnemySpawnMinPlayerDistance * DungeonTuning.EnemySpawnMinPlayerDistance)
            {
                _enemies.Add(new DungeonEnemy(x, y, health));
                return;
            }
        }

        // All attempts landed too close: fall back to the farthest corner from the player.
        var cornerX = _playerX < DungeonTuning.WorldWidth / 2f ? DungeonTuning.WorldWidth - margin : margin;
        var cornerY = _playerY < DungeonTuning.WorldHeight / 2f ? DungeonTuning.WorldHeight - margin : margin;
        _enemies.Add(new DungeonEnemy(cornerX, cornerY, health));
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

    /// <summary>Mutable per-coin state; the public snapshot is built once per frame.</summary>
    private sealed class CoinInstance
    {
        public float X;
        public float Y;
    }
}

/// <summary>One chaser on the field: its position and remaining health.</summary>
public sealed record DungeonEnemy(float X, float Y, int Health);

/// <summary>One live bullet: position only; its flight and damage are internal.</summary>
public sealed record DungeonBullet(float X, float Y);

/// <summary>One in-flight grenade's readback: the projectile's live position, the arrival
/// point its flight is committed to — the heads' AoE ring hangs off it (#354) — the
/// flight's remaining fraction, from the launch toward 0 at the arrival: the deterministic
/// phase the heads' approach flash pulses on, no wall clock involved (#358) — and the
/// flight's blast radius, the owner's level's value committed at throw: the ring can
/// never drift from the burst the sim resolves (#361).</summary>
public sealed record DungeonGrenade(float X, float Y, float ArrivalX, float ArrivalY, float RemainingFraction, float BlastRadius);

/// <summary>One coin lying on the field: position only; banking it is the pickup's effect.</summary>
public sealed record DungeonCoin(float X, float Y);

/// <summary>
/// What one frame did to the world: the one-shot feel events heads react to (#286), plus
/// the kill cues the bag drew this frame (#349) — one cue per kill, so a grenade burst
/// carries its pack's worth at once; null on a frame with no kills. A missing clip plays
/// as an audible no-op until the audio content lands.
/// </summary>
public readonly record struct DungeonFrame(bool EnemyKilled, bool PlayerHit, bool PlayerDown, IReadOnlyList<string>? KillCues = null);
