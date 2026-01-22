using Microsoft.Xna.Framework;
using RainyGame.Entities;

namespace RainyGame.Systems;

/// <summary>
/// Handles spawning of rain droplets.
/// </summary>
public class RainSpawner
{
    private readonly Random _random = new();
    private float _spawnTimer;
    private float _spawnInterval;
    private readonly int _screenWidth;
    
    public float BaseSpawnInterval { get; set; } = 0.08f;
    public float SpawnIntervalVariance { get; set; } = 0.04f;
    public float MinDropletSpeed { get; set; } = 150f;
    public float MaxDropletSpeed { get; set; } = 280f;
    public float MinDropletRadius { get; set; } = 3f;
    public float MaxDropletRadius { get; set; } = 6f;
    public bool WindEnabled { get; set; }
    public float WindStrength { get; set; }
    
    public RainSpawner(int screenWidth)
    {
        _screenWidth = screenWidth;
        ResetSpawnTimer();
    }
    
    private void ResetSpawnTimer()
    {
        _spawnInterval = BaseSpawnInterval + (float)(_random.NextDouble() * 2 - 1) * SpawnIntervalVariance;
        _spawnTimer = _spawnInterval;
    }
    
    public void Update(float deltaTime, List<Droplet> droplets)
    {
        _spawnTimer -= deltaTime;
        
        if (_spawnTimer <= 0)
        {
            SpawnDroplet(droplets);
            ResetSpawnTimer();
        }
    }
    
    private void SpawnDroplet(List<Droplet> droplets)
    {
        var x = (float)_random.NextDouble() * _screenWidth;
        var speed = MinDropletSpeed + (float)_random.NextDouble() * (MaxDropletSpeed - MinDropletSpeed);
        var radius = MinDropletRadius + (float)_random.NextDouble() * (MaxDropletRadius - MinDropletRadius);
        
        var horizontalVelocity = WindEnabled ? WindStrength * 0.3f : 0f;
        
        var droplet = new Droplet(
            new Vector2(x, -10),
            new Vector2(horizontalVelocity, speed)
        )
        {
            Radius = radius
        };
        
        droplets.Add(droplet);
    }
    
    public void SetDifficulty(int level)
    {
        // Increase difficulty with level
        BaseSpawnInterval = Math.Max(0.03f, 0.1f - level * 0.015f);
        MaxDropletSpeed = 280f + level * 30f;
    }
    
    public void RandomizeWind()
    {
        WindStrength = (float)(_random.NextDouble() * 100 - 50);
    }
}
