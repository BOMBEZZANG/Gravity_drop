using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using GravityDrop.Models;
using GravityDrop.Data;

namespace GravityDrop.Utils
{
    public static class LevelValidator
    {
        public struct ValidationResult
        {
            public bool isSolvable;
            public bool hasValidPath;
            public string failureReason;
            public List<string> suggestions;
            public float estimatedSolvability;
        }

        public struct SimulationConfig
        {
            public int maxSimulationSteps;
            public float timeStep;
            public int maxRotationCombinations;
            public float convergenceThreshold;
            public bool enableDetailedLogging;
        }

        private static readonly SimulationConfig defaultConfig = new SimulationConfig
        {
            maxSimulationSteps = 1000,
            timeStep = 0.02f,
            maxRotationCombinations = 32,
            convergenceThreshold = 0.5f,
            enableDetailedLogging = false
        };

        public static ValidationResult ValidateLevel(LevelData levelData, SimulationConfig? config = null)
        {
            if (levelData == null)
            {
                return new ValidationResult
                {
                    isSolvable = false,
                    hasValidPath = false,
                    failureReason = "Level data is null",
                    suggestions = new List<string> { "Provide valid level data" },
                    estimatedSolvability = 0f
                };
            }

            var simConfig = config ?? defaultConfig;
            var result = new ValidationResult
            {
                suggestions = new List<string>(),
                estimatedSolvability = 0f
            };

            // Basic validation checks
            if (!ValidateBasicRequirements(levelData, ref result))
                return result;

            // Geometric validation
            if (!ValidateGeometry(levelData, ref result))
                return result;

            // Physics path validation
            if (!ValidatePhysicsPath(levelData, simConfig, ref result))
                return result;

            // Advanced solvability check
            result.isSolvable = TestSolvabilityWithSimulation(levelData, simConfig, ref result);
            
            return result;
        }

        private static bool ValidateBasicRequirements(LevelData levelData, ref ValidationResult result)
        {
            // Check required components
            if (levelData.targetZone == null)
            {
                result.failureReason = "Missing target zone";
                result.suggestions.Add("Add a target zone to the level");
                return false;
            }

            if (levelData.bounds == null)
            {
                result.failureReason = "Missing level bounds";
                result.suggestions.Add("Define level boundaries");
                return false;
            }

            if (levelData.obstacles == null || levelData.obstacles.Count == 0)
            {
                result.failureReason = "No obstacles present";
                result.suggestions.Add("Add at least one obstacle to create a challenge");
                return false;
            }

            // Check if ball spawn is within bounds
            if (!IsPositionInBounds(levelData.ballSpawnPosition, levelData.bounds))
            {
                result.failureReason = "Ball spawn position is outside level bounds";
                result.suggestions.Add("Move ball spawn position within level boundaries");
                return false;
            }

            // Check if target zone is within bounds
            if (!IsPositionInBounds(levelData.targetZone.position, levelData.bounds))
            {
                result.failureReason = "Target zone is outside level bounds";
                result.suggestions.Add("Move target zone within level boundaries");
                return false;
            }

            return true;
        }

        private static bool ValidateGeometry(LevelData levelData, ref ValidationResult result)
        {
            // Check for obstacle overlaps
            for (int i = 0; i < levelData.obstacles.Count; i++)
            {
                for (int j = i + 1; j < levelData.obstacles.Count; j++)
                {
                    if (GameUtility.IsOverlapping(
                        levelData.obstacles[i].position, levelData.obstacles[i].size,
                        levelData.obstacles[j].position, levelData.obstacles[j].size))
                    {
                        result.failureReason = $"Obstacles {i} and {j} are overlapping";
                        result.suggestions.Add("Separate overlapping obstacles");
                        return false;
                    }
                }
            }

            // Check if obstacles block target zone
            if (IsTargetZoneCompletelyBlocked(levelData))
            {
                result.failureReason = "Target zone is completely blocked by obstacles";
                result.suggestions.Add("Create openings to the target zone");
                result.suggestions.Add("Make some obstacles rotatable");
                return false;
            }

            // Check minimum path width
            if (!HasMinimumPathWidth(levelData))
            {
                result.suggestions.Add("Consider widening paths between obstacles");
            }

            return true;
        }

        private static bool ValidatePhysicsPath(LevelData levelData, SimulationConfig config, ref ValidationResult result)
        {
            // Simple ray-based path checking
            Vector2 ballPos = levelData.ballSpawnPosition;
            Vector2 targetPos = levelData.targetZone.position;

            if (config.enableDetailedLogging)
            {
                UnityEngine.Debug.Log($"ValidatePhysicsPath: Ball at {ballPos}, Target at {targetPos}");
            }

            // Check if there's any possible path considering rotatable obstacles
            if (CanBallReachTarget(levelData, ballPos, targetPos))
            {
                result.hasValidPath = true;
                result.estimatedSolvability += 0.3f;
                if (config.enableDetailedLogging)
                {
                    UnityEngine.Debug.Log("Direct path to target found");
                }
                return true;
            }

            // If no direct path, check if rotatable obstacles can create a path
            if (HasRotatableObstaclesNearPath(levelData, ballPos, targetPos))
            {
                result.hasValidPath = true;
                result.estimatedSolvability += 0.2f;
                result.suggestions.Add("Level may require multiple rotations to solve");
                if (config.enableDetailedLogging)
                {
                    UnityEngine.Debug.Log("Rotatable obstacles found near path - may be solvable");
                }
                return true;
            }

            // For levels with rotatable obstacles, be more lenient
            int rotatableCount = levelData.obstacles.Count(o => o.isRotatable);
            if (rotatableCount > 0)
            {
                result.hasValidPath = true;
                result.estimatedSolvability += 0.1f;
                result.suggestions.Add($"Level has {rotatableCount} rotatable obstacles - may be solvable");
                if (config.enableDetailedLogging)
                {
                    UnityEngine.Debug.Log($"Level has {rotatableCount} rotatable obstacles - assuming solvable");
                }
                return true;
            }

            result.failureReason = "No valid path to target zone";
            result.suggestions.Add("Add rotatable obstacles to create possible paths");
            result.suggestions.Add("Reposition obstacles to allow ball movement");
            return false;
        }

        private static bool TestSolvabilityWithSimulation(LevelData levelData, SimulationConfig config, ref ValidationResult result)
        {
            // Get all rotatable obstacles
            var rotatableObstacles = levelData.obstacles
                .Where(o => o.isRotatable)
                .Select((o, index) => new { obstacle = o, index = index })
                .ToList();

            if (rotatableObstacles.Count == 0)
            {
                // No rotatable obstacles - test current configuration
                return SimulateBallPath(levelData, new List<float>(), config, ref result);
            }

            // Test different rotation combinations
            int maxCombinations = Mathf.Min(config.maxRotationCombinations, 
                (int)Mathf.Pow(4, Mathf.Min(rotatableObstacles.Count, 3)));

            for (int combo = 0; combo < maxCombinations; combo++)
            {
                var rotations = GenerateRotationCombination(combo, rotatableObstacles.Count);
                
                if (SimulateBallPath(levelData, rotations, config, ref result))
                {
                    result.estimatedSolvability += 0.5f;
                    result.suggestions.Add($"Solvable with {rotations.Count(r => r != 0)} rotations");
                    return true;
                }
            }

            result.failureReason = "No solvable configuration found through simulation";
            result.suggestions.Add("Consider adding more rotatable obstacles");
            result.suggestions.Add("Reduce obstacle density near target zone");
            return false;
        }

        private static bool SimulateBallPath(LevelData levelData, List<float> obstacleRotations, 
            SimulationConfig config, ref ValidationResult result)
        {
            if (config.enableDetailedLogging)
            {
                UnityEngine.Debug.Log($"Simulating ball path with {obstacleRotations.Count} rotations");
            }

            // Simple physics simulation
            Vector2 ballPosition = levelData.ballSpawnPosition;
            Vector2 ballVelocity = Vector2.zero;
            Vector2 gravity = new Vector2(0, levelData.gravity);

            // Apply rotations to obstacles
            var simulatedObstacles = ApplyRotationsToObstacles(levelData.obstacles, obstacleRotations);

            int targetReachedSteps = 0;
            bool wasInTarget = false;

            for (int step = 0; step < config.maxSimulationSteps; step++)
            {
                // Apply gravity
                ballVelocity += gravity * config.timeStep;
                
                // Update position
                Vector2 newPosition = ballPosition + ballVelocity * config.timeStep;

                // Check collisions with obstacles
                bool collided = false;
                foreach (var obstacle in simulatedObstacles)
                {
                    if (IsPointInObstacle(newPosition, obstacle))
                    {
                        // Simple bounce simulation
                        Vector2 normal = GetCollisionNormal(ballPosition, obstacle);
                        ballVelocity = Vector2.Reflect(ballVelocity, normal) * 0.6f; // Energy loss
                        collided = true;
                        
                        if (config.enableDetailedLogging && step < 20)
                        {
                            UnityEngine.Debug.Log($"Collision at step {step} with obstacle at {obstacle.position}");
                        }
                        break;
                    }
                }

                if (!collided)
                {
                    ballPosition = newPosition;
                }

                // Check if ball is in target zone
                bool inTarget = IsPointInTargetZone(ballPosition, levelData.targetZone);
                
                if (inTarget)
                {
                    targetReachedSteps++;
                    if (!wasInTarget && config.enableDetailedLogging)
                    {
                        UnityEngine.Debug.Log($"Ball entered target zone at step {step}");
                    }
                    wasInTarget = true;
                    
                    // If ball has been in target for enough steps (simulating success delay)
                    if (targetReachedSteps > 10) // Roughly 0.2 seconds at 0.02 timestep
                    {
                        if (config.enableDetailedLogging)
                        {
                            UnityEngine.Debug.Log($"Ball successfully stayed in target for {targetReachedSteps} steps");
                        }
                        return true;
                    }
                }
                else
                {
                    targetReachedSteps = 0;
                    wasInTarget = false;
                }

                // Check if ball is out of bounds
                if (!IsPositionInBounds(ballPosition, levelData.bounds))
                {
                    if (config.enableDetailedLogging)
                    {
                        UnityEngine.Debug.Log($"Ball went out of bounds at step {step}: {ballPosition}");
                    }
                    break;
                }

                // Check if ball stopped moving (stuck) - but not immediately
                if (ballVelocity.magnitude < config.convergenceThreshold && step > 200)
                {
                    if (config.enableDetailedLogging)
                    {
                        UnityEngine.Debug.Log($"Ball stopped moving at step {step}");
                    }
                    break;
                }
            }

            if (config.enableDetailedLogging)
            {
                UnityEngine.Debug.Log($"Simulation completed without success. Final position: {ballPosition}");
            }
            return false;
        }

        // Helper methods
        private static bool IsPositionInBounds(Vector2 position, LevelBounds bounds)
        {
            return position.x >= bounds.leftBound && position.x <= bounds.rightBound &&
                   position.y >= bounds.bottomBound && position.y <= bounds.topBound;
        }

        private static bool IsTargetZoneCompletelyBlocked(LevelData levelData)
        {
            Vector2 targetPos = levelData.targetZone.position;
            Vector2 targetSize = levelData.targetZone.size;

            // Check all four corners and center of target zone
            Vector2[] checkPoints = {
                targetPos,
                targetPos + new Vector2(-targetSize.x/2, -targetSize.y/2),
                targetPos + new Vector2(targetSize.x/2, -targetSize.y/2),
                targetPos + new Vector2(-targetSize.x/2, targetSize.y/2),
                targetPos + new Vector2(targetSize.x/2, targetSize.y/2)
            };

            foreach (var point in checkPoints)
            {
                bool blocked = false;
                foreach (var obstacle in levelData.obstacles)
                {
                    if (IsPointInObstacle(point, obstacle))
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked) return false;
            }

            return true;
        }

        private static bool HasMinimumPathWidth(LevelData levelData)
        {
            float minPathWidth = 1.0f; // Minimum path width for ball (radius ~0.25)
            
            // Check gaps between obstacles
            for (int i = 0; i < levelData.obstacles.Count; i++)
            {
                for (int j = i + 1; j < levelData.obstacles.Count; j++)
                {
                    float distance = Vector2.Distance(
                        levelData.obstacles[i].position, 
                        levelData.obstacles[j].position);
                    
                    float combinedSize = (levelData.obstacles[i].size.x + levelData.obstacles[j].size.x) / 2f;
                    float gap = distance - combinedSize;
                    
                    if (gap > 0 && gap < minPathWidth)
                    {
                        return false;
                    }
                }
            }
            
            return true;
        }

        private static bool CanBallReachTarget(LevelData levelData, Vector2 start, Vector2 target)
        {
            // Simple line-of-sight check with physics consideration
            Vector2 direction = (target - start).normalized;
            float distance = Vector2.Distance(start, target);
            
            int raySteps = Mathf.CeilToInt(distance / 0.1f);
            
            for (int i = 0; i <= raySteps; i++)
            {
                Vector2 checkPoint = start + direction * (distance * i / raySteps);
                
                foreach (var obstacle in levelData.obstacles)
                {
                    if (!obstacle.isRotatable && IsPointInObstacle(checkPoint, obstacle))
                    {
                        return false;
                    }
                }
            }
            
            return true;
        }

        private static bool HasRotatableObstaclesNearPath(LevelData levelData, Vector2 start, Vector2 target)
        {
            Vector2 pathCenter = (start + target) / 2f;
            float pathLength = Vector2.Distance(start, target);
            
            return levelData.obstacles.Any(obstacle => 
                obstacle.isRotatable && 
                Vector2.Distance(obstacle.position, pathCenter) < pathLength / 2f);
        }

        private static List<ObstacleData> ApplyRotationsToObstacles(List<ObstacleData> obstacles, List<float> rotations)
        {
            var result = new List<ObstacleData>();
            
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i].Clone();
                if (i < rotations.Count && obstacle.isRotatable)
                {
                    obstacle.initialRotation += rotations[i];
                }
                result.Add(obstacle);
            }
            
            return result;
        }

        private static List<float> GenerateRotationCombination(int combinationIndex, int obstacleCount)
        {
            var rotations = new List<float>();
            int temp = combinationIndex;
            
            for (int i = 0; i < obstacleCount; i++)
            {
                int rotationStep = temp % 4; // 0, 90, 180, 270 degrees
                rotations.Add(rotationStep * 90f);
                temp /= 4;
            }
            
            return rotations;
        }

        private static bool IsPointInObstacle(Vector2 point, ObstacleData obstacle)
        {
            Vector2 localPoint = point - obstacle.position;
            
            // Simple AABB check (can be enhanced for rotated obstacles)
            return Mathf.Abs(localPoint.x) < obstacle.size.x / 2f &&
                   Mathf.Abs(localPoint.y) < obstacle.size.y / 2f;
        }

        private static bool IsPointInTargetZone(Vector2 point, TargetZoneData targetZone)
        {
            Vector2 localPoint = point - targetZone.position;
            
            return Mathf.Abs(localPoint.x) < targetZone.size.x / 2f &&
                   Mathf.Abs(localPoint.y) < targetZone.size.y / 2f;
        }

        private static Vector2 GetCollisionNormal(Vector2 ballPosition, ObstacleData obstacle)
        {
            Vector2 toObstacle = obstacle.position - ballPosition;
            return toObstacle.normalized;
        }

        public static void LogValidationResult(ValidationResult result, string levelName = "")
        {
            string prefix = string.IsNullOrEmpty(levelName) ? "" : $"[{levelName}] ";
            
            if (result.isSolvable)
            {
                UnityEngine.Debug.Log($"{prefix}Level is SOLVABLE (confidence: {result.estimatedSolvability:F2})");
            }
            else
            {
                UnityEngine.Debug.LogWarning($"{prefix}Level may be UNSOLVABLE: {result.failureReason}");
            }
            
            if (result.suggestions.Count > 0)
            {
                UnityEngine.Debug.Log($"{prefix}Suggestions: {string.Join(", ", result.suggestions)}");
            }
        }
    }
}