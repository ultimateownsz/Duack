using System;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The dungeon camera rig: exponential-lerp follow toward the player plus a lookahead offset
/// in the movement direction, world-clamped, with screen shake whose magnitude decays
/// exponentially at the authored rate and whose per-frame offset is sampled from the
/// injected random (#286, the deepnight GameFeelDemo technique).
/// </summary>
public sealed class DungeonCamera
{
    private readonly Random _random;

    private float _x;
    private float _y;
    private float _lookX;
    private float _lookY;
    private float _shakeMagnitude;
    private float _shakeX;
    private float _shakeY;

    public DungeonCamera(Random random, float startX, float startY)
    {
        _random = random;
        _x = ClampX(startX);
        _y = ClampY(startY);
    }

    /// <summary>The clamped view center in world coordinates (shake excluded; heads add <see cref="ShakeX"/>/<see cref="ShakeY"/>).</summary>
    public float X => _x;
    public float Y => _y;

    /// <summary>The current lookahead offset the follow target carries.</summary>
    public float LookX => _lookX;
    public float LookY => _lookY;

    /// <summary>The remaining shake magnitude, world units at the view's edge of travel.</summary>
    public float ShakeMagnitude => _shakeMagnitude;

    /// <summary>This frame's sampled shake offset, always within <see cref="ShakeMagnitude"/>.</summary>
    public float ShakeX => _shakeX;
    public float ShakeY => _shakeY;

    /// <summary>
    /// Adds to the shake magnitude; bursts stack instead of resetting, but never past the
    /// authored ceiling — a dense pack's constant kills must settle between beats instead
    /// of shaking the screen permanently.
    /// </summary>
    public void AddShake(float magnitude) =>
        _shakeMagnitude = Math.Min(_shakeMagnitude + magnitude, DungeonTuning.ShakeMagnitudeCap);

    /// <summary>
    /// Advances one frame: the lookahead eases toward <paramref name="moveDirX"/>/
    /// <paramref name="moveDirY"/> (the player's unit move direction, zero when still), the
    /// follow position eases toward player-plus-lookahead, and the shake decays.
    /// </summary>
    public void Update(float deltaSeconds, float targetX, float targetY, float moveDirX, float moveDirY)
    {
        var lookTargetX = moveDirX * DungeonTuning.LookaheadDistance;
        var lookTargetY = moveDirY * DungeonTuning.LookaheadDistance;
        var lookBlend = 1f - MathF.Exp(-DungeonTuning.LookaheadLerpRate * deltaSeconds);
        _lookX += (lookTargetX - _lookX) * lookBlend;
        _lookY += (lookTargetY - _lookY) * lookBlend;

        var followBlend = 1f - MathF.Exp(-DungeonTuning.CameraFollowRate * deltaSeconds);
        _x += (ClampX(targetX + _lookX) - _x) * followBlend;
        _y += (ClampY(targetY + _lookY) - _y) * followBlend;

        _shakeMagnitude *= MathF.Exp(-DungeonTuning.ShakeDecayRate * deltaSeconds);
        if (_shakeMagnitude < 0.01f)
            _shakeMagnitude = 0f;

        // A fresh offset each frame inside the remaining magnitude: uniform in the disc, so
        // no direction is favored over another.
        var angle = (float)(_random.NextDouble() * MathF.PI * 2f);
        var radius = _shakeMagnitude * MathF.Sqrt(_random.NextSingle());
        _shakeX = MathF.Cos(angle) * radius;
        _shakeY = MathF.Sin(angle) * radius;
    }

    private float ClampX(float x) => Math.Clamp(x, DungeonTuning.CameraViewWidth / 2f, DungeonTuning.WorldWidth - DungeonTuning.CameraViewWidth / 2f);

    private float ClampY(float y) => Math.Clamp(y, DungeonTuning.CameraViewHeight / 2f, DungeonTuning.WorldHeight - DungeonTuning.CameraViewHeight / 2f);
}
