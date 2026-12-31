using System;

namespace Duack.Sample.Dungeon;

/// <summary>
/// Per-frame player input, already translated from keyboard, mouse, or controller by the
/// head: movement, the aim direction (mouse cursor or right stick in world space, zero to
/// keep the last aim), held fire, and a dash press (#293, #296). The grenade (#345) needs
/// no input: it throws itself on the authored cadence once the card is owned.
/// </summary>
public readonly record struct DungeonInput(
    float MoveX,
    float MoveY,
    float AimX = 0f,
    float AimY = 0f,
    bool Shoot = false,
    bool Dash = false);
