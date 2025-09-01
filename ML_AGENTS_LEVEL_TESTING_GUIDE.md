# ML-Agents Level Testing Guide for Gravity Drop

## Overview
This guide explains how to use Unity ML-Agents to automatically test and validate your level designs in Gravity Drop. The AI agent will simulate playing through your levels to identify difficulty issues, impossible scenarios, and optimal solutions.

## System Architecture

### Core Components

1. **GravityDropAgent** (`Assets/Scripts/AI/GravityDropAgent.cs`)
   - The ML-Agents brain that controls the AI player
   - Observes: ball position/velocity, target zone, obstacles, game state
   - Actions: Selects which obstacle to rotate
   - Rewards: Success, progress toward target, penalties for failures

2. **AITrainingEnvironment** (`Assets/Scripts/AI/AITrainingEnvironment.cs`)
   - Manages the training/testing process
   - Loads levels sequentially or randomly
   - Collects performance data
   - Triggers level optimization when needed

3. **LevelAnalytics** (`Assets/Scripts/AI/LevelAnalytics.cs`)
   - Tracks AI performance metrics
   - Records failure points and success rates
   - Generates difficulty assessments

4. **AutoLevelOptimizer** (`Assets/Scripts/AI/AutoLevelOptimizer.cs`)
   - Automatically adjusts level parameters based on AI performance
   - Makes levels easier/harder to achieve target difficulty

## Setup Instructions

### Step 1: Scene Setup

1. Create a new scene called "AI_Training_Scene"
2. Add the following GameObjects:

```
AI_Training_Scene
├── GameManager (with GameManager.cs)
├── LevelManager (with LevelManager.cs)
├── GamePresenter (with GamePresenter.cs)
├── GameView (with GameView.cs)
│   ├── Ball (with BallView.cs)
│   ├── TargetZone (with TargetZoneView.cs)
│   └── Obstacles (container)
└── AI_Training_System
    ├── GravityDropAgent (with GravityDropAgent.cs)
    ├── AITrainingEnvironment (with AITrainingEnvironment.cs)
    ├── LevelAnalytics (with LevelAnalytics.cs)
    └── AutoLevelOptimizer (with AutoLevelOptimizer.cs)
```

### Step 2: Configure the Agent

On the GravityDropAgent GameObject:

1. Add **Behavior Parameters** component:
   - Behavior Name: `GravityDropAI`
   - Vector Observation Space Size: `53`
   - Actions: Discrete, Size = 1, Branch 0 Size = 10 (max obstacles)
   
2. Add **Decision Requester** component:
   - Decision Period: `5` (makes decision every 5 fixed updates)
   - Take Actions Between Decisions: `true`

3. Configure Agent Settings:
   ```
   Max Episode Time: 30
   Rotation Cooldown: 0.5
   Success Reward: 1.0
   Rotation Penalty: -0.01
   Progress Reward: 0.1
   Stuck Penalty: -0.05
   ```

### Step 3: Configure Training Environment

On the AITrainingEnvironment:

1. Add your level ScriptableObjects to `Training Levels` list
2. Configure settings:
   ```
   Attempts Per Level: 50
   Randomize Level Order: true
   Level Switch Delay: 1.0
   Enable Continuous Training: false
   Max Total Episodes: 1000
   Reset Level On Failure: true
   Training Time Scale: 3.0 (3x speed)
   ```

3. Enable optimization:
   ```
   Enable Auto Optimization: true
   Optimization Trigger Failures: 10
   Save Training Data: true
   ```

## Running Level Tests

### Method 1: Inference Mode (Quick Testing)

This is for testing levels with a pre-trained AI or heuristic behavior:

```csharp
// In Unity Editor or Runtime
public class LevelTester : MonoBehaviour
{
    public AITrainingEnvironment trainingEnv;
    public LevelData levelToTest;
    
    void Start()
    {
        // Set up single level test
        trainingEnv.trainingLevels.Clear();
        trainingEnv.trainingLevels.Add(levelToTest);
        trainingEnv.attemptsPerLevel = 10;
        trainingEnv.enableContinuousTraining = false;
        
        // Start testing
        trainingEnv.StartTraining();
    }
}
```

### Method 2: Training Mode (Full ML Training)

1. Create a training configuration file
2. Train the agent using Python ML-Agents
3. Use the trained model to test levels

### Method 3: Heuristic Mode (No Training Required)

For immediate testing without ML training, implement a heuristic:

```csharp
public override void Heuristic(in ActionBuffers actionsOut)
{
    var discreteActions = actionsOut.DiscreteActions;
    
    // Simple heuristic: rotate obstacles that would help ball reach target
    if (currentBall != null && targetZone != null)
    {
        Vector2 ballToTarget = targetZone.transform.position - currentBall.Position;
        
        // Find best obstacle to rotate
        int bestObstacle = 0;
        float bestScore = float.MinValue;
        
        for (int i = 0; i < rotatableObstacles.Count; i++)
        {
            // Calculate score based on obstacle position relative to ball path
            float score = CalculateObstacleScore(rotatableObstacles[i], ballToTarget);
            if (score > bestScore)
            {
                bestScore = score;
                bestObstacle = i;
            }
        }
        
        discreteActions[0] = bestObstacle;
    }
}
```

## Training Configuration

Create `config/gravity_drop_config.yaml`:

```yaml
behaviors:
  GravityDropAI:
    trainer_type: ppo
    hyperparameters:
      batch_size: 128
      buffer_size: 2048
      learning_rate: 0.0003
      beta: 0.01
      epsilon: 0.2
      lambd: 0.95
      num_epoch: 3
      learning_rate_schedule: linear
    network_settings:
      normalize: true
      hidden_units: 256
      num_layers: 2
      vis_encode_type: simple
    reward_signals:
      extrinsic:
        gamma: 0.99
        strength: 1.0
    max_steps: 500000
    time_horizon: 64
    summary_freq: 10000
```

## Running ML-Agents Training

1. **Install ML-Agents Python package:**
   ```bash
   pip install mlagents==0.30.0
   ```

2. **Start training:**
   ```bash
   mlagents-learn config/gravity_drop_config.yaml --run-id=GravityDrop_v1
   ```

3. **In Unity:**
   - Press Play in the AI_Training_Scene
   - The agent will connect to the Python trainer
   - Watch as the AI learns to solve levels

4. **Monitor training:**
   ```bash
   tensorboard --logdir results
   ```

## Analyzing Results

### Performance Metrics

The system tracks:
- **Success Rate**: Percentage of successful level completions
- **Average Completion Time**: How quickly the AI solves levels
- **Rotation Efficiency**: Average rotations used vs par
- **Failure Points**: Common locations where AI gets stuck
- **Difficulty Score**: Estimated difficulty based on AI performance

### Reading Analytics Data

```csharp
// Access analytics after training
var analytics = GetComponent<LevelAnalytics>();
var levelData = analytics.GetLevelPerformanceData("Level_1");

Debug.Log($"Success Rate: {levelData.successRate:P}");
Debug.Log($"Average Time: {levelData.averageCompletionTime:F2}s");
Debug.Log($"Common Failure: {levelData.mostCommonFailureReason}");
```

### Level Validation Report

After testing, check the generated report:

```
Assets/Data/Training/training_session_[id].json
```

Contains:
- Per-level success rates
- Failure analysis
- Suggested improvements
- Difficulty assessments

## Workflow for Level Designers

### 1. Create New Level
Design your level in the Unity Editor using LevelData ScriptableObjects

### 2. Quick Validation
```csharp
[ContextMenu("Quick AI Test")]
public void QuickAITest()
{
    var tester = FindObjectOfType<AITrainingEnvironment>();
    tester.trainingLevels = new List<LevelData> { this };
    tester.attemptsPerLevel = 10;
    tester.StartTraining();
}
```

### 3. Analyze Results
- If success rate < 10%: Level might be too hard or impossible
- If success rate > 90%: Level might be too easy
- If avg rotations >> par: Consider adjusting par value
- Check failure points for unintended difficulty spikes

### 4. Auto-Optimize (Optional)
Let the system automatically adjust:
```csharp
optimizer.OptimizeLevel(levelData, targetSuccessRate: 0.5f);
```

### 5. Iterate
Based on AI feedback, adjust:
- Obstacle positions
- Target zone size
- Time limits
- Number of rotatable obstacles

## Best Practices

1. **Start Simple**: Test with basic levels first to ensure AI works
2. **Batch Testing**: Test multiple levels overnight for comprehensive data
3. **Version Control**: Save AI test results with level versions
4. **Difficulty Curve**: Use AI to validate progression across level sets
5. **Edge Cases**: AI helps find exploits or unintended solutions

## Troubleshooting

### AI Not Learning
- Check observation space matches expected size (53)
- Verify rewards are being given correctly
- Ensure Decision Requester is configured
- Check Python trainer is running

### Levels Always Fail
- Verify level is actually solvable manually
- Check physics settings match gameplay
- Ensure obstacles are properly configured as rotatable
- Review reward/penalty balance

### Performance Issues
- Reduce Training Time Scale if physics becomes unstable
- Limit simultaneous training environments
- Use inference mode for quick tests instead of full training

## Advanced Features

### Custom Rewards
Modify `GravityDropAgent.cs` to add level-specific rewards:

```csharp
// Reward for getting closer to target
float currentDistance = Vector2.Distance(ballPos, targetPos);
if (currentDistance < closestDistanceToTarget)
{
    AddReward(progressReward * (closestDistanceToTarget - currentDistance));
    closestDistanceToTarget = currentDistance;
}
```

### Multi-Agent Training
Train multiple agents simultaneously on different levels for faster data collection.

### Curriculum Learning
Start with easy levels and gradually increase difficulty:

```yaml
environment_parameters:
  level_difficulty:
    curriculum:
      - name: Easy
        completion_criteria:
          measure: reward
          min_lesson_length: 100
          threshold: 0.7
        value: 0.0
      - name: Medium
        completion_criteria:
          measure: reward
          min_lesson_length: 100
          threshold: 0.7
        value: 1.0
      - name: Hard
        value: 2.0
```

## Conclusion

ML-Agents provides powerful automated testing for your Gravity Drop levels. Use it to:
- Validate level solvability
- Find optimal solutions
- Identify difficulty issues
- Generate player behavior data
- Auto-balance gameplay

The AI tester complements human playtesting by providing consistent, data-driven feedback on level design quality.