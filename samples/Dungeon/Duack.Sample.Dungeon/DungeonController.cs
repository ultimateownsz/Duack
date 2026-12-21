using System;
using System.Collections.Generic;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon's game-feel core as a pure state machine — no engine types, fully headless and
/// pinned by <c>Duack.Sample.Tests</c> (#286). One <see cref="Update"/> advances the whole
/// simulation: walk (accel/decel curves), dash (cooldown, i-frames), the camera rig
/// (lookahead + lerp + shake), hit-stop on kills, squash &amp; stretch, particles, and the
/// chaser enemies. Heads translate input into <see cref="DungeonInput"/> and draw the public
/// state as placeholder rectangles; the audio layer rides the frame events later (#171).
/// </summary>
public sealed class DungeonController
{
    private readonly Random _random;
    private readonly List<DungeonEnemy> _enemies = new();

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

    public DungeonController(Random? random = null)
    {
        _random = random ?? new Random();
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

    public int PlayerHealth { get; private set; } = DungeonTuning.PlayerMaxHealth;

    /// <summary>Enemies killed since the run started.</summary>
    public int Kills { get; private set; }

    /// <summary>The chasers on the field.</summary>
    public IReadOnlyList<DungeonEnemy> Enemies => _enemies;

    public DungeonFrame Update(float deltaSeconds, in DungeonInput input)
    {
        _dashCooldown = MathF.Max(0f, _dashCooldown - deltaSeconds);
        _iFrameTimer = MathF.Max(0f, _iFrameTimer - deltaSeconds);

        // The dash counts for contact through its final frame: the timer expires during
        // movement, but the burst that reached the enemy is what resolves (#286).
        var dashContact = _dashTimer > 0f;
        HandleDashRequest(in input);
        dashContact |= _dashTimer > 0f;
        MovePlayer(deltaSeconds, input);
        MoveEnemies(deltaSeconds);
        return ResolveContacts(deltaSeconds, dashContact);
    }

    /// <summary>
    /// A dash request starts the authored burst in the held move direction (or the last
    /// facing when none is held); the cooldown gates every re-request (#286).
    /// </summary>
    private void HandleDashRequest(in DungeonInput input)
    {
        if (!input.Dash || _dashCooldown > 0f || _dashTimer > 0f)
            return;

        _dashTimer = DungeonTuning.DashDurationSeconds;
        _dashCooldown = DungeonTuning.DashCooldownSeconds;
        _iFrameTimer = DungeonTuning.DashIFrameSeconds;
        // The burst direction is locked at start: holding a new direction mid-dash
        // only steers the walk that follows.
        _dashDirX = _facingX;
        _dashDirY = _facingY;
        _velX = _dashDirX * DungeonTuning.DashSpeed;
        _velY = _dashDirY * DungeonTuning.DashSpeed;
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
            _velX = Approach(_velX, moveX * DungeonTuning.WalkSpeed, DungeonTuning.WalkAccel * deltaSeconds);
            _velY = Approach(_velY, moveY * DungeonTuning.WalkSpeed, DungeonTuning.WalkAccel * deltaSeconds);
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
            _velX = _dashDirX * DungeonTuning.WalkSpeed;
            _velY = _dashDirY * DungeonTuning.WalkSpeed;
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
                // The respawn delay starts at the kill, never before: a fresh chaser
                // arrives EnemyRespawnDelaySeconds later (#286).
                _respawnCountdown = DungeonTuning.EnemyRespawnDelaySeconds;
                frame = frame with { EnemyKilled = true };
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

                if (PlayerHealth <= 0)
                {
                    PlayerHealth = DungeonTuning.PlayerMaxHealth;
                    _playerX = DungeonTuning.WorldWidth / 2f;
                    _playerY = DungeonTuning.WorldHeight / 2f;
                    _velX = 0f;
                    _velY = 0f;
                    frame = frame with { PlayerDown = true };
                }
            }
        }

        if (_enemies.Count < DungeonTuning.EnemyCount)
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
                _enemies.Add(new DungeonEnemy(x, y));
                return;
            }
        }

        // All attempts landed too close: fall back to the farthest corner from the player.
        var cornerX = _playerX < DungeonTuning.WorldWidth / 2f ? DungeonTuning.WorldWidth - margin : margin;
        var cornerY = _playerY < DungeonTuning.WorldHeight / 2f ? DungeonTuning.WorldHeight - margin : margin;
        _enemies.Add(new DungeonEnemy(cornerX, cornerY));
    }
}

/// <summary>One chaser on the field: its position.</summary>
public sealed record DungeonEnemy(float X, float Y);

/// <summary>What one frame did to the world: the one-shot feel events heads react to (#286).</summary>
public readonly record struct DungeonFrame(bool EnemyKilled, bool PlayerHit, bool PlayerDown);
