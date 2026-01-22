using Microsoft.Xna.Framework;

namespace RainyGame.Geometry;

/// <summary>
/// Represents a line segment between two points.
/// </summary>
public readonly struct Segment
{
    public Vector2 A { get; }
    public Vector2 B { get; }
    
    public Segment(Vector2 a, Vector2 b)
    {
        A = a;
        B = b;
    }
    
    public float Length => Vector2.Distance(A, B);
    
    public Vector2 Direction => B - A;
    
    public Vector2 NormalizedDirection
    {
        get
        {
            var dir = Direction;
            if (dir.LengthSquared() < 0.0001f)
                return Vector2.Zero;
            dir.Normalize();
            return dir;
        }
    }
    
    /// <summary>
    /// Returns the normal vector (perpendicular) to the segment, pointing "left" when looking from A to B.
    /// </summary>
    public Vector2 Normal
    {
        get
        {
            var dir = NormalizedDirection;
            return new Vector2(-dir.Y, dir.X);
        }
    }
}
