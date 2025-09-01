using UnityEngine;
using System.Collections.Generic;
using GravityDrop.Models;
using GravityDrop.Utils;

namespace GravityDrop.Data
{
    [CreateAssetMenu(fileName = "New Level", menuName = "Gravity Drop/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Level Info")]
        public int levelId;
        public string levelName;
        public DifficultyLevel difficulty = DifficultyLevel.Easy;
        
        [Header("Gameplay Settings")]
        public Vector2 ballSpawnPosition;
        public List<ObstacleData> obstacles = new List<ObstacleData>();
        public TargetZoneData targetZone;
        public LevelBounds bounds;
        
        [Header("Parameters")]
        public float timeLimit = -1f;
        public int parRotations = 3;
        public float gravity = -9.81f;
        
        [Header("Visual")]
        public Color backgroundColor = new Color(0.17f, 0.24f, 0.31f);
        public Sprite backgroundSprite;
        
        [Header("Audio")]
        public AudioClip backgroundMusic;
        public float musicVolume = 0.5f;
        
        private void OnValidate()
        {
            if (levelId < 0)
                levelId = 0;
                
            if (parRotations < 1)
                parRotations = 1;
                
            if (string.IsNullOrEmpty(levelName))
                levelName = $"Level {levelId + 1}";
                
            ValidateObstacles();
            ValidateTargetZone();
            ValidateBounds();
            
            // Perform solvability check in editor
            #if UNITY_EDITOR
            ValidateLevelSolvability();
            #endif
        }
        
        private void ValidateObstacles()
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                
                if (string.IsNullOrEmpty(obstacle.id))
                    obstacle.id = $"obstacle_{i}";
                    
                if (obstacle.size.x <= 0)
                    obstacle.size.x = 1f;
                    
                if (obstacle.size.y <= 0)
                    obstacle.size.y = 0.3f;
                    
                if (obstacle.type == ObstacleType.Rotating && !obstacle.isRotatable)
                    obstacle.isRotatable = true;
            }
        }
        
        private void ValidateTargetZone()
        {
            if (targetZone == null)
            {
                targetZone = new TargetZoneData
                {
                    position = new Vector2(0, -5),
                    size = new Vector2(2, 1),
                    successDelay = 0.5f,
                    zoneColor = Color.green
                };
            }
            
            if (targetZone.size.x <= 0)
                targetZone.size.x = 1f;
                
            if (targetZone.size.y <= 0)
                targetZone.size.y = 1f;
                
            if (targetZone.successDelay < 0)
                targetZone.successDelay = 0f;
        }
        
        private void ValidateBounds()
        {
            if (bounds == null)
            {
                bounds = new LevelBounds
                {
                    leftBound = -6f,
                    rightBound = 6f,
                    topBound = 10f,
                    bottomBound = -8f
                };
            }
            
            if (bounds.leftBound >= bounds.rightBound)
            {
                bounds.leftBound = -6f;
                bounds.rightBound = 6f;
            }
            
            if (bounds.bottomBound >= bounds.topBound)
            {
                bounds.bottomBound = -8f;
                bounds.topBound = 10f;
            }
        }
        
        public bool IsValidLevel()
        {
            if (obstacles == null || obstacles.Count == 0)
                return false;
                
            if (targetZone == null)
                return false;
                
            if (bounds == null)
                return false;
                
            foreach (var obstacle in obstacles)
            {
                if (string.IsNullOrEmpty(obstacle.id))
                    return false;
                    
                if (obstacle.size.x <= 0 || obstacle.size.y <= 0)
                    return false;
            }
            
            return true;
        }
        
        public float GetEstimatedDifficulty()
        {
            float difficultyScore = 0f;
            
            difficultyScore += obstacles.Count * 0.5f;
            
            int rotatableObstacles = 0;
            foreach (var obstacle in obstacles)
            {
                if (obstacle.isRotatable)
                    rotatableObstacles++;
            }
            difficultyScore += rotatableObstacles * 1.0f;
            
            if (timeLimit > 0)
                difficultyScore += 2.0f - (timeLimit / 30f);
                
            float targetArea = targetZone.size.x * targetZone.size.y;
            if (targetArea < 2f)
                difficultyScore += (2f - targetArea) * 0.5f;
                
            if (Mathf.Abs(gravity) > 10f)
                difficultyScore += (Mathf.Abs(gravity) - 10f) * 0.1f;
            
            return difficultyScore;
        }
        
        public void GenerateObstacleIds()
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                if (string.IsNullOrEmpty(obstacles[i].id))
                {
                    obstacles[i].id = $"{name}_obstacle_{i}";
                }
            }
        }
        
        public LevelData Clone()
        {
            LevelData clone = CreateInstance<LevelData>();
            
            clone.levelId = this.levelId;
            clone.levelName = this.levelName;
            clone.difficulty = this.difficulty;
            clone.ballSpawnPosition = this.ballSpawnPosition;
            clone.timeLimit = this.timeLimit;
            clone.parRotations = this.parRotations;
            clone.gravity = this.gravity;
            clone.backgroundColor = this.backgroundColor;
            clone.backgroundSprite = this.backgroundSprite;
            clone.backgroundMusic = this.backgroundMusic;
            clone.musicVolume = this.musicVolume;
            
            clone.obstacles = new List<ObstacleData>();
            foreach (var obstacle in obstacles)
            {
                clone.obstacles.Add(obstacle.Clone());
            }
            
            clone.targetZone = targetZone?.Clone();
            clone.bounds = bounds?.Clone();
            
            return clone;
        }

        #if UNITY_EDITOR
        private void ValidateLevelSolvability()
        {
            if (!Application.isPlaying)
            {
                var validationResult = LevelValidator.ValidateLevel(this);
                
                if (!validationResult.isSolvable)
                {
                    UnityEngine.Debug.LogWarning($"Level '{levelName}' may be unsolvable: {validationResult.failureReason}", this);
                    
                    if (validationResult.suggestions.Count > 0)
                    {
                        UnityEngine.Debug.Log($"Suggestions for '{levelName}': {string.Join(", ", validationResult.suggestions)}", this);
                    }
                }
                else
                {
                    UnityEngine.Debug.Log($"Level '{levelName}' appears solvable (confidence: {validationResult.estimatedSolvability:F2})", this);
                }
            }
        }
        #endif

        public LevelValidator.ValidationResult ValidateLevel()
        {
            return LevelValidator.ValidateLevel(this);
        }

        public bool IsSolvable()
        {
            return ValidateLevel().isSolvable;
        }

        public void AutoFixCommonIssues()
        {
            var validation = ValidateLevel();
            
            if (!validation.isSolvable)
            {
                // Auto-fix: Ensure at least one rotatable obstacle
                bool hasRotatable = false;
                foreach (var obstacle in obstacles)
                {
                    if (obstacle.isRotatable)
                    {
                        hasRotatable = true;
                        break;
                    }
                }

                if (!hasRotatable && obstacles.Count > 0)
                {
                    obstacles[0].isRotatable = true;
                    UnityEngine.Debug.Log($"Auto-fix: Made obstacle 0 rotatable in level '{levelName}'");
                }

                // Auto-fix: Ensure target zone is not too small
                if (targetZone != null && targetZone.size.x * targetZone.size.y < 1f)
                {
                    targetZone.size = new Vector2(Mathf.Max(targetZone.size.x, 1f), Mathf.Max(targetZone.size.y, 1f));
                    UnityEngine.Debug.Log($"Auto-fix: Increased target zone size in level '{levelName}'");
                }

                // Auto-fix: Adjust par rotations based on rotatable obstacles
                int rotatableCount = 0;
                foreach (var obstacle in obstacles)
                {
                    if (obstacle.isRotatable)
                        rotatableCount++;
                }
                
                if (rotatableCount > 0)
                {
                    parRotations = Mathf.Max(parRotations, rotatableCount);
                }
            }
        }

        [ContextMenu("Validate Level Solvability")]
        public void ValidateFromContextMenu()
        {
            var result = ValidateLevel();
            LevelValidator.LogValidationResult(result, levelName);
            
            if (!result.isSolvable)
            {
                UnityEngine.Debug.Log("Consider using 'Auto Fix Common Issues' to address some problems.");
            }
        }

        [ContextMenu("Auto Fix Common Issues")]
        public void AutoFixFromContextMenu()
        {
            AutoFixCommonIssues();
            UnityEngine.Debug.Log($"Applied auto-fixes to level '{levelName}'. Re-validate to check results.");
        }
    }
}