# Rainy Game 🌧️🌱

A physics-ish drawing game where you protect plants from rain by drawing umbrella barriers!

## Game Overview

Draw lines to create barriers that deflect falling raindrops away from your precious plants. Keep them dry for 60 seconds to win!

## Requirements

- .NET 9 SDK
- Windows, macOS, or Linux (MonoGame DesktopGL)

## Build & Run

```bash
# Navigate to project folder
cd RainyGame

# Build the project
dotnet build

# Run the game
dotnet run
```

## Controls

| Input | Action |
|-------|--------|
| **Left Mouse (Hold & Drag)** | Draw barrier lines |
| **Right Mouse Click** | Undo last barrier |
| **U** | Undo last barrier |
| **C** | Clear all barriers |
| **W** | Toggle wind on/off |
| **R** | Restart level |
| **N** | Next level (after winning) |
| **F1** | Toggle debug overlay |
| **Escape** | Exit game |

## Game Rules

1. **Objective**: Keep your plants from getting too wet for 60 seconds
2. **Drawing**: Click and drag to draw polyline barriers
3. **Ink Limit**: You have limited "ink" (1200px starting) per level
4. **Barrier Limit**: Maximum 6 barriers at a time
5. **Win**: Survive 60 seconds without exceeding wetness threshold
6. **Lose**: Any plant gets too wet, or total wetness exceeds limit

## Features

- **Polyline Drawing**: Draw complex curved barriers by dragging
- **Collision Physics**: Droplets slide along barriers and fall off edges
- **Progressive Difficulty**: Less ink and time on higher levels
- **Wind System**: Toggle wind (W key) for extra challenge
- **Debug Mode**: Press F1 to see collision normals and droplet velocities

## Project Structure

```
RainyGame/
├── Program.cs              # Entry point
├── Game1.cs                # Main game class
├── RainyGame.csproj        # Project file
├── Entities/
│   ├── Droplet.cs          # Rain droplet entity
│   ├── Barrier.cs          # Barrier/umbrella polyline
│   └── ProtectedObject.cs  # Plants to protect
├── Systems/
│   ├── RainSpawner.cs      # Spawns rain droplets
│   ├── CollisionSystem.cs  # Physics & collisions
│   └── LevelManager.cs     # Level state & win/lose
├── Geometry/
│   ├── Segment.cs          # Line segment struct
│   └── CollisionMath.cs    # Collision utilities
├── Rendering/
│   └── PrimitiveRenderer.cs # Shape drawing utilities
└── UI/
    └── GameHUD.cs          # HUD & overlays
```

## Technical Notes

- Uses MonoGame DesktopGL 3.8.2
- No external physics engine - custom lightweight collision
- Fixed timestep at 60 FPS
- All graphics drawn with primitive shapes (no external assets required)
- Font loading is optional - game works without font files

## Tips

- Draw barriers at angles to redirect rain away from plants
- Use curved barriers to guide droplets to the sides
- Place barriers higher up to protect a wider area
- Watch your ink meter - plan your barriers wisely!
- Wind makes droplets drift - adjust your barriers accordingly

Enjoy protecting your plants! 🌻
