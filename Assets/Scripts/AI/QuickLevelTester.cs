using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using GravityDrop.Data;
using Unity.MLAgents;

namespace GravityDrop.AI
{
    public class QuickLevelTester : MonoBehaviour
    {
        [Header("Quick Test Settings")]
        [SerializeField] private AITrainingEnvironment trainingEnvironment;
        [SerializeField] private GravityDropAgent agent;
        [SerializeField] public LevelData levelToTest;
        [SerializeField] public int numberOfAttempts = 10;
        [SerializeField] public bool useHeuristicMode = true;
        
        [Header("Test Results")]
        [SerializeField] private int successCount = 0;
        [SerializeField] private int failureCount = 0;
        [SerializeField] private float averageCompletionTime = 0f;
        [SerializeField] private List<string> failureReasons = new List<string>();
        
        private List<float> completionTimes = new List<float>();
        private bool isTestRunning = false;
        
        private void Start()
        {
            SetupComponents();
        }
        
        private void SetupComponents()
        {
            if (trainingEnvironment == null)
            {
                trainingEnvironment = FindObjectOfType<AITrainingEnvironment>();
                if (trainingEnvironment == null)
                {
                    // Try to create one
                    GameObject envGO = GameObject.Find("AI_Training_System");
                    if (envGO == null)
                    {
                        envGO = new GameObject("AI_Training_System");
                    }
                    trainingEnvironment = envGO.GetComponent<AITrainingEnvironment>();
                    if (trainingEnvironment == null)
                    {
                        trainingEnvironment = envGO.AddComponent<AITrainingEnvironment>();
                    }
                }
            }
                
            if (agent == null)
            {
                agent = FindObjectOfType<GravityDropAgent>();
                if (agent == null)
                {
                    // Try to create one
                    GameObject agentGO = GameObject.Find("GravityDropAgent");
                    if (agentGO == null)
                    {
                        agentGO = new GameObject("GravityDropAgent");
                    }
                    agent = agentGO.GetComponent<GravityDropAgent>();
                    if (agent == null)
                    {
                        agent = agentGO.AddComponent<GravityDropAgent>();
                    }
                }
            }
        }
        
        [ContextMenu("Run Quick Test")]
        public void RunQuickTest()
        {
            // Ensure components are set up
            SetupComponents();
            
            if (levelToTest == null)
            {
                Debug.LogError("No level selected for testing!");
                return;
            }
            
            if (isTestRunning)
            {
                Debug.LogWarning("Test already in progress!");
                return;
            }
            
            if (trainingEnvironment == null || agent == null)
            {
                Debug.LogError("QuickLevelTester: Required components not found! Please ensure AITrainingEnvironment and GravityDropAgent exist in the scene.");
                return;
            }
            
            StartCoroutine(RunTestSequence());
        }
        
        private IEnumerator RunTestSequence()
        {
            isTestRunning = true;
            ResetTestResults();
            
            Debug.Log($"Starting quick test of level: {levelToTest.levelName}");
            Debug.Log($"Running {numberOfAttempts} attempts in {(useHeuristicMode ? "Heuristic" : "AI")} mode");
            
            // Double-check components before proceeding
            if (trainingEnvironment == null || agent == null)
            {
                Debug.LogError("Components became null during test sequence!");
                isTestRunning = false;
                yield break;
            }
            
            // Configure training environment for single level testing
            trainingEnvironment.ClearTrainingLevels();
            trainingEnvironment.AddTrainingLevel(levelToTest);
            trainingEnvironment.SetAttemptsPerLevel(numberOfAttempts);
            trainingEnvironment.SetContinuousTraining(false);
            trainingEnvironment.SetRandomizeLevelOrder(false);
            
            // Set agent mode
            if (useHeuristicMode)
            {
                var behaviorParams = agent.GetComponent<Unity.MLAgents.Policies.BehaviorParameters>();
                if (behaviorParams != null)
                {
                    behaviorParams.BehaviorType = Unity.MLAgents.Policies.BehaviorType.HeuristicOnly;
                }
            }
            
            // Subscribe to events
            agent.OnEpisodeComplete += HandleEpisodeComplete;
            
            // Start the test
            trainingEnvironment.StartTraining();
            
            // Wait for completion
            while (trainingEnvironment.IsTraining && (successCount + failureCount) < numberOfAttempts)
            {
                yield return new WaitForSeconds(0.5f);
            }
            
            // Stop training
            trainingEnvironment.StopTraining();
            
            // Unsubscribe from events
            agent.OnEpisodeComplete -= HandleEpisodeComplete;
            
            // Display results
            DisplayTestResults();
            
            isTestRunning = false;
        }
        
        private void HandleEpisodeComplete(GravityDropAgent.AgentAnalytics analytics)
        {
            if (analytics.success)
            {
                successCount++;
                completionTimes.Add(analytics.episodeTime);
            }
            else
            {
                failureCount++;
                if (analytics.failures != null && analytics.failures.Count > 0)
                {
                    foreach (var failure in analytics.failures)
                    {
                        if (!string.IsNullOrEmpty(failure.reason))
                            failureReasons.Add(failure.reason);
                    }
                }
            }
            
            // Update average completion time
            if (completionTimes.Count > 0)
            {
                float total = 0f;
                foreach (float time in completionTimes)
                    total += time;
                averageCompletionTime = total / completionTimes.Count;
            }
        }
        
        private void ResetTestResults()
        {
            successCount = 0;
            failureCount = 0;
            averageCompletionTime = 0f;
            completionTimes.Clear();
            failureReasons.Clear();
        }
        
        private void DisplayTestResults()
        {
            Debug.Log("========== LEVEL TEST RESULTS ==========");
            Debug.Log($"Level: {levelToTest.levelName}");
            Debug.Log($"Attempts: {numberOfAttempts}");
            Debug.Log($"Success Rate: {(float)successCount / numberOfAttempts:P1} ({successCount}/{numberOfAttempts})");
            
            if (successCount > 0)
            {
                Debug.Log($"Average Completion Time: {averageCompletionTime:F2} seconds");
                Debug.Log($"Par Rotations: {levelToTest.parRotations}");
            }
            
            if (failureCount > 0)
            {
                Debug.Log($"Failures: {failureCount}");
                if (failureReasons.Count > 0)
                {
                    Debug.Log("Common failure reasons:");
                    var reasonCounts = new Dictionary<string, int>();
                    foreach (string reason in failureReasons)
                    {
                        if (reasonCounts.ContainsKey(reason))
                            reasonCounts[reason]++;
                        else
                            reasonCounts[reason] = 1;
                    }
                    
                    foreach (var kvp in reasonCounts)
                    {
                        Debug.Log($"  - {kvp.Key}: {kvp.Value} times");
                    }
                }
            }
            
            // Difficulty assessment
            string difficultyAssessment = AssessDifficulty();
            Debug.Log($"Difficulty Assessment: {difficultyAssessment}");
            Debug.Log("========================================");
        }
        
        private string AssessDifficulty()
        {
            float successRate = (float)successCount / numberOfAttempts;
            
            if (successRate == 0)
                return "IMPOSSIBLE - Level may be unsolvable";
            else if (successRate < 0.1f)
                return "EXTREMELY HARD - Consider making it easier";
            else if (successRate < 0.3f)
                return "VERY HARD - Good for expert players";
            else if (successRate < 0.5f)
                return "HARD - Challenging but fair";
            else if (successRate < 0.7f)
                return "MEDIUM - Well balanced";
            else if (successRate < 0.9f)
                return "EASY - Good for beginners";
            else
                return "VERY EASY - Consider adding challenge";
        }
        
        [ContextMenu("Test All Levels")]
        public void TestAllLevels()
        {
            StartCoroutine(TestAllLevelsSequence());
        }
        
        private IEnumerator TestAllLevelsSequence()
        {
            var allLevels = Resources.LoadAll<LevelData>("Levels");
            Debug.Log($"Found {allLevels.Length} levels to test");
            
            foreach (var level in allLevels)
            {
                levelToTest = level;
                yield return StartCoroutine(RunTestSequence());
                yield return new WaitForSeconds(2f); // Pause between levels
            }
            
            Debug.Log("All levels tested!");
        }
    }
}