namespace Duack;

/// <summary>
/// Layers the player's saved preferences over the authored mix. The authored config stays the
/// source of truth for everything a developer authors; the store only carries the handful of values
/// the settings overlay exposes, so updating the authored mix never discards a player's volume choice
/// and never writes back into shipped code or assets.
/// </summary>
public static class PlayerSettings
{
    /// <summary>
    /// Store the running game uses. Set once during startup (file store on desktop, localStorage on
    /// web) before the first <see cref="ApplyOverrides(AudioConfig)"/>. Defaults to a file store in
    /// per-user application data.
    /// </summary>
    public static IPlayerSettingsStore Store { get; set; } = new FilePlayerSettingsStore();

    /// <summary>
    /// Diagnostic sink used for player-settings load/save failures. Defaults to the console sink
    /// so a swallowed storage failure is REPORTED by default: the player-settings contract is
    /// "failed writes log via Console.WriteLine (not Debug) so they survive Release/browser
    /// builds", and a null-sink default made every real game silent - a failed localStorage
    /// read/save was indistinguishable from "nothing saved yet" with nowhere to find out why
    /// (dogfooded in monsterprojectweb's web head). Tests that need silence assign
    /// <see cref="NullPlayerSettingsDiagnostics"/> explicitly.
    /// </summary>
    public static IPlayerSettingsDiagnostics Diagnostics { get; set; } = new ConsolePlayerSettingsDiagnostics();

    /// <summary>Returns the effective config: authored defaults with the player's values layered on.</summary>
    public static AudioConfig ApplyOverrides(AudioConfig authored) => ApplyOverrides(authored, Store);

    /// <summary>
    /// Returns the effective config without touching <paramref name="authored"/>. The authored
    /// graph (user buses, contexts, duck sources, cue variation, voice limits, spatial settings,
    /// and mix states) is carried into the clone and sanitized with the overlaid values, and a
    /// store that fails to load simply yields the authored values.
    /// </summary>
    public static AudioConfig ApplyOverrides(AudioConfig authored, IPlayerSettingsStore store)
    {
        if (!store.TryLoad(out var saved) || saved == null) return authored;

        saved.Sanitize();

        var effective = authored.Clone();
        effective.Music.CrossfadeSeconds = saved.CrossfadeSeconds;
        SetBusVolume(effective, BusNames.Master, saved.MasterVolume);
        SetBusVolume(effective, BusNames.Music, saved.MusicMasterVolume);
        SetBusVolume(effective, BusNames.Sfx, saved.SfxMasterVolume);

        effective.Sanitize();
        return effective;
    }

    private static void SetBusVolume(AudioConfig config, string bus, float volume)
    {
        // A hand-composed AudioConfig may replace Buses without the standard entries; the old
        // rebuild always started from the default table, so keep that guarantee instead of
        // throwing a KeyNotFoundException from the overlay.
        if (!config.Buses.TryGetValue(bus, out var entry))
            config.Buses[bus] = entry = new BusConfig();

        entry.Volume = volume;
    }

    /// <summary>
    /// Persists the player-tunable values of <paramref name="config"/>. The result is the store's
    /// verdict, which the overlay turns into its "Saved!" flash, so a failed write must not be
    /// reported as a success.
    /// </summary>
    public static bool SaveOverrides(AudioConfig config) => SaveOverrides(config, Store);

    /// <inheritdoc cref="SaveOverrides(AudioConfig)"/>
    public static bool SaveOverrides(AudioConfig config, IPlayerSettingsStore store)
    {
        var settings = PlayerAudioSettings.FromConfig(config);
        var saved = store.Save(settings);

        if (!saved)
        {
            Diagnostics.Report($"[PlayerSettings] could not persist settings via {store.GetType().Name}");
        }

        return saved;
    }

    /// <summary>Drops the saved preferences so the next <see cref="ApplyOverrides(AudioConfig)"/> uses authored values.</summary>
    public static void ClearOverrides() => Store.Clear();
}

/// <summary>
/// Chooses the platform store. Kept as a pure function so the routing is testable: a normal desktop
/// test run reports <c>OperatingSystem.IsBrowser()</c> as false and could never exercise the browser
/// branch.
/// </summary>
public static class PlayerSettingsStoreSelector
{
    /// <summary>The pure branch: the browser store when <paramref name="isBrowser"/>, the file store otherwise.</summary>
    public static IPlayerSettingsStore Select(
        bool isBrowser,
        IPlayerSettingsStore fileStore,
        IPlayerSettingsStore browserStore) =>
        isBrowser ? browserStore : fileStore;

    /// <summary>Selects for the current platform.</summary>
    public static IPlayerSettingsStore Select(IPlayerSettingsStore fileStore, IPlayerSettingsStore browserStore) =>
        Select(OperatingSystem.IsBrowser(), fileStore, browserStore);
}
