using System;
using System.Collections.Generic;
using System.IO;
using Duack;
using Duack.KNI;
using FlatRedBall2.AnimationEditorCommon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.JSInterop;
using Microsoft.Xna.Platform.Input;

namespace Duack.Spike.Web;

/// <summary>
/// Prerequisite-spike head: one KNI web game answering the five would-this-work questions
/// behind the sample portfolio (issues #157, #158, #160, #161, #162). Each check logs a
/// <c>[spike] NAME PASS|FAIL ...</c> line to the browser console (devtools) and draws a
/// status square: grey pending, green pass, red fail, orange needs a human (gamepad).
/// Keyboard: B fires the SFX burst, R re-runs the load checks. The browser needs the
/// boot-screen click first: autoplay policy gates audio, not loading.
/// </summary>
public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;

    private enum CheckState { Pending, Pass, Fail, HumanNeeded }

    private sealed class Check
    {
        public string Name = "";
        public CheckState State = CheckState.Pending;
        public string Detail = "";
    }

    private readonly List<Check> _checks = new()
    {
        new Check { Name = "PNG" },
        new Check { Name = "ACHJ" },
        new Check { Name = "GAMEPAD" },
        new Check { Name = "FONT" },
        new Check { Name = "BURST" },
    };
    private Check C(string name) => _checks.Find(c => c.Name == name)!;

    // 1. PNG decode (#157)
    private Texture2D? _sheet;

    // 2. .achj parse + draw (#158): normalized coordinates from the pinned wire format.
    private AnimationChainListSave? _chains;
    private float _achjSeconds;

    // 3. Gamepad (#160)
    private bool _padEverConnected;
    private bool _padButtonSeen;

    // 4. BMFont .fnt atlas (#161): text-format glyphs, hand-generated placeholder.
    private Texture2D? _fontAtlas;
    private readonly Dictionary<char, (Rectangle Rect, int Advance)> _glyphs = new();
    private int _fontLineHeight;

    // 5. SFX burst (#162): existing sample cues through the web backend, cap 8.
    private SfxManager? _sfx;
    private int _burstMaxActive;

    private KeyboardState _previousKeyboard;
    private readonly IJSRuntime _js;
    private float _padProbeSeconds;
    private bool _padReadInFlight;
    private bool[] _padButtons = Array.Empty<bool>();
    private bool[] _padButtonsPrevious = Array.Empty<bool>();
    private string _padDirectId = "";
    private bool _padDirectSeen;

    static Game1()
    {
        // The Blazor head's reflection-based factory discovery logs "InputFactory not found"
        // and leaves gamepad (and keyboard) unrouted; register the platform factory explicitly
        // so GamePad.GetState and Keyboard.GetState reach the browser (#160).
        InputFactory.RegisterInputFactory(new ConcreteInputFactory());
    }

    public Game1(IJSRuntime js)
    {
        _js = js;
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();
        Console.WriteLine("[spike] boot: KNI web head alive");
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        RunLoadChecks();
        base.LoadContent();
    }

    private void RunLoadChecks()
    {
        // --- 1. PNG decode via Texture2D.FromStream (#157) ---
        var png = C("PNG");
        try
        {
            _sheet = LoadTexture("sprites/sheet.png") ?? LoadTexture("Content/sprites/sheet.png");
            if (_sheet is null)
            {
                png.State = CheckState.Fail;
                png.Detail = "sheet.png not found under either path";
            }
            else
            {
                png.State = CheckState.Pass;
                png.Detail = $"decoded {_sheet.Width}x{_sheet.Height} RGBA";
            }
        }
        catch (Exception ex)
        {
            png.State = CheckState.Fail;
            png.Detail = ex.Message;
        }
        Console.WriteLine($"[spike] PNG {png.State} {png.Detail}");

        // --- 2. .achj parse via the AOT-safe loader candidate (#158) ---
        var achj = C("ACHJ");
        try
        {
            Stream? stream = OpenContent("sprites/spike.achj") ?? OpenContent("Content/sprites/spike.achj");
            if (stream is null)
            {
                achj.State = CheckState.Fail;
                achj.Detail = "spike.achj not found under either path";
            }
            else
            {
                using (stream)
                    _chains = AnimationChainListSave.FromJsonStream(stream);
                var walk = _chains?.AnimationChains.Find(c => c.Name == "walk");
                if (_chains is null || walk is null || walk.Frames.Count == 0)
                {
                    achj.State = CheckState.Fail;
                    achj.Detail = $"parsed but no walk chain (chains: {_chains?.AnimationChains.Count ?? 0})";
                }
                else
                {
                    achj.State = CheckState.Pass;
                    achj.Detail = $"chains {_chains.AnimationChains.Count}, walk frames {walk.Frames.Count}, "
                        + $"frameLength {walk.Frames[0].FrameLength:0.##}s, "
                        + $"coords L{walk.Frames[0].LeftCoordinate:0.##} R{walk.Frames[0].RightCoordinate:0.##} (normalized)";
                }
            }
        }
        catch (Exception ex)
        {
            achj.State = CheckState.Fail;
            achj.Detail = ex.Message;
        }
        Console.WriteLine($"[spike] ACHJ {achj.State} {achj.Detail}");

        // --- 4. BMFont text .fnt + atlas (#161) ---
        var font = C("FONT");
        try
        {
            Stream? fntStream = OpenContent("fonts/spike.fnt") ?? OpenContent("Content/fonts/spike.fnt");
            if (fntStream is null)
            {
                font.State = CheckState.Fail;
                font.Detail = "spike.fnt not found under either path";
            }
            else
            {
                using (fntStream)
                using (var reader = new StreamReader(fntStream))
                    ParseBmFontText(reader.ReadToEnd());
                _fontAtlas = LoadTexture("fonts/font.png") ?? LoadTexture("Content/fonts/font.png");
                if (_glyphs.Count >= 10 && _fontAtlas is not null)
                {
                    font.State = CheckState.Pass;
                    font.Detail = $"{_glyphs.Count} glyphs, atlas {_fontAtlas.Width}x{_fontAtlas.Height}";
                }
                else
                {
                    font.State = CheckState.Fail;
                    font.Detail = $"glyphs {_glyphs.Count}, atlas {(_fontAtlas is null ? "missing" : "loaded")}";
                }
            }
        }
        catch (Exception ex)
        {
            font.State = CheckState.Fail;
            font.Detail = ex.Message;
        }
        Console.WriteLine($"[spike] FONT {font.State} {font.Detail}");

        // --- 5. SFX burst wiring (#162); the burst itself fires on B. ---
        var burst = C("BURST");
        burst.Detail = "press B (keyboard) or A/B (pad) to fire 50 cues (cap 8)";
        try
        {
            var cueUrls = new List<KeyValuePair<string, string>>();
            for (int i = 1; i <= 3; i++)
                cueUrls.Add(new KeyValuePair<string, string>($"hit-{i}", $"Content/Audio/SFX/hit-{i}.wav"));
            var sfxBackend = new WebAudioSfxBackend(new WebAudioNative(), cueUrls);

            // An empty playlist keeps the duck director happy without playing music.
            var config = new AudioConfigBuilder()
                .WithMasterVolume(1f)
                .WithVoiceLimit(globalMaxVoices: 8, defaultVoiceSeconds: 0.5f)
                .Build();
            var library = AudioLibrary.FromManifest(new AudioLibraryManifest
            {
                Sfx = new List<string> { "hit-1", "hit-2", "hit-3" },
                Tracks = new List<string>(),
            });
            var musicBackend = new MediaPlayerMusicBackend(
                new KniMediaPlayerHost(), contentRoot: "Content/Audio/Tracks", extension: ".ogg");
            var music = new MusicManager(
                musicBackend, new MusicPlaylistController(library.BuildPlaylists(new AudioLibraryPlaylistOptions
                {
                    AllTracksPlaylistName = null,
                })),
                config.Music, masterVolume: config.Buses[BusNames.Master].Volume);
            _sfx = new SfxManager(library, sfxBackend, music,
                masterVolume: config.Buses[BusNames.Master].Volume,
                sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
                sfxConfig: config.Sfx, voiceLimits: config.Sfx.VoiceLimits);
            Console.WriteLine("[spike] BURST wired: 3 cues through WebAudioSfxBackend, global cap 8");
        }
        catch (Exception ex)
        {
            burst.State = CheckState.Fail;
            burst.Detail = ex.Message;
            Console.WriteLine($"[spike] BURST FAIL {ex.Message}");
        }
    }

    private Stream? OpenContent(string path)
    {
        try { return TitleContainer.OpenStream(path); }
        catch { return null; }
    }

    private Texture2D? LoadTexture(string path)
    {
        var stream = OpenContent(path);
        if (stream is null) return null;
        using (stream)
            return Texture2D.FromStream(GraphicsDevice, stream);
    }

    /// <summary>Parses the BMFont text format's char lines only - enough for the spike.</summary>
    private void ParseBmFontText(string text)
    {
        _glyphs.Clear();
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("common "))
            {
                foreach (var token in trimmed.Split(' '))
                {
                    var kv = token.Split('=');
                    if (kv.Length == 2 && kv[0] == "lineHeight")
                        _fontLineHeight = int.Parse(kv[1]);
                }
            }
            else if (trimmed.StartsWith("char "))
            {
                int id = 0, x = 0, y = 0, w = 0, h = 0, advance = 0;
                foreach (var token in trimmed.Split(' '))
                {
                    var kv = token.Split('=');
                    if (kv.Length != 2) continue;
                    switch (kv[0])
                    {
                        case "id": id = int.Parse(kv[1]); break;
                        case "x": x = int.Parse(kv[1]); break;
                        case "y": y = int.Parse(kv[1]); break;
                        case "width": w = int.Parse(kv[1]); break;
                        case "height": h = int.Parse(kv[1]); break;
                        case "xadvance": advance = int.Parse(kv[1]); break;
                    }
                }
                _glyphs[(char)id] = (new Rectangle(x, y, w, h), advance);
            }
        }
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // --- 3. Gamepad (#160): needs a human with a controller; PASS is human evidence. ---
        PollDirectPad();

        var pad = C("GAMEPAD");
        try
        {
            var state = GamePad.GetState(PlayerIndex.One);
            if (state.IsConnected) _padEverConnected = true;

            // Layer diagnostics, once every two seconds: what does each XNA player index see,
            // and what does the browser's Gamepad API see? The gap names the broken layer.
            _padProbeSeconds += dt;
            if (_padProbeSeconds >= 2f)
            {
                _padProbeSeconds = 0f;
                for (var idx = PlayerIndex.One; idx <= PlayerIndex.Four; idx++)
                {
                    var s = GamePad.GetState(idx);
                    if (s.IsConnected || s.PacketNumber != 0)
                        Console.WriteLine($"[spike] GamePad {idx}: connected={s.IsConnected} packet={s.PacketNumber} "
                            + $"A={s.Buttons.A} B={s.Buttons.B} X={s.Buttons.X} Y={s.Buttons.Y} "
                            + $"Start={s.Buttons.Start} Back={s.Buttons.Back} "
                            + $"DUp={s.DPad.Up} DDown={s.DPad.Down} DLeft={s.DPad.Left} DRight={s.DPad.Right} "
                            + $"L={s.Triggers.Left:0.##} R={s.Triggers.Right:0.##} "
                            + $"LS=({s.ThumbSticks.Left.X:0.##},{s.ThumbSticks.Left.Y:0.##})");
                }
                try
                {
                    var probeTask = _js.InvokeAsync<string>("eval",
                        "JSON.stringify((navigator.getGamepads()||[]).filter(Boolean).map(g=>({index:g.index,id:g.id,mapping:g.mapping,timestamp:g.timestamp,pressed:g.buttons.map(b=>b.pressed?1:0).join(''),axes:g.axes.map(a=>Math.round(a*100)/100)})))");
                    probeTask.AsTask().ContinueWith(task =>
                    {
                        if (task.IsCompletedSuccessfully)
                            Console.WriteLine($"[spike] navigator.getGamepads(): {task.Result}");
                        else
                            Console.WriteLine($"[spike] navigator.getGamepads() probe failed: {task.Exception?.GetBaseException().Message}");
                    });
                }
                catch (Exception jsEx)
                {
                    Console.WriteLine($"[spike] navigator.getGamepads() probe failed: {jsEx.Message}");
                }
            }

            var pressed = state.IsConnected &&
                (state.Buttons.A == ButtonState.Pressed || state.Buttons.B == ButtonState.Pressed ||
                 state.Buttons.Start == ButtonState.Pressed || state.DPad.Up == ButtonState.Pressed);
            if (pressed) _padButtonSeen = true;
            if (_padButtonSeen)
            {
                pad.State = CheckState.Pass;
                pad.Detail = "connected + button press observed";
            }
            else if (_padEverConnected)
            {
                pad.State = CheckState.HumanNeeded;
                pad.Detail = "connected; press a button";
            }
            else
            {
                pad.State = CheckState.HumanNeeded;
                pad.Detail = "no controller connected (plug one in)";
            }
        }
        catch (Exception ex)
        {
            pad.State = CheckState.Fail;
            pad.Detail = ex.Message;
        }

        // Direct-interop verdict (#165): KNI's shim may stay dark in Chromium, but the
        // raw Gamepad API flows there - a button press on the direct path is the proof,
        // and pad A or B (standard indices 0/1) fires the burst like keyboard B does.
        if (_padDirectSeen)
        {
            if (PadPressed(0) || PadPressed(1))
            {
                pad.State = CheckState.Pass;
                pad.Detail = $"direct interop: button observed on '{_padDirectId}'";
            }
            else
            {
                pad.State = CheckState.HumanNeeded;
                pad.Detail = $"direct interop sees '{_padDirectId}'; press A or B";
            }
        }

        // --- 5. Burst trigger + live cap readout (#162) ---
        var burst = C("BURST");
        var keyboard = Keyboard.GetState();
        if ((WasPressed(keyboard, Keys.B) || PadPressedEdge(0) || PadPressedEdge(1)) && _sfx is not null)
        {
            // A gamepad press is not a user-activation gesture in Chromium, so a run started
            // from the pad can leave the AudioContext suspended with every play queued
            // silently; nudge the resume hook and report the state so silence is diagnosable.
            _js.InvokeVoidAsync("eval", "globalThis.DuackWebAudio && DuackWebAudio.resumeAudioContext && DuackWebAudio.resumeAudioContext()");
            _js.InvokeAsync<string>("eval",
                    "globalThis.DuackWebAudio && DuackWebAudio.state ? JSON.stringify(DuackWebAudio.state()) : 'no DuackWebAudio'")
                .AsTask().ContinueWith(t =>
                {
                    if (t.IsCompletedSuccessfully)
                        Console.WriteLine($"[spike] WebAudio state: {t.Result}");
                });
            for (int i = 0; i < 50; i++)
                _sfx.Play($"hit-{1 + (i % 3)}", pitch: ((i % 7) - 3) * 0.05f, duck: false);
            Console.WriteLine($"[spike] BURST fired 50; active {_sfx.ActiveVoiceCount}");
        }
        if (WasPressed(keyboard, Keys.R))
            RunLoadChecks();
        if (_sfx is not null)
        {
            _sfx.Update(dt);
            _burstMaxActive = Math.Max(_burstMaxActive, _sfx.ActiveVoiceCount);
            if (burst.State == CheckState.Pending || burst.State == CheckState.Fail) { /* wiring verdict already recorded */ }
            if (_burstMaxActive > 0 && burst.State == CheckState.Pending)
            {
                // First activity: the numeric half of the verdict. The audible half is human (C4).
                burst.State = _burstMaxActive <= 8 ? CheckState.Pass : CheckState.Fail;
                burst.Detail = $"max active {_burstMaxActive} (cap 8); audible check is human";
            }
        }
        if (WasPressed(keyboard, Keys.B) && _sfx is null)
            Console.WriteLine("[spike] BURST FAIL: manager not wired");

        _previousKeyboard = keyboard;
        _achjSeconds += dt;
        base.Update(gameTime);
    }

    private bool WasPressed(KeyboardState cur, Keys key) =>
        cur.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

    /// <summary>Pulls the JS-side snapshot (~60Hz poller) into C# at frame rate with an
    /// in-flight guard; edge detection happens against the previous snapshot.</summary>
    private async void PollDirectPad()
    {
        if (_padReadInFlight) return;
        _padReadInFlight = true;
        try
        {
            var snapshot = await _js.InvokeAsync<string>("eval", "globalThis.SpikePadState === undefined ? null : globalThis.SpikePadState");
            if (snapshot is not null)
            {
                var node = System.Text.Json.Nodes.JsonNode.Parse(snapshot);
                var buttons = node?["buttons"] as System.Text.Json.Nodes.JsonArray;
                if (buttons is not null)
                {
                    _padButtonsPrevious = _padButtons;
                    _padButtons = new bool[buttons.Count];
                    for (int i = 0; i < buttons.Count; i++)
                        _padButtons[i] = buttons[i]?.GetValue<int>() == 1;
                    _padDirectId = node?["id"]?.GetValue<string>() ?? "";
                    _padDirectSeen = true;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[spike] direct pad poll failed: {ex.Message}");
        }
        finally
        {
            _padReadInFlight = false;
        }
    }

    private bool PadPressed(int index) =>
        (uint)index < (uint)_padButtons.Length && _padButtons[index];

    /// <summary>True on the frame the standard-layout button at <paramref name="index"/> went down.</summary>
    private bool PadPressedEdge(int index) =>
        PadPressed(index) && !((uint)index < (uint)_padButtonsPrevious.Length && _padButtonsPrevious[index]);

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(15, 17, 21));
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        // Status panel: one colored square + index digit per check.
        var viewport = GraphicsDevice.Viewport;
        for (int i = 0; i < _checks.Count; i++)
        {
            var check = _checks[i];
            var y = 20 + i * 24;
            var color = check.State switch
            {
                CheckState.Pass => Color.LimeGreen,
                CheckState.Fail => Color.OrangeRed,
                CheckState.HumanNeeded => Color.Orange,
                _ => Color.Gray,
            };
            DrawRect(new Rectangle(20, y, 14, 14), color);
            if (_glyphs.TryGetValue((char)('0' + (i + 1)), out var glyph) && _fontAtlas is not null)
                _spriteBatch.Draw(_fontAtlas, new Vector2(42, y), glyph.Rect, Color.White);
            // Detail is console-only; the square carries the verdict on screen.
        }

        // 1. The decoded sheet, top right (#157).
        if (_sheet is not null)
            _spriteBatch.Draw(_sheet, new Vector2(viewport.Width - 180, 20), Color.White);

        // 2. The parsed walk chain, animated via its normalized frame coordinates (#158).
        var walk = _chains?.AnimationChains.Find(c => c.Name == "walk");
        if (walk is not null && walk.Frames.Count > 0 && _sheet is not null)
        {
            var frame = walk.Frames[(int)(_achjSeconds / Math.Max(0.01f, walk.Frames[0].FrameLength)) % walk.Frames.Count];
            var rect = new Rectangle(
                (int)(frame.LeftCoordinate * _sheet.Width),
                (int)(frame.TopCoordinate * _sheet.Height),
                (int)((frame.RightCoordinate - frame.LeftCoordinate) * _sheet.Width),
                (int)((frame.BottomCoordinate - frame.TopCoordinate) * _sheet.Height));
            _spriteBatch.Draw(_sheet, new Vector2(viewport.Width - 180, 110),
                rect, Color.White, 0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);
        }

        // 4. The parsed font atlas rendering digits (#161).
        if (_fontAtlas is not null)
        {
            var x = 20f;
            var y = 160f;
            foreach (var ch in "0123456789")
            {
                if (_glyphs.TryGetValue(ch, out var glyph))
                {
                    _spriteBatch.Draw(_fontAtlas, new Vector2(x, y), glyph.Rect, Color.White);
                    x += glyph.Advance * 2f; // 2x scale
                }
            }
        }

        // 5. The burst counter, scaled glyphs (max active voices) (#162).
        if (_sfx is not null && _glyphs.Count > 0)
            DrawNumber(_burstMaxActive, 20, 200, 4f);

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawNumber(int value, int x, int y, float scale)
    {
        if (_fontAtlas is null) return;
        var text = value.ToString();
        foreach (var ch in text)
        {
            if (_glyphs.TryGetValue(ch, out var glyph))
            {
                var dest = new Rectangle(x, y, (int)(glyph.Rect.Width * scale), (int)(glyph.Rect.Height * scale));
                _spriteBatch.Draw(_fontAtlas, dest, glyph.Rect, Color.White);
                x += (int)(glyph.Advance * scale);
            }
        }
    }

    private void DrawRect(Rectangle rect, Color color)
    {
        _spriteBatch.Draw(_pixel, rect, color);
    }
}
