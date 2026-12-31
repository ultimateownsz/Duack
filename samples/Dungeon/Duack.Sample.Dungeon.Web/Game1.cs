using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Versioning;
using Duack;
using Duack.MonoGame.Web;
using Duack.Sample.Dungeon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The MonoGame.Web head of the dungeon sample (the exp 17 presentation ruling: both
/// web heads per sample): the same engine-free <see cref="DungeonSetup"/> — walk + dash
/// over chasers, with the camera rig (lookahead, lerp, shake), hit-stop, squash &amp;
/// stretch, and particles doing the game-feel work (#286); points, upgrade menus, and
/// runs riding the survivors loop (#293). The audio layer wires the real managers over
/// the empty-library path (#336): web cannot enumerate directories and no audio content
/// ships, so the manifest read is guarded and everything runs silent until audio content
/// lands. Every kill's drawn cue plays through the voice-capped <see cref="SfxManager"/>
/// while the HUD counts the active voices (#349). Music rides the adapter's
/// <see cref="AudioElementMediaPlayerHost"/> over the duack-music.js bridge;
/// MonoGame.Web's SDL2 input needs no KNI input-factory workaround.
///
/// <para>Keyboard: WASD or arrows move, M toggles manual aiming (the gun auto-aims and
/// auto-fires by default), left-click/Space/J fires, LeftShift/K dashes, 1/2/3 or the mouse
/// pick shop cards, Enter closes the shop, Enter starts the next run, Esc quits. Gamepad:
/// left stick or D-pad moves, right stick aims (and overrides the auto-aim while pushed),
/// A/right-trigger fires, B/left-trigger dashes, stick/d-pad moves the shop selection with
/// A buying and Start/B continuing.</para>
/// </summary>
[SupportedOSPlatform("browser")]
public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D _pixel = null!;
    private BmFont _hudFont = null!;
    private Texture2D _hudFontAtlas = null!;
    private const float HudTextScale = 0.8f; // relative to the 20px BMFont's native size

    private readonly DungeonSetup _dungeon = new();
    private MusicManager _music = null!;
    private SfxManager _sfx = null!;
    private MixStateSetup _mixStates = null!;
    private int _voiceCap;
    private readonly MixStateIcon _mixIcon = new();
    private readonly VoicesDisplayVisibility _voiceSlots = new();
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private MouseState _previousMouse;
    private float _clock;
    private bool _manualAim;

    // The frame-rate readout: frames counted over a half-second window, so the number
    // settles instead of flickering per frame.
    private int _fpsFrames;
    private float _fpsWindowSeconds;
    private int _fps;

    // The shop's input state: which card is selected (mouse hover, stick, or d-pad) and the
    // card rects of the last Draw pass, so the mouse hit-tests one frame stale — no player
    // can feel it (the aim path rides the same staleness).
    private int _menuSelection;
    private float _menuMoveCooldown;
    private readonly List<Rectangle> _menuCards = new();
    private Rectangle _menuContinue;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();

        // The audio layer (#336): the real managers over the empty-library path.
        // Web cannot enumerate directories and no audio content ships with this
        // sample, so there is no manifest to read — the guarded read falls back
        // to the empty manifest and everything runs silent by design until the
        // audio-content box lands.
        var config = DungeonAudio.BuildConfig();
        AudioLibraryManifest manifest;
        try
        {
            var stream = TitleContainer.OpenStream("Content/Audio/audio-manifest.json")
                ?? throw new FileNotFoundException("audio-manifest.json not found");
            using (stream)
            using (var reader = new StreamReader(stream))
                manifest = AudioLibraryManifestJson.Deserialize(reader.ReadToEnd());
            Console.WriteLine($"[Dungeon] audio manifest: {manifest.Sfx.Count} sfx, {manifest.Tracks.Count} tracks");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Dungeon] no audio manifest ({ex.Message}); the library stays empty and silent");
            manifest = new AudioLibraryManifest { Sfx = new List<string>(), Tracks = new List<string>() };
        }
        var library = AudioLibrary.FromManifest(manifest);

        var playlists = new MusicPlaylistController(library.BuildPlaylists());
        _music = new MusicManager(
            new MediaPlayerMusicBackend(new AudioElementMediaPlayerHost(), contentRoot: "Content/Audio/Tracks", extension: ".ogg"),
            playlists, config.Music, masterVolume: config.Buses[BusNames.Master].Volume);
        var sfxUrls = new List<KeyValuePair<string, string>>();
        foreach (var cue in library.Sfx)
            sfxUrls.Add(new KeyValuePair<string, string>(cue, $"Content/Audio/SFX/{cue}.wav"));
        _sfx = new SfxManager(library, new WebAudioSfxBackend(new WebAudioNative(), sfxUrls), _music,
            masterVolume: config.Buses[BusNames.Master].Volume,
            sfxBusVolume: config.Buses[BusNames.Sfx].Volume, sfxConfig: config.Sfx);
        _mixStates = new MixStateSetup(config, _music.Buses, _sfx.Buses);
        // The HUD's slot-bar count mirrors the limiter the config actually arms (#349).
        _voiceCap = config.Sfx.VoiceLimits?.GlobalMaxVoices ?? 0;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        
        // HUD text: the committed BMFont atlas (no content pipeline, no SpriteFont), loaded
        // through the shared raw-asset contract — the only FromStream lives in the adapter.
        (_hudFont, _hudFontAtlas) = RawAssetAdapters.Font(GraphicsDevice, "hud");
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += dt;

        _fpsFrames++;
        _fpsWindowSeconds += dt;
        if (_fpsWindowSeconds >= 0.5f)
        {
            _fps = (int)(_fpsFrames / _fpsWindowSeconds);
            _fpsFrames = 0;
            _fpsWindowSeconds = 0f;
        }

        var keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
            Exit();
        var pad = GamePad.GetState(PlayerIndex.One);

        DungeonFrame frame;
        switch (_dungeon.Phase)
        {
            case DungeonPhase.UpgradeChoice:
                // The shop holds the world; the selection is explicit presses, hover, or clicks.
                frame = _dungeon.Update(dt, default);
                UpdateUpgradeMenu(dt, keyboard, pad, Mouse.GetState());
                break;
            case DungeonPhase.RunOver:
                frame = _dungeon.Update(dt, default);
                if (KeyPressed(keyboard, Keys.Enter, Keys.Space) || PadPressed(pad, Buttons.Start))
                    _dungeon.StartRun();
                break;
            default:
                // Manual aiming toggles with M (or pad Y): off, the gun aims itself; on, the
                // mouse cursor takes the aim (the right stick overrides either way).
                if (KeyPressed(keyboard, Keys.M) || PadPressed(pad, Buttons.Y))
                    _manualAim = !_manualAim;
                frame = _dungeon.Update(dt, ReadInput(keyboard, pad, Mouse.GetState()));
                break;
        }

        // The mix-state driver ticks every frame, whichever phase the run is in:
        // the eased transition and the wave-pressure read both stay live.
        _mixStates.Update(dt, _dungeon.PlayerX, _dungeon.PlayerY, _dungeon.Enemies);
        _mixIcon.Update(_mixStates.IsTransitioning, _mixStates.CurrentState, _mixStates.ToState,
            _mixStates.ElapsedSeconds, _mixStates.DurationSeconds);

        // The voice limiter ages its voices on unscaled time, then the frame's drawn kill
        // cues play: one cue per kill, so a grenade burst plays its pack's worth at once
        // through the cap (#349). A missing clip (no audio content yet) is an audible no-op.
        _sfx.Update(dt);
        PlayKillCues(frame);
        // The voice-slot row's visibility reads the same frame's count: a burst shows the
        // row the frame it lands (#353).
        _voiceSlots.Update(_sfx.ActiveVoiceCount, dt);

        _previousKeyboard = keyboard;
        _previousPad = pad;
        base.Update(gameTime);
    }

    /// <summary>Plays the frame's drawn kill cues through the standard sfx path, no duck —
    /// the heads' half of the bag's frame ride (#349).</summary>
    private void PlayKillCues(DungeonFrame frame)
    {
        if (frame.KillCues is null)
            return;
        foreach (var killCue in frame.KillCues)
            _sfx.Play(killCue, duck: false);
    }

    /// <summary>
    /// The shop's input: keys 1/2/3 buy a card, Enter/Space continues; the mouse hovers a
    /// card — moving the selection — and clicks to buy it or continue; the pad's stick or
    /// d-pad moves the selection on a small repeat, A buys it, Start/B continues. The core
    /// refuses unaffordable and maxed buys itself, so the head can offer every input
    /// recklessly (#171's loop).
    /// </summary>
    private void UpdateUpgradeMenu(float dt, KeyboardState keyboard, GamePadState pad, MouseState mouse)
    {
        var choices = _dungeon.PendingChoices;
        if (choices.Count == 0)
            return;
        if (_menuSelection >= choices.Count)
            _menuSelection = 0;

        // Keyboard.
        if (KeyPressed(keyboard, Keys.D1, Keys.NumPad1))
            _dungeon.ChooseUpgrade(0);
        else if (KeyPressed(keyboard, Keys.D2, Keys.NumPad2))
            _dungeon.ChooseUpgrade(1);
        else if (KeyPressed(keyboard, Keys.D3, Keys.NumPad3))
            _dungeon.ChooseUpgrade(2);
        else if (KeyPressed(keyboard, Keys.Enter, Keys.Space))
            _dungeon.CloseUpgradeMenu();

        // Gamepad: stick or d-pad moves the selection on a small repeat, A buys, Start/B continues.
        _menuMoveCooldown = MathF.Max(0f, _menuMoveCooldown - dt);
        var move = 0;
        if (pad.ThumbSticks.Left.X < -0.5f || pad.DPad.Left == ButtonState.Pressed)
            move = -1;
        else if (pad.ThumbSticks.Left.X > 0.5f || pad.DPad.Right == ButtonState.Pressed)
            move = 1;
        if (move != 0 && _menuMoveCooldown <= 0f)
        {
            _menuSelection = (_menuSelection + move + choices.Count) % choices.Count;
            _menuMoveCooldown = 0.25f;
        }
        if (PadPressed(pad, Buttons.A))
            _dungeon.ChooseUpgrade(_menuSelection);
        else if (PadPressed(pad, Buttons.Start, Buttons.B))
            _dungeon.CloseUpgradeMenu();

        // Mouse: hovering a card moves the selection; the press-edge click buys it or continues.
        for (var slot = 0; slot < _menuCards.Count; slot++)
            if (_menuCards[slot].Contains(mouse.X, mouse.Y))
                _menuSelection = slot;
        var clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        if (clicked)
        {
            if (_menuCards.Count > 0 && _menuCards[Math.Min(_menuSelection, _menuCards.Count - 1)].Contains(mouse.X, mouse.Y))
                _dungeon.ChooseUpgrade(_menuSelection);
            else if (_menuContinue.Contains(mouse.X, mouse.Y))
                _dungeon.CloseUpgradeMenu();
        }

        _previousMouse = mouse;
    }

    private bool KeyPressed(KeyboardState keyboard, params Keys[] keys)
    {
        foreach (var key in keys)
            if (keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key))
                return true;
        return false;
    }

    private bool PadPressed(GamePadState pad, params Buttons[] buttons)
    {
        if (!pad.IsConnected || !_previousPad.IsConnected)
            return false;
        foreach (var button in buttons)
            if (pad.IsButtonDown(button) && !_previousPad.IsButtonDown(button))
                return true;
        return false;
    }

    /// <summary>
    /// Keyboard, mouse, and gamepad land on the same <see cref="DungeonInput"/>: WASD/arrows
    /// or left-stick/D-pad move; the mouse cursor (world space, via the last Draw pass's
    /// transform) or the right stick aims the gun; fire is a hold, the dash fires on the
    /// press, not the hold (the core's cooldown would otherwise re-fire on every held frame).
    /// </summary>
    private DungeonInput ReadInput(KeyboardState keyboard, GamePadState pad, MouseState mouse)
    {
        var moveX = 0f;
        var moveY = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) moveX -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) moveX += 1f;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up)) moveY -= 1f;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down)) moveY += 1f;

        if (pad.IsConnected)
        {
            var stickX = pad.ThumbSticks.Left.X;
            var stickY = pad.ThumbSticks.Left.Y;
            if (MathF.Abs(stickX) > 0.25f || MathF.Abs(stickY) > 0.25f)
            {
                moveX += stickX;
                moveY -= stickY;
            }
            if (pad.DPad.Left == ButtonState.Pressed) moveX -= 1f;
            if (pad.DPad.Right == ButtonState.Pressed) moveX += 1f;
            if (pad.DPad.Up == ButtonState.Pressed) moveY -= 1f;
            if (pad.DPad.Down == ButtonState.Pressed) moveY += 1f;
        }

        // The aim: off manual aiming the head feeds no aim at all — the core's gun aims
        // itself at the nearest chaser and fires on its own. With manual aiming on (M or pad
        // Y toggle), the cursor takes the aim; the right stick overrides either way while
        // pushed. The cursor reads the last Draw pass's transform, one frame stale, which no
        // player can feel.
        var aimX = 0f;
        var aimY = 0f;
        if (_manualAim)
        {
            var cursorX = _viewLeftX + (mouse.X - _originX) / _viewScale;
            var cursorY = _viewTopY + (mouse.Y - _originY) / _viewScale;
            var aimDx = cursorX - _dungeon.PlayerX;
            var aimDy = cursorY - _dungeon.PlayerY;
            var aimLength = MathF.Sqrt(aimDx * aimDx + aimDy * aimDy);
            if (aimLength > 2f)
            {
                aimX = aimDx / aimLength;
                aimY = aimDy / aimLength;
            }
        }

        if (pad.IsConnected)
        {
            var stickX = pad.ThumbSticks.Right.X;
            var stickY = pad.ThumbSticks.Right.Y;
            if (MathF.Abs(stickX) > 0.3f || MathF.Abs(stickY) > 0.3f)
            {
                aimX = stickX;
                aimY = -stickY;
            }
        }

        var shoot = mouse.LeftButton == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Space) ||
                    keyboard.IsKeyDown(Keys.J) ||
                    (pad.IsConnected && (pad.Buttons.A == ButtonState.Pressed || pad.Triggers.Right > 0.5f));
        var dashHeld = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.K) ||
                       (pad.IsConnected && (pad.Buttons.B == ButtonState.Pressed || pad.Triggers.Left > 0.5f));
        var dashHeldBefore = _previousKeyboard.IsKeyDown(Keys.LeftShift) || _previousKeyboard.IsKeyDown(Keys.K) ||
                             (_previousPad.IsConnected && (_previousPad.Buttons.B == ButtonState.Pressed ||
                                                           _previousPad.Triggers.Left > 0.5f));

        return new DungeonInput(Math.Clamp(moveX, -1f, 1f), Math.Clamp(moveY, -1f, 1f), aimX, aimY, shoot, dashHeld && !dashHeldBefore);
    }

    protected override void Draw(GameTime gameTime)
    {
        var viewport = GraphicsDevice.Viewport;
        GraphicsDevice.Clear(new Color(18, 15, 24));

        _spriteBatch!.Begin(samplerState: SamplerState.PointClamp);

        // The camera's 640x360 view of the 1280x720 world, uniformly scaled and letterboxed
        // into the viewport; the shake offset rides the view origin.
        var scale = MathF.Min(viewport.Width / DungeonTuning.CameraViewWidth, viewport.Height / DungeonTuning.CameraViewHeight);
        _viewLeftX = _dungeon.CameraX - DungeonTuning.CameraViewWidth / 2f + _dungeon.ShakeX;
        _viewTopY = _dungeon.CameraY - DungeonTuning.CameraViewHeight / 2f + _dungeon.ShakeY;
        _viewScale = scale;
        _originX = (viewport.Width - DungeonTuning.CameraViewWidth * scale) / 2f;
        _originY = (viewport.Height - DungeonTuning.CameraViewHeight * scale) / 2f;
        var originX = (int)_originX;
        var originY = (int)_originY;

        // The world floor, so the camera travel and shake are visible against the bounds.
        DrawWorldRect(originX, originY, scale, DungeonTuning.WorldWidth / 2f, DungeonTuning.WorldHeight / 2f,
            DungeonTuning.WorldWidth, DungeonTuning.WorldHeight, new Color(30, 25, 38));

        foreach (var particle in _dungeon.Particles)
            DrawWorldRect(originX, originY, scale, particle.X, particle.Y, particle.Size, particle.Size,
                Color.Gold * particle.Life01);

        // The dropped coins: small gold pips waiting to be walked over.
        foreach (var coin in _dungeon.CoinsOnGround)
            DrawWorldRect(originX, originY, scale, coin.X, coin.Y, 6f, 6f, Color.Gold);

        foreach (var bullet in _dungeon.Bullets)
            DrawWorldRect(originX, originY, scale, bullet.X, bullet.Y, 8f, 8f, Color.Yellow);

        // The grenade's lob in flight (#351): a quad per in-flight position, so the
        // automatic throw's cadence is visible before audio content lands. The AoE ring
        // (#354) rides the same readback: a faint square at the blast radius around the
        // arrival point, so the burst's reach reads before it lands. The lob reads as a
        // lob (#358): the quad draws at the authored size and flashes as it approaches
        // its arrival — the flash phase rides the readback's remaining fraction,
        // deterministic, pulsing bright through the last stretch before the burst.
        foreach (var grenade in _dungeon.GrenadesInFlight)
        {
            DrawWorldRectRing(originX, originY, scale, grenade.ArrivalX, grenade.ArrivalY,
                DungeonTuning.GrenadeBlastRadius, new Color(Color.Orange, DungeonTuning.GrenadeRingAlpha));
            var flash = 0f;
            if (grenade.RemainingFraction < DungeonTuning.GrenadeLobFlashWindow)
            {
                var phase = grenade.RemainingFraction / DungeonTuning.GrenadeLobFlashWindow;
                flash = (0.5f + 0.5f * MathF.Sin(phase * DungeonTuning.GrenadeLobFlashPulses * MathF.PI * 2f))
                    * DungeonTuning.GrenadeLobFlashStrength;
            }
            DrawWorldRect(originX, originY, scale, grenade.X, grenade.Y,
                DungeonTuning.GrenadeLobSize, DungeonTuning.GrenadeLobSize,
                Color.Lerp(Color.Orange, Color.White, flash));
        }

        foreach (var enemy in _dungeon.Enemies)
            DrawWorldRect(originX, originY, scale, enemy.X, enemy.Y, DungeonTuning.EnemyRadius * 2f, DungeonTuning.EnemyRadius * 2f, Color.OrangeRed);

        // The gun: a short barrel pointing where the core's aim points.
        var gunX = _dungeon.PlayerX + _dungeon.AimX * (DungeonTuning.PlayerHalf + 6f);
        var gunY = _dungeon.PlayerY + _dungeon.AimY * (DungeonTuning.PlayerHalf + 6f);
        DrawWorldRect(originX, originY, scale, gunX, gunY, 14f, 5f, Color.LightSteelBlue);

        // The player, squashed and stretched by the core's pose; it flickers while
        // invulnerable so the i-frame window reads on screen.
        if (!(_dungeon.PlayerInvulnerable && (int)(_clock * 10f) % 2 == 0))
            DrawWorldRectScaled(originX, originY, scale, _dungeon.PlayerX, _dungeon.PlayerY,
                DungeonTuning.PlayerHalf * 2f, DungeonTuning.PlayerHalf * 2f,
                _dungeon.PlayerScaleX, _dungeon.PlayerScaleY, Color.CornflowerBlue);

        DrawMixStateIcon(originX, originY, scale, _mixIcon.Displayed,
            _mixStates.ToState ?? _mixStates.CurrentState);
        // The voices display joins the icon as the bottom-right cluster (#353): the gauge
        // row (fill + ratio label) one row above the mix row, the slot bars only while
        // the limiter is under pressure.
        DrawVoicesGauge(originX, originY, scale);
        DrawVoiceSlots(originX, originY, scale);
        DrawHud(originX, originY, scale);
        if (_dungeon.Phase == DungeonPhase.UpgradeChoice)
            DrawUpgradeMenu(originX, originY, scale);
        if (_dungeon.Phase == DungeonPhase.RunOver)
            DrawRunOver(originX, originY, scale);

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawWorldRect(int originX, int originY, float scale, float worldX, float worldY, float w, float h, Color color)
    {
        var left = originX + (worldX - w / 2f - _viewLeftX) * scale;
        var top = originY + (worldY - h / 2f - _viewTopY) * scale;
        DrawRect(new Rectangle((int)left, (int)top, Math.Max(1, (int)(w * scale)), Math.Max(1, (int)(h * scale))), color);
    }

    private void DrawWorldRectScaled(int originX, int originY, float scale, float worldX, float worldY, float w, float h, float scaleX, float scaleY, Color color)
    {
        // The pose scales the body around its center.
        var left = originX + (worldX - w / 2f - _viewLeftX) * scale - w * scale * (scaleX - 1f) / 2f;
        var top = originY + (worldY - h / 2f - _viewTopY) * scale - h * scale * (scaleY - 1f) / 2f;
        DrawRect(new Rectangle((int)left, (int)top, Math.Max(1, (int)(w * scale * scaleX)), Math.Max(1, (int)(h * scale * scaleY))), color);
    }

    /// <summary>A square ring in world space: four thin rects on the existing rect path —
    /// the AoE ring's reach marker around a blast center (#354).</summary>
    private void DrawWorldRectRing(int originX, int originY, float scale, float worldX, float worldY, float radius, Color color)
    {
        var left = originX + (worldX - radius - _viewLeftX) * scale;
        var top = originY + (worldY - radius - _viewTopY) * scale;
        var size = (int)(radius * 2f * scale);
        var thickness = Math.Max(1, (int)(DungeonTuning.GrenadeRingThickness * scale));
        DrawRect(new Rectangle((int)left, (int)top, size, thickness), color);
        DrawRect(new Rectangle((int)left, (int)top + size - thickness, size, thickness), color);
        DrawRect(new Rectangle((int)left, (int)top, thickness, size), color);
        DrawRect(new Rectangle((int)left + size - thickness, (int)top, thickness, size), color);
    }

    // The view transform of the current Draw pass; the aim path reads it one frame stale.
    private float _viewLeftX;
    private float _viewTopY;
    private float _viewScale = 1f;
    private float _originX;
    private float _originY;

    /// <summary>
    /// The wave strip across the top of the view (the story sample's duck-bar pattern), with
    /// the health pips and the dash pip under it on the left and the score/kill readouts on
    /// the right.
    /// </summary>
    private void DrawHud(int originX, int originY, float scale)
    {
        DrawWaveBar(originX, originY, scale);

        // Below the strip: health pips (top left); empty pips read the lost hearts.
        for (var i = 0; i < _dungeon.EffectiveMaxHealth; i++)
        {
            var filled = i < _dungeon.PlayerHealth;
            DrawRect(new Rectangle(originX + (int)(12 * scale) + i * (int)(18 * scale), originY + (int)(30 * scale),
                (int)(12 * scale), (int)(12 * scale)), filled ? Color.IndianRed : Color.DimGray);
        }

        // The dash-ready pip right under the hearts: bright when a dash is available. It
        // reads only once dash is owned — before the upgrade there is no pip at all.
        if (_dungeon.DashUnlocked)
            DrawRect(new Rectangle(originX + (int)(12 * scale), originY + (int)(48 * scale),
                (int)(12 * scale), (int)(6 * scale)), _dungeon.DashReady ? Color.Gold : Color.DimGray);

        // Score / kills / coins (top right column, under the strip), the frame rate last —
        // the playtest signal that the pack's density has outrun the head.
        DrawReadout(originX, originY, scale, 30, "SCORE", _dungeon.Score);
        DrawReadout(originX, originY, scale, 50, "KILLS", _dungeon.Kills);
        DrawReadout(originX, originY, scale, 70, "COINS", _dungeon.Coins);
        DrawReadout(originX, originY, scale, 90, "FPS", _fps);

        // The mix-state readback (#336), bottom left under the pips: the state machine
        // verifiable while playtesting, before any audio file exists. The live wave
        // pressure (in-radius + point-blank counts) rides the same line, and the line
        // draws in the icon's displayed tint — state-colored, easing with the fade (#351).
        DrawGlyphText(originX + (int)(8 * scale), originY + (int)(110 * scale), 1,
            _mixStates.Describe(), IconColor(_mixIcon.Displayed));
    }

    /// <summary>
    /// The wave strip across the top of the view, the story sample's duck-bar pattern adapted:
    /// a title strip naming the wave, the fill rising with the wave's downed enemies toward
    /// its quota, and the kills-against-quota count right-aligned inside it.
    /// </summary>
    private void DrawWaveBar(int originX, int originY, float scale)
    {
        var x = originX + (int)(8 * scale);
        var y = originY + (int)(8 * scale);
        var w = (int)(DungeonTuning.CameraViewWidth * scale) - (int)(16 * scale);
        var h = (int)(18 * scale);

        DrawRect(new Rectangle(x, y, w, h), Color.Black * 0.7f);

        // The fill rises with the wave's kills; its full width is the wave's quota. Its
        // heat ramps toward Gold across the last stretch before the quota (#354) — a
        // gradient the eye rides up, not the two-frame swap it never visited.
        var progress = Math.Clamp((float)_dungeon.WaveKills / _dungeon.WaveKillQuota, 0f, 1f);
        var fillWidth = (int)(w * progress);
        if (fillWidth > 0)
        {
            var ramp = Math.Clamp((progress - DungeonTuning.WaveBarGoldRampStart) / (1f - DungeonTuning.WaveBarGoldRampStart), 0f, 1f);
            DrawRect(new Rectangle(x, y, fillWidth, h), Color.Lerp(Color.LightGreen, Color.Gold, ramp));
        }

        // The quota tick (#354): a small notch at the fill's 100%-of-quota edge — the
        // strip's right end — so the eye catches the fill's edge reaching the quota
        // instead of reading it off the count alone.
        var tickWidth = Math.Max(1, (int)(DungeonTuning.WaveBarQuotaTickWidth * scale));
        DrawRect(new Rectangle(x + w - tickWidth, y, tickWidth, h), Color.White);

        DrawGlyphText(x + (int)(6 * scale), y + (int)(2 * scale), 1, $"WAVE {_dungeon.WaveNumber}", Color.White);

        var quotaText = $"{_dungeon.WaveKills}/{_dungeon.WaveKillQuota}";
        var quotaWidth = MeasureGlyphText(quotaText, 1);
        DrawGlyphText(x + w - (int)(6 * scale) - quotaWidth, y + (int)(2 * scale), 1, quotaText, Color.White);
    }

    /// <summary>Right-aligned label/value readout under the wave strip, measured off the real font.</summary>
    private void DrawReadout(int originX, int originY, float scale, int y, string label, int value)
    {
        var y0 = originY + (int)(y * scale);
        var valueText = value.ToString();
        var gap = (int)(6 * scale);
        var totalWidth = MeasureGlyphText(label, 1) + gap + MeasureGlyphText(valueText, 1);
        var x = originX + (int)((DungeonTuning.CameraViewWidth - 12f) * scale) - totalWidth;
        x = DrawGlyphText(x, y0, 1, label, Color.Gray);
        DrawGlyphText(x + gap, y0, 1, valueText, Color.White);
    }

    /// <summary>
    /// The voices label's ratio text: active/cap — honest while silent (0/8 still names the
    /// cap), informative under fire (#353). With no cap armed, the bare count.
    /// </summary>
    private string VoicesRatioText() =>
        _voiceCap > 0 ? $"{_sfx.ActiveVoiceCount}/{_voiceCap}" : _sfx.ActiveVoiceCount.ToString();

    /// <summary>
    /// The voices row in the bottom-right cluster (#353): a square gauge one row above the
    /// mix-state icon, cloning the mix row's geometry exactly — the same square size and
    /// right-edge alignment, the label beside it with the same label-to-square gap and
    /// vertical centering. The gauge's fill rises with the voice pressure (empty at 0/8,
    /// full at the cap), so the ratio is visible in the icon itself; the always-on label
    /// carries the exact numbers.
    /// </summary>
    private void DrawVoicesGauge(int originX, int originY, float scale)
    {
        var size = Math.Max(1, (int)(DungeonTuning.MixIconSize * scale));
        var x = originX + (int)((DungeonTuning.CameraViewWidth - DungeonTuning.MixIconRightOffset) * scale) - size;
        var y = originY + (int)((DungeonTuning.CameraViewHeight - DungeonTuning.VoicesGaugeBottomOffset) * scale) - size;

        // The gauge: the dim background quad is the cap's full shape; the fill quad rises
        // with the pressure, left to right — fill fraction = active/cap.
        var active = _sfx.ActiveVoiceCount;
        DrawRect(new Rectangle(x, y, size, size), IconColor(IconLook.FromRgb(DungeonTuning.VoicesSlotEmptyRgb)));
        var fillWidth = _voiceCap > 0 ? (int)(size * Math.Clamp((float)active / _voiceCap, 0f, 1f)) : 0;
        if (fillWidth > 0)
            DrawRect(new Rectangle(x, y, fillWidth, size), IconColor(IconLook.FromRgb(DungeonTuning.VoicesSlotFillRgb)));

        // The ratio label beside the square: the mix row's label geometry, with the
        // label/value pair's own internal gap.
        var textScale = DungeonTuning.VoicesLabelScale;
        var valueText = VoicesRatioText();
        var pairGap = (int)(6 * scale);
        var totalWidth = MeasureGlyphText("VOICES", textScale) + pairGap + MeasureGlyphText(valueText, textScale);
        var labelHeight = (int)(_hudFont.LineHeight * textScale * HudTextScale);
        var labelX = x - (int)(DungeonTuning.MixIconLabelOffset * scale) - totalWidth;
        var labelY = y + (size - labelHeight) / 2;
        var afterLabel = DrawGlyphText(labelX, labelY, textScale, "VOICES", Color.Gray);
        DrawGlyphText(afterLabel + pairGap, labelY, textScale, valueText, Color.White);
    }

    /// <summary>
    /// The voice-slot row in the bottom-right cluster (#353): the display's on-demand part,
    /// drawn only while the visibility model says the limiter is under pressure — a row
    /// directly above the gauge row, right-aligned with it. The filled bars read the live
    /// voices, the empty ones the free headroom (#349); the colors are the authored tuning
    /// constants (#353). Rides the same rect path as every other HUD meter.
    /// </summary>
    private void DrawVoiceSlots(int originX, int originY, float scale)
    {
        if (_voiceCap <= 0 || !_voiceSlots.Visible)
            return;
        var barWidth = (int)(10 * scale);
        var barHeight = (int)(6 * scale);
        var gap = (int)(4 * scale);
        var rowWidth = _voiceCap * barWidth + (_voiceCap - 1) * gap;
        var x = originX + (int)((DungeonTuning.CameraViewWidth - DungeonTuning.MixIconRightOffset) * scale) - rowWidth;
        var gaugeTop = originY + (int)((DungeonTuning.CameraViewHeight - DungeonTuning.VoicesGaugeBottomOffset) * scale)
            - (int)(DungeonTuning.MixIconSize * scale);
        var y = gaugeTop - gap - barHeight;
        var active = _sfx.ActiveVoiceCount;
        var fill = IconColor(IconLook.FromRgb(DungeonTuning.VoicesSlotFillRgb));
        var empty = IconColor(IconLook.FromRgb(DungeonTuning.VoicesSlotEmptyRgb));
        for (var i = 0; i < _voiceCap; i++)
            DrawRect(new Rectangle(x + i * (barWidth + gap), y, barWidth, barHeight),
                i < active ? fill : empty);
    }

    private void DrawUpgradeMenu(int originX, int originY, float scale)
    {
        // A dim panel, so the field reads as paused behind the choices.
        DrawRect(new Rectangle(originX, originY, (int)(DungeonTuning.CameraViewWidth * scale), (int)(DungeonTuning.CameraViewHeight * scale)),
            new Color(8, 6, 12) * 0.7f);

        var choices = _dungeon.PendingChoices;
        var boxW = (int)(150 * scale);
        var boxH = (int)(120 * scale);
        var gap = (int)(20 * scale);
        var startX = originX + ((int)(DungeonTuning.CameraViewWidth * scale) - choices.Count * boxW - (choices.Count - 1) * gap) / 2;

        _menuCards.Clear();
        for (var slot = 0; slot < choices.Count; slot++)
        {
            var choice = choices[slot];
            var boxX = startX + slot * (boxW + gap);
            var boxY = originY + (int)(120 * scale);
            var card = new Rectangle(boxX, boxY, boxW, boxH);
            _menuCards.Add(card);
            DrawRect(card, new Color(30, 25, 38));
            DrawRect(new Rectangle(boxX, boxY, boxW, (int)(2 * scale)), Color.Gold);

            // The selected card reads a gold edge.
            if (slot == _menuSelection)
            {
                DrawRect(new Rectangle(boxX, boxY + boxH - (int)(2 * scale), boxW, (int)(2 * scale)), Color.Gold);
                DrawRect(new Rectangle(boxX, boxY, (int)(2 * scale), boxH), Color.Gold);
                DrawRect(new Rectangle(boxX + boxW - (int)(2 * scale), boxY, (int)(2 * scale), boxH), Color.Gold);
            }

            var maxed = choice.Level >= choice.MaxLevel;
            var bought = choice.BoughtThisVisit;
            var affordable = !maxed && !bought && _dungeon.Coins >= DungeonTuning.UpgradeCoinCost(choice.Level);
            var ink = maxed || bought ? Color.DimGray : affordable ? Color.White : Color.Gray;
            var centerX = boxX + boxW / 2;

            // The name, centered and sized to the box (the old scale 2 overflowed it).
            DrawCenteredText(centerX, boxY + (int)(10 * scale), 1, choice.Name, ink);

            // The level pips, centered as a row.
            var pipRow = choice.MaxLevel * (int)(14 * scale) - (int)(4 * scale);
            var pipX = boxX + (boxW - pipRow) / 2;
            for (var i = 0; i < choice.MaxLevel; i++)
                DrawRect(new Rectangle(pipX + i * (int)(14 * scale), boxY + (int)(36 * scale),
                    (int)(10 * scale), (int)(10 * scale)), i < choice.Level ? Color.Gold : Color.DimGray);

            // The pitch, centered and word-wrapped into the box's width.
            DrawCenteredWrapped(centerX, boxY + (int)(58 * scale), 1, choice.Description,
                boxW - (int)(20 * scale), ink);

            // The coin cost of the next level, bottom left (MAX when sold out, BOUGHT when
            // the card already sold this visit); the slot number that buys it (keyboard
            // 1/2/3, pad A) sits bottom right.
            var costY = boxY + boxH - (int)(24 * scale);
            DrawRect(new Rectangle(boxX + (int)(10 * scale), costY + (int)(3 * scale),
                (int)(8 * scale), (int)(8 * scale)), affordable ? Color.Gold : Color.DimGray);
            DrawGlyphText(boxX + (int)(24 * scale), costY, 1,
                maxed ? "MAX" : bought ? "BOUGHT" : DungeonTuning.UpgradeCoinCost(choice.Level).ToString(),
                affordable ? Color.Gold : Color.DimGray);
            DrawDigit(boxX + boxW - (int)(22 * scale), costY, (int)(14 * scale), slot + 1, Color.CornflowerBlue);
        }

        // The continue strip: closing the shop resumes the run (Enter/Start/B, or a click).
        var continueW = (int)(150 * scale);
        var continueH = (int)(18 * scale);
        var continueX = originX + ((int)(DungeonTuning.CameraViewWidth * scale) - continueW) / 2;
        var continueY = originY + (int)(276 * scale);
        _menuContinue = new Rectangle(continueX, continueY, continueW, continueH);
        DrawRect(_menuContinue, new Color(30, 25, 38));
        DrawRect(new Rectangle(continueX, continueY + continueH - (int)(2 * scale), continueW, (int)(2 * scale)),
            _menuContinue.Contains(Mouse.GetState().X, Mouse.GetState().Y) ? Color.Gold : Color.CornflowerBlue);
        DrawCenteredText(originX + (int)(DungeonTuning.CameraViewWidth * scale) / 2, continueY + (int)(2 * scale), 1,
            "CONTINUE", Color.CornflowerBlue);
    }

    private void DrawRunOver(int originX, int originY, float scale)
    {
        DrawRect(new Rectangle(originX, originY, (int)(DungeonTuning.CameraViewWidth * scale), (int)(DungeonTuning.CameraViewHeight * scale)),
            new Color(8, 6, 12) * 0.8f);

        // Every line centers on the view's middle; the offsets below only space the rows.
        var centerX = originX + (int)(DungeonTuning.CameraViewWidth * scale) / 2;

        DrawCenteredText(centerX, originY + (int)(100 * scale), 3, "RUN OVER", Color.IndianRed);

        // The score is the headline (#354): the run's last impression carries a hierarchy —
        // the score in the mix state's warm tint at 3x, the remaining stats at 2x beneath
        // it (the Peak-End Rule: the run ends on its last impression).
        var headline = IconColor(IconLook.FromRgb(DungeonTuning.MixIconCombatRgb));
        DrawCenteredStat(centerX, originY + (int)(150 * scale), 3, "SCORE", _dungeon.Score, headline);
        DrawCenteredStat(centerX, originY + (int)(205 * scale), 2, "KILLS", _dungeon.Kills);
        DrawCenteredStat(centerX, originY + (int)(235 * scale), 2, "TIME", (int)_dungeon.RunTimeSeconds);
        DrawCenteredStat(centerX, originY + (int)(265 * scale), 2, "WAVES", _dungeon.WaveNumber);
        DrawCenteredText(centerX, originY + (int)(300 * scale), 2, "PRESS ENTER OR START", Color.CornflowerBlue);
    }

    /// <summary>Draws the text through the HUD font's BMFont atlas; returns the next x.</summary>
    private int DrawGlyphText(int x, int y, int scale, string text, Color color)
    {
        var layout = BmFontText.Layout(_hudFont, text);
        var scaleToHud = scale * HudTextScale;
        foreach (var p in layout.Glyphs)
        {
            var dest = new Rectangle(
                x + (int)(p.X * scaleToHud), y + (int)(p.Y * scaleToHud),
                (int)(p.Glyph.Width * scaleToHud), (int)(p.Glyph.Height * scaleToHud));
            if (dest.Width > 0 && dest.Height > 0)
                _spriteBatch.Draw(_hudFontAtlas, dest,
                    new Rectangle(p.Glyph.X, p.Glyph.Y, p.Glyph.Width, p.Glyph.Height),
                    color);
        }
        return x + (int)(layout.Width * scaleToHud);
    }

    /// <summary>The laid-out width of the text at the given scale, in screen pixels.</summary>
    private int MeasureGlyphText(string text, int scale) =>
        (int)(BmFontText.Layout(_hudFont, text).Width * scale * HudTextScale);

    /// <summary>Draws the text centered on the given x; the run-over screen's alignment primitive.</summary>
    private void DrawCenteredText(int centerX, int y, int scale, string text, Color color) =>
        DrawGlyphText(centerX - MeasureGlyphText(text, scale) / 2, y, scale, text, color);

    /// <summary>One centered label/value line: the label gray and the value white, or both
    /// in the given color when the line is a headline (the run-over screen's score).</summary>
    private void DrawCenteredStat(int centerX, int y, int scale, string label, int value, Color? color = null)
    {
        var valueText = value.ToString();
        var gap = (int)(6 * scale);
        var totalWidth = MeasureGlyphText(label, scale) + gap + MeasureGlyphText(valueText, scale);
        var x = DrawGlyphText(centerX - totalWidth / 2, y, scale, label, color ?? Color.Gray);
        DrawGlyphText(x + gap, y, scale, valueText, color ?? Color.White);
    }

    /// <summary>Greedy word wrap measured through the HUD font, at the given screen width.</summary>
    private List<string> WrapGlyphText(string text, int maxWidth, int scale)
    {
        var lines = new List<string>();
        var current = "";
        foreach (var word in text.Split(' '))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && MeasureGlyphText(candidate, scale) > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }
        lines.Add(current);
        return lines;
    }

    /// <summary>Draws the text centered and word-wrapped at the given width, each line centered.</summary>
    private void DrawCenteredWrapped(int centerX, int y, int scale, string text, int maxWidth, Color color)
    {
        var lineAdvance = (int)(_hudFont.LineHeight * scale * HudTextScale);
        var lineY = y;
        foreach (var line in WrapGlyphText(text, maxWidth, scale))
        {
            DrawCenteredText(centerX, lineY, scale, line, color);
            lineY += lineAdvance;
        }
    }

    /// <summary>Seven-segment digit readout (the concurrency example's no-asset pattern).</summary>
    private void DrawDigit(int x, int y, int size, int digit, Color color)
    {
        var seg = Math.Max(2, size / 7);
        var on = digit switch
        {
            0 => new[] { true, true, true, false, true, true, true },
            1 => new[] { false, false, true, false, false, true, false },
            2 => new[] { true, false, true, true, true, false, true },
            3 => new[] { true, false, true, true, false, true, true },
            4 => new[] { false, true, true, true, false, true, false },
            5 => new[] { true, true, false, true, false, true, true },
            6 => new[] { true, true, false, true, true, true, true },
            7 => new[] { true, false, true, false, false, true, false },
            8 => new[] { true, true, true, true, true, true, true },
            9 => new[] { true, true, true, true, false, true, true },
            _ => new[] { false, false, false, false, false, false, false },
        };
        if (on[0]) DrawRect(new Rectangle(x + seg, y, size - 2 * seg, seg), color);
        if (on[1]) DrawRect(new Rectangle(x, y + seg, seg, size / 2 - seg), color);
        if (on[2]) DrawRect(new Rectangle(x + size - seg, y + seg, seg, size / 2 - seg), color);
        if (on[3]) DrawRect(new Rectangle(x + seg, y + size / 2, size - 2 * seg, seg), color);
        if (on[4]) DrawRect(new Rectangle(x, y + size / 2 + seg, seg, size / 2 - seg), color);
        if (on[5]) DrawRect(new Rectangle(x + size - seg, y + size / 2, seg, size / 2 - seg), color);
        if (on[6]) DrawRect(new Rectangle(x + seg, y + size - seg, size - 2 * seg, seg), color);
    }

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch!.Draw(_pixel, rect, color);


    /// <summary>The icon look as a draw color — the icon square, its label, and the readback line share it.</summary>
    private static Color IconColor(IconLook look) => new(look.R, look.G, look.B);

    /// <summary>
    /// The mix-state icon (#351): a compact square in the model's eased tint, in the
    /// screen's bottom-right corner — the empty area under the field, the state-colored
    /// signal the screen-edge band used to carry. The state's name rides beside the
    /// square in the icon's own color: the color+word pairing teaches what each color
    /// means every second it is on screen, and mid-fade the word names the target — the
    /// direction the color is easing toward.
    /// </summary>
    private void DrawMixStateIcon(int originX, int originY, float scale, IconLook look, string? labelStateName)
    {
        var size = Math.Max(1, (int)(DungeonTuning.MixIconSize * scale));
        var x = originX + (int)((DungeonTuning.CameraViewWidth - DungeonTuning.MixIconRightOffset) * scale) - size;
        var y = originY + (int)((DungeonTuning.CameraViewHeight - DungeonTuning.MixIconBottomOffset) * scale) - size;
        DrawRect(new Rectangle(x, y, size, size), IconColor(look));

        var label = labelStateName?.ToUpperInvariant();
        if (string.IsNullOrEmpty(label))
            return;
        var labelScale = DungeonTuning.MixIconLabelScale;
        var labelWidth = MeasureGlyphText(label, labelScale);
        var labelHeight = (int)(_hudFont.LineHeight * labelScale * HudTextScale);
        var labelX = x - (int)(DungeonTuning.MixIconLabelOffset * scale) - labelWidth;
        var labelY = y + (size - labelHeight) / 2;
        DrawGlyphText(labelX, labelY, labelScale, label, IconColor(look));
    }

    /// <summary>3x5 pixel glyphs (bit 2 = left column), the letters the HUD labels need.</summary>
    private static readonly IReadOnlyDictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>
    {
        ['A'] = new byte[] { 0b111, 0b101, 0b111, 0b101, 0b101 },
        ['B'] = new byte[] { 0b110, 0b101, 0b110, 0b101, 0b110 },
        ['C'] = new byte[] { 0b111, 0b100, 0b100, 0b100, 0b111 },
        ['D'] = new byte[] { 0b110, 0b101, 0b101, 0b101, 0b110 },
        ['E'] = new byte[] { 0b111, 0b100, 0b111, 0b100, 0b111 },
        ['F'] = new byte[] { 0b111, 0b100, 0b111, 0b100, 0b100 },
        ['G'] = new byte[] { 0b111, 0b100, 0b101, 0b101, 0b111 },
        ['H'] = new byte[] { 0b101, 0b101, 0b111, 0b101, 0b101 },
        ['I'] = new byte[] { 0b111, 0b010, 0b010, 0b010, 0b111 },
        ['K'] = new byte[] { 0b101, 0b110, 0b100, 0b110, 0b101 },
        ['L'] = new byte[] { 0b100, 0b100, 0b100, 0b100, 0b111 },
        ['M'] = new byte[] { 0b101, 0b111, 0b111, 0b101, 0b101 },
        ['N'] = new byte[] { 0b110, 0b101, 0b101, 0b101, 0b101 },
        ['O'] = new byte[] { 0b111, 0b101, 0b101, 0b101, 0b111 },
        ['P'] = new byte[] { 0b110, 0b101, 0b110, 0b100, 0b100 },
        ['R'] = new byte[] { 0b111, 0b101, 0b110, 0b101, 0b101 },
        ['S'] = new byte[] { 0b111, 0b100, 0b111, 0b001, 0b111 },
        ['T'] = new byte[] { 0b111, 0b010, 0b010, 0b010, 0b010 },
        ['U'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b111 },
        ['V'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b010 },
        ['W'] = new byte[] { 0b101, 0b101, 0b111, 0b111, 0b101 },
        ['X'] = new byte[] { 0b101, 0b101, 0b010, 0b101, 0b101 },
    };
}
