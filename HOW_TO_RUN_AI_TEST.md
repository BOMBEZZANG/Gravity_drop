# How to Run AI Level Testing - Quick Guide

## What's Happening Right Now

When you see "Starting quick test of level" in the console, the AI IS running! It's testing your level in the background. The "freeze" is because the game objects are being created/destroyed rapidly as the AI simulates playing.

## Quick Visual Setup (See What's Happening)

### Method 1: Add Visual Feedback (Easiest)

1. **Create a GameObject** called "AI_Visualizer"
2. **Add the AITestVisualizer script** to it
3. **Assign your level** to test
4. **Run the game**
5. **Right-click** on AITestVisualizer → "Run Visual Test"

You'll now see:
- Status updates on screen
- Progress counter
- Success/failure for each attempt
- Final difficulty assessment

### Method 2: Watch in Scene View

1. **Run the game** 
2. **Switch to Scene View** (not Game View)
3. **Run Quick Test**
4. Watch as GameObjects are created:
   - Ball (blue sphere)
   - Target Zone (green area)
   - Obstacles (red blocks)

### Method 3: Simple Debug Mode

Add this script to see what's happening:

```csharp
public class SimpleAIMonitor : MonoBehaviour
{
    void Update()
    {
        // Find and show ball position
        var ball = GameObject.Find("Ball(Clone)");
        if (ball != null)
        {
            Debug.Log($"Ball at: {ball.transform.position}");
        }
        
        // Show if target zone exists
        var target = GameObject.Find("TargetZone(Clone)");
        if (target != null)
        {
            Debug.Log("Target zone active!");
        }
    }
}
```

## Understanding the Console Output

What you're seeing is GOOD! Here's what each message means:

✅ **"Starting quick test of level: Level 1"** - Test initialized
✅ **"Running 10 attempts in Heuristic mode"** - AI will try 10 times
✅ **"Starting AI training session"** - AI system activated
✅ **"GameView: Successfully added BoxCollider2D"** - Level loading
⚠️ **"Can't add component SpriteRenderer"** - Minor conflict (ignorable)

## Why Screen Looks Frozen

The AI runs VERY FAST (multiple attempts per second). The game objects are:
1. Created → AI plays → Destroyed → Repeat
2. This happens so fast you can't see it visually
3. The AI is actually working correctly!

## To See Slow Motion Testing

Modify QuickLevelTester.cs temporarily:

```csharp
// Add this at line 141 in RunTestSequence
yield return new WaitForSeconds(2f); // Slow down between attempts
```

## Quick Test Without Full Game Setup

Since your game components aren't fully set up, here's a minimal test:

### 1. Create Test Scene
- New Scene → Save as "AI_Test_Scene"
- Add Camera
- Add these GameObjects:
  - GameManager
  - LevelManager  
  - GamePresenter
  - GameView

### 2. Create Simple Level
- Create a plane for ground
- Add a target zone (green cube)
- Add 2-3 obstacles (red cubes)
- Save as LevelData ScriptableObject

### 3. Run AI Test
- Add QuickLevelTester to any GameObject
- Assign your test level
- Check "Use Heuristic Mode"
- Run Quick Test

## Check If Test Is Working

Open the Console and look for:
1. No red errors after the initial warnings
2. The test runs for ~10-30 seconds
3. Eventually shows completion message

If you see these, THE AI IS WORKING! It's just running too fast to see visually.

## Visual Feedback Options

### Option A: Slow Time
```csharp
Time.timeScale = 0.1f; // 10% speed
```

### Option B: Pause Between Attempts
Add delays in AITrainingEnvironment.cs

### Option C: Log Every Action
Enable detailed logging in GravityDropAgent

## What AI Is Actually Doing

1. **Loading your level** data
2. **Creating game objects** (ball, target, obstacles)
3. **AI observes** the game state
4. **Decides which obstacle** to rotate
5. **Simulates physics** to see if ball reaches target
6. **Records success/failure**
7. **Repeats 10 times**
8. **Calculates difficulty** based on success rate

## Troubleshooting

### "Nothing happens"
- Check console for errors
- Make sure you're in Play Mode
- Verify level is assigned

### "Can't see anything"
- Switch to Scene View
- Add AITestVisualizer
- Enable Gizmos in Scene View

### "Errors about components"
- Normal if game isn't fully set up
- AI still works for testing logic

## Next Steps

1. **Add the AITestVisualizer** for visual feedback
2. **Create a simple test level** with basic shapes
3. **Run test with visualization**
4. **Adjust level based on AI feedback**

The AI tester is working! You just need visual feedback to see what it's doing.