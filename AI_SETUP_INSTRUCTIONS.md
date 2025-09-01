# AI Training Environment Setup Instructions

## Quick Setup (Recommended)

### Step 1: Create the AI Testing GameObject
1. In Unity, create an empty GameObject and name it "AI_Testing_System"
2. Add the `QuickLevelTester` script to this GameObject

### Step 2: Assign Components in Inspector
On the **QuickLevelTester** component, you can either:

#### Option A: Leave Everything Empty (Auto-Setup)
- **Training Environment**: Leave empty (will auto-create)
- **Agent**: Leave empty (will auto-create)
- **Level To Test**: Assign your level ScriptableObject here
- **Number Of Attempts**: 10 (default)
- **Use Heuristic Mode**: Check this box (no ML training needed)

#### Option B: Manual Setup (More Control)
If you want more control, create the components manually:

1. Create GameObject "AI_Training_Environment"
   - Add `AITrainingEnvironment` script
   - In the Inspector:
     - **AI Agent**: Can leave empty (auto-creates)
     - **Optimizer**: Can leave empty (auto-creates)
     - **Analytics**: Can leave empty (auto-creates)

2. Create GameObject "AI_Agent"
   - Add `GravityDropAgent` script
   - Add `Unity.MLAgents.Policies.BehaviorParameters` component
   - Configure Behavior Parameters:
     - Behavior Name: "GravityDropAI"
     - Vector Observation Space Size: 53
     - Actions: Discrete, Branch 0 Size = 10

3. Ensure these GameObjects exist in your scene:
   - **GameManager** (with GameManager script)
   - **LevelManager** (with LevelManager script)
   - **GamePresenter** (with GamePresenter script)
   - **GameView** (with GameView script)

## Testing Your Level

### Simple Test (No Setup Required)
1. Select your level asset in Project window
2. Right-click on `QuickLevelTester` component
3. Select "Run Quick Test"

### What Each Field Does

**AITrainingEnvironment Inspector Fields:**
- **Training Configuration**
  - Training Levels: Leave empty (QuickLevelTester will set this)
  - Attempts Per Level: How many times to test each level
  - Randomize Level Order: For multiple levels
  - Level Switch Delay: Pause between levels

- **AI Agent**
  - Agent: Reference to GravityDropAgent (can leave empty)
  - Enable Continuous Training: For long training sessions
  - Max Total Episodes: Maximum attempts across all levels

- **Environment Settings**
  - Reset Level On Failure: Restart level after each failure
  - Use Physics Time Scale: Speed up testing
  - Training Time Scale: How fast to run (1 = normal, 3 = 3x speed)

- **Optimization** (Optional)
  - Optimizer: Leave empty (auto-creates if needed)
  - Enable Auto Optimization: Auto-adjust difficulty
  - Optimization Trigger Failures: When to optimize

- **Data Collection** (Optional)
  - Analytics: Leave empty (auto-creates if needed)
  - Save Training Data: Save results to file
  - Training Data Path: Where to save results

## Minimum Required Setup

The absolute minimum you need:
1. A GameObject with `QuickLevelTester` script
2. Your level ScriptableObject assigned to "Level To Test"
3. Click "Run Quick Test"

Everything else will be created automatically!

## Troubleshooting

### "Object reference not set" Error
- Make sure you have GameManager and LevelManager in your scene
- These are required for the game to work, not just AI testing

### "No level selected for testing"
- Assign a LevelData ScriptableObject to the "Level To Test" field

### AI Not Moving
- Make sure "Use Heuristic Mode" is checked
- This uses rule-based AI instead of trained ML model

### Nothing Happens
- Check Unity Console for errors
- Make sure you're in Play Mode
- Verify your level has obstacles and a target zone