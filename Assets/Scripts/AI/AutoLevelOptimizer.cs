using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using GravityDrop.Data;
using GravityDrop.Models;
using GravityDrop.Utils;

namespace GravityDrop.AI
{
    public class AutoLevelOptimizer : MonoBehaviour
    {
        [Header("Optimization Settings")]
        [SerializeField] private float targetSuccessRate = 0.7f;
        [SerializeField] private float successRateTolerance = 0.1f;
        [SerializeField] private int maxOptimizationIterations = 5;
        [SerializeField] private bool enableAggressiveOptimization = false;
        
        [Header("Adjustment Parameters")]
        [SerializeField] private float minObstacleMovement = 0.5f;
        [SerializeField] private float maxObstacleMovement = 2f;
        [SerializeField] private float targetZoneSizeAdjustment = 0.2f;
        [SerializeField] private float obstacleRotationAdjustment = 15f;
        
        [Header("Debug")]
        [SerializeField] private bool enableDetailedLogging = true;
        [SerializeField] private bool saveOptimizationHistory = true;
        
        private LevelAnalytics levelAnalytics;
        private List<OptimizationHistory> optimizationHistory = new List<OptimizationHistory>();
        
        public System.Action<LevelData, OptimizationResult> OnLevelOptimized;
        
        [System.Serializable]
        public struct OptimizationResult
        {
            public bool wasOptimized;
            public int iterationsUsed;
            public float initialSuccessRate;
            public float finalSuccessRate;
            public List<string> changesApplied;
            public string optimizationSummary;
        }
        
        [System.Serializable]
        public struct OptimizationHistory
        {
            public string levelId;
            public System.DateTime timestamp;
            public OptimizationResult result;
            public LevelData originalLevel;
            public LevelData optimizedLevel;
        }
        
        private void Awake()
        {
            levelAnalytics = GetComponent<LevelAnalytics>();
            if (levelAnalytics == null)
            {
                levelAnalytics = gameObject.AddComponent<LevelAnalytics>();
            }
            
            // Subscribe to analytics events
            levelAnalytics.OnProblemsDetected += HandleProblemsDetected;
        }

        public void OptimizeLevel(LevelData levelData, System.Action<OptimizationResult> callback = null)
        {
            if (levelData == null)
            {
                Debug.LogError("Cannot optimize null level data");
                callback?.Invoke(new OptimizationResult { wasOptimized = false });
                return;
            }
            
            StartCoroutine(OptimizeLevelCoroutine(levelData, callback));
        }
        
        private System.Collections.IEnumerator OptimizeLevelCoroutine(LevelData levelData, System.Action<OptimizationResult> callback)
        {
            var result = new OptimizationResult
            {
                changesApplied = new List<string>(),
                iterationsUsed = 0
            };
            
            var originalLevel = levelData.Clone();
            var workingLevel = levelData.Clone();
            
            if (enableDetailedLogging)
            {
                Debug.Log($"Starting optimization for level: {levelData.levelName}");
            }
            
            // Get initial performance metrics
            yield return StartCoroutine(AnalyzeLevel(workingLevel));
            var initialPerformance = levelAnalytics.GetLevelPerformance(GetLevelId(workingLevel));
            
            if (initialPerformance == null)
            {
                Debug.LogError("Failed to get initial performance metrics");
                callback?.Invoke(result);
                yield break;
            }
            
            result.initialSuccessRate = initialPerformance.successRate;
            
            // Check if optimization is needed
            if (IsLevelWellBalanced(initialPerformance))
            {
                result.optimizationSummary = "Level is already well-balanced, no optimization needed";
                if (enableDetailedLogging)
                {
                    Debug.Log(result.optimizationSummary);
                }
                callback?.Invoke(result);
                yield break;
            }
            
            // Perform iterative optimization
            for (int iteration = 0; iteration < maxOptimizationIterations; iteration++)
            {
                result.iterationsUsed++;
                
                if (enableDetailedLogging)
                {
                    Debug.Log($"Optimization iteration {iteration + 1}/{maxOptimizationIterations}");
                }
                
                // Apply optimizations based on detected problems
                bool changesApplied = ApplyOptimizations(workingLevel, initialPerformance.problemAreas, result.changesApplied);
                
                if (!changesApplied)
                {
                    if (enableDetailedLogging)
                    {
                        Debug.Log("No more optimizations can be applied");
                    }
                    break;
                }
                
                // Re-analyze the modified level
                yield return StartCoroutine(AnalyzeLevel(workingLevel));
                var newPerformance = levelAnalytics.GetLevelPerformance(GetLevelId(workingLevel));
                
                if (newPerformance != null && IsLevelWellBalanced(newPerformance))
                {
                    result.finalSuccessRate = newPerformance.successRate;
                    result.wasOptimized = true;
                    result.optimizationSummary = $"Level optimized successfully in {iteration + 1} iterations";
                    break;
                }
                
                // Safety check - if we're making things worse, revert
                if (newPerformance != null && newPerformance.successRate < result.initialSuccessRate * 0.8f)
                {
                    if (enableDetailedLogging)
                    {
                        Debug.LogWarning("Optimization is making level worse, reverting changes");
                    }
                    workingLevel = originalLevel.Clone();
                    result.changesApplied.Clear();
                    break;
                }
            }
            
            // Copy optimized level back to original
            if (result.wasOptimized)
            {
                CopyLevelData(workingLevel, levelData);
                
                if (saveOptimizationHistory)
                {
                    SaveOptimizationHistory(originalLevel, workingLevel, result);
                }
                
                OnLevelOptimized?.Invoke(levelData, result);
            }
            
            if (enableDetailedLogging)
            {
                Debug.Log($"Optimization complete: {result.optimizationSummary}");
                foreach (var change in result.changesApplied)
                {
                    Debug.Log($"Applied: {change}");
                }
            }
            
            callback?.Invoke(result);
        }
        
        private System.Collections.IEnumerator AnalyzeLevel(LevelData levelData)
        {
            // Start AI analysis
            levelAnalytics.StartLevelAnalysis(levelData, 30); // 30 attempts for quick analysis
            
            // Wait for analysis to complete
            string levelId = GetLevelId(levelData);
            LevelPerformanceData performance = null;
            
            float timeout = 60f; // 1 minute timeout
            float elapsed = 0f;
            
            while (elapsed < timeout)
            {
                yield return new WaitForSeconds(1f);
                elapsed += 1f;
                
                performance = levelAnalytics.GetLevelPerformance(levelId);
                if (performance != null && performance.totalAttempts >= 20)
                {
                    break;
                }
            }
            
            if (performance == null)
            {
                Debug.LogError($"Analysis timed out for level {levelId}");
            }
        }
        
        private bool ApplyOptimizations(LevelData levelData, List<ProblemArea> problemAreas, List<string> changeLog)
        {
            bool anyChangesApplied = false;
            
            foreach (var problem in problemAreas)
            {
                switch (problem.problemType)
                {
                    case "stuck":
                        if (FixStuckZone(levelData, problem, changeLog))
                            anyChangesApplied = true;
                        break;
                        
                    case "unreachable":
                        if (FixUnreachableTarget(levelData, problem, changeLog))
                            anyChangesApplied = true;
                        break;
                        
                    case "too_complex":
                        if (ReduceComplexity(levelData, problem, changeLog))
                            anyChangesApplied = true;
                        break;
                }
            }
            
            // Apply general balancing if no specific problems were detected
            if (!anyChangesApplied)
            {
                anyChangesApplied = ApplyGeneralBalancing(levelData, changeLog);
            }
            
            return anyChangesApplied;
        }
        
        private bool FixStuckZone(LevelData levelData, ProblemArea problem, List<string> changeLog)
        {
            // Find obstacles near the stuck zone and move them
            bool changed = false;
            
            for (int i = 0; i < levelData.obstacles.Count; i++)
            {
                var obstacle = levelData.obstacles[i];
                float distance = Vector2.Distance(obstacle.position, problem.center);
                
                if (distance <= problem.radius + 1f) // Within problem area
                {
                    // Move obstacle away from problem center
                    Vector2 direction = (obstacle.position - problem.center).normalized;
                    if (direction.magnitude < 0.1f)
                        direction = Random.insideUnitCircle.normalized;
                    
                    obstacle.position += direction * minObstacleMovement;
                    
                    // Ensure obstacle stays within bounds
                    if (levelData.bounds != null)
                    {
                        obstacle.position = GameUtility.ClampToWorldBounds(obstacle.position, levelData.bounds);
                    }
                    
                    changeLog.Add($"Moved obstacle {i} away from stuck zone at {problem.center}");
                    changed = true;
                }
            }
            
            return changed;
        }
        
        private bool FixUnreachableTarget(LevelData levelData, ProblemArea problem, List<string> changeLog)
        {
            // Strategy: Make sure at least one obstacle is rotatable and positioned to create a path
            bool changed = false;
            
            // Ensure at least 50% of obstacles are rotatable
            int rotatableCount = levelData.obstacles.Count(o => o.isRotatable);
            int targetRotatable = Mathf.CeilToInt(levelData.obstacles.Count * 0.5f);
            
            if (rotatableCount < targetRotatable)
            {
                var nonRotatableObstacles = levelData.obstacles.Where(o => !o.isRotatable).ToList();
                for (int i = 0; i < nonRotatableObstacles.Count && rotatableCount < targetRotatable; i++)
                {
                    nonRotatableObstacles[i].isRotatable = true;
                    rotatableCount++;
                    changeLog.Add($"Made obstacle rotatable to improve reachability");
                    changed = true;
                }
            }
            
            // Increase target zone size slightly
            if (levelData.targetZone != null)
            {
                levelData.targetZone.size *= (1f + targetZoneSizeAdjustment);
                changeLog.Add($"Increased target zone size to improve reachability");
                changed = true;
            }
            
            return changed;
        }
        
        private bool ReduceComplexity(LevelData levelData, ProblemArea problem, List<string> changeLog)
        {
            bool changed = false;
            
            // Remove some obstacles if there are too many
            if (levelData.obstacles.Count > 6)
            {
                var leastImportantObstacles = levelData.obstacles
                    .OrderBy(o => Vector2.Distance(o.position, levelData.ballSpawnPosition))
                    .Skip(1) // Keep the closest one
                    .Take(levelData.obstacles.Count - 5) // Remove excess
                    .ToList();
                
                foreach (var obstacle in leastImportantObstacles)
                {
                    levelData.obstacles.Remove(obstacle);
                    changeLog.Add($"Removed obstacle to reduce complexity");
                    changed = true;
                }
            }
            
            // Adjust obstacle rotations to be more aligned
            foreach (var obstacle in levelData.obstacles.Where(o => o.isRotatable))
            {
                // Snap to more predictable angles
                float currentRotation = obstacle.initialRotation;
                float snappedRotation = Mathf.Round(currentRotation / 45f) * 45f;
                
                if (Mathf.Abs(currentRotation - snappedRotation) > 5f)
                {
                    obstacle.initialRotation = snappedRotation;
                    changeLog.Add($"Adjusted obstacle rotation for simplicity");
                    changed = true;
                }
            }
            
            return changed;
        }
        
        private bool ApplyGeneralBalancing(LevelData levelData, List<string> changeLog)
        {
            // This method applies general improvements when no specific problems are detected
            bool changed = false;
            
            // Ensure reasonable spacing between obstacles
            for (int i = 0; i < levelData.obstacles.Count; i++)
            {
                for (int j = i + 1; j < levelData.obstacles.Count; j++)
                {
                    float distance = Vector2.Distance(levelData.obstacles[i].position, levelData.obstacles[j].position);
                    if (distance < 1.5f) // Too close
                    {
                        Vector2 direction = (levelData.obstacles[j].position - levelData.obstacles[i].position).normalized;
                        levelData.obstacles[j].position = levelData.obstacles[i].position + direction * 1.5f;
                        
                        // Keep within bounds
                        if (levelData.bounds != null)
                        {
                            levelData.obstacles[j].position = GameUtility.ClampToWorldBounds(levelData.obstacles[j].position, levelData.bounds);
                        }
                        
                        changeLog.Add($"Adjusted obstacle spacing for better gameplay");
                        changed = true;
                    }
                }
            }
            
            return changed;
        }
        
        private void HandleProblemsDetected(string levelId, List<ProblemArea> problems)
        {
            if (enableDetailedLogging)
            {
                Debug.Log($"Problems detected in level {levelId}: {problems.Count} issues");
                foreach (var problem in problems)
                {
                    Debug.Log($"- {problem.problemType} at {problem.center} ({problem.occurrenceCount} occurrences)");
                }
            }
        }
        
        private bool IsLevelWellBalanced(LevelPerformanceData performance)
        {
            return performance.successRate >= (targetSuccessRate - successRateTolerance) &&
                   performance.successRate <= (targetSuccessRate + successRateTolerance);
        }
        
        private string GetLevelId(LevelData levelData)
        {
            return $"{levelData.levelId}_{levelData.levelName}".Replace(" ", "_");
        }
        
        private void CopyLevelData(LevelData source, LevelData destination)
        {
            destination.obstacles.Clear();
            destination.obstacles.AddRange(source.obstacles.Select(o => o.Clone()));
            destination.targetZone = source.targetZone?.Clone();
            destination.ballSpawnPosition = source.ballSpawnPosition;
            destination.bounds = source.bounds?.Clone();
            destination.parRotations = source.parRotations;
            destination.gravity = source.gravity;
        }
        
        private void SaveOptimizationHistory(LevelData originalLevel, LevelData optimizedLevel, OptimizationResult result)
        {
            var history = new OptimizationHistory
            {
                levelId = GetLevelId(originalLevel),
                timestamp = System.DateTime.Now,
                result = result,
                originalLevel = originalLevel,
                optimizedLevel = optimizedLevel
            };
            
            optimizationHistory.Add(history);
            
            // Keep only the last 50 optimizations to prevent memory issues
            if (optimizationHistory.Count > 50)
            {
                optimizationHistory.RemoveAt(0);
            }
        }
        
        [ContextMenu("Optimize Current Level")]
        public void OptimizeCurrentLevelFromMenu()
        {
            // This method can be called from the Unity Inspector for testing
            var levelManager = FindObjectOfType<GravityDrop.Managers.LevelManager>();
            if (levelManager != null && levelManager.LevelDatabase.Count > 0)
            {
                var currentLevel = levelManager.LevelDatabase[0]; // Test with first level
                OptimizeLevel(currentLevel, result =>
                {
                    Debug.Log($"Optimization complete: {result.optimizationSummary}");
                });
            }
            else
            {
                Debug.LogError("No levels found to optimize");
            }
        }
        
        public void OptimizeAllLevels(System.Action<List<OptimizationResult>> callback = null)
        {
            StartCoroutine(OptimizeAllLevelsCoroutine(callback));
        }
        
        private System.Collections.IEnumerator OptimizeAllLevelsCoroutine(System.Action<List<OptimizationResult>> callback)
        {
            var levelManager = FindObjectOfType<GravityDrop.Managers.LevelManager>();
            if (levelManager == null || levelManager.LevelDatabase.Count == 0)
            {
                Debug.LogError("No level manager or levels found");
                callback?.Invoke(new List<OptimizationResult>());
                yield break;
            }
            
            var results = new List<OptimizationResult>();
            
            foreach (var levelData in levelManager.LevelDatabase)
            {
                Debug.Log($"Optimizing level: {levelData.levelName}");
                
                OptimizationResult result = default;
                bool completed = false;
                
                OptimizeLevel(levelData, r =>
                {
                    result = r;
                    completed = true;
                });
                
                // Wait for optimization to complete
                yield return new WaitUntil(() => completed);
                
                results.Add(result);
                
                // Small delay between optimizations
                yield return new WaitForSeconds(1f);
            }
            
            Debug.Log($"Optimized {results.Count} levels. Successfully optimized: {results.Count(r => r.wasOptimized)}");
            callback?.Invoke(results);
        }
    }
}