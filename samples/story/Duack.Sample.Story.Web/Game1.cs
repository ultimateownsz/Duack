using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Duack;
using Duack.KNI;
using Duack.Sample.Core;
using Duack.Sample.Story.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Duack.Sample.Story.Web;

/// <summary>
/// KNI/BlazorGL web counterpart of the desktop sample: same scripted storyline, same rendering,
/// same duck meter — but music rides the platform <c>MediaPlayer</c> (HTML &lt;audio&gt;) and SFX
/// ride <see cref="WebAudioSfxBackend"/> (WebAudio <c>AudioBufferSourceNode</c>) so one-shot cues
/// can overlap the music track while <see cref="DuckMixer"/> dips the music volume.
/// </summary>
public class Game1 : Game, IDisposable
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D _pixel = null!;
    private BmFont _hudFont = null!;
    private Texture2D _hudFontAtlas = null!;
    private List<RawAssetAdapters.AchxFrame>? _heroFrames;
    private Texture2D? _heroTexture;
    private float _heroSeconds;

    private AudioLibrary _library = null!;
    private MusicPlaylistController _controller = null!;
    private MusicManager _manager = null!;
    private SfxManager? _sfx = null!;
    private MixStateController _states = null!;
    private readonly StoryController _story = new();
    private MarbleBag<string> _hitBag = null!;

    private float _flash;
    private float _hitFlash;
    private int _hitSide = -1;
    private float _duckPeakHold = 1f;

    private bool _musicStarted;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();

        // Web cannot enumerate directories; rebuild the library from the checked-in manifest.
        AudioLibraryManifest manifest;
        try
        {
            // Try multiple paths since KNI TitleContainer resolution varies by platform.
            Stream? stream = null;
            string[] paths = { "Audio/audio-manifest.json", "Content/Audio/audio-manifest.json" };
            foreach (var p in paths)
            {
                try
                {
                    stream = TitleContainer.OpenStream(p);
                    break;
                }
                catch { }
            }
            if (stream == null)
                throw new FileNotFoundException("audio-manifest.json not found");

            using (stream)
            using (var reader = new StreamReader(stream))
            {
                manifest = AudioLibraryManifestJson.Deserialize(reader.ReadToEnd());
            }
            Console.WriteLine($"[Duack] Loaded manifest: {manifest.Sfx.Count} sfx, {manifest.Tracks.Count} tracks");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Duack] Failed to load manifest: {ex.Message}");
            manifest = new AudioLibraryManifest { Sfx = new List<string>(), Tracks = new List<string>() };
        }
        _library = AudioLibrary.FromManifest(manifest);

        var hitCues = _library.Sfx.Where(n => n.StartsWith("hit", StringComparison.Ordinal)).ToList();
        _hitBag = new MarbleBag<string>(hitCues.Count > 0 ? hitCues : new[] { StoryController.HitCue }, avoidImmediateRepeat: true);

        var playlists = SampleAudio.BuildPlaylists(_library);
        var config = SampleAudio.BuildConfig();

        // KNI adapter: platform MediaPlayer (HTML <audio>) for music.
        var backend = new MediaPlayerMusicBackend(
            new KniMediaPlayerHost(), contentRoot: "Content/Audio/Tracks", extension: ".ogg");
        _controller = new MusicPlaylistController(playlists);
        _manager = new MusicManager(backend, _controller, config.Music, masterVolume: config.Buses[BusNames.Master].Volume);

        // WebAudio SFX backend: one-shots overlap the music track while DuckMixer dips music.
        // Cue URLs are relative to the app root; WAV files live in wwwroot/Content/Audio/SFX/.
        var sfxUrls = _library.Sfx.Select(cue => new KeyValuePair<string, string>(
            cue, $"Content/Audio/SFX/{cue}.wav"));
        var sfxBackend = new WebAudioSfxBackend(new WebAudioNative(), sfxUrls);
        // Voice limits on the web head too (#38): same cap as the desktop stress
        // example, so a heavy page burst cannot saturate WebAudio. DefaultVoiceSeconds is the
        // authored lifetime; aged by SfxManager.Update every frame below.
        _sfx = new SfxManager(_library, sfxBackend, _manager, "sfx",
            masterVolume: config.Buses[BusNames.Master].Volume,
            sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
            sfxConfig: config.Sfx,
            voiceLimits: new VoiceLimitConfig
            {
                GlobalMaxVoices = 8,
                DefaultVoiceSeconds = 1.0f,
                DefaultStealingPolicy = VoiceStealingPolicy.Oldest,
            });

        // First-track latency (maintainer ruling, Nov 25 round 5): the platform <audio>
        // fetches its OGG on first play - warm the browser HTTP cache for every track URL
        // right after the start gesture (this runs post-gesture), so the first track starts
        // from cache. The platform MediaPlayer API offers no preload seam (KniMediaPlayerHost
        // reaches only Play/Stop), so the cache warm is the honest mechanism; the element's
        // one-time OGG decode on play remains, and the SFX buffers are already fully decoded
        // by the backend's constructor call above.
        sfxBackend.WarmHttpCache(_library.Tracks
            .Select(track => $"Content/Audio/Tracks/{track}.ogg")
            .ToArray());

        _manager.TrackCompleted += finished =>
            System.Diagnostics.Debug.WriteLine($"[Sample] track finished: {finished.Name} ({finished.Context})");

        // The mix-state scenario rides the story, same as the desktop head: the field holds
        // "calm", the battle entry eases into "combat" while the battle-track crossfade
        // plays (#127).
        _states = new MixStateController(config, _manager, _sfx!);
        _states.ApplyCalm();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        // HUD text: the committed BMFont atlas (no content pipeline, no SpriteFont), loaded
        // through the shared raw-asset contract — the only FromStream lives in the adapter.
        (_hudFont, _hudFontAtlas) = RawAssetAdapters.Font(GraphicsDevice, "hud");

        var hero = RawAssetAdapters.HeroSprite(GraphicsDevice);
        _heroFrames = hero?.Frames;
        _heroTexture = hero?.Texture;

        RawAssetAdapters.LogContractReports();
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _manager.Update(dt);
        _states.Update(dt);
        _heroSeconds += dt;
        // Voice lifetimes must age on the same unscaled dt: the authored limits never expire
        // otherwise, and one sustained burst would saturate the cap forever (#38).
        _sfx?.Update(dt);

        if (_flash > 0f) _flash = Math.Max(0f, _flash - dt);
        if (_hitFlash > 0f) _hitFlash = Math.Max(0f, _hitFlash - dt);

        // Start music on first update — the user already gestured (boot-screen click), so
        // browser autoplay policy is satisfied.
        if (!_musicStarted)
        {
            _musicStarted = true;
            _manager.Play(StoryController.OverworldPlaylist);
        }

        // The demo is a non-interactive showcase (maintainer ruling, Nov 25 round 3): the
        // storyline advances on its own timers, no key drives anything.
        ApplyFrame(_story.Update(dt));

        base.Update(gameTime);
    }

    private void ApplyFrame(StoryFrame frame)
    {
        // One readback line per scene switch, same as the desktop head: it keeps the mixed
        // bus readback visible in a non-interactive demo (unified mixer path, #36, Nov 2026).
        if (frame.SceneChanged)
        {
            _states.OnScene(_story.Scene);
            System.Diagnostics.Debug.WriteLine($"[Sample] scene: {_story.Scene} {_states.Describe()}");
        }

        if (frame.Music is not null || frame.SceneChanged)
            _manager.ReleaseDucks();

        if (frame.SceneChanged)
            _sfx?.Stop();

        if (frame.Sfx == StoryController.BattleStartCue)
        {
            if (_manager.CurrentTrack?.Name != StoryController.BattlePlaylist)
                _manager.Play(StoryController.BattlePlaylist, fadeInSeconds: StoryController.BattleIntroSeconds);
        }

        if (frame.Music is not null && _manager.CurrentTrack?.Name != frame.Music)
        {
            _manager.Stop();
            _manager.Play(frame.Music, fadeInSeconds: 0.8f);
        }

        if (frame.Sfx is not null)
        {
            // Never let a previous one-shot (e.g. a long dialog cue) bleed into the next cue.
            _sfx?.Stop();

            // Every story cue ducks: no beat shares its frame with a music switch anymore
            // (the fainting blow lands on the battle screen; the walk switch frame carries no
            // sfx), so there is no "cue accompanying a switch" to exempt from ducking.
            // Hit cues draw from the MarbleBag so a battle never plays the same hit twice in a row
            // (matches the desktop sample).
            var cueName = frame.Sfx;
            if (frame.Sfx == StoryController.HitCue && _hitBag is not null)
                cueName = _hitBag.Draw();

            if (_sfx!.Play(cueName, frame.Pitch, duck: true, bus: frame.Bus) &&
                (frame.Sfx == StoryController.HitCue || frame.Sfx == StoryController.BattleStartCue))
            {
                _flash = 0.12f;
                if (frame.Sfx == StoryController.HitCue)
                {
                    _hitSide = (_story.BattleRound % 2 == 1) ? 1 : 0;
                    _hitFlash = 0.25f;
                }
            }
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        var inBattle = _story.Scene is StoryScene.Battle or StoryScene.BattleIntro;
        GraphicsDevice.Clear(inBattle ? Color.DarkRed : Color.DarkGreen);

        _spriteBatch!.Begin(samplerState: SamplerState.PointClamp);

        DrawDuckBar(GraphicsDevice.Viewport);
        DrawCaption(GraphicsDevice.Viewport);

        switch (_story.Scene)
        {
            case StoryScene.Walk:
            case StoryScene.Notice:
                DrawOverworld(GraphicsDevice.Viewport);
                break;
            case StoryScene.Dialog:
                DrawOverworld(GraphicsDevice.Viewport);
                DrawDialog(GraphicsDevice.Viewport);
                break;
            case StoryScene.BattleIntro:
            case StoryScene.Battle:
                DrawBattle(GraphicsDevice.Viewport);
                break;
        }

        if (_flash > 0f)
            _spriteBatch.Draw(_pixel, GraphicsDevice.Viewport.Bounds, Color.White * (_flash / 0.12f));

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    // --- Rendering helpers (same as desktop) ---

    private void DrawDuckBar(Viewport viewport)
    {
        if (_duckPeakHold < _manager.DuckRatio)
            _duckPeakHold = _manager.DuckRatio;
        else
            _duckPeakHold = Math.Max(_manager.DuckRatio, _duckPeakHold - 0.005f);

        var x = 8;
        var w = viewport.Width - 16;

        var title = new Rectangle(x, 8, w, 10);
        DrawRect(title, Color.Black * 0.7f);
        DrawRect(new Rectangle(title.X + 4, title.Y + 3, 30, 4), Color.White * 0.85f);
        var readout = new Rectangle(title.Right - 50, title.Y + 3, (int)(46 * (1f - _manager.DuckRatio)), 4);
        if (readout.Width > 0)
            DrawRect(readout, _manager.DuckRatio < 0.99f ? Color.OrangeRed : Color.LightGreen);

        var musicLabel = new Rectangle(x, 20, 46, 12);
        DrawRect(musicLabel, Color.Black * 0.5f);
        DrawRect(new Rectangle(musicLabel.X + 4, musicLabel.Y + 3, 8, 6), Color.CornflowerBlue);

        var musicBar = new Rectangle(x + 48, 20, w - 48, 12);
        DrawRect(musicBar, Color.Black * 0.6f);
        var ratio = _manager.DuckRatio;
        var musicFill = new Rectangle(musicBar.X, musicBar.Y, (int)(musicBar.Width * ratio), musicBar.Height);
        var musicColor = ratio > 0.99f ? Color.LightGreen : ratio > 0.6f ? Color.Orange : Color.OrangeRed;
        DrawRect(musicFill, musicColor);

        for (var i = 0; i <= 4; i++)
        {
            var tx = musicBar.X + (int)(musicBar.Width * (i / 4f));
            DrawRect(new Rectangle(tx, musicBar.Bottom - 3, 1, 3), Color.White * 0.35f);
        }

        var peakX = musicBar.X + (int)(musicBar.Width * _duckPeakHold);
        DrawRect(new Rectangle(peakX, musicBar.Y, 2, musicBar.Height), Color.White * 0.9f);

        var sfxLabel = new Rectangle(x, 34, 46, 12);
        DrawRect(sfxLabel, Color.Black * 0.5f);
        DrawRect(new Rectangle(sfxLabel.X + 4, sfxLabel.Y + 3, 8, 6), Color.Orange);

        var sfxBar = new Rectangle(x + 48, 34, w - 48, 12);
        DrawRect(sfxBar, Color.Black * 0.6f);

        if (ratio < 0.99f)
            DrawRect(new Rectangle(sfxBar.X, sfxBar.Y, sfxBar.Width, sfxBar.Height), Color.Orange * 0.85f);
        else
            DrawRect(new Rectangle(sfxBar.X, sfxBar.Y + sfxBar.Height / 2, sfxBar.Width, 2), Color.White * 0.15f);

        DrawRect(new Rectangle(x + 44, 32, 2, 4), Color.White * 0.4f);
    }

    private void DrawOverworld(Viewport viewport)
    {
        var pathY = viewport.Height / 2;
        var startX = 60;
        var npcX = viewport.Width - 140;
        DrawRect(new Rectangle(startX, pathY + 60, npcX - startX, 6), Color.White * 0.25f);
        var progress = MathHelper.Clamp(_story.WalkProgress / StoryController.NoticeThreshold, 0f, 1f);
        var playerX = (int)MathHelper.Lerp(startX, npcX - 40, progress);
        DrawHero(new Rectangle(playerX, pathY, 32, 60));
        DrawRect(new Rectangle(npcX, pathY, 32, 60), Color.Gold);
        if (_story.Scene == StoryScene.Notice)
        {
            DrawRect(new Rectangle(npcX + 12, pathY - 26, 8, 18), Color.Yellow);
            DrawRect(new Rectangle(npcX + 12, pathY - 5, 8, 6), Color.Yellow);
        }
    }

    private void DrawDialog(Viewport viewport)
    {
        var box = new Rectangle(40, viewport.Height - 110, viewport.Width - 80, 90);
        DrawRect(box, Color.Black * 0.8f);
        DrawRect(new Rectangle(box.X, box.Y, box.Width, 3), Color.White * 0.6f);
        DrawRect(new Rectangle(box.X + 12, box.Y + 12, 40, 40), Color.Gold);
        DrawRect(new Rectangle(box.X + 16, box.Y + 16, 32, 32), Color.DarkGoldenrod);
        var line = SampleHud.DialogLines[Math.Min(_story.DialogLine, SampleHud.DialogLines.Length - 1)];
        var textX = box.X + 110;
        var textY = box.Y + 16;
        var layout = BmFontText.Layout(_hudFont, line, box.Right - textX - 16);
        DrawText(layout, new Vector2(textX, textY), Color.White);
        if ((Environment.TickCount64 / 400) % 2 == 0)
            DrawRect(new Rectangle(textX + layout.Width + 4, textY + 2, 6, 6), Color.White);
        for (var i = 0; i < StoryController.DialogLineCount; i++)
        {
            var pip = new Rectangle(box.X + 16 + i * 26, box.Bottom - 16, 18, 8);
            DrawRect(pip, i <= _story.DialogLine ? Color.White : Color.White * 0.25f);
        }
    }

    /// <summary>Names the scene top-right, so every screen shows real HUD text.</summary>
    private void DrawCaption(Viewport viewport)
    {
        var layout = BmFontText.Layout(_hudFont, SampleHud.Caption(_story.Scene));
        var position = new Vector2(viewport.Width - layout.Width - 10, 10);
        DrawText(layout, position, Color.White * 0.9f);
    }

    /// <summary>Draws laid-out HUD text as atlas quads; glyphs the font lacks were already skipped at layout time.</summary>
    private void DrawText(BmFontTextLayout layout, Vector2 position, Color color)
    {
        foreach (var placement in layout.Glyphs)
        {
            if (placement.Glyph.Width < 1 || placement.Glyph.Height < 1)
                continue;
            var destination = new Rectangle(
                (int)position.X + placement.X, (int)position.Y + placement.Y,
                placement.Glyph.Width, placement.Glyph.Height);
            var source = new Rectangle(
                placement.Glyph.X, placement.Glyph.Y, placement.Glyph.Width, placement.Glyph.Height);
            _spriteBatch!.Draw(_hudFontAtlas, destination, source, color);
        }
    }

    private void DrawBattle(Viewport viewport)
    {
        var centerX = viewport.Width / 2;
        var y = viewport.Height / 2 + 40;

        var playerFlash = (_hitSide == 0 && _hitFlash > 0f) ? (_hitFlash / 0.25f) : 0f;
        var foeFlash = (_hitSide == 1 && _hitFlash > 0f) ? (_hitFlash / 0.25f) : 0f;

        var playerRect = new Rectangle(centerX - 220, y, 120, 120);
        var foeRect = new Rectangle(centerX + 100, y, 120, 120);
        if (playerFlash > 0f)
        {
            playerRect.Inflate((int)(6 * playerFlash), (int)(6 * playerFlash));
            DrawRect(playerRect, Color.White * (0.6f * playerFlash));
        }
        if (foeFlash > 0f)
        {
            foeRect.Inflate((int)(6 * foeFlash), (int)(6 * foeFlash));
            DrawRect(foeRect, Color.White * (0.6f * foeFlash));
        }

        DrawHero(new Rectangle(centerX - 220, y, 120, 120));
        DrawRect(new Rectangle(centerX + 100, y, 120, 120), Color.Red);

        DrawHpBar(new Rectangle(centerX - 220, y - 14, 120, 8), _story.PlayerHp, Color.CornflowerBlue);
        DrawHpBar(new Rectangle(centerX + 100, y - 14, 120, 8), _story.FoeHp, Color.Red);

        const int pipSize = 12;
        const int pipGap = 6;
        const int pipsPerRow = 5;
        var rowWidth = pipsPerRow * pipSize + (pipsPerRow - 1) * pipGap;
        var startX = centerX - rowWidth / 2;
        for (var i = 0; i < _story.BattleRound && i < 10; i++)
        {
            var col = i % pipsPerRow;
            var row = i / pipsPerRow;
            var px = startX + col * (pipSize + pipGap);
            var py = 52 + row * (pipSize + pipGap);
            DrawRect(new Rectangle(px, py, pipSize, pipSize), Color.White * 0.7f);
        }

        if (_hitFlash > 0f)
        {
            var attackerX = (_hitSide == 0) ? (centerX + 100 + 60) : (centerX - 220 + 60);
            var markerColor = (_hitSide == 0) ? Color.CornflowerBlue : Color.Red;
            DrawRect(new Rectangle(attackerX - 4, y - 30, 8, 180), markerColor * (_hitFlash / 0.25f));
        }
    }

    private void DrawHpBar(Rectangle rect, float fill, Color color)
    {
        DrawRect(rect, Color.Black * 0.6f);
        DrawRect(new Rectangle(rect.X, rect.Y, (int)(rect.Width * MathHelper.Clamp(fill, 0f, 1f)), rect.Height), color);
    }

    /// <summary>Draws the player as the loaded hero animation's current frame (the
    /// spike's visible loading proof), falling back to the rectangle when it did not
    /// load. The frame advances on the .achx's authored lengths.</summary>
    private void DrawHero(Rectangle bounds)
    {
        if (_heroFrames is null || _heroFrames.Count == 0 || _heroTexture is null)
        {
            DrawRect(bounds, Color.CornflowerBlue);
            return;
        }

        var remaining = _heroSeconds % _heroFrames.Sum(f => f.FrameLength);
        var frame = _heroFrames[0];
        foreach (var candidate in _heroFrames)
        {
            if (remaining < candidate.FrameLength)
            {
                frame = candidate;
                break;
            }
            remaining -= candidate.FrameLength;
        }

        var source = new Rectangle(frame.Left, frame.Top, frame.Right - frame.Left, frame.Bottom - frame.Top);
        var width = (int)(bounds.Height * (source.Width / (float)source.Height));
        var destination = new Rectangle(bounds.X - (width - bounds.Width) / 2, bounds.Y, width, bounds.Height);
        _spriteBatch!.Draw(_heroTexture, destination, source, Color.White);
    }

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch!.Draw(_pixel, rect, color);

    /// <inheritdoc />
    public new void Dispose()
    {
        base.Dispose();
    }
}
