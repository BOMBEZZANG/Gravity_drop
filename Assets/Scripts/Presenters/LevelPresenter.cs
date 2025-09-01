using UnityEngine;
using System;
using System.Collections.Generic;
using GravityDrop.Models;
using GravityDrop.Data;

namespace GravityDrop.Presenters
{
    public class LevelPresenter : MonoBehaviour
    {
        [Header("Level Data")]
        [SerializeField] private List<LevelData> availableLevels = new List<LevelData>();
        [SerializeField] private int currentLevelIndex = 0;
        
        [Header("Level Progress")]
        private Dictionary<int, LevelProgress> levelProgressData = new Dictionary<int, LevelProgress>();
        
        private GamePresenter gamePresenter;
        private LevelModel currentLevelModel;
        
        public List<LevelData> AvailableLevels => availableLevels;
        public int CurrentLevelIndex => currentLevelIndex;
        public LevelModel CurrentLevelModel => currentLevelModel;
        public int TotalLevels => availableLevels.Count;
        
        public event Action<LevelModel> OnLevelLoaded;
        public event Action<int> OnLevelUnlocked;
        public event Action<LevelProgress> OnProgressUpdated;
        public event Action OnAllLevelsCompleted;
        
        private void Awake()
        {
            gamePresenter = GetComponent<GamePresenter>();
            if (!gamePresenter)
                gamePresenter = gameObject.AddComponent<GamePresenter>();
                
            InitializeLevelProgress();
        }
        
        private void Start()
        {
            SubscribeToGameEvents();
            LoadTestLevels();
        }
        
        private void InitializeLevelProgress()
        {
            for (int i = 0; i < availableLevels.Count; i++)
            {
                if (!levelProgressData.ContainsKey(i))
                {
                    levelProgressData[i] = new LevelProgress
                    {
                        levelId = i,
                        isUnlocked = i == 0,
                        isCompleted = false,
                        bestStars = 0,
                        bestRotations = int.MaxValue,
                        bestTime = float.MaxValue
                    };
                }
            }
        }
        
        private void LoadTestLevels()
        {
            if (availableLevels.Count == 0)
            {
                CreateTestLevel();
            }
        }
        
        private void CreateTestLevel()
        {
            LevelData testLevel = ScriptableObject.CreateInstance<LevelData>();
            testLevel.levelId = 0;
            testLevel.levelName = "Test Level";
            testLevel.difficulty = DifficultyLevel.Easy;
            testLevel.parRotations = 3;
            
            testLevel.ballSpawnPosition = new Vector2(0, 8);
            
            testLevel.obstacles = new List<ObstacleData>
            {
                new ObstacleData
                {
                    id = "obstacle_1",
                    position = new Vector2(0, 4),
                    initialRotation = 30f,
                    type = ObstacleType.Static,
                    size = new Vector2(3, 0.3f),
                    isRotatable = false
                },
                new ObstacleData
                {
                    id = "obstacle_2",
                    position = new Vector2(2, 0),
                    initialRotation = 0f,
                    type = ObstacleType.Rotating,
                    size = new Vector2(2, 0.3f),
                    isRotatable = true,
                    rotationLimit = -1
                },
                new ObstacleData
                {
                    id = "obstacle_3",
                    position = new Vector2(-2, -2),
                    initialRotation = -30f,
                    type = ObstacleType.Static,
                    size = new Vector2(3, 0.3f),
                    isRotatable = false
                }
            };
            
            testLevel.targetZone = new TargetZoneData
            {
                position = new Vector2(0, -6),
                size = new Vector2(2, 1),
                successDelay = 0.5f,
                zoneColor = Color.green
            };
            
            testLevel.bounds = new LevelBounds
            {
                leftBound = -5.5f,
                rightBound = 5.5f,
                topBound = 10f,
                bottomBound = -11f
            };
            
            availableLevels.Add(testLevel);
        }
        
        public void LoadLevel(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= availableLevels.Count)
            {
                UnityEngine.Debug.LogError($"LevelPresenter: Invalid level index {levelIndex}");
                return;
            }
            
            if (!IsLevelUnlocked(levelIndex))
            {
                UnityEngine.Debug.LogWarning($"LevelPresenter: Level {levelIndex} is locked");
                return;
            }
            
            currentLevelIndex = levelIndex;
            LevelData levelData = availableLevels[levelIndex];
            
            currentLevelModel = ConvertToLevelModel(levelData);
            
            if (gamePresenter != null)
            {
                gamePresenter.InitializeLevel(currentLevelModel);
            }
            
            OnLevelLoaded?.Invoke(currentLevelModel);
        }
        
        private LevelModel ConvertToLevelModel(LevelData data)
        {
            LevelModel model = new LevelModel
            {
                levelId = data.levelId,
                levelName = data.levelName,
                ballSpawnPosition = data.ballSpawnPosition,
                targetZone = data.targetZone,
                bounds = data.bounds,
                timeLimit = data.timeLimit,
                parRotations = data.parRotations,
                gravity = data.gravity,
                difficulty = data.difficulty
            };
            
            foreach (var obstacleData in data.obstacles)
            {
                model.obstacles.Add(obstacleData.Clone());
            }
            
            return model;
        }
        
        public void LoadCurrentLevel()
        {
            LoadLevel(currentLevelIndex);
        }
        
        public void LoadNextLevel()
        {
            if (currentLevelIndex < availableLevels.Count - 1)
            {
                LoadLevel(currentLevelIndex + 1);
            }
            else
            {
                OnAllLevelsCompleted?.Invoke();
            }
        }
        
        public void LoadPreviousLevel()
        {
            if (currentLevelIndex > 0)
            {
                LoadLevel(currentLevelIndex - 1);
            }
        }
        
        public void RestartCurrentLevel()
        {
            if (gamePresenter != null)
            {
                gamePresenter.RestartLevel();
            }
        }
        
        private void SubscribeToGameEvents()
        {
            if (gamePresenter != null)
            {
                gamePresenter.OnLevelCompleted += HandleLevelCompleted;
                gamePresenter.OnLevelFailed += HandleLevelFailed;
            }
        }
        
        private void HandleLevelCompleted()
        {
            UpdateLevelProgress(true);
            UnlockNextLevel();
        }
        
        private void HandleLevelFailed()
        {
            UpdateLevelProgress(false);
        }
        
        private void UpdateLevelProgress(bool completed)
        {
            if (!levelProgressData.ContainsKey(currentLevelIndex))
                return;
                
            LevelProgress progress = levelProgressData[currentLevelIndex];
            
            if (completed)
            {
                progress.isCompleted = true;
                
                if (currentLevelModel != null)
                {
                    int stars = currentLevelModel.CalculateStarRating();
                    progress.bestStars = Mathf.Max(progress.bestStars, stars);
                    
                    if (currentLevelModel.CurrentRotations < progress.bestRotations)
                    {
                        progress.bestRotations = currentLevelModel.CurrentRotations;
                    }
                    
                    if (currentLevelModel.ElapsedTime < progress.bestTime)
                    {
                        progress.bestTime = currentLevelModel.ElapsedTime;
                    }
                }
            }
            
            progress.attempts++;
            OnProgressUpdated?.Invoke(progress);
        }
        
        private void UnlockNextLevel()
        {
            int nextLevel = currentLevelIndex + 1;
            
            if (nextLevel < availableLevels.Count && !levelProgressData[nextLevel].isUnlocked)
            {
                levelProgressData[nextLevel].isUnlocked = true;
                OnLevelUnlocked?.Invoke(nextLevel);
            }
        }
        
        public bool IsLevelUnlocked(int levelIndex)
        {
            if (levelProgressData.ContainsKey(levelIndex))
            {
                return levelProgressData[levelIndex].isUnlocked;
            }
            return levelIndex == 0;
        }
        
        public bool IsLevelCompleted(int levelIndex)
        {
            if (levelProgressData.ContainsKey(levelIndex))
            {
                return levelProgressData[levelIndex].isCompleted;
            }
            return false;
        }
        
        public LevelProgress GetLevelProgress(int levelIndex)
        {
            if (levelProgressData.ContainsKey(levelIndex))
            {
                return levelProgressData[levelIndex];
            }
            return null;
        }
        
        public int GetTotalStars()
        {
            int totalStars = 0;
            foreach (var progress in levelProgressData.Values)
            {
                totalStars += progress.bestStars;
            }
            return totalStars;
        }
        
        public int GetCompletedLevelsCount()
        {
            int count = 0;
            foreach (var progress in levelProgressData.Values)
            {
                if (progress.isCompleted)
                    count++;
            }
            return count;
        }
        
        public void ResetAllProgress()
        {
            levelProgressData.Clear();
            InitializeLevelProgress();
        }
        
        private void OnDestroy()
        {
            if (gamePresenter != null)
            {
                gamePresenter.OnLevelCompleted -= HandleLevelCompleted;
                gamePresenter.OnLevelFailed -= HandleLevelFailed;
            }
        }
    }
    
    [Serializable]
    public class LevelProgress
    {
        public int levelId;
        public bool isUnlocked;
        public bool isCompleted;
        public int bestStars;
        public int bestRotations;
        public float bestTime;
        public int attempts;
    }
}