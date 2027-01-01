using System;

namespace Duack.Sample.Dungeon;

/// <summary>One live particle: position, remaining life as 0..1, and draw size.</summary>
public sealed record DungeonParticle(float X, float Y, float Life01, float Size);
