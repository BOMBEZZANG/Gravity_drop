using UnityEngine;
using System;
using System.Collections.Generic;
using GravityDrop.Models;
using GravityDrop.Data;
using GravityDrop.Utils;

namespace GravityDrop.Managers
{
    public class LevelManager : MonoBehaviour
    {
        private static LevelManager instance;
        public static LevelManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<LevelManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("LevelManager");
                        instance = go.AddComponent<LevelManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }
        
        [Header("Level Data")]
        [SerializeField] private List<LevelData> levelDatabase = new List<LevelData>();
        [SerializeField] private string levelDataPath = "LevelData/";
        
        [Header("Current Session")]
        private int currentLevelIndex = 0;
        private LevelModel currentLevel;
        private Dictionary<int, LevelStatistics> levelStats = new Dictionary<int, LevelStatistics>();
        
        [Header("Validation")]
        [SerializeField] private bool validateLevelsOnStart = false;
        [SerializeField] private bool autoFixUnsolvableLevels = true;
        [SerializeField] private bool logValidationResults = true;
        
        public List<LevelData> LevelDatabase => levelDatabase;
        public int CurrentLevelIndex => currentLevelIndex;
        public LevelModel CurrentLevel => currentLevel;
        public int TotalLevels => levelDatabase.Count;
        
        public event Action<List<LevelData>> OnLevelDatabaseLoaded;
        public event Action<LevelData> OnLevelDataValidated;
        public event Action<int, string> OnLevelValidationFailed;
        
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            instance = this;
            DontDestroyOnLoad(gameObject);
            
            Initialize();
        }
        
        private void Initialize()
        {
            LoadLevelDatabase();
            
            if (validateLevelsOnStart)
            {
                ValidateAllLevels();
            }
        }
        
        private void LoadLevelDatabase()
        {
            levelDatabase.Clear();
            
            LevelData[] loadedLevels = Resources.LoadAll<LevelData>(levelDataPath);
            
            if (loadedLevels.Length == 0)
            {
                UnityEngine.Debug.LogWarning("LevelManager: No level data found in Resources/" + levelDataPath + ". Creating default test levels.");
                CreateDefaultLevels();
            }
            else
            {
                foreach (var level in loadedLevels)
                {
                    levelDatabase.Add(level);
                }
                
                SortLevelsByIndex();
                UnityEngine.Debug.Log($"LevelManager: Loaded {levelDatabase.Count} levels from database.");
            }
            
            OnLevelDatabaseLoaded?.Invoke(levelDatabase);
        }
        
        private void CreateDefaultLevels()
        {
            CreateTestLevel();
        }
        
        private void CreateTestLevel()
        {
            // Create an extremely simple level with NO obstacles - guaranteed solvable
            LevelData testLevel = ScriptableObject.CreateInstance<LevelData>();
            testLevel.name = "TestLevel_01";
            testLevel.levelId = 0;
            testLevel.levelName = "First Steps";
            testLevel.difficulty = DifficultyLevel.Easy;
            testLevel.parRotations = 0; // No obstacles to rotate
            testLevel.timeLimit = -1f;
            testLevel.gravity = -9.81f;
            
            testLevel.ballSpawnPosition = new Vector2(0, 8);
            
            // NO obstacles - ball falls straight down to target
            testLevel.obstacles = new List<ObstacleData>();
            
            testLevel.targetZone = new TargetZoneData
            {
                position = new Vector2(0, -6), // Directly below ball spawn
                size = new Vector2(3, 2), // Large target zone
                successDelay = 0.5f,
                zoneColor = new Color(0, 1, 0, 0.3f)
            };
            
            testLevel.bounds = new LevelBounds
            {
                leftBound = -6f,
                rightBound = 6f,
                topBound = 10f,
                bottomBound = -8f
            };
            
            levelDatabase.Add(testLevel);
            
            CreateMediumTestLevel();
            CreateHardTestLevel();
        }
        
        private void CreateMediumTestLevel()
        {
            // Create a simple level with one rotatable obstacle
            LevelData mediumLevel = ScriptableObject.CreateInstance<LevelData>();
            mediumLevel.name = "TestLevel_02";
            mediumLevel.levelId = 1;
            mediumLevel.levelName = "The Challenge";
            mediumLevel.difficulty = DifficultyLevel.Medium;
            mediumLevel.parRotations = 1;
            mediumLevel.timeLimit = -1f;
            mediumLevel.gravity = -9.81f;
            
            mediumLevel.ballSpawnPosition = new Vector2(0, 8);
            
            // One rotatable obstacle to the side - requires player interaction
            mediumLevel.obstacles = new List<ObstacleData>
            {
                new ObstacleData
                {
                    id = "medium_rotatable_1",
                    position = new Vector2(0, 2), // In the path, but rotatable
                    initialRotation = 0f, // Horizontal - blocks path
                    type = ObstacleType.Rotating,
                    size = new Vector2(4f, 0.3f),
                    isRotatable = true,
                    rotationLimit = -1
                }
            };
            
            mediumLevel.targetZone = new TargetZoneData
            {
                position = new Vector2(0, -6),
                size = new Vector2(2.5f, 1.5f),
                successDelay = 0.5f,
                zoneColor = new Color(1, 0.5f, 0, 0.3f)
            };
            
            mediumLevel.bounds = new LevelBounds
            {
                leftBound = -6f,
                rightBound = 6f,
                topBound = 10f,
                bottomBound = -8f
            };
            
            levelDatabase.Add(mediumLevel);
        }
        
        private void CreateHardTestLevel()
        {
            // Create a level with two rotatable obstacles
            LevelData hardLevel = ScriptableObject.CreateInstance<LevelData>();
            hardLevel.name = "TestLevel_03";
            hardLevel.levelId = 2;
            hardLevel.levelName = "Master's Test";
            hardLevel.difficulty = DifficultyLevel.Hard;
            hardLevel.parRotations = 2;
            hardLevel.timeLimit = -1f;
            hardLevel.gravity = -9.81f;
            
            hardLevel.ballSpawnPosition = new Vector2(0, 8);
            
            // Two rotatable obstacles
            hardLevel.obstacles = new List<ObstacleData>
            {
                new ObstacleData
                {
                    id = "hard_rotatable_1",
                    position = new Vector2(-1.5f, 4),
                    initialRotation = 45f,
                    type = ObstacleType.Rotating,
                    size = new Vector2(2f, 0.3f),
                    isRotatable = true,
                    rotationLimit = -1
                },
                new ObstacleData
                {
                    id = "hard_rotatable_2",
                    position = new Vector2(1.5f, 1),
                    initialRotation = -45f,
                    type = ObstacleType.Rotating,
                    size = new Vector2(2f, 0.3f),
                    isRotatable = true,
                    rotationLimit = -1
                }
            };
            
            hardLevel.targetZone = new TargetZoneData
            {
                position = new Vector2(0, -6),
                size = new Vector2(2f, 1f),
                successDelay = 0.5f,
                zoneColor = new Color(1, 0, 0, 0.3f)
            };
            
            hardLevel.bounds = new LevelBounds
            {
                leftBound = -6f,
                rightBound = 6f,
                topBound = 10f,
                bottomBound = -8f
            };
            
            levelDatabase.Add(hardLevel);
        }
        
        private void SortLevelsByIndex()
        {
            levelDatabase.Sort((a, b) => a.levelId.CompareTo(b.levelId));
        }
        
        public LevelData GetLevelData(int levelIndex)
        {
            if (levelIndex >= 0 && levelIndex < levelDatabase.Count)
            {
                return levelDatabase[levelIndex];
            }
            
            UnityEngine.Debug.LogError($"LevelManager: Invalid level index {levelIndex}. Total levels: {levelDatabase.Count}");
            return null;
        }
        
        public LevelModel GetLevelModel(int levelIndex)
        {
            LevelData data = GetLevelData(levelIndex);
            if (data == null)
                return null;
                
            return ConvertToModel(data);
        }
        
        private LevelModel ConvertToModel(LevelData data)
        {
            LevelModel model = new LevelModel
            {
                levelId = data.levelId,
                levelName = data.levelName,
                ballSpawnPosition = data.ballSpawnPosition,
                targetZone = data.targetZone?.Clone(),
                bounds = data.bounds?.Clone(),
                timeLimit = data.timeLimit,
                parRotations = data.parRotations,
                gravity = data.gravity,
                difficulty = data.difficulty
            };
            
            foreach (var obstacle in data.obstacles)
            {
                model.obstacles.Add(obstacle.Clone());
            }
            
            return model;
        }
        
        public void SetCurrentLevel(int levelIndex)
        {
            if (levelIndex >= 0 && levelIndex < levelDatabase.Count)
            {
                currentLevelIndex = levelIndex;
                currentLevel = GetLevelModel(levelIndex);
            }
        }
        
        public bool HasNextLevel()
        {
            return currentLevelIndex + 1 < levelDatabase.Count;
        }
        
        public bool HasPreviousLevel()
        {
            return currentLevelIndex > 0;
        }
        
        public LevelData GetNextLevelData()
        {
            if (HasNextLevel())
            {
                return GetLevelData(currentLevelIndex + 1);
            }
            return null;
        }
        
        public LevelData GetPreviousLevelData()
        {
            if (HasPreviousLevel())
            {
                return GetLevelData(currentLevelIndex - 1);
            }
            return null;
        }
        
        private void ValidateAllLevels()
        {
            if (!validateLevelsOnStart)
                return;

            UnityEngine.Debug.Log($"Starting validation of {levelDatabase.Count} levels...");
            int solvableCount = 0;
            int fixedCount = 0;

            for (int i = 0; i < levelDatabase.Count; i++)
            {
                UnityEngine.Debug.Log($"Validating level {i}: {levelDatabase[i].levelName}");
                
                // Use detailed simulation config for debugging
                var simConfig = new LevelValidator.SimulationConfig
                {
                    maxSimulationSteps = 1000,
                    timeStep = 0.02f,
                    maxRotationCombinations = 32,
                    convergenceThreshold = 0.5f,
                    enableDetailedLogging = true
                };
                
                var result = LevelValidator.ValidateLevel(levelDatabase[i], simConfig);
                
                UnityEngine.Debug.Log($"Level {levelDatabase[i].levelName} validation result: " +
                    $"Solvable={result.isSolvable}, HasValidPath={result.hasValidPath}, " +
                    $"Reason={result.failureReason}, Confidence={result.estimatedSolvability:F2}");
                
                if (result.isSolvable)
                {
                    solvableCount++;
                }
                else 
                {
                    UnityEngine.Debug.LogWarning($"Level {levelDatabase[i].levelName} failed validation: {result.failureReason}");
                    
                    if (autoFixUnsolvableLevels)
                    {
                        UnityEngine.Debug.Log($"Attempting to fix level: {levelDatabase[i].levelName}");
                        LevelDesignGuidelines.OptimizeLevelForSolvability(levelDatabase[i]);
                        
                        var revalidation = LevelValidator.ValidateLevel(levelDatabase[i], simConfig);
                        UnityEngine.Debug.Log($"Revalidation result: Solvable={revalidation.isSolvable}, Reason={revalidation.failureReason}");
                        
                        if (revalidation.isSolvable)
                        {
                            fixedCount++;
                            solvableCount++;
                            UnityEngine.Debug.Log($"Successfully fixed level: {levelDatabase[i].levelName}");
                        }
                        else
                        {
                            UnityEngine.Debug.LogError($"Failed to fix level: {levelDatabase[i].levelName} - {revalidation.failureReason}");
                        }
                    }
                }

                ValidateLevel(levelDatabase[i]);
            }

            UnityEngine.Debug.Log($"Level validation complete: {solvableCount}/{levelDatabase.Count} solvable, {fixedCount} fixed");
        }
        
        private void ValidateLevel(LevelData level)
        {
            List<string> issues = new List<string>();
            
            if (level.obstacles == null || level.obstacles.Count == 0)
                issues.Add("No obstacles defined");
                
            if (level.targetZone == null)
                issues.Add("No target zone defined");
                
            if (level.bounds == null)
                issues.Add("No level bounds defined");
                
            if (level.parRotations <= 0)
                issues.Add("Par rotations must be positive");
                
            foreach (var obstacle in level.obstacles)
            {
                if (string.IsNullOrEmpty(obstacle.id))
                    issues.Add($"Obstacle at {obstacle.position} has no ID");
                    
                if (obstacle.size.x <= 0 || obstacle.size.y <= 0)
                    issues.Add($"Obstacle {obstacle.id} has invalid size");
            }
            
            if (issues.Count == 0)
            {
                OnLevelDataValidated?.Invoke(level);
            }
            else
            {
                string issueString = string.Join(", ", issues);
                OnLevelValidationFailed?.Invoke(level.levelId, issueString);
                UnityEngine.Debug.LogWarning($"Level {level.levelId} ({level.levelName}) validation failed: {issueString}");
            }
        }
        
        public void AddLevelData(LevelData levelData)
        {
            if (levelData == null)
                return;
                
            levelDatabase.Add(levelData);
            SortLevelsByIndex();
        }
        
        public void RemoveLevelData(int levelIndex)
        {
            if (levelIndex >= 0 && levelIndex < levelDatabase.Count)
            {
                levelDatabase.RemoveAt(levelIndex);
            }
        }
        
        public void RecordLevelStatistics(int levelId, int rotations, float time, int stars)
        {
            if (!levelStats.ContainsKey(levelId))
            {
                levelStats[levelId] = new LevelStatistics { levelId = levelId };
            }
            
            LevelStatistics stats = levelStats[levelId];
            stats.attempts++;
            stats.totalRotations += rotations;
            stats.totalTime += time;
            
            if (stars > 0)
            {
                stats.completions++;
                if (rotations < stats.bestRotations)
                    stats.bestRotations = rotations;
                if (time < stats.bestTime)
                    stats.bestTime = time;
                if (stars > stats.bestStars)
                    stats.bestStars = stars;
            }
        }
        
        public LevelStatistics GetLevelStatistics(int levelId)
        {
            return levelStats.ContainsKey(levelId) ? levelStats[levelId] : null;
        }
        
        private LevelValidator.ValidationResult ValidateLevelSolvability(LevelData level)
        {
            var result = LevelValidator.ValidateLevel(level);

            if (logValidationResults)
            {
                if (result.isSolvable)
                {
                    UnityEngine.Debug.Log($"✓ Level '{level.levelName}' is solvable (confidence: {result.estimatedSolvability:F2})");
                }
                else
                {
                    UnityEngine.Debug.LogWarning($"✗ Level '{level.levelName}' may be unsolvable: {result.failureReason}");
                    if (result.suggestions.Count > 0)
                    {
                        UnityEngine.Debug.Log($"  Suggestions: {string.Join(", ", result.suggestions)}");
                    }
                }
            }

            return result;
        }

        public bool IsLevelSolvable(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= levelDatabase.Count)
                return false;

            return ValidateLevelSolvability(levelDatabase[levelIndex]).isSolvable;
        }

        public LevelValidator.ValidationResult GetLevelValidation(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= levelDatabase.Count)
            {
                return new LevelValidator.ValidationResult
                {
                    isSolvable = false,
                    hasValidPath = false,
                    failureReason = "Invalid level index",
                    suggestions = new List<string>(),
                    estimatedSolvability = 0f
                };
            }

            return ValidateLevelSolvability(levelDatabase[levelIndex]);
        }

        [ContextMenu("Validate Current Level")]
        public void ValidateCurrentLevelFromMenu()
        {
            if (currentLevelIndex >= 0 && currentLevelIndex < levelDatabase.Count)
            {
                var result = ValidateLevelSolvability(levelDatabase[currentLevelIndex]);
                LevelValidator.LogValidationResult(result, levelDatabase[currentLevelIndex].levelName);
            }
        }

        [ContextMenu("Generate Test Levels")]
        public void GenerateTestLevelsFromMenu()
        {
            // Generate a few test levels using the design guidelines
            for (int i = 0; i < 3; i++)
            {
                var difficulty = (DifficultyLevel)(i % 3);
                var newLevel = LevelDesignGuidelines.CreateSolvableLevel(difficulty, levelDatabase.Count + i);
                newLevel.name = $"Generated_{difficulty}_Level_{i + 1}";
                
                levelDatabase.Add(newLevel);
                UnityEngine.Debug.Log($"Generated level: {newLevel.levelName} ({difficulty})");
            }

            ValidateAllLevels();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
    
    [Serializable]
    public class LevelStatistics
    {
        public int levelId;
        public int attempts;
        public int completions;
        public int totalRotations;
        public float totalTime;
        public int bestRotations = int.MaxValue;
        public float bestTime = float.MaxValue;
        public int bestStars;
        
        public float SuccessRate => attempts > 0 ? (float)completions / attempts : 0f;
        public float AverageRotations => completions > 0 ? (float)totalRotations / completions : 0f;
        public float AverageTime => completions > 0 ? totalTime / completions : 0f;
    }
}