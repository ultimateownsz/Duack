using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;
using MonoGame.Extended.Tilemaps.LDtk;
using MonoGame.Extended.Tilemaps.Rendering;

namespace Duack.Spike.Ldtk;

// Experiment 09 (design/experiments/09-ldtk-orthogonal-maps.md): one shared
// game, two heads. Every criterion prints a `[spike] NAME PASS|FAIL` console
// line so a headless read of devtools/terminal is the whole evidence trail.
public class LdtkSpikeGame : Game
{
    private readonly string _mapPath;
    private readonly Func<string, Stream> _resolver;
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Tilemap _tilemap;
    private TilemapSpriteBatchRenderer _renderer;
    private OrthographicCamera _camera;
    private KeyboardState _prevKeys;
    private bool _doorOpen;
    private bool _renderPassPrinted;

    public LdtkSpikeGame(string mapPath, Func<string, Stream> resolver = null)
    {
        _mapPath = mapPath;
        _resolver = resolver;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
        };
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _camera = new OrthographicCamera(GraphicsDevice)
        {
            MinimumZoom = 0.25f,
        };

        try
        {
            LDtkJsonParser parser = _resolver is null
                ? new LDtkJsonParser()
                : new LDtkJsonParser(resourceResolver: path =>
                {
                    Console.WriteLine($"[spike] resolver requested: {path}");
                    return _resolver(path);
                });

            _tilemap = parser.ParseFromFile(_mapPath, GraphicsDevice);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[spike] PARSE FAIL: {ex.GetType().Name}: {ex.Message}");
            return;
        }

        Console.WriteLine(
            $"[spike] PARSE PASS: {_tilemap.Width}x{_tilemap.Height} tiles, " +
            $"tile {_tilemap.TileWidth}x{_tilemap.TileHeight}px");
        Console.WriteLine(
            _tilemap.Orientation == TilemapOrientation.Orthogonal
                ? $"[spike] ORTHO PASS: orientation={_tilemap.Orientation}"
                : $"[spike] ORTHO FAIL: orientation={_tilemap.Orientation}");

        int tileLayers = CountLayers<TilemapTileLayer>();
        int objectLayers = CountLayers<TilemapObjectLayer>();
        Console.WriteLine(
            tileLayers >= 1 && objectLayers >= 1
                ? $"[spike] LAYERS PASS: {tileLayers} tile layers, {objectLayers} object layers"
                : $"[spike] LAYERS FAIL: {tileLayers} tile layers, {objectLayers} object layers");

        CheckTriggerProperty();

        _renderer = new TilemapSpriteBatchRenderer
        {
            // Runtime parser loads non-premultiplied PNGs; this is the documented default.
            BlendState = BlendState.NonPremultiplied,
        };
        _renderer.LoadTilemap(_tilemap);
    }

    private int CountLayers<T>() where T : TilemapLayer
    {
        int count = 0;
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is T)
            {
                count++;
            }
        }
        return count;
    }

    // Criterion: one custom property survives the parse into game logic - the
    // trigger object must carry a visible key/value pair read through the API.
    private void CheckTriggerProperty()
    {
        foreach (TilemapLayer layer in _tilemap.Layers)
        {
            if (layer is not TilemapObjectLayer objectLayer)
            {
                continue;
            }
            foreach (TilemapObject obj in objectLayer.Objects)
            {
                bool isTrigger = obj.Name.Contains("Trigger", StringComparison.OrdinalIgnoreCase)
                    || obj.Class.Contains("Trigger", StringComparison.OrdinalIgnoreCase);
                if (!isTrigger)
                {
                    continue;
                }

                int printed = 0;
                foreach (KeyValuePair<string, TilemapPropertyValue> pair in obj.Properties)
                {
                    Console.WriteLine(
                        $"[spike] PROP PASS: trigger '{obj.Name}' field '{pair.Key}' = '{pair.Value.AsString()}'");
                    printed++;
                }
                if (printed > 0)
                {
                    return;
                }
                Console.WriteLine(
                    "[spike] PROP FAIL: trigger object found but carries no custom fields");
                return;
            }
        }
        Console.WriteLine("[spike] PROP FAIL: no object named/classed 'Trigger' found");
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keys = Keyboard.GetState();
        if (keys.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        // Criterion: the door opens on the trigger - Space plays the player
        // stepping on it; the Doors tile layer toggles visibility.
        if (_tilemap is not null
            && keys.IsKeyDown(Keys.Space) && !_prevKeys.IsKeyDown(Keys.Space)
            && _tilemap.Layers.TryGetValue("Doors", out TilemapLayer doorLayer))
        {
            _doorOpen = !_doorOpen;
            doorLayer.IsVisible = !_doorOpen;
            Console.WriteLine($"[spike] DOOR PASS: doors {(_doorOpen ? "open" : "closed")}");
        }

        float move = 4f;
        if (keys.IsKeyDown(Keys.Left) || keys.IsKeyDown(Keys.A))
        {
            _camera.Move(new Vector2(-move, 0));
        }
        if (keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D))
        {
            _camera.Move(new Vector2(move, 0));
        }
        if (keys.IsKeyDown(Keys.Up) || keys.IsKeyDown(Keys.W))
        {
            _camera.Move(new Vector2(0, -move));
        }
        if (keys.IsKeyDown(Keys.Down) || keys.IsKeyDown(Keys.S))
        {
            _camera.Move(new Vector2(0, move));
        }

        _prevKeys = keys;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(_tilemap?.BackgroundColor ?? Color.Black);

        if (_renderer is not null)
        {
            _renderer.Update(gameTime);
            _renderer.Draw(_spriteBatch, _camera);

            if (!_renderPassPrinted)
            {
                _renderPassPrinted = true;
                Console.WriteLine("[spike] RENDER PASS: TilemapSpriteBatchRenderer drew the map");
            }
        }

        base.Draw(gameTime);
    }
}
