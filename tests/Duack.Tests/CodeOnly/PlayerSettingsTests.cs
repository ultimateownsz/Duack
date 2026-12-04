using Duack;
using Xunit;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Pins Plan C: player-tunable audio values live in a separate per-user store, layered over the
/// authored code config, and Save must report real failure instead of always claiming success.
/// The authored config is never written by gameplay.
/// </summary>
public class PlayerSettingsTests
{
    private static AudioConfig Defaults()
    {
        var config = new AudioConfig
        {
            Music = new MusicConfig
            {
                CrossfadeSeconds = 1.2f,
                Contexts = new Dictionary<string, float> { ["Overworld"] = 0.5f },
                DuckSources = new Dictionary<string, DuckSourceConfig>
                {
                    ["sfx"] = new() { Ratio = 0.3f }
                }
            }
        };
        config.Buses[BusNames.Music].Volume = 0.8f;
        config.Buses[BusNames.Sfx].Volume = 0.9f;
        return config;
    }

    [Fact]
    public void A_fresh_PlayerAudioSettings_defaults_to_a_hearable_crossfade()
    {
        Assert.Equal(3.5f, new PlayerAudioSettings().CrossfadeSeconds);
    }

    [Fact]
    public void ApplyOverrides_keeps_authored_values_when_nothing_is_saved()
    {
        var defaults = Defaults();
        var effective = PlayerSettings.ApplyOverrides(defaults, new InMemoryPlayerSettingsStore());

        Assert.Equal(0.8f, effective.Buses[BusNames.Music].Volume);
        Assert.Equal(0.9f, effective.Buses[BusNames.Sfx].Volume);
        Assert.Equal(1.2f, effective.Music.CrossfadeSeconds);
    }

    [Fact]
    public void ApplyOverrides_layers_saved_values_over_authored_defaults()
    {
        var store = new InMemoryPlayerSettingsStore();
        Assert.True(store.Save(new PlayerAudioSettings
        {
            MusicMasterVolume = 0.25f,
            SfxMasterVolume = 0.5f,
            CrossfadeSeconds = 3f
        }));

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Equal(0.25f, effective.Buses[BusNames.Music].Volume);
        Assert.Equal(0.5f, effective.Buses[BusNames.Sfx].Volume);
        Assert.Equal(3f, effective.Music.CrossfadeSeconds);
    }

    [Fact]
    public void ApplyOverrides_layers_saved_master_over_authored_default()
    {
        var store = new InMemoryPlayerSettingsStore();
        Assert.True(store.Save(new PlayerAudioSettings { MasterVolume = 0.4f }));

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Equal(0.4f, effective.Buses[BusNames.Master].Volume);
    }

    [Fact]
    public void ApplyOverrides_defaults_master_to_full_volume_when_absent_in_saved_settings()
    {
        // Backward compatibility: settings saved before the master bus existed have no
        // master_volume field; deserialization leaves the default (1f = full volume).
        var store = new InMemoryPlayerSettingsStore();
        Assert.True(store.Save(new PlayerAudioSettings { MusicMasterVolume = 0.5f }));

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Equal(1f, effective.Buses[BusNames.Master].Volume);
    }

    [Fact]
    public void ApplyOverrides_clamps_corrupt_saved_master()
    {
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings { MasterVolume = 4f });

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Equal(1f, effective.Buses[BusNames.Master].Volume);
    }

    [Fact]
    public void ApplyOverrides_leaves_authored_defaults_unmutated()
    {
        var defaults = Defaults();
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings { MusicMasterVolume = 0.1f });

        PlayerSettings.ApplyOverrides(defaults, store);

        Assert.Equal(0.8f, defaults.Buses[BusNames.Music].Volume);
    }

    [Fact]
    public void ApplyOverrides_preserves_authored_sections_the_player_cannot_edit()
    {
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings { MusicMasterVolume = 0.25f, SfxMasterVolume = 0.5f });

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Equal(0.5f, effective.Music.Contexts["Overworld"]);
        Assert.Equal(0.3f, effective.Music.DuckSources["sfx"].Ratio);
    }

    [Fact]
    public void ApplyOverrides_preserves_authored_cue_variation()
    {
        // Symptom (consumer adoption): the authored cue variation (marble-bag pitch
        // jitter for hits/footsteps) silently disappeared as soon as a player had saved volume
        // settings, because ApplyOverrides rebuilt MusicConfig/SfxConfig from the saved blob and
        // carried only master/crossfade/contexts/duck sources - every cue played dead flat for
        // those players only.
        var authored = Defaults();
        authored.Music.CueVariation = new CueVariation(0.2f, 0.1f);
        authored.Sfx.CueVariation = new CueVariation(0.08f, 0f);
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings { MusicMasterVolume = 0.25f });

        var effective = PlayerSettings.ApplyOverrides(authored, store);

        Assert.NotNull(effective.Music.CueVariation);
        Assert.Equal(0.2f, effective.Music.CueVariation!.Value.PitchRange);
        Assert.Equal(0.1f, effective.Music.CueVariation.Value.VolumeRange);
        Assert.NotNull(effective.Sfx.CueVariation);
        Assert.Equal(0.08f, effective.Sfx.CueVariation!.Value.PitchRange);
    }

    [Fact]
    public void ApplyOverrides_leaves_cue_variation_null_when_none_is_authored()
    {
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings { MusicMasterVolume = 0.25f });

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Null(effective.Music.CueVariation);
        Assert.Null(effective.Sfx.CueVariation);
    }

    [Fact]
    public void ApplyOverrides_preserves_user_buses_and_authored_sfx_configuration()
    {
        var authored = new AudioConfigBuilder()
            .WithBus("ambience", 0.4f)
            .WithVoiceLimit(8, 0.75f, VoiceStealingPolicy.Priority)
            .WithCueVoiceLimit("footstep", new CueVoiceLimit
            {
                MaxVoices = 2,
                Priority = 3,
                DurationSeconds = 0.25f,
                StealingPolicy = VoiceStealingPolicy.Quietest
            })
            .WithSpatial(new SpatialConfig
            {
                ReferenceDistance = 2f,
                MaxDistance = 40f,
                Model = DistanceModel.Linear
            })
            .WithContext("battle", 0.8f)
            .WithDuckSource("dialogue", new DuckSourceConfig
            {
                Ratio = 0.2f,
                AttackSeconds = 0.05f,
                Target = "ambience"
            })
            .WithMixState("combat", state => state.Bus(BusNames.Music, 0.4f).Bus("ambience", 1f))
            .Build();
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings
        {
            MasterVolume = 0.5f,
            MusicMasterVolume = 0.6f,
            SfxMasterVolume = 0.7f,
            CrossfadeSeconds = 2f
        });

        var effective = PlayerSettings.ApplyOverrides(authored, store);

        Assert.Equal(0.4f, effective.Buses["ambience"].Volume);
        Assert.NotNull(effective.Sfx.VoiceLimits);
        Assert.Equal(8, effective.Sfx.VoiceLimits.GlobalMaxVoices);
        Assert.Equal(0.75f, effective.Sfx.VoiceLimits.DefaultVoiceSeconds);
        Assert.Equal(VoiceStealingPolicy.Priority, effective.Sfx.VoiceLimits.DefaultStealingPolicy);
        Assert.Equal(2, effective.Sfx.VoiceLimits.CueLimits["footstep"].MaxVoices);
        Assert.Equal(3, effective.Sfx.VoiceLimits.CueLimits["footstep"].Priority);
        Assert.Equal(0.25f, effective.Sfx.VoiceLimits.CueLimits["footstep"].DurationSeconds);
        Assert.Equal(VoiceStealingPolicy.Quietest, effective.Sfx.VoiceLimits.CueLimits["footstep"].StealingPolicy);
        Assert.NotNull(effective.Sfx.Spatial);
        Assert.Equal(2f, effective.Sfx.Spatial.ReferenceDistance);
        Assert.Equal(40f, effective.Sfx.Spatial.MaxDistance);
        Assert.Equal(DistanceModel.Linear, effective.Sfx.Spatial.Model);
        Assert.Equal(0.8f, effective.Music.Contexts["battle"]);
        Assert.Equal(0.2f, effective.Music.DuckSources["dialogue"].Ratio);
        Assert.Equal("ambience", effective.Music.DuckSources["dialogue"].Target);
        Assert.Equal(0.4f, effective.MixStates["combat"].Buses[BusNames.Music]);

        Assert.Equal(0.5f, effective.Buses[BusNames.Master].Volume);
        Assert.Equal(0.6f, effective.Buses[BusNames.Music].Volume);
        Assert.Equal(0.7f, effective.Buses[BusNames.Sfx].Volume);
        Assert.Equal(2f, effective.Music.CrossfadeSeconds);

        Assert.Equal(1f, authored.Buses[BusNames.Master].Volume);
        Assert.Equal(0.4f, authored.Buses["ambience"].Volume);
        Assert.Equal(8, authored.Sfx.VoiceLimits!.GlobalMaxVoices);
        Assert.Equal(2f, authored.Sfx.Spatial!.ReferenceDistance);

        effective.Buses["ambience"].Volume = 0.1f;
        effective.Sfx.VoiceLimits!.GlobalMaxVoices = 1;
        effective.Sfx.Spatial!.ReferenceDistance = 9f;
        effective.Music.Contexts["battle"] = 0.1f;
        effective.Music.DuckSources["dialogue"].Ratio = 0.9f;
        effective.MixStates["combat"].Buses[BusNames.Music] = 0.1f;
        effective.Sfx.VoiceLimits.CueLimits["footstep"].MaxVoices = 99;

        Assert.Equal(0.4f, authored.Buses["ambience"].Volume);
        Assert.Equal(8, authored.Sfx.VoiceLimits.GlobalMaxVoices);
        Assert.Equal(2f, authored.Sfx.Spatial.ReferenceDistance);
        Assert.Equal(0.8f, authored.Music.Contexts["battle"]);
        Assert.Equal(0.2f, authored.Music.DuckSources["dialogue"].Ratio);
        Assert.Equal(0.4f, authored.MixStates["combat"].Buses[BusNames.Music]);
        Assert.Equal(2, authored.Sfx.VoiceLimits.CueLimits["footstep"].MaxVoices);
    }

    [Fact]
    public void ApplyOverrides_adds_missing_standard_buses_instead_of_throwing()
    {
        var authored = new AudioConfig
        {
            Buses = new Dictionary<string, BusConfig>(StringComparer.Ordinal)
            {
                ["ambience"] = new() { Volume = 0.4f }
            }
        };
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings
        {
            MasterVolume = 0.5f,
            MusicMasterVolume = 0.6f,
            SfxMasterVolume = 0.7f
        });

        var effective = PlayerSettings.ApplyOverrides(authored, store);

        Assert.Equal(0.5f, effective.Buses[BusNames.Master].Volume);
        Assert.Equal(0.6f, effective.Buses[BusNames.Music].Volume);
        Assert.Equal(0.7f, effective.Buses[BusNames.Sfx].Volume);
        Assert.Equal(0.4f, effective.Buses["ambience"].Volume);
        Assert.False(authored.Buses.ContainsKey(BusNames.Master));
    }

    [Fact]
    public void ApplyOverrides_clamps_corrupt_saved_values()
    {
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings
        {
            MusicMasterVolume = 4f,
            SfxMasterVolume = -1f,
            CrossfadeSeconds = 900f
        });

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);

        Assert.Equal(1f, effective.Buses[BusNames.Music].Volume);
        Assert.Equal(0f, effective.Buses[BusNames.Sfx].Volume);
        Assert.Equal(10f, effective.Music.CrossfadeSeconds);
    }

    [Fact]
    public void SaveOverrides_returns_false_when_the_store_reports_failure()
    {
        // The "Saved!" lie: on a browser with storage blocked, the old code flashed success while
        // AudioConfig.Save had already returned. The result must now be the store's verdict.
        var config = Defaults();
        var failing = new InMemoryPlayerSettingsStore { FailWrites = true };

        Assert.False(PlayerSettings.SaveOverrides(config, failing));
    }

    [Fact]
    public void SaveOverrides_returns_true_when_the_store_accepts_the_write()
    {
        var store = new InMemoryPlayerSettingsStore();

        Assert.True(PlayerSettings.SaveOverrides(Defaults(), store));
    }

    [Fact]
    public void SaveOverrides_clamps_before_persisting()
    {
        var config = Defaults();
        config.Buses[BusNames.Music].Volume = 7f;
        var store = new InMemoryPlayerSettingsStore();

        Assert.True(PlayerSettings.SaveOverrides(config, store));
        Assert.True(store.TryLoad(out var saved));
        Assert.Equal(1f, saved!.MusicMasterVolume);
    }

    [Fact]
    public void SaveOverrides_stores_the_master_bus_volume()
    {
        var config = Defaults();
        config.Buses[BusNames.Master].Volume = 0.3f;
        var store = new InMemoryPlayerSettingsStore();

        PlayerSettings.SaveOverrides(config, store);

        Assert.True(store.TryLoad(out var saved));
        Assert.Equal(0.3f, saved!.MasterVolume);
    }

    [Fact]
    public void SaveOverrides_stores_only_player_tunable_fields()
    {
        var config = Defaults();
        config.Buses[BusNames.Music].Volume = 0.4f;
        var store = new InMemoryPlayerSettingsStore();

        PlayerSettings.SaveOverrides(config, store);

        Assert.True(store.TryLoad(out var saved));
        Assert.Equal(0.4f, saved!.MusicMasterVolume);
        Assert.Equal(0.9f, saved.SfxMasterVolume);
        Assert.Equal(1.2f, saved.CrossfadeSeconds);
    }

    [Fact]
    public void ClearOverrides_restores_authored_defaults()
    {
        var store = new InMemoryPlayerSettingsStore();
        store.Save(new PlayerAudioSettings { MusicMasterVolume = 0.1f });

        store.Clear();

        var effective = PlayerSettings.ApplyOverrides(Defaults(), store);
        Assert.Equal(0.8f, effective.Buses[BusNames.Music].Volume);
    }

    [Fact]
    public void Selector_returns_the_browser_store_only_in_a_browser()
    {
        var file = new InMemoryPlayerSettingsStore { Name = "file" };
        var browser = new InMemoryPlayerSettingsStore { Name = "browser" };

        Assert.Same(browser, PlayerSettingsStoreSelector.Select(true, file, browser));
        Assert.Same(file, PlayerSettingsStoreSelector.Select(false, file, browser));
    }

    [Fact]
    public void Diagnostics_default_to_console_so_storage_failures_survive_release()
    {
        // The player-settings skill's contract: "Failed writes log via Console.WriteLine (not
        // Debug) so they survive Release/browser builds." A null-sink default made every real
        // game silent: a failed localStorage save/read is indistinguishable from "nothing saved
        // yet" and reports nowhere - dogfooded in monsterprojectweb, where the web head's
        // storage failures were invisible because nothing wired a sink. The store-level sink
        // stays opt-in (tests pin that); the FACADE's default must be the console one.
        Assert.IsType<ConsolePlayerSettingsDiagnostics>(PlayerSettings.Diagnostics);
    }
}
