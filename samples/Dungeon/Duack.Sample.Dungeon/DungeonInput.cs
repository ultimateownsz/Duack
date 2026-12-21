using System;

namespace Duack.Sample.Dungeon;

/// <summary>Per-frame player input, already translated from keyboard or controller by the head.</summary>
public readonly record struct DungeonInput(float MoveX, float MoveY, bool Dash);
