using Microsoft.Xna.Framework;

namespace RainyGame.Entities;

/// <summary>
/// Represents an object that must be protected from rain.
/// </summary>
public class ProtectedObject
{
    public Vector2 Position { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public float Wetness { get; set; }
    public float MaxWetness { get; set; }
    public string Name { get; set; }
    public Color Color { get; set; }
    
    public Rectangle Bounds => new(
        (int)(Position.X - Width / 2f),
        (int)(Position.Y - Height),
        Width,
        Height
    );
    
    public float WetnessPercent => MaxWetness > 0 ? Wetness / MaxWetness : 0;
    
    public bool IsOverwet => Wetness >= MaxWetness;
    
    public ProtectedObject(Vector2 position, int width, int height, float maxWetness, string name)
    {
        Position = position;
        Width = width;
        Height = height;
        MaxWetness = maxWetness;
        Name = name;
        Wetness = 0;
        Color = new Color(60, 180, 60); // Green for plants
    }
    
    public void AddWetness(float amount)
    {
        Wetness = Math.Min(Wetness + amount, MaxWetness);
    }
    
    public void Reset()
    {
        Wetness = 0;
    }
}
