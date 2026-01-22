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
        var centerX = bounds.X + bounds.Width / 2f;
        var baseY = bounds.Y + bounds.Height;
        var wetness = obj.WetnessPercent;
        
        // Droop factor when wet (leaves sag)
        var droopAmount = wetness * 8f;
        
        // === DRAW POT ===
        var potHeight = 22;
        var potTopWidth = bounds.Width + 16;
        var potBottomWidth = bounds.Width - 4;
        var potTop = baseY - potHeight;
        
        // Pot rim
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX - potTopWidth / 2 - 3), (int)potTop - 6, (int)potTopWidth + 6, 8),
            new Color(160, 82, 45)); // Sienna
        
        // Pot body (trapezoid approximated with rectangles)
        for (int i = 0; i < potHeight; i++)
        {
            var t = i / (float)potHeight;
            var width = MathHelper.Lerp(potTopWidth, potBottomWidth, t);
            var shade = MathHelper.Lerp(0.9f, 0.6f, t);
            var potColor = new Color((int)(139 * shade), (int)(69 * shade), (int)(19 * shade));
            _primitiveRenderer.DrawRectangle(
                new Vector2(centerX - width / 2, potTop + i), (int)width, 1, potColor);
        }
        
        // Soil
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX - potTopWidth / 2 + 3), (int)potTop - 3, (int)potTopWidth - 6, 6),
            new Color(60, 40, 30));
        
        // === DRAW PLANT BASED ON TYPE ===
        var stemBaseY = potTop - 3;
        var plantHeight = bounds.Height - potHeight;
        
        if (obj.Name == "Flower" || obj.Name == "Plant")
        {
            DrawFlowerPlant(centerX, stemBaseY, plantHeight, wetness, droopAmount);
        }
        else if (obj.Name == "Cactus")
        {
            DrawCactus(centerX, stemBaseY, plantHeight, wetness);
        }
        else if (obj.Name == "Fern")
        {
            DrawFern(centerX, stemBaseY, plantHeight, wetness, droopAmount);
        }
        else // Sapling or default
        {
            DrawSapling(centerX, stemBaseY, plantHeight, wetness, droopAmount);
        }
        
        // Draw water droplets on plant when wet
        if (wetness > 0.2f)
        {
            DrawWaterDroplets(centerX, stemBaseY, plantHeight, wetness);
        }
    }
    
    private void DrawFlowerPlant(float centerX, float baseY, float height, float wetness, float droop)
    {
        var stemColor = Color.Lerp(new Color(60, 130, 60), new Color(40, 90, 80), wetness * 0.5f);
        var flowerColor = Color.Lerp(new Color(255, 100, 150), new Color(200, 80, 130), wetness * 0.3f);
        var petalColor = Color.Lerp(new Color(255, 180, 200), new Color(180, 140, 160), wetness * 0.3f);
        
        // Main stem
        var stemTop = baseY - height * 0.6f;
        _primitiveRenderer.DrawThickLine(
            new Vector2(centerX, baseY),
            new Vector2(centerX + droop * 0.3f, stemTop + droop),
            stemColor, 4f);
        
        // Leaves on stem
        for (int i = 0; i < 3; i++)
        {
            var leafY = baseY - height * (0.15f + i * 0.15f);
            var side = (i % 2 == 0) ? -1 : 1;
            var leafDroop = droop * (0.5f + i * 0.2f);
            DrawLeaf(centerX + side * 3, leafY, side * 18, -8 + leafDroop, stemColor, 0.7f);
        }
        
        // Flower head
        var flowerCenterX = centerX + droop * 0.5f;
        var flowerCenterY = stemTop + droop - 5;
        
        // Petals
        for (int i = 0; i < 6; i++)
        {
            var angle = i * MathF.PI / 3f + wetness * 0.3f;
            var petalX = flowerCenterX + MathF.Cos(angle) * 12;
            var petalY = flowerCenterY + MathF.Sin(angle) * 10 + droop * 0.3f;
            _primitiveRenderer.DrawCircle(new Vector2(petalX, petalY), 8, petalColor, 10);
        }
        
        // Flower center
        _primitiveRenderer.DrawCircle(new Vector2(flowerCenterX, flowerCenterY), 7, flowerColor, 12);
        _primitiveRenderer.DrawCircle(new Vector2(flowerCenterX, flowerCenterY), 4, new Color(255, 200, 100), 8);
    }
    
    private void DrawCactus(float centerX, float baseY, float height, float wetness)
    {
        var cactusColor = Color.Lerp(new Color(80, 160, 80), new Color(60, 140, 100), wetness * 0.4f);
        var darkColor = Color.Lerp(new Color(50, 120, 50), new Color(40, 100, 80), wetness * 0.4f);
        
        // Main body
        var bodyWidth = 24;
        var bodyHeight = height * 0.8f;
        
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX - bodyWidth / 2), (int)(baseY - bodyHeight), bodyWidth, (int)bodyHeight),
            cactusColor);
        
        // Rounded top
        _primitiveRenderer.DrawCircle(new Vector2(centerX, baseY - bodyHeight), bodyWidth / 2f, cactusColor, 12);
        
        // Vertical lines (ridges)
        for (int i = -2; i <= 2; i++)
        {
            var lineX = centerX + i * 4;
            _primitiveRenderer.DrawLine(
                new Vector2(lineX, baseY - bodyHeight + 10),
                new Vector2(lineX, baseY - 5),
                darkColor, 1f);
        }
        
        // Arms
        var armY = baseY - bodyHeight * 0.5f;
        // Left arm
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX - bodyWidth / 2 - 12), (int)armY, 14, 8), cactusColor);
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX - bodyWidth / 2 - 12), (int)(armY - 15), 8, 18), cactusColor);
        _primitiveRenderer.DrawCircle(new Vector2(centerX - bodyWidth / 2 - 8, armY - 15), 4, cactusColor, 8);
        
        // Right arm
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX + bodyWidth / 2 - 2), (int)(armY + 10), 14, 8), cactusColor);
        _primitiveRenderer.DrawRectangle(
            new Rectangle((int)(centerX + bodyWidth / 2 + 6), (int)(armY - 8), 8, 22), cactusColor);
        _primitiveRenderer.DrawCircle(new Vector2(centerX + bodyWidth / 2 + 10, armY - 8), 4, cactusColor, 8);
        
        // Small flower on top
        if (wetness < 0.5f)
        {
            _primitiveRenderer.DrawCircle(new Vector2(centerX, baseY - bodyHeight - 8), 5, new Color(255, 80, 120), 8);
            _primitiveRenderer.DrawCircle(new Vector2(centerX, baseY - bodyHeight - 8), 2, Color.Yellow, 6);
        }
    }
    
    private void DrawFern(float centerX, float baseY, float height, float wetness, float droop)
    {
        var fernColor = Color.Lerp(new Color(50, 140, 50), new Color(40, 110, 80), wetness * 0.4f);
        var lightFern = Color.Lerp(new Color(70, 170, 70), new Color(50, 130, 90), wetness * 0.4f);
        
        // Multiple fronds
        var frondCount = 7;
        for (int i = 0; i < frondCount; i++)
        {
            var angle = (i - frondCount / 2f) * 0.25f;
            var frondHeight = height * (0.7f + (frondCount / 2f - MathF.Abs(i - frondCount / 2f)) * 0.1f);
            var droopFactor = droop * (0.3f + MathF.Abs(i - frondCount / 2f) * 0.15f);
            
            DrawFrond(centerX, baseY, angle, frondHeight, droopFactor, i % 2 == 0 ? fernColor : lightFern);
        }
    }
    
    private void DrawFrond(float x, float baseY, float angle, float length, float droop, Color color)
    {
        var segments = 8;
        var prevX = x;
        var prevY = baseY;
        
        for (int i = 1; i <= segments; i++)
        {
            var t = i / (float)segments;
            var curveX = x + MathF.Sin(angle) * length * t + droop * t * t;
            var curveY = baseY - length * t + droop * t;
            
            _primitiveRenderer.DrawThickLine(new Vector2(prevX, prevY), new Vector2(curveX, curveY), color, 3f - t * 2f);
            
            // Small leaflets
            if (i > 1 && i < segments)
            {
                var leafletSize = 6 * (1 - t * 0.5f);
                _primitiveRenderer.DrawLine(
                    new Vector2(curveX, curveY),
                    new Vector2(curveX - leafletSize, curveY - leafletSize * 0.5f),
                    color, 2f);
                _primitiveRenderer.DrawLine(
                    new Vector2(curveX, curveY),
                    new Vector2(curveX + leafletSize, curveY - leafletSize * 0.5f),
                    color, 2f);
            }
            
            prevX = curveX;
            prevY = curveY;
        }
    }
    
    private void DrawSapling(float centerX, float baseY, float height, float wetness, float droop)
    {
        var trunkColor = new Color(101, 67, 33);
        var leafColor = Color.Lerp(new Color(60, 150, 60), new Color(50, 120, 90), wetness * 0.4f);
        var lightLeaf = Color.Lerp(new Color(80, 180, 80), new Color(60, 140, 100), wetness * 0.4f);
        
        // Trunk
        var trunkHeight = height * 0.4f;
        _primitiveRenderer.DrawThickLine(
            new Vector2(centerX, baseY),
            new Vector2(centerX, baseY - trunkHeight),
            trunkColor, 6f);
        
        // Foliage layers (triangular tree shape)
        var foliageBase = baseY - trunkHeight + 10;
        var layers = 3;
        
        for (int layer = 0; layer < layers; layer++)
        {
            var layerY = foliageBase - layer * (height * 0.18f);
            var layerWidth = 35 - layer * 8 + droop * 0.5f;
            var layerHeight = 25 - layer * 3;
            var color = layer % 2 == 0 ? leafColor : lightLeaf;
            
            // Draw triangular layer
            DrawTreeLayer(centerX + droop * 0.2f * layer, layerY, layerWidth, layerHeight, color);
        }
    }
    
    private void DrawTreeLayer(float centerX, float baseY, float width, float height, Color color)
    {
        // Draw filled triangle using horizontal lines
        for (int y = 0; y < height; y++)
        {
            var t = y / height;
            var lineWidth = width * (1 - t);
            _primitiveRenderer.DrawLine(
                new Vector2(centerX - lineWidth / 2, baseY - y),
                new Vector2(centerX + lineWidth / 2, baseY - y),
                color, 1f);
        }
    }
    
    private void DrawLeaf(float x, float y, float dx, float dy, Color color, float size)
    {
        var endX = x + dx;
        var endY = y + dy;
        
        // Leaf as tapered shape
        _primitiveRenderer.DrawThickLine(new Vector2(x, y), new Vector2(endX, endY), color, 4f * size);
        _primitiveRenderer.DrawCircle(new Vector2(endX, endY), 5 * size, color, 8);
    }
    
    private void DrawWaterDroplets(float centerX, float baseY, float height, float wetness)
    {
        var dropletColor = new Color(150, 200, 255, 180);
        var random = new Random((int)(centerX * 100)); // Deterministic based on position
        
        var dropCount = (int)(wetness * 5);
        for (int i = 0; i < dropCount; i++)
        {
            var dropX = centerX + (random.NextSingle() - 0.5f) * 30;
            var dropY = baseY - height * (0.2f + random.NextSingle() * 0.6f);
            _primitiveRenderer.DrawCircle(new Vector2(dropX, dropY), 2f, dropletColor, 6);
        }
    }

    protected override void UnloadContent()
    {
        _primitiveRenderer?.Dispose();
        base.UnloadContent();
    }
}
