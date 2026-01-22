using Microsoft.Xna.Framework;
using RainyGame.Geometry;

namespace RainyGame.Entities;

/// <summary>
/// Represents a barrier/umbrella drawn by the player as a polyline.
/// </summary>
public class Barrier
{
    public List<Vector2> Points { get; }
    public float Thickness { get; set; } = 8f;
    public Color Color { get; set; } = new Color(139, 90, 43); // Brown/wooden color
    public bool IsPreview { get; set; }
    
    private List<Segment>? _cachedSegments;
    
    public Barrier(bool isPreview = false)
    {
        Points = new List<Vector2>();
        IsPreview = isPreview;
        if (isPreview)
        {
            Color = new Color(139, 90, 43, 128); // Semi-transparent for preview
        }
    }
    
    public Barrier(List<Vector2> points, bool isPreview = false) : this(isPreview)
    {
        Points.AddRange(points);
        InvalidateCache();
    }
    
    public void AddPoint(Vector2 point)
    {
        Points.Add(point);
        InvalidateCache();
    }
    
    public void UpdateLastPoint(Vector2 point)
    {
        if (Points.Count > 0)
        {
            Points[^1] = point;
            InvalidateCache();
        }
    }
    
    public void InvalidateCache()
    {
        _cachedSegments = null;
    }
    
    public List<Segment> GetSegments()
    {
        if (_cachedSegments != null)
            return _cachedSegments;
        
        _cachedSegments = new List<Segment>();
        
        for (int i = 0; i < Points.Count - 1; i++)
        {
            _cachedSegments.Add(new Segment(Points[i], Points[i + 1]));
        }
        
        return _cachedSegments;
    }
    
    public float TotalLength
    {
        get
        {
            float length = 0;
            for (int i = 0; i < Points.Count - 1; i++)
            {
                length += Vector2.Distance(Points[i], Points[i + 1]);
            }
            return length;
        }
    }
    
    public bool IsValid => Points.Count >= 2 && TotalLength >= 10f;
}
