using Microsoft.Xna.Framework;
using RainyGame.Entities;

namespace RainyGame.Systems;

/// <summary>
/// Manages level configuration, win/lose conditions, and level progression.
/// </summary>
public class LevelManager
{
    public int CurrentLevel { get; private set; } = 1;
    public float LevelDuration { get; set; } = 60f;
    public float RemainingTime { get; private set; }
    public float MaxTotalWetness { get; set; } = 200f;
    public float MaxInkLength { get; set; } = 1200f;
    public int MaxBarriers { get; set; } = 6;
    public GameState State { get; private set; } = GameState.Playing;
    
    private readonly int _screenWidth;
    private readonly int _screenHeight;
    private readonly Random _random = new();
    
    public LevelManager(int screenWidth, int screenHeight)
    {
        _screenWidth = screenWidth;
        _screenHeight = screenHeight;
    }
    
    public void Initialize()
    {
        RemainingTime = LevelDuration;
        State = GameState.Playing;
    }
    
    public List<ProtectedObject> CreateProtectedObjects()
    {
        var objects = new List<ProtectedObject>();
        var count = Math.Min(1 + CurrentLevel / 2, 3); // 1-3 objects based on level
        
        var spacing = _screenWidth / (count + 1);
        var groundY = _screenHeight - 50;
        
        for (int i = 0; i < count; i++)
        {
            var x = spacing * (i + 1) + (float)(_random.NextDouble() * 60 - 30);
            var width = 50 + _random.Next(30);
            var height = 60 + _random.Next(40);
            var maxWetness = 80f + CurrentLevel * 10f; // Harder levels = less tolerance
            
            var names = new[] { "Plant", "Flower", "Sapling", "Fern", "Cactus" };
            var name = names[_random.Next(names.Length)];
            
            objects.Add(new ProtectedObject(
                new Vector2(x, groundY),
                width,
                height,
                maxWetness,
                name
            ));
        }
        
        return objects;
    }
    
    public void Update(float deltaTime, List<ProtectedObject> protectedObjects)
    {
        if (State != GameState.Playing)
            return;
        
        RemainingTime -= deltaTime;
        
        // Check win condition
        if (RemainingTime <= 0)
        {
            State = GameState.Won;
            return;
        }
        
        // Check lose conditions
        var totalWetness = protectedObjects.Sum(o => o.Wetness);
        
        if (totalWetness >= MaxTotalWetness)
        {
            State = GameState.Lost;
            return;
        }
        
        foreach (var obj in protectedObjects)
        {
            if (obj.IsOverwet)
            {
                State = GameState.Lost;
                return;
            }
        }
    }
    
    public void Restart()
    {
        RemainingTime = LevelDuration;
        State = GameState.Playing;
    }
    
    public void NextLevel()
    {
        CurrentLevel++;
        MaxInkLength = Math.Max(800f, MaxInkLength - 50f); // Less ink on harder levels
        LevelDuration = Math.Max(45f, LevelDuration - 2f); // Less time on harder levels
        Restart();
    }
    
    public void ResetToLevel(int level)
    {
        CurrentLevel = level;
        MaxInkLength = 1200f - (level - 1) * 50f;
        LevelDuration = 60f - (level - 1) * 2f;
        Restart();
    }
    
    public float GetTotalWetness(List<ProtectedObject> protectedObjects)
    {
        return protectedObjects.Sum(o => o.Wetness);
    }
    
    public float GetTotalWetnessPercent(List<ProtectedObject> protectedObjects)
    {
        return GetTotalWetness(protectedObjects) / MaxTotalWetness;
    }
}

public enum GameState
{
    Playing,
    Won,
    Lost,
    Paused
}
