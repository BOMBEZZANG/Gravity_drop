using UnityEngine;
using System;
using System.Collections.Generic;

namespace GravityDrop.Models
{
    [Serializable]
    public class LevelModel
    {
        public int levelId;
        public string levelName;
        public Vector2 ballSpawnPosition;
        public List<ObstacleData> obstacles = new List<ObstacleData>();
        public TargetZoneData targetZone;
        public LevelBounds bounds;
        public float timeLimit = -1f;
        public int parRotations = 3;
        public float gravity = -9.81f;
        public DifficultyLevel difficulty = DifficultyLevel.Easy;
        
        private int currentRotations = 0;
        private float elapsedTime = 0f;
        private bool isCompleted = false;
        private bool isFailed = false;
        
        public int CurrentRotations => currentRotations;
        public float ElapsedTime => elapsedTime;
        public bool IsCompleted => isCompleted;
        public bool IsFailed => isFailed;
        
        public event Action<int> OnRotationCountChanged;
        public event Action<float> OnTimeChanged;
        public event Action OnLevelCompleted;
        public event Action OnLevelFailed;
        
        public void IncrementRotation()
        {
            currentRotations++;
            OnRotationCountChanged?.Invoke(currentRotations);
        }
        
        public void UpdateTime(float deltaTime)
        {
            if (isCompleted || isFailed)
                return;
                
            elapsedTime += deltaTime;
            OnTimeChanged?.Invoke(elapsedTime);
            
            if (timeLimit > 0 && elapsedTime >= timeLimit)
            {
                SetFailed();
            }
        }
        
        public void SetCompleted()
        {
            if (!isCompleted && !isFailed)
            {
                isCompleted = true;
                OnLevelCompleted?.Invoke();
            }
        }
        
        public void SetFailed()
        {
            if (!isCompleted && !isFailed)
            {
                isFailed = true;
                OnLevelFailed?.Invoke();
            }
        }
        
        public void ResetLevel()
        {
            currentRotations = 0;
            elapsedTime = 0f;
            isCompleted = false;
            isFailed = false;
            
            foreach (var obstacle in obstacles)
            {
                obstacle.currentRotation = obstacle.initialRotation;
            }
        }
        
        public int CalculateStarRating()
        {
            if (!isCompleted)
                return 0;
                
            if (currentRotations <= parRotations)
                return 3;
            else if (currentRotations <= parRotations * 1.5f)
                return 2;
            else
                return 1;
        }
        
        public LevelModel Clone()
        {
            var clonedLevel = new LevelModel
            {
                levelId = this.levelId,
                levelName = this.levelName,
                ballSpawnPosition = this.ballSpawnPosition,
                targetZone = this.targetZone?.Clone(),
                bounds = this.bounds?.Clone(),
                timeLimit = this.timeLimit,
                parRotations = this.parRotations,
                gravity = this.gravity,
                difficulty = this.difficulty
            };
            
            foreach (var obstacle in obstacles)
            {
                clonedLevel.obstacles.Add(obstacle.Clone());
            }
            
            return clonedLevel;
        }
    }
    
    [Serializable]
    public class ObstacleData
    {
        public string id;
        public Vector2 position;
        public float initialRotation;
        public float currentRotation;
        public ObstacleType type;
        public Vector2 size = Vector2.one;
        public bool isRotatable;
        public int rotationLimit = -1;
        
        public ObstacleData Clone()
        {
            return new ObstacleData
            {
                id = this.id,
                position = this.position,
                initialRotation = this.initialRotation,
                currentRotation = this.currentRotation,
                type = this.type,
                size = this.size,
                isRotatable = this.isRotatable,
                rotationLimit = this.rotationLimit
            };
        }
    }
    
    [Serializable]
    public class TargetZoneData
    {
        public Vector2 position;
        public Vector2 size;
        public float successDelay = 0.5f;
        public Color zoneColor = Color.green;
        
        public TargetZoneData Clone()
        {
            return new TargetZoneData
            {
                position = this.position,
                size = this.size,
                successDelay = this.successDelay,
                zoneColor = this.zoneColor
            };
        }
    }
    
    [Serializable]
    public class LevelBounds
    {
        public float leftBound = -5f;
        public float rightBound = 5f;
        public float topBound = 10f;
        public float bottomBound = -10f;
        
        public bool IsOutOfBounds(Vector2 position)
        {
            return position.x < leftBound || position.x > rightBound ||
                   position.y < bottomBound || position.y > topBound;
        }
        
        public LevelBounds Clone()
        {
            return new LevelBounds
            {
                leftBound = this.leftBound,
                rightBound = this.rightBound,
                topBound = this.topBound,
                bottomBound = this.bottomBound
            };
        }
    }
    
    public enum DifficultyLevel
    {
        Easy,
        Medium,
        Hard
    }
}