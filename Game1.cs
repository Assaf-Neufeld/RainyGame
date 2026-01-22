using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RainyGame.Entities;
using RainyGame.Rendering;
using RainyGame.Systems;
using RainyGame.UI;
using Barrier = RainyGame.Entities.Barrier;

namespace RainyGame;

/// <summary>
/// Main game class - MonoGame entry point.
/// </summary>
public class Game1 : Game
{
    // Graphics
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private PrimitiveRenderer _primitiveRenderer = null!;
    private FontSystem _fontSystem = null!;
    
    // Screen dimensions
    private const int ScreenWidth = 1280;
    private const int ScreenHeight = 720;
    
    // Game systems
    private LevelManager _levelManager = null!;
    private RainSpawner _rainSpawner = null!;
    private CollisionSystem _collisionSystem = null!;
    private GameHUD _hud = null!;
    
    // Game entities
    private List<Droplet> _droplets = null!;
    private List<Barrier> _barriers = null!;
    private List<ProtectedObject> _protectedObjects = null!;
    
    // Drawing state
    private Barrier? _currentDrawingBarrier;
    private bool _isDrawing;
    private Vector2 _lastDrawPoint;
    private const float MinPointDistance = 10f; // Minimum distance between polyline points
    
    // Input state
    private MouseState _previousMouseState;
    private KeyboardState _previousKeyboardState;
    
    // Debug
    private bool _debugMode;
    
    // Colors
    private static readonly Color SkyColor = new(40, 60, 90);
    private static readonly Color GroundColor = new(60, 80, 50);
    private static readonly Color DropletColor = new(100, 150, 220);
    private static readonly Color SplashColor = new(150, 180, 230);
    
    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = ScreenWidth;
        _graphics.PreferredBackBufferHeight = ScreenHeight;
        _graphics.ApplyChanges();
        
        Window.Title = "Rainy Game - Protect the Plants!";
        
        // Initialize systems
        _levelManager = new LevelManager(ScreenWidth, ScreenHeight);
        _rainSpawner = new RainSpawner(ScreenWidth);
        _collisionSystem = new CollisionSystem(ScreenWidth, ScreenHeight);
        
        // Initialize entity lists
        _droplets = new List<Droplet>();
        _barriers = new List<Barrier>();
        
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _primitiveRenderer = new PrimitiveRenderer(GraphicsDevice, _spriteBatch);
        
        // Create font system - load system font file
        _fontSystem = new FontSystem();
        
        // Try to load Arial from Windows fonts folder
        var fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
        if (File.Exists(fontPath))
        {
            _fontSystem.AddFont(File.ReadAllBytes(fontPath));
        }
        else
        {
            // Fallback: try segoeui or other common fonts
            var fallbackFonts = new[] { "segoeui.ttf", "tahoma.ttf", "verdana.ttf" };
            foreach (var font in fallbackFonts)
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), font);
                if (File.Exists(path))
                {
                    _fontSystem.AddFont(File.ReadAllBytes(path));
                    break;
                }
            }
        }
        
        _hud = new GameHUD(_primitiveRenderer, _spriteBatch, _fontSystem, ScreenWidth, ScreenHeight);
        
        // Start first level
        StartLevel();
    }

    private void StartLevel()
    {
        _droplets.Clear();
        _barriers.Clear();
        _currentDrawingBarrier = null;
        _isDrawing = false;
        
        _levelManager.Initialize();
        _protectedObjects = _levelManager.CreateProtectedObjects();
        _rainSpawner.SetDifficulty(_levelManager.CurrentLevel);
        
        // Reset protected objects
        foreach (var obj in _protectedObjects)
        {
            obj.Reset();
        }
    }

    protected override void Update(GameTime gameTime)
    {
        var deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var keyboardState = Keyboard.GetState();
        var mouseState = Mouse.GetState();
        
        // Global controls
        if (keyboardState.IsKeyDown(Keys.Escape))
            Exit();
        
        // Debug toggle
        if (IsKeyPressed(keyboardState, Keys.F1))
            _debugMode = !_debugMode;
        
        // Wind toggle
        if (IsKeyPressed(keyboardState, Keys.W))
        {
            _rainSpawner.WindEnabled = !_rainSpawner.WindEnabled;
            if (_rainSpawner.WindEnabled)
            {
                _rainSpawner.RandomizeWind();
                _collisionSystem.Wind = new Vector2(_rainSpawner.WindStrength, 0);
            }
            else
            {
                _collisionSystem.Wind = Vector2.Zero;
            }
        }
        
        // Game state controls
        if (_levelManager.State == GameState.Won || _levelManager.State == GameState.Lost)
        {
            if (IsKeyPressed(keyboardState, Keys.R))
            {
                _levelManager.Restart();
                StartLevel();
            }
            else if (IsKeyPressed(keyboardState, Keys.N) && _levelManager.State == GameState.Won)
            {
                _levelManager.NextLevel();
                StartLevel();
            }
        }
        else if (_levelManager.State == GameState.Playing)
        {
            // Drawing controls
            HandleDrawingInput(mouseState);
            
            // Undo/clear controls
            if (IsKeyPressed(keyboardState, Keys.U) || IsRightMousePressed(mouseState))
            {
                UndoLastBarrier();
            }
            
            if (IsKeyPressed(keyboardState, Keys.C))
            {
                ClearAllBarriers();
            }
            
            // Update game systems
            _rainSpawner.Update(deltaTime, _droplets);
            _collisionSystem.Update(deltaTime, _droplets, _barriers, _protectedObjects);
            _levelManager.Update(deltaTime, _protectedObjects);
        }
        
        _previousMouseState = mouseState;
        _previousKeyboardState = keyboardState;
        
        base.Update(gameTime);
    }

    private void HandleDrawingInput(MouseState mouseState)
    {
        var mousePos = new Vector2(mouseState.X, mouseState.Y);
        
        // Start drawing
        if (mouseState.LeftButton == ButtonState.Pressed && _previousMouseState.LeftButton == ButtonState.Released)
        {
            if (CanStartNewBarrier())
            {
                _isDrawing = true;
                _currentDrawingBarrier = new Barrier(isPreview: true);
                _currentDrawingBarrier.AddPoint(mousePos);
                _lastDrawPoint = mousePos;
            }
        }
        
        // Continue drawing
        if (_isDrawing && mouseState.LeftButton == ButtonState.Pressed && _currentDrawingBarrier != null)
        {
            var distance = Vector2.Distance(mousePos, _lastDrawPoint);
            
            // Add new point if moved enough and within ink limit
            if (distance >= MinPointDistance)
            {
                var usedInk = GetUsedInkLength();
                var potentialNewInk = usedInk + _currentDrawingBarrier.TotalLength + distance;
                
                if (potentialNewInk <= _levelManager.MaxInkLength)
                {
                    _currentDrawingBarrier.AddPoint(mousePos);
                    _lastDrawPoint = mousePos;
                }
            }
        }
        
        // Finish drawing
        if (_isDrawing && mouseState.LeftButton == ButtonState.Released)
        {
            if (_currentDrawingBarrier != null && _currentDrawingBarrier.IsValid)
            {
                // Commit the barrier
                _currentDrawingBarrier.IsPreview = false;
                _currentDrawingBarrier.Color = new Color(139, 90, 43);
                _barriers.Add(_currentDrawingBarrier);
            }
            
            _currentDrawingBarrier = null;
            _isDrawing = false;
        }
    }

    private bool CanStartNewBarrier()
    {
        if (_barriers.Count >= _levelManager.MaxBarriers)
            return false;
        
        var usedInk = GetUsedInkLength();
        return usedInk < _levelManager.MaxInkLength;
    }

    private float GetUsedInkLength()
    {
        return _barriers.Where(b => !b.IsPreview).Sum(b => b.TotalLength);
    }

    private void UndoLastBarrier()
    {
        if (_barriers.Count > 0)
        {
            _barriers.RemoveAt(_barriers.Count - 1);
        }
    }

    private void ClearAllBarriers()
    {
        _barriers.Clear();
    }

    private bool IsKeyPressed(KeyboardState current, Keys key)
    {
        return current.IsKeyDown(key) && _previousKeyboardState.IsKeyUp(key);
    }

    private bool IsRightMousePressed(MouseState current)
    {
        return current.RightButton == ButtonState.Pressed && _previousMouseState.RightButton == ButtonState.Released;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(SkyColor);
        
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        
        // Draw ground
        _primitiveRenderer.DrawRectangle(
            new Rectangle(0, ScreenHeight - 50, ScreenWidth, 50),
            GroundColor
        );
        
        // Draw protected objects
        foreach (var obj in _protectedObjects)
        {
            DrawProtectedObject(obj);
        }
        
        // Draw barriers
        foreach (var barrier in _barriers)
        {
            _primitiveRenderer.DrawPolyline(barrier.Points, barrier.Color, barrier.Thickness);
        }
        
        // Draw current drawing barrier preview
        if (_currentDrawingBarrier != null && _currentDrawingBarrier.Points.Count >= 1)
        {
            _primitiveRenderer.DrawPolyline(
                _currentDrawingBarrier.Points,
                new Color(139, 90, 43, 128),
                _currentDrawingBarrier.Thickness
            );
        }
        
        // Draw droplets
        foreach (var droplet in _droplets)
        {
            DrawDroplet(droplet);
        }
        
        // Draw HUD
        _hud.DrawHUD(
            _levelManager,
            _protectedObjects,
            GetUsedInkLength(),
            _barriers.Count(b => !b.IsPreview),
            _rainSpawner.WindEnabled
        );
        
        // Draw game over/win overlay
        _hud.DrawGameOverlay(_levelManager.State, _levelManager.CurrentLevel);
        
        // Draw debug overlay
        if (_debugMode)
        {
            _hud.DrawDebugOverlay(_droplets, _barriers, _collisionSystem);
        }
        
        _spriteBatch.End();
        
        base.Draw(gameTime);
    }

    private void DrawDroplet(Droplet droplet)
    {
        if (!droplet.IsActive)
            return;
        
        switch (droplet.State)
        {
            case DropletState.Falling:
            case DropletState.Sliding:
                _primitiveRenderer.DrawCircle(droplet.Position, droplet.Radius, DropletColor, 8);
                break;
                
            case DropletState.Splashing:
                // Splash animation - expanding rings
                var progress = 1f - (droplet.SplashTimer / Droplet.SplashDuration);
                var splashRadius = droplet.Radius + progress * 15f;
                var alpha = (byte)(255 * (1f - progress));
                
                _primitiveRenderer.DrawCircleOutline(
                    droplet.Position,
                    splashRadius,
                    new Color(SplashColor.R, SplashColor.G, SplashColor.B, alpha),
                    12,
                    2f
                );
                break;
        }
    }

    private void DrawProtectedObject(ProtectedObject obj)
    {
        var bounds = obj.Bounds;
        
        // Draw pot/base
        var potHeight = 15;
        var potBounds = new Rectangle(
            bounds.X - 5,
            bounds.Y + bounds.Height - potHeight,
            bounds.Width + 10,
            potHeight
        );
        _primitiveRenderer.DrawRectangle(potBounds, new Color(139, 69, 19)); // Brown pot
        
        // Draw plant (main body)
        var plantColor = Color.Lerp(obj.Color, new Color(60, 120, 180), obj.WetnessPercent * 0.5f);
        _primitiveRenderer.DrawRectangle(bounds, plantColor);
        
        // Draw some simple "leaves" on top
        var leafSize = bounds.Width / 3;
        var topCenter = new Vector2(bounds.X + bounds.Width / 2f, bounds.Y);
        
        // Center leaf
        _primitiveRenderer.DrawCircle(
            new Vector2(topCenter.X, topCenter.Y - leafSize / 2),
            leafSize / 2f,
            Color.Lerp(new Color(80, 160, 80), new Color(60, 120, 150), obj.WetnessPercent * 0.4f),
            8
        );
        
        // Side leaves
        _primitiveRenderer.DrawCircle(
            new Vector2(topCenter.X - leafSize * 0.8f, topCenter.Y + leafSize / 3),
            leafSize / 2.5f,
            Color.Lerp(new Color(70, 150, 70), new Color(50, 110, 140), obj.WetnessPercent * 0.4f),
            8
        );
        _primitiveRenderer.DrawCircle(
            new Vector2(topCenter.X + leafSize * 0.8f, topCenter.Y + leafSize / 3),
            leafSize / 2.5f,
            Color.Lerp(new Color(70, 150, 70), new Color(50, 110, 140), obj.WetnessPercent * 0.4f),
            8
        );
    }

    protected override void UnloadContent()
    {
        _primitiveRenderer?.Dispose();
        base.UnloadContent();
    }
}
