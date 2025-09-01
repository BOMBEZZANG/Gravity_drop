using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using GravityDrop.Models;
using GravityDrop.Data;

namespace GravityDrop.Utils
{
    public static class LevelDesignGuidelines
    {
        public struct DesignRules
        {
            public float minObstacleSpacing;
            public float minTargetZoneSize;
            public float maxObstacleDensity;
            public int minRotatableObstacles;
            public float ballRadius;
            public float minPathWidth;
            public Vector2 recommendedBallSpawn;
            public Vector2 recommendedTargetPosition;
        }

        public static readonly DesignRules EasyLevel = new DesignRules
        {
            minObstacleSpacing = 1.5f,
            minTargetZoneSize = 2.0f,
            maxObstacleDensity = 0.3f,
            minRotatableObstacles = 1,
            ballRadius = 0.25f,
            minPathWidth = 1.0f,
            recommendedBallSpawn = new Vector2(0, 8),
            recommendedTargetPosition = new Vector2(0, -6)
        };

        public static readonly DesignRules MediumLevel = new DesignRules
        {
            minObstacleSpacing = 1.2f,
            minTargetZoneSize = 1.5f,
            maxObstacleDensity = 0.4f,
            minRotatableObstacles = 2,
            ballRadius = 0.25f,
            minPathWidth = 0.8f,
            recommendedBallSpawn = new Vector2(0, 8),
            recommendedTargetPosition = new Vector2(0, -6)
        };

        public static readonly DesignRules HardLevel = new DesignRules
        {
            minObstacleSpacing = 1.0f,
            minTargetZoneSize = 1.0f,
            maxObstacleDensity = 0.5f,
            minRotatableObstacles = 3,
            ballRadius = 0.25f,
            minPathWidth = 0.6f,
            recommendedBallSpawn = new Vector2(0, 8),
            recommendedTargetPosition = new Vector2(0, -6)
        };

        public static DesignRules GetRulesForDifficulty(DifficultyLevel difficulty)
        {
            switch (difficulty)
            {
                case DifficultyLevel.Easy: return EasyLevel;
                case DifficultyLevel.Medium: return MediumLevel;
                case DifficultyLevel.Hard: return HardLevel;
                default: return EasyLevel;
            }
        }

        public static LevelData CreateSolvableLevel(DifficultyLevel difficulty, int levelId)
        {
            var rules = GetRulesForDifficulty(difficulty);
            var levelData = ScriptableObject.CreateInstance<LevelData>();
            
            levelData.levelId = levelId;
            levelData.levelName = $"Generated Level {levelId + 1}";
            levelData.difficulty = difficulty;
            
            SetupBasicLevelStructure(levelData, rules);
            AddObstaclesWithGoodSpacing(levelData, rules);
            EnsureValidPaths(levelData, rules);
            SetDifficultyParameters(levelData, rules);
            
            return levelData;
        }

        private static void SetupBasicLevelStructure(LevelData levelData, DesignRules rules)
        {
            // Set up bounds
            levelData.bounds = new LevelBounds
            {
                leftBound = -8f,
                rightBound = 8f,
                topBound = 10f,
                bottomBound = -8f
            };

            // Position ball spawn
            levelData.ballSpawnPosition = rules.recommendedBallSpawn;

            // Create target zone
            levelData.targetZone = new TargetZoneData
            {
                position = rules.recommendedTargetPosition,
                size = new Vector2(rules.minTargetZoneSize, rules.minTargetZoneSize / 2f),
                successDelay = 0.5f,
                zoneColor = Color.green
            };

            // Set physics parameters
            levelData.gravity = -9.81f;
            levelData.parRotations = rules.minRotatableObstacles;
        }

        private static void AddObstaclesWithGoodSpacing(LevelData levelData, DesignRules rules)
        {
            levelData.obstacles = new List<ObstacleData>();
            
            int obstacleCount = GetOptimalObstacleCount(levelData.difficulty);
            int rotatableCount = Mathf.Max(rules.minRotatableObstacles, obstacleCount / 2);

            List<Vector2> validPositions = GenerateValidObstaclePositions(levelData, rules, obstacleCount);

            for (int i = 0; i < obstacleCount && i < validPositions.Count; i++)
            {
                var obstacle = new ObstacleData
                {
                    id = $"obstacle_{i}",
                    type = ObstacleType.Static,
                    position = validPositions[i],
                    size = GetObstacleSizeForDifficulty(levelData.difficulty),
                    initialRotation = Random.Range(0, 4) * 45f,
                    isRotatable = i < rotatableCount,
                    rotationLimit = -1
                };

                levelData.obstacles.Add(obstacle);
            }
        }

        private static List<Vector2> GenerateValidObstaclePositions(LevelData levelData, DesignRules rules, int count)
        {
            var positions = new List<Vector2>();
            var bounds = levelData.bounds;
            int maxAttempts = count * 10;
            int attempts = 0;

            // Create zones to avoid (around ball spawn and target)
            var avoidZones = new List<(Vector2 center, float radius)>
            {
                (levelData.ballSpawnPosition, 2f),
                (levelData.targetZone.position, 2f)
            };

            // Create a central corridor that should remain relatively clear
            float corridorWidth = 2f;
            float corridorCenterX = (levelData.ballSpawnPosition.x + levelData.targetZone.position.x) / 2f;

            while (positions.Count < count && attempts < maxAttempts)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(bounds.leftBound + 1f, bounds.rightBound - 1f),
                    Random.Range(bounds.bottomBound + 1f, bounds.topBound - 1f)
                );

                bool validPosition = true;

                // Check avoid zones
                foreach (var zone in avoidZones)
                {
                    if (Vector2.Distance(candidate, zone.center) < zone.radius)
                    {
                        validPosition = false;
                        break;
                    }
                }

                // Don't completely block the central corridor
                if (validPosition && Mathf.Abs(candidate.x - corridorCenterX) < corridorWidth / 2f)
                {
                    // Only allow some obstacles in the corridor, and make them rotatable
                    if (Random.Range(0f, 1f) > 0.3f)
                    {
                        validPosition = false;
                    }
                }

                // Check spacing from other obstacles
                if (validPosition)
                {
                    foreach (var existing in positions)
                    {
                        if (Vector2.Distance(candidate, existing) < rules.minObstacleSpacing)
                        {
                            validPosition = false;
                            break;
                        }
                    }
                }

                if (validPosition)
                {
                    positions.Add(candidate);
                }

                attempts++;
            }

            return positions;
        }

        private static void EnsureValidPaths(LevelData levelData, DesignRules rules)
        {
            // Make sure there's at least one clear path possibility
            Vector2 ballPos = levelData.ballSpawnPosition;
            Vector2 targetPos = levelData.targetZone.position;

            // Check if direct path is completely blocked
            if (IsPathCompletelyBlocked(levelData, ballPos, targetPos))
            {
                // Find the obstacle most directly blocking the path and make it rotatable
                float directPathBlocker = FindObstacleMostBlockingPath(levelData, ballPos, targetPos);
                if (directPathBlocker >= 0)
                {
                    levelData.obstacles[(int)directPathBlocker].isRotatable = true;
                }
            }

            // Ensure we have enough rotatable obstacles for the difficulty
            var rules_for_level = GetRulesForDifficulty(levelData.difficulty);
            int rotatableCount = levelData.obstacles.Count(o => o.isRotatable);
            
            if (rotatableCount < rules_for_level.minRotatableObstacles)
            {
                int needed = rules_for_level.minRotatableObstacles - rotatableCount;
                for (int i = 0; i < levelData.obstacles.Count && needed > 0; i++)
                {
                    if (!levelData.obstacles[i].isRotatable)
                    {
                        levelData.obstacles[i].isRotatable = true;
                        needed--;
                    }
                }
            }
        }

        private static bool IsPathCompletelyBlocked(LevelData levelData, Vector2 start, Vector2 end)
        {
            Vector2 direction = (end - start).normalized;
            float distance = Vector2.Distance(start, end);
            int steps = Mathf.CeilToInt(distance / 0.2f);

            for (int i = 1; i < steps; i++)
            {
                Vector2 checkPoint = start + direction * (distance * i / steps);
                bool blocked = false;

                foreach (var obstacle in levelData.obstacles)
                {
                    if (IsPointNearObstacle(checkPoint, obstacle, 0.5f))
                    {
                        blocked = true;
                        break;
                    }
                }

                if (blocked)
                {
                    // Check if there's any alternative path around this point
                    Vector2 perpendicular = new Vector2(-direction.y, direction.x);
                    bool leftClear = !IsPointBlocked(checkPoint + perpendicular * 1f, levelData.obstacles);
                    bool rightClear = !IsPointBlocked(checkPoint - perpendicular * 1f, levelData.obstacles);
                    
                    if (!leftClear && !rightClear)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static int FindObstacleMostBlockingPath(LevelData levelData, Vector2 start, Vector2 end)
        {
            Vector2 pathCenter = (start + end) / 2f;
            float minDistance = float.MaxValue;
            int closestObstacle = -1;

            for (int i = 0; i < levelData.obstacles.Count; i++)
            {
                float distance = Vector2.Distance(levelData.obstacles[i].position, pathCenter);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestObstacle = i;
                }
            }

            return closestObstacle;
        }

        private static bool IsPointNearObstacle(Vector2 point, ObstacleData obstacle, float margin)
        {
            Vector2 localPoint = point - obstacle.position;
            return Mathf.Abs(localPoint.x) < (obstacle.size.x / 2f + margin) &&
                   Mathf.Abs(localPoint.y) < (obstacle.size.y / 2f + margin);
        }

        private static bool IsPointBlocked(Vector2 point, List<ObstacleData> obstacles)
        {
            foreach (var obstacle in obstacles)
            {
                if (IsPointNearObstacle(point, obstacle, 0f))
                {
                    return true;
                }
            }
            return false;
        }

        private static void SetDifficultyParameters(LevelData levelData, DesignRules rules)
        {
            int rotatableCount = levelData.obstacles.Count(o => o.isRotatable);
            
            switch (levelData.difficulty)
            {
                case DifficultyLevel.Easy:
                    levelData.parRotations = rotatableCount + 1;
                    levelData.timeLimit = -1f; // No time limit
                    break;
                case DifficultyLevel.Medium:
                    levelData.parRotations = rotatableCount;
                    levelData.timeLimit = 60f;
                    break;
                case DifficultyLevel.Hard:
                    levelData.parRotations = Mathf.Max(1, rotatableCount - 1);
                    levelData.timeLimit = 45f;
                    break;
            }
        }

        private static int GetOptimalObstacleCount(DifficultyLevel difficulty)
        {
            switch (difficulty)
            {
                case DifficultyLevel.Easy: return Random.Range(3, 5);
                case DifficultyLevel.Medium: return Random.Range(4, 7);
                case DifficultyLevel.Hard: return Random.Range(6, 9);
                default: return 4;
            }
        }

        private static Vector2 GetObstacleSizeForDifficulty(DifficultyLevel difficulty)
        {
            switch (difficulty)
            {
                case DifficultyLevel.Easy: return new Vector2(2f, 0.3f);
                case DifficultyLevel.Medium: return new Vector2(1.8f, 0.3f);
                case DifficultyLevel.Hard: return new Vector2(1.5f, 0.3f);
                default: return new Vector2(2f, 0.3f);
            }
        }

        public static void OptimizeLevelForSolvability(LevelData levelData)
        {
            var rules = GetRulesForDifficulty(levelData.difficulty);
            var validation = LevelValidator.ValidateLevel(levelData);

            if (!validation.isSolvable)
            {
                UnityEngine.Debug.Log($"Optimizing unsolvable level: {levelData.levelName}");

                // Strategy 1: Make more obstacles rotatable
                int rotatableCount = levelData.obstacles.Count(o => o.isRotatable);
                if (rotatableCount < rules.minRotatableObstacles)
                {
                    for (int i = 0; i < levelData.obstacles.Count && rotatableCount < rules.minRotatableObstacles; i++)
                    {
                        if (!levelData.obstacles[i].isRotatable)
                        {
                            levelData.obstacles[i].isRotatable = true;
                            rotatableCount++;
                        }
                    }
                }

                // Strategy 2: Increase target zone size slightly
                if (levelData.targetZone.size.x * levelData.targetZone.size.y < rules.minTargetZoneSize)
                {
                    levelData.targetZone.size = Vector2.Max(levelData.targetZone.size, 
                        new Vector2(rules.minTargetZoneSize, rules.minTargetZoneSize / 2f));
                }

                // Strategy 3: Adjust par rotations
                levelData.parRotations = Mathf.Max(levelData.parRotations, rotatableCount);

                // Strategy 4: Remove obstacles that are too close to the target
                for (int i = levelData.obstacles.Count - 1; i >= 0; i--)
                {
                    if (Vector2.Distance(levelData.obstacles[i].position, levelData.targetZone.position) < 1.5f)
                    {
                        if (levelData.obstacles[i].isRotatable)
                        {
                            // Keep it but move it slightly
                            Vector2 awayFromTarget = (levelData.obstacles[i].position - levelData.targetZone.position).normalized;
                            levelData.obstacles[i].position = levelData.targetZone.position + awayFromTarget * 2f;
                        }
                    }
                }

                UnityEngine.Debug.Log($"Applied optimizations to level: {levelData.levelName}");
            }
        }

        public static string GetDesignTips(DifficultyLevel difficulty)
        {
            var rules = GetRulesForDifficulty(difficulty);
            
            return $"Design Tips for {difficulty} Level:\n" +
                   $"• Keep obstacles at least {rules.minObstacleSpacing}m apart\n" +
                   $"• Target zone should be at least {rules.minTargetZoneSize}m²\n" +
                   $"• Include at least {rules.minRotatableObstacles} rotatable obstacles\n" +
                   $"• Ensure paths are at least {rules.minPathWidth}m wide\n" +
                   $"• Place ball spawn around {rules.recommendedBallSpawn}\n" +
                   $"• Place target around {rules.recommendedTargetPosition}\n" +
                   $"• Test your level using the validation system!";
        }
    }
}