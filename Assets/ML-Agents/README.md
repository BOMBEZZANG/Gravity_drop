# 🤖 Gravity Drop AI System - ML-Agents Integration

This system uses Unity ML-Agents to automatically test levels and optimize them for balanced gameplay using AI-driven analysis.

## 🚀 Setup Instructions

### 1. Install Unity ML-Agents

```bash
# Install ML-Agents Python package
pip install mlagents==0.30.0

# Install Unity ML-Agents Package
# In Unity: Window > Package Manager > Add package from git URL:
# https://github.com/Unity-Technologies/ml-agents.git?path=com.unity.ml-agents
```

### 2. Setup Training Environment

1. **Create Training Scene:**
   - Create a new scene called "AI_Training"
   - Add the following GameObjects:
     ```
     AI_Training (Scene)
     ├── GameManager (with GameManager script)
     ├── LevelManager (with LevelManager script) 
     ├── GamePresenter (with GamePresenter script)
     ├── GameView (with GameView script)
     └── AI_Agent (with all AI scripts)
     ```

2. **Configure AI Agent GameObject:**
   ```csharp
   AI_Agent:
   ├── GravityDropAgent (ML-Agent)
   ├── LevelAnalytics (Data collection)
   ├── AutoLevelOptimizer (Level adjustment)
   ├── AITrainingEnvironment (Training manager)
   └── Decision Requester (ML-Agents component)
   ```

3. **Setup Decision Requester:**
   - Add "Decision Requester" component to AI_Agent
   - Set "Decision Period" to 5 (agent decides every 5 frames)
   - Set "Take Actions Between Decisions" to true

### 3. Configure Behavior Parameters

1. **Add Behavior Parameters component** to AI_Agent:
   ```
   Behavior Name: GravityDropAgent
   Behavior Type: Default
   Team ID: 0
   Use Child Sensors: true
   
   Observations:
   - Vector Observation Space: 53
   - Stacked Vectors: 1
   
   Actions:
   - Continuous Actions: 0
   - Discrete Actions: 10 (max obstacles to choose from)
   ```

## 🎮 How to Use the AI System

### Method 1: Manual Testing

1. **Open AI Training scene**
2. **Play the scene in Unity**
3. **Right-click on AI Agent > Start Training** (Inspector context menu)
4. **Watch the AI learn to solve levels**
5. **Check console for optimization results**

### Method 2: Full ML-Agents Training

1. **Build the training scene:**
   ```bash
   # Build Unity project with AI Training scene
   # File > Build Settings > Add AI_Training scene > Build
   ```

2. **Start training with ML-Agents:**
   ```bash
   cd /path/to/Gravity_Drop
   mlagents-learn Assets/ML-Agents/config.yaml --run-id=gravity_drop_training
   ```

3. **Monitor training:**
   ```bash
   # Open TensorBoard to monitor training progress
   tensorboard --logdir=results
   ```

### Method 3: Level Optimization Only

```csharp
// In code or Inspector context menu:
var optimizer = FindObjectOfType<AutoLevelOptimizer>();
optimizer.OptimizeAllLevels(results => {
    Debug.Log($"Optimized {results.Count} levels");
});
```

## 📊 Understanding the AI Analysis

### Performance Metrics

The AI provides these key metrics for each level:

- **Success Rate**: Percentage of times AI solves the level (target: 60-80%)
- **Average Time**: Time taken to complete successful attempts
- **Average Rotations**: Number of obstacle rotations needed
- **Difficulty Score**: 0-1 scale based on AI performance
- **Problem Areas**: Specific locations where AI gets stuck

### Problem Types Detected

1. **Stuck Zones**: Areas where ball gets permanently stuck
   - *Solution*: Move nearby obstacles or add escape routes

2. **Unreachable Target**: Target zone cannot be reached
   - *Solution*: Add rotatable obstacles or resize target

3. **Too Complex**: Requires too many rotations to solve
   - *Solution*: Simplify obstacle layout or reduce count

4. **Too Easy**: AI solves every time with minimal effort
   - *Solution*: Add obstacles or reduce target size

### Automatic Optimizations Applied

The system automatically applies these fixes:

- **Repositions obstacles** away from stuck zones
- **Makes obstacles rotatable** when paths are blocked
- **Adjusts target zone size** for better balance
- **Removes excess obstacles** to reduce complexity
- **Optimizes obstacle spacing** for better gameplay

## 🎯 Best Practices

### Level Design Guidelines

1. **Always have at least one rotatable obstacle**
2. **Ensure obstacles can create alternate paths when rotated**
3. **Keep obstacle density reasonable (5-7 obstacles max)**
4. **Test with AI before releasing to players**

### Training Tips

1. **Start with easier levels** to help AI learn basic concepts
2. **Use curriculum learning** to gradually increase difficulty  
3. **Monitor success rates** - aim for 60-80% for balanced levels
4. **Run 50+ episodes per level** for reliable statistics

### Optimization Workflow

```mermaid
graph TD
    A[Create Level] --> B[Run AI Analysis]
    B --> C{Success Rate OK?}
    C -->|Yes| D[Level Ready]
    C -->|No| E[Auto-Optimize]
    E --> F[Re-analyze]
    F --> G{Improved?}
    G -->|Yes| D
    G -->|No| H[Manual Review Needed]
```

## 🛠️ Troubleshooting

### Common Issues

**Problem**: AI agent not taking actions
- *Solution*: Check Decision Requester is enabled and configured
- *Solution*: Verify Behavior Parameters match config.yaml

**Problem**: Training very slow
- *Solution*: Reduce screen resolution in config.yaml
- *Solution*: Increase time_scale for faster physics

**Problem**: AI never succeeds
- *Solution*: Start with simpler levels (no obstacles)
- *Solution*: Check level bounds include both spawn and target

**Problem**: Optimization not working
- *Solution*: Ensure AutoLevelOptimizer is attached to AI Agent
- *Solution*: Check target success rate is realistic (0.6-0.8)

### Debug Commands

```csharp
// In Unity Console:
// Validate single level
levelData.ValidateFromContextMenu();

// Optimize single level  
levelData.AutoFixFromContextMenu();

// Generate test levels
levelManager.GenerateTestLevelsFromMenu();

// Start AI analysis
aiEnvironment.StartTrainingFromMenu();
```

## 📈 Expected Results

After training, you should see:

- **Balanced Levels**: 60-80% success rate across difficulty levels
- **No Unsolvable Levels**: AI can solve all levels with enough attempts
- **Appropriate Difficulty Curve**: Easy → Medium → Hard progression
- **Elimination of Stuck Zones**: No areas where players get permanently stuck
- **Optimal Obstacle Placement**: Challenges that feel fair and solvable

## 🔮 Advanced Features

### Curriculum Learning

The system supports progressive difficulty:
1. Train on easy levels first
2. Gradually introduce harder mechanics
3. Adapt to player skill progression

### Multi-Agent Training

You can train multiple AI agents with different skill levels:
- **Novice AI**: Represents new players
- **Average AI**: Represents typical players
- **Expert AI**: Represents skilled players

### Real-Time Adaptation

The system can adapt levels during gameplay:
- Monitor player performance
- Adjust obstacle positions dynamically
- Maintain optimal challenge level

---

**Ready to create perfectly balanced levels?** 🎮✨

Follow the setup instructions above and let the AI help you create the best possible player experience!