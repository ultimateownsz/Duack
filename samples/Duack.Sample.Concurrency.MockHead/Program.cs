using System;
using Duack.Sample.Core;

namespace Duack.Sample.Concurrency.MockHead;

/// <summary>
/// The control mock head (exp 15, #240): drives the shared core's focus model the way
/// the crossfade mock drives its own sample core. The point is the reference graph, not
/// the behavior: this head can only reach the SHARED Duack.Sample.Core — the
/// concurrency sample's own state lives inside the desktop head's Game1, so anything
/// platform-specific this head needs lands in a project every other sample builds
/// against.
/// </summary>
public static class Program
{
    public static void Main()
    {
        var focus = new ControlFocus();
        Console.WriteLine($"focus control: {focus.Selected}");
        focus.Move(1);
        focus.Move(1);
        Console.WriteLine($"focus control after two moves: {focus.Selected}");
        Console.WriteLine("control mock head OK");
    }
}
