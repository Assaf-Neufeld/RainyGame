using Microsoft.Xna.Framework;
using RainyGame.Geometry;

namespace RainyGame.Entities;

/// <summary>
/// Represents a rain droplet falling from the sky.
/// </summary>
public class Droplet
{
    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public float Radius { get; set; } = 4f;
    public bool IsActive { get; set; } = true;
    public DropletState State { get; set; } = DropletState.Falling;
    
    // Sliding state
    public Segment? SlidingSegment { get; set; }
    public float SlideParameter { get; set; }
    public int SlideDirection { get; set; } = 1; // 1 = towards B, -1 = towards A
    
    // Splash animation
    public float SplashTimer { get; set; }
    public const float SplashDuration = 0.3f;
    
    // Anti-jitter
    public int CollisionCooldown { get; set; }
    
    public Droplet(Vector2 position, Vector2 velocity)
    {
        Position = position;
        Velocity = velocity;
    }
    
    public void Update(float deltaTime, float gravity, Vector2 wind)
    {
        CollisionCooldown = Math.Max(0, CollisionCooldown - 1);
        
        switch (State)
        {
            case DropletState.Falling:
                // Apply gravity and wind
                Velocity += new Vector2(wind.X, gravity) * deltaTime;
                // Terminal velocity
                Velocity = new Vector2(
                    Math.Clamp(Velocity.X, -200f, 200f),
                    Math.Clamp(Velocity.Y, -500f, 400f)
                );
                Position += Velocity * deltaTime;
                break;
                
            case DropletState.Sliding:
                if (SlidingSegment.HasValue)
                {
                    var seg = SlidingSegment.Value;
                    var dir = seg.NormalizedDirection;
                    
                    // Slide speed based on gravity projected onto tangent
                    var gravityVec = new Vector2(0, gravity);
                    var slideSpeed = Vector2.Dot(gravityVec, dir) * deltaTime * 0.5f;
                    
                    // Determine slide direction based on segment slope
                    if (Math.Abs(slideSpeed) < 0.1f)
                    {
                        // Nearly horizontal - use existing velocity direction
                        slideSpeed = SlideDirection * 50f * deltaTime;
                    }
                    
                    SlideParameter += slideSpeed / Math.Max(seg.Length, 1f);
                    
                    // Check if we've reached the end of the segment
                    if (SlideParameter < 0f || SlideParameter > 1f)
                    {
                        // Fall off the segment
                        State = DropletState.Falling;
                        Velocity = dir * slideSpeed * 60f + new Vector2(0, 50f);
                        SlidingSegment = null;
                    }
                    else
                    {
                        Position = seg.A + (seg.B - seg.A) * SlideParameter + seg.Normal * (Radius + 4f);
                    }
                }
                break;
                
            case DropletState.Splashing:
                SplashTimer -= deltaTime;
                if (SplashTimer <= 0)
                {
                    IsActive = false;
                }
                break;
        }
    }
    
    public void StartSplash()
    {
        State = DropletState.Splashing;
        SplashTimer = SplashDuration;
        Velocity = Vector2.Zero;
    }
    
    public void StartSliding(Segment segment, Vector2 hitPoint)
    {
        State = DropletState.Sliding;
        SlidingSegment = segment;
        SlideParameter = CollisionMath.GetParameterOnSegment(segment.A, segment.B, hitPoint);
        
        // Determine slide direction based on segment orientation
        var dir = segment.NormalizedDirection;
        SlideDirection = dir.X >= 0 ? 1 : -1;
        if (segment.A.Y > segment.B.Y)
            SlideDirection = -1;
        else if (segment.A.Y < segment.B.Y)
            SlideDirection = 1;
    }
}

public enum DropletState
{
    Falling,
    Sliding,
    Splashing
}
