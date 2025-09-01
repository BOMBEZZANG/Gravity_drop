# PHASE 1 Development Request Document
## "Gravity Drop" - Core Foundation & Basic Mechanics

---

## 1. PHASE 1 OBJECTIVES

### Primary Goal:
Establish the core physics system and basic interaction mechanics that will serve as the foundation for the entire game.

### Key Deliverables:
1. Functional physics-based ball movement
2. Rotatable obstacle system with tap controls
3. Basic level structure with win/lose conditions
4. MVP-Manager architecture implementation

---

## 2. PROJECT SETUP SPECIFICATIONS

### 2.1 Unity Project Configuration

```
Project Settings:
- Template: 2D (Built-in Render Pipeline)
- Company Name: [YourCompany]
- Product Name: GravityDrop
- Default Orientation: Portrait
- Aspect Ratio: 9:16 (1080x1920)
```

### 2.2 Project Settings Configuration

```yaml
Physics2D Settings:
  - Gravity: (0, -9.81)
  - Default Material: None
  - Velocity Iterations: 8
  - Position Iterations: 3
  - Velocity Threshold: 1
  - Max Linear Correction: 0.2
  - Max Angular Correction: 8
  - Max Translation Speed: 100
  - Max Rotation Speed: 360
  - Baumgarte Scale: 0.2
  - Baumgarte Time of Impact Scale: 0.75
  - Time to Sleep: 0.5
  - Linear Sleep Tolerance: 0.01
  - Angular Sleep Tolerance: 2
  - Queries Hit Triggers: true
  - Queries Start In Colliders: true
  - Callback On Disable: false
  - Reuse Collision Callbacks: false
  - Auto Sync Transforms: false

Time Settings:
  - Fixed Timestep: 0.02 (50 Hz)
  - Maximum Allowed Timestep: 0.1
  - Time Scale: 1
```

### 2.3 Folder Structure

```
Assets/
├── Scripts/
│   ├── Models/
│   │   ├── BallModel.cs
│   │   ├── ObstacleModel.cs
│   │   └── LevelModel.cs
│   ├── Views/
│   │   ├── BallView.cs
│   │   ├── ObstacleView.cs
│   │   └── GameView.cs
│   ├── Presenters/
│   │   ├── GamePresenter.cs
│   │   └── LevelPresenter.cs
│   ├── Managers/
│   │   ├── GameManager.cs
│   │   ├── InputManager.cs
│   │   └── LevelManager.cs
│   ├── Data/
│   │   └── LevelData.cs
│   └── Utils/
│       └── Constants.cs
├── Prefabs/
│   ├── Ball.prefab
│   ├── Obstacles/
│   │   ├── StaticObstacle.prefab
│   │   └── RotatingObstacle.prefab
│   ├── TargetZone.prefab
│   └── LevelBoundary.prefab
├── Materials/
│   ├── PhysicsMaterials/
│   │   ├── BallPhysics.physicsMaterial2D
│   │   └── ObstaclePhysics.physicsMaterial2D
│   └── RenderMaterials/
├── Sprites/
│   ├── Ball/
│   ├── Obstacles/
│   └── Environment/
├── Scenes/
│   ├── MainGame.unity
│   └── TestLevel.unity
└── Resources/
    └── LevelData/
```

---

## 3. CORE SYSTEMS IMPLEMENTATION

### 3.1 Ball System

#### BallModel.cs
```csharp
namespace GravityDrop.Models
{
    [System.Serializable]
    public class BallModel
    {
        public float mass = 1.0f;
        public float bounciness = 0.6f;
        public float friction = 0.2f;
        public float gravityScale = 1.0f;
        public float maxVelocity = 20f;
        public Vector2 startPosition;
        public BallState currentState;
    }
    
    public enum BallState
    {
        Idle,
        Falling,
        Success,
        Failed
    }
}
```

#### BallView.cs Requirements
- **Components**: 
  - Rigidbody2D (Dynamic body type)
  - CircleCollider2D (radius: 0.25 units)
  - SpriteRenderer
  - TrailRenderer (optional for Phase 1)

- **Physics Configuration**:
  - Mass: 1.0
  - Linear Drag: 0.1
  - Angular Drag: 0.05
  - Collision Detection: Continuous
  - Freeze Rotation: false

- **Methods to Implement**:
  ```csharp
  void Initialize(BallModel model)
  void StartFalling()
  void ResetPosition()
  void OnCollisionEnter2D(Collision2D collision)
  void CheckVelocityLimits()
  ```

### 3.2 Obstacle System

#### ObstacleModel.cs
```csharp
namespace GravityDrop.Models
{
    [System.Serializable]
    public class ObstacleModel
    {
        public ObstacleType type;
        public float currentRotation;
        public float targetRotation;
        public float rotationSpeed = 180f; // degrees per second
        public float rotationIncrement = 45f;
        public bool isRotatable;
        public int rotationLimit = -1; // -1 for unlimited
        public int currentRotations = 0;
    }
    
    public enum ObstacleType
    {
        Static,
        Rotating,
        Moving, // For future phases
        Breakable // For future phases
    }
}
```

#### ObstacleView.cs Requirements
- **Components**:
  - BoxCollider2D or PolygonCollider2D
  - SpriteRenderer
  - Optional: Outline effect for selected state

- **Interaction System**:
  ```csharp
  void OnMouseDown() // For tap detection
  void RotateObstacle(float targetAngle)
  IEnumerator SmoothRotation(float targetAngle)
  void UpdateRotationState()
  bool CanRotate()
  ```

- **Visual Feedback**:
  - Highlight on hover/touch
  - Smooth rotation animation (0.3 seconds)
  - Visual indicator for rotatable obstacles
  - Rotation preview (ghost image at next rotation position)

### 3.3 Input System

#### InputManager.cs Requirements
```csharp
namespace GravityDrop.Managers
{
    public class InputManager : MonoBehaviour
    {
        // Singleton pattern
        public static InputManager Instance;
        
        // Events
        public event System.Action<Vector2> OnTapDetected;
        public event System.Action<GameObject> OnObstacleTapped;
        
        // Configuration
        public LayerMask obstacleLayer;
        public float tapThreshold = 0.2f; // seconds
        
        // Methods to implement
        void DetectTap()
        GameObject GetObjectAtPosition(Vector2 position)
        bool IsValidTap(float touchDuration)
        void HandleObstacleInteraction(GameObject obstacle)
    }
}
```

### 3.4 Level Structure

#### LevelModel.cs
```csharp
namespace GravityDrop.Models
{
    [System.Serializable]
    public class LevelModel
    {
        public int levelId;
        public string levelName;
        public Vector2 ballSpawnPosition;
        public List<ObstacleData> obstacles;
        public TargetZoneData targetZone;
        public LevelBounds bounds;
        public float timeLimit = -1; // -1 for unlimited
        public int parRotations = 3; // optimal solution
    }
    
    [System.Serializable]
    public class ObstacleData
    {
        public Vector2 position;
        public float initialRotation;
        public ObstacleType type;
        public Vector2 size = Vector2.one;
    }
    
    [System.Serializable]
    public class TargetZoneData
    {
        public Vector2 position;
        public Vector2 size;
        public float successDelay = 0.5f;
    }
    
    [System.Serializable]
    public class LevelBounds
    {
        public float leftBound = -5f;
        public float rightBound = 5f;
        public float topBound = 10f;
        public float bottomBound = -10f;
    }
}
```

#### Target Zone Implementation
- **Components**:
  - BoxCollider2D (IsTrigger = true)
  - Visual indicator (pulsing effect)
  
- **Detection Logic**:
  ```csharp
  void OnTriggerEnter2D(Collider2D other)
  void OnTriggerStay2D(Collider2D other)
  bool ValidateSuccess(GameObject ball)
  void TriggerSuccessSequence()
  ```

---

## 4. GAME FLOW IMPLEMENTATION

### 4.1 GameManager.cs Core Structure

```csharp
namespace GravityDrop.Managers
{
    public class GameManager : MonoBehaviour
    {
        // Singleton
        public static GameManager Instance;
        
        // Game States
        public enum GameState
        {
            Initializing,
            Ready,
            Playing,
            Paused,
            Success,
            Failed
        }
        
        // Current State
        public GameState currentState;
        
        // References
        private GamePresenter gamePresenter;
        private LevelManager levelManager;
        private InputManager inputManager;
        
        // Core Methods
        void InitializeGame()
        void StartLevel()
        void RestartLevel()
        void OnLevelComplete()
        void OnLevelFailed()
        void PauseGame()
        void ResumeGame()
        void UpdateGameState(GameState newState)
    }
}
```

### 4.2 Game Presenter Pattern

```csharp
namespace GravityDrop.Presenters
{
    public class GamePresenter : MonoBehaviour
    {
        // Models
        private LevelModel currentLevel;
        private BallModel ballModel;
        private List<ObstacleModel> obstacleModels;
        
        // Views
        private GameView gameView;
        private BallView ballView;
        private List<ObstacleView> obstacleViews;
        
        // Methods
        public void InitializeLevel(LevelModel level)
        public void SpawnBall()
        public void SpawnObstacles()
        public void HandleBallState(BallState state)
        public void HandleObstacleRotation(int obstacleId)
        public void CleanupLevel()
    }
}
```

---

## 5. PHYSICS CONFIGURATION

### 5.1 Physics Materials Setup

#### Ball Physics Material
```yaml
BallPhysics.physicsMaterial2D:
  Friction: 0.2
  Bounciness: 0.6
```

#### Obstacle Physics Material
```yaml
ObstaclePhysics.physicsMaterial2D:
  Friction: 0.3
  Bounciness: 0.7
```

### 5.2 Collision Matrix Configuration

```
Layer Setup:
- Layer 6: Ball
- Layer 7: Obstacle
- Layer 8: TargetZone
- Layer 9: Boundary
- Layer 10: UI

Collision Matrix:
        Ball | Obstacle | Target | Boundary | UI
Ball     NO  |   YES    |  YES   |   YES    | NO
Obstacle NO  |    NO    |   NO   |    NO    | NO
Target   YES |    NO    |   NO   |    NO    | NO
Boundary YES |    NO    |   NO   |    NO    | NO
UI       NO  |    NO    |   NO   |    NO    | NO
```

---

## 6. TEST LEVEL SPECIFICATIONS

### 6.1 TestLevel.unity Scene Setup

```yaml
Scene Hierarchy:
- Main Camera
  - Position: (0, 0, -10)
  - Orthographic Size: 10
  - Background Color: #2C3E50

- GameManager (GameObject)
  - GameManager.cs
  - InputManager.cs
  - LevelManager.cs

- Level Container
  - Boundaries
    - LeftWall (x: -5.5)
    - RightWall (x: 5.5)
    - BottomKillZone (y: -11)
  
  - Spawn Point (0, 8, 0)
  
  - Obstacles Container
    - StaticObstacle_01 (0, 4, 0) rotation: 30°
    - RotatingObstacle_01 (2, 0, 0) rotation: 0°
    - StaticObstacle_02 (-2, -2, 0) rotation: -30°
  
  - TargetZone (0, -6, 0)
    - Size: (2, 1)
```

### 6.2 Test Scenarios

```csharp
Test Case 1: Basic Ball Physics
- Spawn ball at (0, 8)
- Ball should fall and accelerate
- Ball should bounce off obstacles
- Verify physics feels natural

Test Case 2: Obstacle Rotation
- Tap rotating obstacle
- Should rotate 45 degrees clockwise
- Rotation should be smooth (0.3s)
- Ball trajectory should change based on angle

Test Case 3: Win Condition
- Guide ball to target zone
- Ball must stay in zone for 0.5 seconds
- Success state should trigger
- Visual/audio feedback should play

Test Case 4: Fail Condition
- Ball falls below bottom boundary
- Fail state should trigger immediately
- Level should be restartable

Test Case 5: Input Validation
- Tap on non-rotatable obstacle (no rotation)
- Tap on empty space (no action)
- Rapid tapping (queue or ignore)
- Tap during ball fall (should work)
```

---

## 7. PERFORMANCE REQUIREMENTS

### Target Metrics:
- **Frame Rate**: Stable 60 FPS
- **Physics Update Rate**: 50 Hz (0.02 fixed timestep)
- **Input Response**: < 100ms
- **Memory Usage**: < 100MB RAM
- **Draw Calls**: < 20 per frame

### Optimization Requirements:
- Object pooling for frequently spawned objects
- Efficient collision detection (use appropriate collider types)
- Minimize physics calculations when ball is stationary
- LOD system not required for Phase 1

---

## 8. DELIVERABLE CHECKLIST

### Core Systems:
- [ ] Unity project with correct 2D settings
- [ ] Complete folder structure
- [ ] MVP-Manager architecture base classes

### Ball System:
- [ ] Ball prefab with physics components
- [ ] Ball spawn system
- [ ] Ball physics (gravity, bounce, friction)
- [ ] Ball state management
- [ ] Velocity limiting

### Obstacle System:
- [ ] Static obstacle prefab
- [ ] Rotating obstacle prefab
- [ ] Tap-to-rotate mechanism
- [ ] Smooth rotation animation
- [ ] Visual feedback for interaction

### Level System:
- [ ] Level boundary setup
- [ ] Target zone with detection
- [ ] Win condition detection
- [ ] Fail condition detection
- [ ] Level reset functionality

### Input System:
- [ ] Touch/click detection
- [ ] Obstacle selection
- [ ] Input validation
- [ ] Event system for inputs

### Game Flow:
- [ ] Game state management
- [ ] Level initialization
- [ ] Game loop (Ready → Playing → Success/Fail)
- [ ] Basic restart functionality

---

## 9. ACCEPTANCE CRITERIA

### Functional Requirements:
1. **Ball spawns and falls naturally under gravity**
   - Verified by visual inspection
   - Physics feels realistic and predictable

2. **Obstacles rotate exactly 45° when tapped**
   - Measurement: rotation.z % 45 == 0
   - Smooth animation completed in 0.3 seconds

3. **Ball bounces correctly off obstacles**
   - Angle of reflection appropriate
   - Energy loss realistic (based on bounciness)

4. **Target zone detection works reliably**
   - Ball triggers success after 0.5 seconds in zone
   - No false positives or negatives

5. **Game states transition correctly**
   - Ready → Playing on ball spawn
   - Playing → Success on target reached
   - Playing → Failed on out of bounds
   - Success/Failed → Ready on restart

### Technical Requirements:
1. **Code follows MVP-Manager pattern**
   - Clear separation of concerns
   - No direct View-Model communication
   - Presenters handle all logic

2. **No physics glitches**
   - No ball passing through obstacles
   - No infinite bounce scenarios
   - No stuck ball situations

3. **Consistent frame rate**
   - 60 FPS on development machine
   - No frame drops during normal gameplay

---

## 10. KNOWN LIMITATIONS (ACCEPTABLE FOR PHASE 1)

- No menu system (direct scene load)
- Placeholder graphics (basic shapes)
- No audio implementation
- No visual effects beyond basic
- No save system
- Single test level only
- No UI beyond debug text
- No optimization beyond basic

---

## 11. HANDOFF REQUIREMENTS

Upon Phase 1 completion, provide:

1. **Working Unity Project** with all source code
2. **Documentation** including:
   - Code comments for complex logic
   - List of any third-party assets used
   - Known issues or limitations
3. **Test Report** showing all test cases passed
4. **Video Demonstration** of core mechanics working
5. **Build** (Windows/Mac standalone for testing)

---

## 12. TECHNICAL NOTES

### Critical Implementation Details:

1. **Continuous Collision Detection**: Essential for preventing ball from passing through thin obstacles at high speeds

2. **Fixed Timestep**: Must be consistent for physics reproducibility across devices

3. **Input Layer Separation**: UI inputs must not interfere with game object interactions

4. **Transform vs Physics**: Always use Rigidbody2D methods for moving physics objects, never modify transform directly

5. **Rotation Clamping**: Ensure rotations stay within 0-360 range to prevent overflow issues

---

*This Phase 1 specification provides the complete foundation for the Gravity Drop MVP. Successful completion of these requirements will establish all core systems needed for Phase 2 level development.*