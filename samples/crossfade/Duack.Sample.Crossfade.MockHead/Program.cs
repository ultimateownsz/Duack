using System;
using System.Collections.Generic;
using Duack;
using Duack.Sample.Crossfade;

namespace Duack.Sample.Crossfade.MockHead;

/// <summary>
/// The mock third head (exp 15, #240): constructs the sample's engine-free core with a
/// silent backend and drives its command surface exactly the way a real platform head
/// would - select, transport, presets, focus, volume. No engine package on the graph;
/// if this compiles and runs, a new platform is one head project, not a rework.
/// </summary>
public static class Program
{
    public static void Main()
    {
        var manifest = new AudioLibraryManifest
        {
            Sfx = new List<string>(),
            Tracks = new List<string> { "overworld", "cave", "battle" },
        };
        var sample = new CrossfadeSample(manifest, new SilentMusicBackend());

        Console.WriteLine($"tracks: {string.Join(", ", sample.Tracks)}");
        sample.SelectTrack(1);
        Console.WriteLine($"selected: {sample.CurrentTrackName} (index {sample.CurrentTrackIndex})");

        sample.ToggleCrossfade();
        Console.WriteLine($"crossfade enabled: {sample.CrossfadeEnabled}");
        sample.SelectCrossfadePreset(2);
        Console.WriteLine($"preset: {sample.CrossfadePresets[sample.CrossfadePresetIndex]:0}s");

        sample.NextTrack();
        sample.PreviousTrack();
        sample.TogglePlayPause();
        sample.StopPlayback();
        sample.SetMasterVolume(0.5f);
        Console.WriteLine($"master volume: {sample.MasterVolume:0.00}");

        sample.MoveFocus(1);
        sample.RunFocusAction();
        Console.WriteLine($"focus control: {sample.SelectedControl}");

        for (var i = 0; i < 10; i++)
            sample.Update(0.016f);
        Console.WriteLine($"update loop: 10 frames, transition {sample.IsTransitioning}");

        Console.WriteLine("mock head OK");
    }
}
