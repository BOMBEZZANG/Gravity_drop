# Gravity Drop - Phase 1 Implementation

A physics-based puzzle game built with Unity 2D using the MVP-Manager architecture pattern. Players guide a falling ball to target zones by rotating obstacles through tap controls.

## 🎯 Project Overview

**Gravity Drop** is a mobile-first physics puzzle game where players must strategically rotate obstacles to guide a falling ball into target zones. This Phase 1 implementation provides the core foundation with physics system, basic interactions, and level structure.

### Key Features (Phase 1)
- ⚽ Realistic physics-based ball movement
- 🔄 Tap-to-rotate obstacle system (45° increments) 
- 🎯 Target zone detection with success conditions
- 🏗️ Modular MVP-Manager architecture
- 📱 Touch/mouse input support
- 🧪 3 test levels (Easy, Medium, Hard)

## 🏗️ Architecture

This project follows the **MVP-Manager** pattern for clean separation of concerns and modularity:

```
├── Models/          # Data structures and game state
├── Views/           # Visual components and Unity GameObjects  
├── Presenters/      # Business logic and coordination
├── Managers/        # Singleton services and systems
├── Data/            # ScriptableObject data containers
└── Utils/           # Helper utilities and constants
```

### Core Systems
- **GameManager**: Main game state and flow control (Singleton)
- **InputManager**: Touch/click input handling (Singleton)
- **LevelManager**: Level data management and progression (Singleton)
- **GamePresenter**: Coordinates game objects and logic
- **LevelPresenter**: Manages level progression and statistics

## 🚀 Quick Setup

### Requirements
- Unity 2022.3 LTS or newer
- Target Platform: Mobile (iOS/Android) or Standalone

### Installation Steps

1. **Open the project in Unity**
   ```bash
   # Open Unity Hub and add this project folder
   # Or open Unity and select this folder
   ```

2. **Run automatic setup**
   ```
   Unity Menu Bar → Gravity Drop → Setup Project
   ```
   This will:
   - Create required tags and layers
   - Configure physics settings
   - Create folder structure
   - Setup collision matrix

3. **Create a test scene**
   - Create a new scene: `Assets/Scenes/TestLevel.unity`
   - Add an empty GameObject named "GameManager"
   - Attach the `GameManager` script
   - The system will auto-create other required managers

4. **Press Play!**
   - The game will automatically load the first test level
   - Click/tap obstacles to rotate them
   - Guide the ball to the green target zone

## 🎮 How to Play

1. **Objective**: Guide the falling ball into the green target zone
2. **Controls**: 
   - **PC**: Click on rotatable obstacles (highlighted in yellow)
   - **Mobile**: Tap on rotatable obstacles
3. **Mechanics**: 
   - Obstacles rotate 45° clockwise when clicked/tapped
   - Ball must stay in target zone for 0.5 seconds to win
   - Ball falling out of bounds = level failed
4. **Winning**: Try to complete levels using as few rotations as possible!

## 📁 Project Structure

```
Assets/
├── Scripts/
│   ├── Models/              # Game data models
│   │   ├── BallModel.cs
│   │   ├── ObstacleModel.cs
│   │   └── LevelModel.cs
│   ├── Views/               # Visual components
│   │   ├── BallView.cs
│   │   ├── ObstacleView.cs
│   │   ├── GameView.cs
│   │   └── TargetZoneView.cs
│   ├── Presenters/          # Business logic
│   │   ├── GamePresenter.cs
│   │   └── LevelPresenter.cs
│   ├── Managers/            # Singleton services
│   │   ├── GameManager.cs
│   │   ├── InputManager.cs
│   │   └── LevelManager.cs
│   ├── Data/                # Data containers
│   │   └── LevelData.cs
│   └── Utils/               # Utilities
│       ├── Constants.cs
│       ├── GameUtility.cs
│       ├── PhysicsSetup.cs
│       └── ProjectSetup.cs
├── Prefabs/                 # Game object prefabs
├── Materials/               # Physics & render materials
├── Sprites/                 # Art assets
├── Scenes/                  # Unity scenes
└── Resources/               # Runtime-loaded assets
    └── LevelData/           # Level configuration files
```

## ⚙️ Configuration

### Physics Settings
- **Gravity**: -9.81 m/s² (configurable per level)
- **Fixed Timestep**: 0.02s (50Hz)
- **Ball Properties**: Mass: 1.0, Bounciness: 0.6, Friction: 0.2
- **Obstacle Properties**: Bounciness: 0.7, Friction: 0.3

### Input Settings  
- **Tap Threshold**: 0.2 seconds
- **Max Touch Distance**: 0.5 units
- **Double Tap**: 0.3 seconds

### Game Settings
- **Rotation Increment**: 45°
- **Rotation Duration**: 0.3 seconds  
- **Target Success Delay**: 0.5 seconds

## 🛠️ Development Tools

### Unity Editor Menus
Access these from the Unity menu bar under "Gravity Drop":

- **Setup Project**: Complete project configuration
- **Setup Tags**: Create required tags only  
- **Setup Layers**: Create required layers only
- **Setup Physics**: Configure physics settings
- **Create Folders**: Generate folder structure
- **Validate Setup**: Check configuration

### Creating New Levels
1. Right-click in Project window
2. Create → Gravity Drop → Level Data  
3. Configure in Inspector:
   - Ball spawn position
   - Obstacle positions and types
   - Target zone location
   - Level boundaries
4. Add to LevelManager database

### Debugging Tools
- Enable debug logs in `Constants.DebugConstants`
- Visual gizmos for bounds and physics
- Performance monitoring built-in
- Level validation system

## 🏷️ Tags & Layers

### Tags
- `Ball` - Ball game object
- `Obstacle` - Rotatable obstacles
- `TargetZone` - Success zones
- `KillZone` - Failure boundaries  
- `Boundary` - Level walls

### Layers  
- `6: Ball` - Ball physics layer
- `7: Obstacle` - Obstacle collision layer
- `8: TargetZone` - Target trigger layer
- `9: Boundary` - Level boundary layer
- `10: UI` - User interface layer

## 🎯 Phase 1 Acceptance Criteria

### ✅ Functional Requirements
- [x] Ball spawns and falls under gravity
- [x] Obstacles rotate 45° on tap/click
- [x] Ball bounces realistically off obstacles  
- [x] Target zone detects ball entry/success
- [x] Level boundaries and fail conditions
- [x] Game state management (Ready → Playing → Success/Failed)
- [x] Level reset functionality
- [x] MVP-Manager architecture implemented

### ✅ Technical Requirements  
- [x] Clean separation of Models, Views, Presenters
- [x] Singleton pattern for Managers
- [x] No physics glitches or pass-through
- [x] Consistent 60 FPS performance  
- [x] Touch and mouse input support
- [x] Modular, extensible code structure

## 🚧 Known Limitations (Phase 1)

These are intentionally deferred to future phases:
- No menu system (direct scene loading)
- Placeholder graphics (primitives)  
- No audio system
- No visual effects/polish
- No save system
- Single test level only
- No UI beyond debug feedback

## 🧪 Testing

### Manual Testing Scenarios
1. **Physics**: Ball falls naturally, bounces correctly
2. **Rotation**: Obstacles rotate smoothly 45° per tap
3. **Win Condition**: Ball stays in target zone for 0.5s
4. **Fail Condition**: Ball falls below boundary
5. **Input**: Tap validation, multiple rapid taps
6. **Performance**: Maintain 60 FPS during gameplay

### Debug Controls
- `P` or `Escape`: Pause/Resume
- `R`: Restart current level
- Mouse/Touch: Interact with obstacles

## 🔧 Troubleshooting

### Common Issues

**"Ball passes through obstacles"**
- Ensure Collision Detection is set to "Continuous" 
- Check obstacle colliders are properly configured
- Verify physics materials are applied

**"Input not responding"**  
- Check camera reference in InputManager
- Verify obstacle layers and tags
- Ensure ObstacleView components are attached

**"Physics feels off"**
- Run "Gravity Drop → Validate Setup" 
- Check gravity and timestep settings
- Verify physics materials values

**"Missing references"**
- Run "Gravity Drop → Setup Project"
- Check all Singleton managers are created
- Verify scene has GameManager object

### Performance Issues
- Enable physics debugging in Constants
- Check draw call count (target: <20)
- Monitor memory usage (target: <100MB)
- Verify fixed timestep is 0.02

## 🚀 Next Steps (Future Phases)

Phase 1 provides the foundation for:
- **Phase 2**: 12 complete levels, level progression system
- **Phase 3**: Full UI/UX, visual polish, effects  
- **Phase 4**: Audio system, game feel enhancements
- **Phase 5**: Optimization, testing, final polish

## 📝 Code Style

- **Namespace**: All classes use `GravityDrop.*` namespaces
- **Naming**: PascalCase for public, camelCase for private
- **Events**: Use C# events for decoupled communication  
- **Singletons**: Lazy initialization with null checks
- **Comments**: Minimal, code should be self-documenting
- **Unity**: Follow Unity best practices for MonoBehaviours

## 🤝 Contributing

This is Phase 1 of the MVP implementation. Future phases will build upon this foundation:

1. Maintain the MVP-Manager architecture
2. Follow existing code patterns and conventions
3. Use the established event system for communication
4. Extend via ScriptableObjects where possible
5. Keep performance targets in mind

## 📄 License

Internal development project - all rights reserved.

---

**🎮 Happy Gaming! Guide that ball to victory!** ⚽🎯