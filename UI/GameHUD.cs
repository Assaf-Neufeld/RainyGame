using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RainyGame.Entities;
using RainyGame.Rendering;
using RainyGame.Systems;
using Barrier = RainyGame.Entities.Barrier;

namespace RainyGame.UI;

/// <summary>
/// Handles all UI/HUD rendering for the game.
/// </summary>
public class GameHUD
{
    private readonly PrimitiveRenderer _renderer;
    private readonly SpriteFontBase _font;
    private readonly SpriteFontBase _fontSmall;
    private readonly SpriteFontBase _fontLarge;
    private readonly SpriteBatch _spriteBatch;
    private readonly int _screenWidth;
    private readonly int _screenHeight;
    
    // Colors
    private static readonly Color BackgroundColor = new(30, 30, 50);
    private static readonly Color TextColor = Color.White;
    private static readonly Color BarBackgroundColor = new(50, 50, 70);
    private static readonly Color WetnessBarColor = new(70, 130, 200);
    private static readonly Color WetnessBarDangerColor = new(200, 70, 70);
    private static readonly Color InkBarColor = new(180, 140, 100);
    private static readonly Color TimerColor = Color.LightYellow;
    private static readonly Color WinColor = new(100, 200, 100);
    private static readonly Color LoseColor = new(200, 100, 100);
    private static readonly Color OverlayColor = new(0, 0, 0, 180);
    
    public GameHUD(PrimitiveRenderer renderer, SpriteBatch spriteBatch, FontSystem fontSystem, int screenWidth, int screenHeight)
    {
        _renderer = renderer;
        _spriteBatch = spriteBatch;
        _font = fontSystem.GetFont(20);
        _fontSmall = fontSystem.GetFont(14);
        _fontLarge = fontSystem.GetFont(28);
        _screenWidth = screenWidth;
        _screenHeight = screenHeight;
    }
    
    public void DrawHUD(
        LevelManager levelManager,
        List<ProtectedObject> protectedObjects,
        float usedInkLength,
        int barrierCount,
        bool windEnabled)
    {
        var padding = 10;
        var barHeight = 20;
        var barWidth = 150;
        
        // Timer
        var timeText = $"Time: {levelManager.RemainingTime:F1}s";
        DrawText(timeText, new Vector2(_screenWidth / 2 - 50, padding), TimerColor);
        
        // Level
        var levelText = $"Level {levelManager.CurrentLevel}";
        DrawText(levelText, new Vector2(_screenWidth / 2 - 30, padding + 25), TextColor);
        
        // Ink remaining bar (top-left)
        var inkRemaining = levelManager.MaxInkLength - usedInkLength;
        var inkPercent = inkRemaining / levelManager.MaxInkLength;
        
        DrawText("Ink:", new Vector2(padding, padding), TextColor);
        DrawProgressBar(
            new Rectangle(padding + 40, padding, barWidth, barHeight),
            inkPercent,
            InkBarColor
        );
        DrawText($"{inkRemaining:F0}px", new Vector2(padding + 45 + barWidth, padding), TextColor);
        
        // Barriers count
        var barriersText = $"Barriers: {barrierCount}/{levelManager.MaxBarriers}";
        DrawText(barriersText, new Vector2(padding, padding + 30), TextColor);
        
        // Wind indicator
        if (windEnabled)
        {
            DrawText("Wind: ON", new Vector2(padding, padding + 55), new Color(150, 200, 255));
        }
        
        // Total wetness bar (top-right)
        var totalWetness = levelManager.GetTotalWetnessPercent(protectedObjects);
        var wetnessColor = totalWetness > 0.7f ? WetnessBarDangerColor : WetnessBarColor;
        
        DrawText("Total Wetness:", new Vector2(_screenWidth - 270, padding), TextColor);
        DrawProgressBar(
            new Rectangle(_screenWidth - 160, padding, barWidth, barHeight),
            totalWetness,
            wetnessColor
        );
        
        // Individual object wetness bars (near each object)
        foreach (var obj in protectedObjects)
        {
            var barX = (int)obj.Position.X - 30;
            var barY = obj.Bounds.Y - 25;
            var objWetnessColor = obj.WetnessPercent > 0.7f ? WetnessBarDangerColor : WetnessBarColor;
            
            DrawProgressBar(
                new Rectangle(barX, barY, 60, 8),
                obj.WetnessPercent,
                objWetnessColor
            );
            
            // Object name
            DrawText(obj.Name, new Vector2(barX, barY - 15), TextColor, 0.7f);
        }
        
        // Controls hint (bottom)
        var controlsText = "LMB: Draw | RMB: Undo | U: Undo | C: Clear | W: Wind | F1: Debug";
        DrawText(controlsText, new Vector2(padding, _screenHeight - 25), new Color(150, 150, 150), 0.8f);
    }
    
    public void DrawGameOverlay(GameState state, int level)
    {
        if (state == GameState.Playing)
            return;
        
        // Dark overlay
        _renderer.DrawRectangle(new Rectangle(0, 0, _screenWidth, _screenHeight), OverlayColor);
        
        // Message box
        var boxWidth = 400;
        var boxHeight = 200;
        var boxX = (_screenWidth - boxWidth) / 2;
        var boxY = (_screenHeight - boxHeight) / 2;
        
        _renderer.DrawRectangle(new Rectangle(boxX, boxY, boxWidth, boxHeight), new Color(40, 40, 60));
        _renderer.DrawRectangleOutline(new Rectangle(boxX, boxY, boxWidth, boxHeight), TextColor, 2);
        
        if (state == GameState.Won)
        {
            DrawText("LEVEL COMPLETE!", new Vector2(boxX + 100, boxY + 30), WinColor, 1.2f);
            DrawText($"Level {level} cleared!", new Vector2(boxX + 130, boxY + 70), TextColor);
            DrawText("Press N for Next Level", new Vector2(boxX + 100, boxY + 110), TextColor);
            DrawText("Press R to Restart", new Vector2(boxX + 115, boxY + 140), TextColor);
        }
        else if (state == GameState.Lost)
        {
            DrawText("GAME OVER", new Vector2(boxX + 130, boxY + 30), LoseColor, 1.2f);
            DrawText("Your plants got too wet!", new Vector2(boxX + 95, boxY + 70), TextColor);
            DrawText("Press R to Restart", new Vector2(boxX + 115, boxY + 120), TextColor);
        }
    }
    
    public void DrawDebugOverlay(
        List<Droplet> droplets,
        List<Barrier> barriers,
        CollisionSystem collisionSystem)
    {
        // Draw droplet velocities
        foreach (var droplet in droplets.Where(d => d.IsActive && d.State == DropletState.Falling))
        {
            var velocityEnd = droplet.Position + droplet.Velocity * 0.1f;
            _renderer.DrawArrow(droplet.Position, velocityEnd, Color.Yellow, 1f);
        }
        
        // Draw barrier segment endpoints and normals
        foreach (var barrier in barriers.Where(b => !b.IsPreview))
        {
            foreach (var segment in barrier.GetSegments())
            {
                // Endpoints
                _renderer.DrawCircle(segment.A, 4, Color.Cyan, 8);
                _renderer.DrawCircle(segment.B, 4, Color.Cyan, 8);
                
                // Normal at midpoint
                var midpoint = (segment.A + segment.B) / 2;
                var normalEnd = midpoint + segment.Normal * 20;
                _renderer.DrawArrow(midpoint, normalEnd, Color.Magenta, 1f);
            }
        }
        
        // Debug info text
        var debugText = $"Droplets: {droplets.Count} | Wind: {collisionSystem.Wind.X:F0}";
        DrawText(debugText, new Vector2(10, _screenHeight - 50), Color.Lime, 0.8f);
    }
    
    private void DrawProgressBar(Rectangle bounds, float percent, Color fillColor)
    {
        percent = Math.Clamp(percent, 0f, 1f);
        
        // Background
        _renderer.DrawRectangle(bounds, BarBackgroundColor);
        
        // Fill
        var fillWidth = (int)(bounds.Width * percent);
        if (fillWidth > 0)
        {
            _renderer.DrawRectangle(
                new Rectangle(bounds.X, bounds.Y, fillWidth, bounds.Height),
                fillColor
            );
        }
        
        // Border
        _renderer.DrawRectangleOutline(bounds, TextColor, 1);
    }
    
    private void DrawText(string text, Vector2 position, Color color, float scale = 1f)
    {
        var font = scale < 0.9f ? _fontSmall : (scale > 1.1f ? _fontLarge : _font);
        font.DrawText(_spriteBatch, text, position, color);
    }
}
