using System;
using System.Runtime.InteropServices.JavaScript;

namespace Duack.Sample.Crossfade;

/// <summary>Page-visible status line for the head's own diagnostics: the boot screen's
/// status div doubles as the runtime audio-status surface, so a silent failure (the
/// dogfood report's diagnosability ask) is answerable without a debugger — the manifest
/// counts land here on boot, and every load failure lands here in red.</summary>
public static partial class HeadStatus
{
    [JSImport("globalThis.duackHeadStatus")]
    private static partial void ReportImpl([JSMarshalAs<JSType.String>] string message, [JSMarshalAs<JSType.Boolean>] bool isError);

    public static void Report(string message, bool isError = false)
    {
        Console.Error.WriteLine($"[Duack] {message}");
        try { ReportImpl(message, isError); }
        catch { /* the page helper is a nicety; the console line above is the record */ }
    }
}
