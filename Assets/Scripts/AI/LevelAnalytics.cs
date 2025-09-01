using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using GravityDrop.Data;
using GravityDrop.Models;

namespace GravityDrop.AI
{
    [System.Serializable]
    public class LevelPerformanceData
    {
        public string levelId;
        public string levelName;
        public int totalAttempts;
        public int successfulAttempts;
        public float averageTime;
        public float averageRotations;
        public List<Vector2> commonFailurePoints;
        public List<string> commonFailureReasons;
        public float difficultyScore; // 0-1, based on AI performance
        public DateTime lastTested;
        
        [Header("Detailed Analytics")]
        public float successRate => totalAttempts > 0 ? (float)successfulAttempts / totalAttempts : 0f;
        public bool isUnsolvable => totalAttempts >= 50 && successRate < 0.05f;
        public bool isTooEasy => successRate > 0.95f && averageRotations < 1f;
        public bool isWellBalanced => successRate >= 0.6f && successRate <= 0.8f;
        
        public List<ProblemArea> problemAreas = new List<ProblemArea>();
    }
    
    [System.Serializable]
    public struct ProblemArea
    {
        public Vector2 center;
        public float radius;
        public string problemType; // "stuck", "unreachable", "too_complex"
        public int occurrenceCount;
        public List<int> affectedObstacles; // Indices of obstacles causing this problem
        public string suggestedFix;
    }
    
    public class LevelAnalytics : MonoBehaviour
    {
        [Header("Analytics Settings")]
        [SerializeField] private int minAttemptsForAnalysis = 20;
        [SerializeField] private int maxAttemptsPerLevel = 100;
        [SerializeField] private float stuckThreshold = 2f; // seconds
        [SerializeField] private float proximityThreshold = 1f; // units
        
        [Header("Problem Detection")]
        [SerializeField] private int minOccurrencesForProblem = 3;
        [SerializeField] private bool enableAutoSaving = true;
        [SerializeField] private string analyticsPath = "Assets/Data/Analytics/";
        
        private Dictionary<string, LevelPerformanceData> levelPerformance = new Dictionary<string, LevelPerformanceData>();
        private GravityDropAgent agent;
        
        public System.Action<LevelPerformanceData> OnLevelAnalysisComplete;
        public System.Action<string, List<ProblemArea>> OnProblemsDetected;
        
        private void Awake()
        {
            agent = GetComponent<GravityDropAgent>();
            if (agent != null)
            {
                agent.OnEpisodeComplete += ProcessAgentAnalytics;
            }
            
            LoadExistingAnalytics();
        }

        public void StartLevelAnalysis(LevelData levelData, int numberOfAttempts = 50)
        {
            if (levelData == null)
            {
                Debug.LogError("Cannot analyze null level data");
                return;
            }
            
            string levelId = GetLevelId(levelData);
            
            // Initialize or reset performance data
            if (!levelPerformance.ContainsKey(levelId))
            {
                levelPerformance[levelId] = new LevelPerformanceData
                {
                    levelId = levelId,
                    levelName = levelData.levelName,
                    commonFailurePoints = new List<Vector2>(),
                    commonFailureReasons = new List<string>(),
                    problemAreas = new List<ProblemArea>()
                };
            }
            
            var performance = levelPerformance[levelId];
            performance.lastTested = DateTime.Now;
            
            Debug.Log($"Starting AI analysis of level: {levelData.levelName} ({numberOfAttempts} attempts)");
            
            // The AI agent will automatically run episodes and call ProcessAgentAnalytics
            StartCoroutine(RunAnalysisSession(levelId, numberOfAttempts));
        }
        
        private System.Collections.IEnumerator RunAnalysisSession(string levelId, int targetAttempts)
        {
            var performance = levelPerformance[levelId];
            int startingAttempts = performance.totalAttempts;
            
            // Wait for analysis to complete
            while (performance.totalAttempts - startingAttempts < targetAttempts)
            {
                yield return new WaitForSeconds(1f);
                
                // Safety timeout
                if (Time.time > 300f) // 5 minutes max
                {
                    Debug.LogWarning($"Analysis session timed out for level {levelId}");
                    break;
                }
            }
            
            // Analyze results and detect problems
            AnalyzeLevelPerformance(levelId);
            
            OnLevelAnalysisComplete?.Invoke(performance);
            
            if (enableAutoSaving)
            {
                SaveAnalytics();
            }
        }

        private void ProcessAgentAnalytics(GravityDropAgent.AgentAnalytics analytics)
        {
            // Get current level ID (you'll need to implement this based on your game flow)
            string levelId = GetCurrentLevelId();
            if (string.IsNullOrEmpty(levelId))
                return;
            
            if (!levelPerformance.ContainsKey(levelId))
                return;
                
            var performance = levelPerformance[levelId];
            
            // Update basic statistics
            performance.totalAttempts++;
            if (analytics.success)
            {
                performance.successfulAttempts++;
            }
            
            // Update averages
            performance.averageTime = UpdateRunningAverage(performance.averageTime, analytics.episodeTime, performance.totalAttempts);
            performance.averageRotations = UpdateRunningAverage(performance.averageRotations, analytics.rotationsUsed, performance.totalAttempts);
            
            // Collect failure data
            foreach (var failure in analytics.failures)
            {
                performance.commonFailurePoints.Add(failure.ballPosition);
                performance.commonFailureReasons.Add(failure.reason);
            }
            
            // Update difficulty score (inverse of success rate with time factor)
            performance.difficultyScore = CalculateDifficultyScore(performance);
            
            Debug.Log($"Level {levelId} - Attempt {performance.totalAttempts}: " +
                     $"Success: {analytics.success}, Time: {analytics.episodeTime:F2}s, " +
                     $"Rotations: {analytics.rotationsUsed}, Success Rate: {performance.successRate:F2}");
        }
        
        private void AnalyzeLevelPerformance(string levelId)
        {
            if (!levelPerformance.ContainsKey(levelId))
                return;
                
            var performance = levelPerformance[levelId];
            
            if (performance.totalAttempts < minAttemptsForAnalysis)
            {
                Debug.Log($"Not enough attempts for analysis ({performance.totalAttempts}/{minAttemptsForAnalysis})");
                return;
            }
            
            // Clear previous problem areas
            performance.problemAreas.Clear();
            
            // Detect stuck zones
            DetectStuckZones(performance);
            
            // Detect unreachable areas
            DetectUnreachableAreas(performance);
            
            // Detect complexity issues
            DetectComplexityIssues(performance);
            
            // Generate suggestions
            GenerateSuggestions(performance);
            
            // Report findings
            ReportAnalysisResults(performance);
        }
        
        private void DetectStuckZones(LevelPerformanceData performance)
        {
            // Group failure points by proximity
            var stuckFailures = performance.commonFailurePoints
                .Where((_, i) => performance.commonFailureReasons[i] == "stuck")
                .ToList();
            
            if (stuckFailures.Count < minOccurrencesForProblem)
                return;
            
            // Cluster nearby stuck points
            var clusters = ClusterPoints(stuckFailures, proximityThreshold);
            
            foreach (var cluster in clusters)
            {
                if (cluster.Count >= minOccurrencesForProblem)
                {
                    var center = CalculateClusterCenter(cluster);
                    var problemArea = new ProblemArea
                    {
                        center = center,
                        radius = proximityThreshold,
                        problemType = "stuck",
                        occurrenceCount = cluster.Count,
                        affectedObstacles = new List<int>(), // TODO: Determine which obstacles are nearby
                        suggestedFix = "Reposition nearby obstacles or add escape route"
                    };
                    
                    performance.problemAreas.Add(problemArea);
                }
            }
        }
        
        private void DetectUnreachableAreas(LevelPerformanceData performance)
        {
            // If success rate is very low, the target might be unreachable
            if (performance.successRate < 0.1f && performance.totalAttempts >= 20)
            {
                var problemArea = new ProblemArea
                {
                    center = Vector2.zero, // TODO: Get target position
                    radius = 2f,
                    problemType = "unreachable",
                    occurrenceCount = performance.totalAttempts - performance.successfulAttempts,
                    affectedObstacles = new List<int>(),
                    suggestedFix = "Add rotatable obstacles or reposition existing ones to create path"
                };
                
                performance.problemAreas.Add(problemArea);
            }
        }
        
        private void DetectComplexityIssues(LevelPerformanceData performance)
        {
            // If average rotations is very high, level might be too complex
            if (performance.averageRotations > 8f && performance.successRate < 0.4f)
            {
                var problemArea = new ProblemArea
                {
                    center = Vector2.zero,
                    radius = 5f,
                    problemType = "too_complex",
                    occurrenceCount = performance.totalAttempts,
                    affectedObstacles = new List<int>(),
                    suggestedFix = "Reduce number of obstacles or simplify their positions"
                };
                
                performance.problemAreas.Add(problemArea);
            }
        }
        
        private void GenerateSuggestions(LevelPerformanceData performance)
        {
            // This method can be expanded to provide more detailed suggestions
            // based on the problem areas detected
        }
        
        private void ReportAnalysisResults(LevelPerformanceData performance)
        {
            Debug.Log($"=== Analysis Results for {performance.levelName} ===");
            Debug.Log($"Total Attempts: {performance.totalAttempts}");
            Debug.Log($"Success Rate: {performance.successRate:P2}");
            Debug.Log($"Average Time: {performance.averageTime:F2}s");
            Debug.Log($"Average Rotations: {performance.averageRotations:F2}");
            Debug.Log($"Difficulty Score: {performance.difficultyScore:F2}");
            
            if (performance.isUnsolvable)
                Debug.LogError("⚠️  Level appears to be UNSOLVABLE!");
            else if (performance.isTooEasy)
                Debug.LogWarning("⚡ Level appears to be TOO EASY");
            else if (performance.isWellBalanced)
                Debug.Log("✅ Level appears to be WELL BALANCED");
            
            foreach (var problem in performance.problemAreas)
            {
                Debug.LogWarning($"Problem detected: {problem.problemType} at {problem.center} " +
                               $"({problem.occurrenceCount} occurrences) - {problem.suggestedFix}");
            }
            
            if (performance.problemAreas.Count > 0)
            {
                OnProblemsDetected?.Invoke(performance.levelId, performance.problemAreas);
            }
        }
        
        // Helper Methods
        private string GetLevelId(LevelData levelData)
        {
            return $"{levelData.levelId}_{levelData.levelName}".Replace(" ", "_");
        }
        
        private string GetCurrentLevelId()
        {
            // TODO: Implement based on your current level tracking system
            // This should return the ID of the level currently being tested
            return "current_level"; // Placeholder
        }
        
        private float UpdateRunningAverage(float currentAverage, float newValue, int count)
        {
            return ((currentAverage * (count - 1)) + newValue) / count;
        }
        
        private float CalculateDifficultyScore(LevelPerformanceData performance)
        {
            float baseScore = 1f - performance.successRate;
            float timeMultiplier = Mathf.Min(performance.averageTime / 10f, 2f);
            float rotationMultiplier = Mathf.Min(performance.averageRotations / 5f, 2f);
            
            return Mathf.Clamp01(baseScore * timeMultiplier * rotationMultiplier);
        }
        
        private List<List<Vector2>> ClusterPoints(List<Vector2> points, float threshold)
        {
            var clusters = new List<List<Vector2>>();
            var unprocessed = new List<Vector2>(points);
            
            while (unprocessed.Count > 0)
            {
                var cluster = new List<Vector2>();
                var seed = unprocessed[0];
                unprocessed.RemoveAt(0);
                cluster.Add(seed);
                
                for (int i = unprocessed.Count - 1; i >= 0; i--)
                {
                    if (Vector2.Distance(seed, unprocessed[i]) <= threshold)
                    {
                        cluster.Add(unprocessed[i]);
                        unprocessed.RemoveAt(i);
                    }
                }
                
                clusters.Add(cluster);
            }
            
            return clusters;
        }
        
        private Vector2 CalculateClusterCenter(List<Vector2> cluster)
        {
            if (cluster.Count == 0) return Vector2.zero;
            
            Vector2 sum = Vector2.zero;
            foreach (var point in cluster)
            {
                sum += point;
            }
            return sum / cluster.Count;
        }
        
        public LevelPerformanceData GetLevelPerformance(string levelId)
        {
            return levelPerformance.ContainsKey(levelId) ? levelPerformance[levelId] : null;
        }
        
        public void ClearAnalytics(string levelId)
        {
            if (levelPerformance.ContainsKey(levelId))
            {
                levelPerformance.Remove(levelId);
            }
        }
        
        public void SaveAnalytics()
        {
            try
            {
                // Create directory if it doesn't exist
                if (!System.IO.Directory.Exists(analyticsPath))
                {
                    System.IO.Directory.CreateDirectory(analyticsPath);
                }
                
                // Save each level's performance data
                foreach (var kvp in levelPerformance)
                {
                    string json = JsonUtility.ToJson(kvp.Value, true);
                    string filePath = $"{analyticsPath}/{kvp.Key}_analytics.json";
                    System.IO.File.WriteAllText(filePath, json);
                }
                
                Debug.Log($"Analytics saved to {analyticsPath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save analytics: {e.Message}");
            }
        }
        
        public void LoadExistingAnalytics()
        {
            try
            {
                if (!System.IO.Directory.Exists(analyticsPath))
                    return;
                
                var files = System.IO.Directory.GetFiles(analyticsPath, "*_analytics.json");
                foreach (var file in files)
                {
                    string json = System.IO.File.ReadAllText(file);
                    var performance = JsonUtility.FromJson<LevelPerformanceData>(json);
                    if (performance != null)
                    {
                        levelPerformance[performance.levelId] = performance;
                    }
                }
                
                Debug.Log($"Loaded analytics for {levelPerformance.Count} levels");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load analytics: {e.Message}");
            }
        }
    }
}