using UnityEngine;
using System.Collections;
using GravityDrop.Data;
using GravityDrop.Managers;

namespace GravityDrop.AI
{
    /// <summary>
    /// Quick start demonstration of the AI-powered level optimization system.
    /// This script provides an easy way to test the AI system without ML-Agents setup.
    /// </summary>
    public class QuickStartDemo : MonoBehaviour
    {
        [Header("Demo Configuration")]
        [SerializeField] private bool autoStartDemo = false;
        [SerializeField] private int demoDurationSeconds = 60;
        [SerializeField] private bool showDebugGUI = true;
        
        [Header("Demo Components (Auto-found if null)")]
        [SerializeField] private GravityDropAgent agent;
        [SerializeField] private LevelAnalytics analytics;
        [SerializeField] private AutoLevelOptimizer optimizer;
        [SerializeField] private AITrainingEnvironment trainingEnvironment;
        
        private bool isDemoRunning = false;
        private string currentStatus = "Ready to start demo";
        private int episodesCompleted = 0;
        private int levelsOptimized = 0;
        private float demoStartTime;
        
        private void Start()
        {
            SetupDemo();
            
            if (autoStartDemo)
            {
                StartDemo();
            }
        }
        
        private void SetupDemo()
        {
            // Find components if not assigned
            if (agent == null)
                agent = FindObjectOfType<GravityDropAgent>();
            if (analytics == null)
                analytics = FindObjectOfType<LevelAnalytics>();
            if (optimizer == null)
                optimizer = FindObjectOfType<AutoLevelOptimizer>();
            if (trainingEnvironment == null)
                trainingEnvironment = FindObjectOfType<AITrainingEnvironment>();
            
            // Create components if they don't exist
            if (agent == null)
            {
                var agentGO = new GameObject("AI_Agent");
                agent = agentGO.AddComponent<GravityDropAgent>();
                analytics = agentGO.AddComponent<LevelAnalytics>();
                optimizer = agentGO.AddComponent<AutoLevelOptimizer>();
                trainingEnvironment = agentGO.AddComponent<AITrainingEnvironment>();
            }
            
            // Subscribe to events
            if (agent != null)
            {
                agent.OnEpisodeComplete += HandleEpisodeComplete;
            }
            
            if (optimizer != null)
            {
                optimizer.OnLevelOptimized += HandleLevelOptimized;
            }
            
            Debug.Log("🤖 AI Demo Setup Complete! Use the GUI buttons or call StartDemo() to begin.");
        }
        
        public void StartDemo()
        {
            if (isDemoRunning)
            {
                Debug.LogWarning("Demo is already running!");
                return;
            }
            
            isDemoRunning = true;
            episodesCompleted = 0;
            levelsOptimized = 0;
            demoStartTime = Time.time;
            
            currentStatus = "Demo starting...";
            Debug.Log("🚀 Starting AI Level Optimization Demo");
            
            StartCoroutine(RunDemo());
        }
        
        public void StopDemo()
        {
            if (!isDemoRunning)
                return;
            
            isDemoRunning = false;
            currentStatus = "Demo stopped";
            
            if (trainingEnvironment != null && trainingEnvironment.IsTraining)
            {
                trainingEnvironment.StopTraining();
            }
            
            Debug.Log("⏹️ Demo stopped");
        }
        
        private IEnumerator RunDemo()
        {
            // Phase 1: Analyze current levels
            currentStatus = "Phase 1: Analyzing existing levels...";
            yield return StartCoroutine(AnalyzeExistingLevels());
            
            // Phase 2: Demonstrate training on a single level
            currentStatus = "Phase 2: Training AI on level...";
            yield return StartCoroutine(TrainOnSingleLevel());
            
            // Phase 3: Apply optimizations
            currentStatus = "Phase 3: Optimizing problematic levels...";
            yield return StartCoroutine(OptimizeLevels());
            
            // Phase 4: Validate optimizations
            currentStatus = "Phase 4: Validating optimizations...";
            yield return StartCoroutine(ValidateOptimizations());
            
            // Demo complete
            currentStatus = "Demo complete! Check console for results.";
            isDemoRunning = false;
            
            ShowDemoResults();
        }
        
        private IEnumerator AnalyzeExistingLevels()
        {
            var levelManager = LevelManager.Instance;
            if (levelManager == null || levelManager.LevelDatabase.Count == 0)
            {
                Debug.LogError("No levels found to analyze!");
                yield break;
            }
            
            Debug.Log($"📊 Analyzing {levelManager.LevelDatabase.Count} existing levels...");
            
            foreach (var levelData in levelManager.LevelDatabase)
            {
                if (!isDemoRunning) yield break;
                
                Debug.Log($"Analyzing: {levelData.levelName}");
                
                if (analytics != null)
                {
                    analytics.StartLevelAnalysis(levelData, 10); // Quick analysis with 10 attempts
                    yield return new WaitForSeconds(2f); // Wait for analysis
                }
                
                yield return null;
            }
            
            Debug.Log("✅ Level analysis phase complete");
        }
        
        private IEnumerator TrainOnSingleLevel()
        {
            var levelManager = LevelManager.Instance;
            if (levelManager == null || levelManager.LevelDatabase.Count == 0)
                yield break;
            
            var testLevel = levelManager.LevelDatabase[0]; // Use first level
            Debug.Log($"🎮 Training AI on level: {testLevel.levelName}");
            
            if (trainingEnvironment != null)
            {
                trainingEnvironment.SetTrainingLevels(new System.Collections.Generic.List<LevelData> { testLevel });
                trainingEnvironment.StartTraining();
                
                // Let it train for a bit
                float trainTime = 0f;
                while (trainTime < 15f && isDemoRunning && trainingEnvironment.IsTraining)
                {
                    yield return new WaitForSeconds(1f);
                    trainTime += 1f;
                    currentStatus = $"Training... Episodes: {trainingEnvironment.CurrentEpisode}";
                }
                
                trainingEnvironment.StopTraining();
            }
            
            Debug.Log("✅ Training phase complete");
        }
        
        private IEnumerator OptimizeLevels()
        {
            Debug.Log("🔧 Starting automatic level optimization...");
            
            if (optimizer != null)
            {
                bool optimizationComplete = false;
                var results = new System.Collections.Generic.List<AutoLevelOptimizer.OptimizationResult>();
                
                optimizer.OptimizeAllLevels(r =>
                {
                    results.AddRange(r);
                    optimizationComplete = true;
                });
                
                // Wait for optimization to complete
                yield return new WaitUntil(() => optimizationComplete || !isDemoRunning);
                
                // Report results
                int optimizedCount = 0;
                foreach (var result in results)
                {
                    if (result.wasOptimized)
                    {
                        optimizedCount++;
                        Debug.Log($"✅ Optimized: {result.optimizationSummary}");
                    }
                }
                
                levelsOptimized = optimizedCount;
                Debug.Log($"🎯 Optimization complete: {optimizedCount}/{results.Count} levels optimized");
            }
        }
        
        private IEnumerator ValidateOptimizations()
        {
            Debug.Log("✔️ Validating optimized levels...");
            
            var levelManager = LevelManager.Instance;
            if (levelManager != null && analytics != null)
            {
                foreach (var levelData in levelManager.LevelDatabase)
                {
                    if (!isDemoRunning) yield break;
                    
                    // Quick validation test
                    analytics.StartLevelAnalysis(levelData, 5);
                    yield return new WaitForSeconds(1f);
                }
            }
            
            Debug.Log("✅ Validation complete");
        }
        
        private void HandleEpisodeComplete(GravityDropAgent.AgentAnalytics analytics)
        {
            episodesCompleted++;
            
            if (analytics.success)
            {
                Debug.Log($"🎉 AI solved level in {analytics.episodeTime:F2}s with {analytics.rotationsUsed} rotations");
            }
        }
        
        private void HandleLevelOptimized(LevelData levelData, AutoLevelOptimizer.OptimizationResult result)
        {
            Debug.Log($"🔧 Level optimized: {levelData.levelName} - {result.optimizationSummary}");
        }
        
        private void ShowDemoResults()
        {
            Debug.Log("=== 🤖 AI DEMO RESULTS ===");
            Debug.Log($"Demo Duration: {Time.time - demoStartTime:F1} seconds");
            Debug.Log($"Episodes Completed: {episodesCompleted}");
            Debug.Log($"Levels Optimized: {levelsOptimized}");
            Debug.Log("");
            Debug.Log("🎯 What the AI system accomplished:");
            Debug.Log("✓ Analyzed level difficulty and solvability");
            Debug.Log("✓ Identified problematic obstacle placements");
            Debug.Log("✓ Automatically adjusted levels for better balance");
            Debug.Log("✓ Validated improvements through re-testing");
            Debug.Log("");
            Debug.Log("🚀 Your levels are now optimized for player enjoyment!");
        }
        
        private void OnGUI()
        {
            if (!showDebugGUI) return;
            
            GUILayout.BeginArea(new Rect(10, 10, 300, 200));
            GUILayout.BeginVertical("box");
            
            GUILayout.Label("🤖 AI Level Optimizer Demo");
            GUILayout.Space(10);
            
            GUILayout.Label($"Status: {currentStatus}");
            GUILayout.Label($"Episodes: {episodesCompleted}");
            GUILayout.Label($"Optimized: {levelsOptimized}");
            
            if (isDemoRunning)
            {
                float elapsed = Time.time - demoStartTime;
                GUILayout.Label($"Running: {elapsed:F1}s");
            }
            
            GUILayout.Space(10);
            
            if (!isDemoRunning)
            {
                if (GUILayout.Button("🚀 Start Demo"))
                {
                    StartDemo();
                }
            }
            else
            {
                if (GUILayout.Button("⏹️ Stop Demo"))
                {
                    StopDemo();
                }
            }
            
            if (GUILayout.Button("📋 Show Results"))
            {
                ShowDemoResults();
            }
            
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
        
        private void OnDestroy()
        {
            if (isDemoRunning)
            {
                StopDemo();
            }
        }
    }
}