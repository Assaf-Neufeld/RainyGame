using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RainyGame.Rendering;

/// <summary>
/// Utility class for drawing primitive shapes without external textures.
/// Uses a 1x1 white pixel texture for all rendering.
/// </summary>
public class PrimitiveRenderer : IDisposable
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly SpriteBatch _spriteBatch;
    private Texture2D _pixel = null!;
    
    public PrimitiveRenderer(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch)
    {
        _graphicsDevice = graphicsDevice;
        _spriteBatch = spriteBatch;
        CreatePixelTexture();
    }
    
    private void CreatePixelTexture()
    {
        _pixel = new Texture2D(_graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }
    
    /// <summary>
    /// Draws a filled rectangle.
    /// </summary>
    public void DrawRectangle(Rectangle rect, Color color)
    {
        _spriteBatch.Draw(_pixel, rect, color);
    }
    
    /// <summary>
    /// Draws a filled rectangle.
    /// </summary>
    public void DrawRectangle(Vector2 position, int width, int height, Color color)
    {
        _spriteBatch.Draw(_pixel, new Rectangle((int)position.X, (int)position.Y, width, height), color);
    }
    
    /// <summary>
    /// Draws a rectangle outline.
    /// </summary>
    public void DrawRectangleOutline(Rectangle rect, Color color, int thickness = 1)
    {
        // Top
        DrawRectangle(new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        // Bottom
        DrawRectangle(new Rectangle(rect.X, rect.Y + rect.Height - thickness, rect.Width, thickness), color);
        // Left
        DrawRectangle(new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        // Right
        DrawRectangle(new Rectangle(rect.X + rect.Width - thickness, rect.Y, thickness, rect.Height), color);
    }
    
    /// <summary>
    /// Draws a line between two points with specified thickness.
    /// </summary>
    public void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1f)
    {
        var delta = end - start;
        var length = delta.Length();
        
        if (length < 0.1f)
            return;
        
        var angle = MathF.Atan2(delta.Y, delta.X);
        
        _spriteBatch.Draw(
            _pixel,
            start,
            null,
            color,
            angle,
            new Vector2(0, 0.5f),
            new Vector2(length, thickness),
            SpriteEffects.None,
            0
        );
    }
    
    /// <summary>
    /// Draws a thick line with rounded ends (using circles at endpoints).
    /// </summary>
    public void DrawThickLine(Vector2 start, Vector2 end, Color color, float thickness)
    {
        DrawLine(start, end, color, thickness);
        DrawCircle(start, thickness / 2f, color, 8);
        DrawCircle(end, thickness / 2f, color, 8);
    }
    
    /// <summary>
    /// Draws a filled circle approximated by drawing lines from center.
    /// </summary>
    public void DrawCircle(Vector2 center, float radius, Color color, int segments = 16)
    {
        if (radius < 1)
        {
            DrawRectangle(new Rectangle((int)center.X, (int)center.Y, 1, 1), color);
            return;
        }
        
        // Draw filled circle using radial lines
        var angleStep = MathF.PI * 2f / segments;
        
        for (int i = 0; i < segments; i++)
        {
            var angle1 = i * angleStep;
            var angle2 = (i + 1) * angleStep;
            
            var p1 = center + new Vector2(MathF.Cos(angle1), MathF.Sin(angle1)) * radius;
            var p2 = center + new Vector2(MathF.Cos(angle2), MathF.Sin(angle2)) * radius;
            
            DrawTriangle(center, p1, p2, color);
        }
    }
    
    /// <summary>
    /// Draws a circle outline.
    /// </summary>
    public void DrawCircleOutline(Vector2 center, float radius, Color color, int segments = 16, float thickness = 1f)
    {
        var angleStep = MathF.PI * 2f / segments;
        
        for (int i = 0; i < segments; i++)
        {
            var angle1 = i * angleStep;
            var angle2 = (i + 1) * angleStep;
            
            var p1 = center + new Vector2(MathF.Cos(angle1), MathF.Sin(angle1)) * radius;
            var p2 = center + new Vector2(MathF.Cos(angle2), MathF.Sin(angle2)) * radius;
            
            DrawLine(p1, p2, color, thickness);
        }
    }
    
    /// <summary>
    /// Draws a filled triangle.
    /// </summary>
    public void DrawTriangle(Vector2 p1, Vector2 p2, Vector2 p3, Color color)
    {
        // Simple triangle fill using horizontal lines (scanline approach)
        // Sort points by Y
        Vector2[] points = { p1, p2, p3 };
        Array.Sort(points, (a, b) => a.Y.CompareTo(b.Y));
        
        var top = points[0];
        var mid = points[1];
        var bot = points[2];
        
        var totalHeight = bot.Y - top.Y;
        if (totalHeight < 0.5f)
        {
            DrawLine(top, bot, color, 1);
            return;
        }
        
        // Draw upper part (top to mid)
        for (float y = top.Y; y <= mid.Y; y++)
        {
            var t1 = (y - top.Y) / totalHeight;
            var t2 = (mid.Y - top.Y) > 0.5f ? (y - top.Y) / (mid.Y - top.Y) : 0;
            
            var x1 = top.X + (bot.X - top.X) * t1;
            var x2 = top.X + (mid.X - top.X) * t2;
            
            if (x1 > x2) (x1, x2) = (x2, x1);
            
            DrawLine(new Vector2(x1, y), new Vector2(x2, y), color, 1);
        }
        
        // Draw lower part (mid to bot)
        for (float y = mid.Y; y <= bot.Y; y++)
        {
            var t1 = (y - top.Y) / totalHeight;
            var t2 = (bot.Y - mid.Y) > 0.5f ? (y - mid.Y) / (bot.Y - mid.Y) : 0;
            
            var x1 = top.X + (bot.X - top.X) * t1;
            var x2 = mid.X + (bot.X - mid.X) * t2;
            
            if (x1 > x2) (x1, x2) = (x2, x1);
            
            DrawLine(new Vector2(x1, y), new Vector2(x2, y), color, 1);
        }
    }
    
    /// <summary>
    /// Draws an arrow for debug visualization.
    /// </summary>
    public void DrawArrow(Vector2 start, Vector2 end, Color color, float thickness = 2f)
    {
        DrawLine(start, end, color, thickness);
        
        var dir = end - start;
        if (dir.LengthSquared() < 1)
            return;
            
        dir.Normalize();
        var perpendicular = new Vector2(-dir.Y, dir.X);
        
        var arrowSize = 8f;
        var arrowBase = end - dir * arrowSize;
        
        DrawLine(end, arrowBase + perpendicular * arrowSize * 0.5f, color, thickness);
        DrawLine(end, arrowBase - perpendicular * arrowSize * 0.5f, color, thickness);
    }
    
    /// <summary>
    /// Draws a polyline (connected line segments).
    /// </summary>
    public void DrawPolyline(IList<Vector2> points, Color color, float thickness)
    {
        for (int i = 0; i < points.Count - 1; i++)
        {
            DrawThickLine(points[i], points[i + 1], color, thickness);
        }
    }
    
    public void Dispose()
    {
        _pixel?.Dispose();
    }
}
