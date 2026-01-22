using Microsoft.Xna.Framework;
using RainyGame.Entities;
using RainyGame.Geometry;
using Barrier = RainyGame.Entities.Barrier;

namespace RainyGame.Systems;

/// <summary>
/// Handles collision detection and response between droplets and barriers/objects.
/// </summary>
public class CollisionSystem
{
    private readonly int _screenWidth;
    private readonly int _screenHeight;
    private readonly int _groundY;
    
    public float Gravity { get; set; } = 400f;
    public Vector2 Wind { get; set; } = Vector2.Zero;
    public float WetnessPerHit { get; set; } = 5f;
    
    public CollisionSystem(int screenWidth, int screenHeight)
    {
        _screenWidth = screenWidth;
        _screenHeight = screenHeight;
        _groundY = screenHeight - 50; // Ground level
    }
    
    public void Update(float deltaTime, List<Droplet> droplets, List<Barrier> barriers, List<ProtectedObject> protectedObjects)
    {
        foreach (var droplet in droplets)
        {
            if (!droplet.IsActive)
                continue;
            
            // Update droplet physics
            droplet.Update(deltaTime, Gravity, Wind);
            
            // Check ground collision
            if (droplet.Position.Y >= _groundY)
            {
                droplet.Position = new Vector2(droplet.Position.X, _groundY);
                droplet.StartSplash();
                continue;
            }
            
            // Remove droplets that go off-screen horizontally
            if (droplet.Position.X < -50 || droplet.Position.X > _screenWidth + 50)
            {
                droplet.IsActive = false;
                continue;
            }
            
            // Skip collision checks if in cooldown or splashing
            if (droplet.CollisionCooldown > 0 || droplet.State == DropletState.Splashing)
                continue;
            
            // Check barrier collisions (only for falling droplets)
            if (droplet.State == DropletState.Falling)
            {
                CheckBarrierCollisions(droplet, barriers);
            }
            
            // Check protected object collisions
            if (droplet.State == DropletState.Falling || droplet.State == DropletState.Sliding)
            {
                CheckProtectedObjectCollisions(droplet, protectedObjects);
            }
        }
        
        // Remove inactive droplets
        droplets.RemoveAll(d => !d.IsActive);
    }
    
    private void CheckBarrierCollisions(Droplet droplet, List<Barrier> barriers)
    {
        foreach (var barrier in barriers)
        {
            if (barrier.IsPreview)
                continue;
            
            foreach (var segment in barrier.GetSegments())
            {
                if (CollisionMath.CircleThickSegmentCollision(
                    droplet.Position,
                    droplet.Radius,
                    segment.A,
                    segment.B,
                    barrier.Thickness,
                    out var closestPoint,
                    out var normal,
                    out var penetration))
                {
                    // Resolve penetration
                    droplet.Position += normal * penetration;
                    
                    // Determine behavior based on segment angle
                    var segmentAngle = MathF.Atan2(segment.Direction.Y, segment.Direction.X);
                    var absAngle = MathF.Abs(segmentAngle);
                    
                    // If segment is relatively flat (< 45 degrees from horizontal), slide
                    if (absAngle < MathF.PI * 0.35f || absAngle > MathF.PI * 0.65f)
                    {
                        droplet.StartSliding(segment, closestPoint);
                    }
                    else
                    {
                        // Steep segment - reflect with damping
                        droplet.Velocity = CollisionMath.Reflect(droplet.Velocity, normal, 0.4f);
                        droplet.CollisionCooldown = 5;
                    }
                    
                    return; // Only handle one collision per frame
                }
            }
        }
    }
    
    private void CheckProtectedObjectCollisions(Droplet droplet, List<ProtectedObject> protectedObjects)
    {
        foreach (var obj in protectedObjects)
        {
            if (CollisionMath.CircleRectangleCollision(droplet.Position, droplet.Radius, obj.Bounds))
            {
                obj.AddWetness(WetnessPerHit);
                droplet.StartSplash();
                return;
            }
        }
    }
}
