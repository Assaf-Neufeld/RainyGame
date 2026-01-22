using Microsoft.Xna.Framework;

namespace RainyGame.Geometry;

/// <summary>
/// Collision detection and geometry utility functions.
/// </summary>
public static class CollisionMath
{
    /// <summary>
    /// Finds the closest point on a line segment to a given point.
    /// </summary>
    public static Vector2 ClosestPointOnSegment(Vector2 a, Vector2 b, Vector2 p)
    {
        var ab = b - a;
        var lengthSq = ab.LengthSquared();
        
        if (lengthSq < 0.0001f)
            return a; // Segment is essentially a point
        
        // Project p onto the line, clamping to [0, 1] to stay on segment
        var t = Math.Clamp(Vector2.Dot(p - a, ab) / lengthSq, 0f, 1f);
        
        return a + ab * t;
    }
    
    /// <summary>
    /// Returns the squared distance from point p to the closest point on segment (a, b).
    /// </summary>
    public static float DistanceSquaredToSegment(Vector2 a, Vector2 b, Vector2 p)
    {
        var closest = ClosestPointOnSegment(a, b, p);
        return Vector2.DistanceSquared(p, closest);
    }
    
    /// <summary>
    /// Tests if a circle collides with a line segment.
    /// </summary>
    /// <param name="circleCenter">Center of the circle</param>
    /// <param name="radius">Radius of the circle</param>
    /// <param name="a">Start point of segment</param>
    /// <param name="b">End point of segment</param>
    /// <param name="closestPoint">The closest point on the segment to the circle center</param>
    /// <param name="normal">The collision normal (from segment towards circle center)</param>
    /// <param name="penetration">How much the circle penetrates the segment</param>
    /// <returns>True if there is a collision</returns>
    public static bool CircleSegmentCollision(
        Vector2 circleCenter,
        float radius,
        Vector2 a,
        Vector2 b,
        out Vector2 closestPoint,
        out Vector2 normal,
        out float penetration)
    {
        closestPoint = ClosestPointOnSegment(a, b, circleCenter);
        var toCircle = circleCenter - closestPoint;
        var distSq = toCircle.LengthSquared();
        
        penetration = 0f;
        normal = Vector2.UnitY; // Default normal (upward)
        
        if (distSq < 0.0001f)
        {
            // Circle center is exactly on the segment, use segment normal
            var segment = new Segment(a, b);
            normal = segment.Normal;
            penetration = radius;
            return true;
        }
        
        var dist = MathF.Sqrt(distSq);
        
        if (dist < radius)
        {
            normal = toCircle / dist; // Normalize
            penetration = radius - dist;
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// Tests if a circle collides with a thick segment (segment with width/thickness).
    /// </summary>
    public static bool CircleThickSegmentCollision(
        Vector2 circleCenter,
        float circleRadius,
        Vector2 a,
        Vector2 b,
        float segmentThickness,
        out Vector2 closestPoint,
        out Vector2 normal,
        out float penetration)
    {
        // Treat thick segment as segment collision with increased radius
        var effectiveRadius = circleRadius + segmentThickness / 2f;
        return CircleSegmentCollision(circleCenter, effectiveRadius, a, b, out closestPoint, out normal, out penetration);
    }
    
    /// <summary>
    /// Reflects a velocity vector off a surface with a given normal.
    /// </summary>
    public static Vector2 Reflect(Vector2 velocity, Vector2 normal, float damping = 0.5f)
    {
        // v' = v - 2(v · n)n
        var reflected = velocity - 2f * Vector2.Dot(velocity, normal) * normal;
        return reflected * damping;
    }
    
    /// <summary>
    /// Projects a velocity onto a surface tangent for sliding motion.
    /// </summary>
    public static Vector2 ProjectOntoTangent(Vector2 velocity, Vector2 normal)
    {
        // Remove the normal component of velocity
        return velocity - Vector2.Dot(velocity, normal) * normal;
    }
    
    /// <summary>
    /// Gets the parameter t for where point p lies along segment a->b (0 = at a, 1 = at b).
    /// </summary>
    public static float GetParameterOnSegment(Vector2 a, Vector2 b, Vector2 p)
    {
        var ab = b - a;
        var lengthSq = ab.LengthSquared();
        
        if (lengthSq < 0.0001f)
            return 0f;
        
        return Vector2.Dot(p - a, ab) / lengthSq;
    }
    
    /// <summary>
    /// Checks if a point is inside a rectangle.
    /// </summary>
    public static bool PointInRectangle(Vector2 point, Rectangle rect)
    {
        return point.X >= rect.X && point.X <= rect.X + rect.Width &&
               point.Y >= rect.Y && point.Y <= rect.Y + rect.Height;
    }
    
    /// <summary>
    /// Checks if a circle intersects with a rectangle.
    /// </summary>
    public static bool CircleRectangleCollision(Vector2 circleCenter, float radius, Rectangle rect)
    {
        // Find the closest point on the rectangle to the circle center
        var closestX = Math.Clamp(circleCenter.X, rect.X, rect.X + rect.Width);
        var closestY = Math.Clamp(circleCenter.Y, rect.Y, rect.Y + rect.Height);
        
        var distSq = Vector2.DistanceSquared(circleCenter, new Vector2(closestX, closestY));
        return distSq < radius * radius;
    }
}
