using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using GravityDrop.Models;
using GravityDrop.Views;
using GravityDrop.Managers;

namespace GravityDrop.Presenters
{
    public class GamePresenter : MonoBehaviour
    {
        [Header("Models")]
        private LevelModel currentLevel;
        private BallModel ballModel;
        private List<ObstacleModel> obstacleModels = new List<ObstacleModel>();
        
        [Header("Views")]
        private GameView gameView;
        private BallView ballView;
        private List<ObstacleView> obstacleViews = new List<ObstacleView>();
        private TargetZoneView targetZoneView;
        
        [Header("Game State")]
        private bool isLevelActive = false;
        private int totalRotations = 0;
        
        public LevelModel CurrentLevel => currentLevel;
        public bool IsLevelActive => isLevelActive;
        public int TotalRotations => totalRotations;
        
        public event Action<LevelModel> OnLevelInitialized;
        public event Action OnLevelStarted;
        public event Action OnLevelCompleted;
        public event Action OnLevelFailed;
        public event Action<int> OnRotationPerformed;
        
        private void Awake()
        {
            gameView = GetComponent<GameView>();
            if (!gameView)
                gameView = gameObject.AddComponent<GameView>();
        }
        
        public void InitializeLevel(LevelModel level)
        {
            if (level == null)
            {
                UnityEngine.Debug.LogError("GamePresenter: Cannot initialize with null level");
                return;
            }
            
            CleanupLevel();
            
            currentLevel = level;
            isLevelActive = false;
            totalRotations = 0;
            
            SetupLevelEnvironment();
            SpawnObstacles();
            SpawnTargetZone();
            SpawnBall();
            
            SubscribeToLevelEvents();
            
            OnLevelInitialized?.Invoke(currentLevel);
        }
        
        private void SetupLevelEnvironment()
        {
            if (currentLevel.bounds != null)
            {
                gameView.CreateLevelBoundaries(currentLevel.bounds);
            }
            
            Physics2D.gravity = new Vector2(0, currentLevel.gravity);
        }
        
        private void SpawnBall()
        {
            ballModel = new BallModel
            {
                startPosition = currentLevel.ballSpawnPosition,
                currentState = BallState.Idle
            };
            
            ballView = gameView.SpawnBall(ballModel);
            
            if (ballView != null)
            {
                ballView.OnBallOutOfBounds += HandleBallOutOfBounds;
                ballView.OnBallCollision += HandleBallCollision;
            }
        }
        
        private void SpawnObstacles()
        {
            obstacleModels.Clear();
            obstacleViews.Clear();
            
            foreach (var obstacleData in currentLevel.obstacles)
            {
                ObstacleModel model = new ObstacleModel
                {
                    obstacleId = obstacleData.id ?? System.Guid.NewGuid().ToString(),
                    type = obstacleData.type,
                    position = obstacleData.position,
                    size = obstacleData.size,
                    currentRotation = obstacleData.initialRotation,
                    targetRotation = obstacleData.initialRotation,
                    isRotatable = obstacleData.isRotatable || obstacleData.type == ObstacleType.Rotating,
                    rotationLimit = obstacleData.rotationLimit
                };
                
                obstacleModels.Add(model);
                
                ObstacleView view = gameView.SpawnObstacle(obstacleData);
                if (view != null)
                {
                    view.OnObstacleTapped += HandleObstacleTapped;
                    view.OnRotationCompleted += HandleRotationCompleted;
                    obstacleViews.Add(view);
                }
            }
        }
        
        private void SpawnTargetZone()
        {
            if (currentLevel.targetZone != null)
            {
                targetZoneView = gameView.SpawnTargetZone(currentLevel.targetZone);
                
                if (targetZoneView != null)
                {
                    targetZoneView.OnSuccessTriggered += HandleTargetReached;
                }
            }
        }
        
        public void StartLevel()
        {
            if (currentLevel == null || isLevelActive)
                return;
                
            isLevelActive = true;
            totalRotations = 0;
            
            if (ballView != null)
            {
                ballView.StartFalling();
            }
            
            EnableObstacleInteraction(true);
            
            OnLevelStarted?.Invoke();
        }
        
        public void RestartLevel()
        {
            if (currentLevel == null)
                return;
                
            isLevelActive = false;
            currentLevel.ResetLevel();
            
            ResetBall();
            ResetObstacles();
            ResetTargetZone();
            
            totalRotations = 0;
        }
        
        private void ResetBall()
        {
            if (ballView != null)
            {
                ballView.ResetPosition();
                ballModel.SetState(BallState.Idle);
            }
        }
        
        private void ResetObstacles()
        {
            for (int i = 0; i < obstacleViews.Count && i < currentLevel.obstacles.Count; i++)
            {
                var view = obstacleViews[i];
                var data = currentLevel.obstacles[i];
                
                if (view != null && view.Model != null)
                {
                    view.Model.currentRotation = data.initialRotation;
                    view.Model.targetRotation = data.initialRotation;
                    view.Model.ResetRotationCount();
                    view.transform.rotation = Quaternion.Euler(0, 0, data.initialRotation);
                }
            }
        }
        
        private void ResetTargetZone()
        {
            if (targetZoneView != null)
            {
                targetZoneView.Reset();
            }
        }
        
        private void HandleObstacleTapped(ObstacleView obstacle)
        {
            if (!isLevelActive || !obstacle.CanRotate)
                return;
                
            HandleObstacleRotation(obstacle);
        }
        
        public void HandleObstacleRotation(ObstacleView obstacle)
        {
            if (!obstacle || !obstacle.CanRotate)
                return;
                
            obstacle.RotateObstacle();
            totalRotations++;
            currentLevel.IncrementRotation();
            
            OnRotationPerformed?.Invoke(totalRotations);
        }
        
        public void HandleObstacleRotation(string obstacleId)
        {
            var obstacle = obstacleViews.FirstOrDefault(o => o.ObstacleId == obstacleId);
            if (obstacle != null)
            {
                HandleObstacleRotation(obstacle);
            }
        }
        
        private void HandleRotationCompleted(ObstacleView obstacle)
        {
            
        }
        
        private void HandleBallCollision(Collision2D collision)
        {
            
        }
        
        private void HandleBallOutOfBounds()
        {
            if (!isLevelActive)
                return;
                
            HandleLevelFailed();
        }
        
        private void HandleTargetReached()
        {
            if (!isLevelActive)
                return;
                
            HandleLevelCompleted();
        }
        
        private void HandleLevelCompleted()
        {
            isLevelActive = false;
            currentLevel.SetCompleted();
            
            DisableInteractions();
            
            OnLevelCompleted?.Invoke();
        }
        
        private void HandleLevelFailed()
        {
            isLevelActive = false;
            currentLevel.SetFailed();
            
            if (ballModel != null)
            {
                ballModel.SetState(BallState.Failed);
            }
            
            DisableInteractions();
            
            OnLevelFailed?.Invoke();
        }
        
        private void EnableObstacleInteraction(bool enable)
        {
            foreach (var obstacle in obstacleViews)
            {
                if (obstacle != null)
                {
                    obstacle.SetInteractable(enable);
                }
            }
        }
        
        private void DisableInteractions()
        {
            EnableObstacleInteraction(false);
            
            if (ballView != null)
            {
                ballView.Stop();
            }
        }
        
        public void CleanupLevel()
        {
            UnsubscribeFromEvents();
            
            isLevelActive = false;
            totalRotations = 0;
            
            if (gameView != null)
            {
                gameView.ClearLevel();
            }
            
            ballModel = null;
            ballView = null;
            obstacleModels.Clear();
            obstacleViews.Clear();
            targetZoneView = null;
            currentLevel = null;
        }
        
        private void SubscribeToLevelEvents()
        {
            if (currentLevel != null)
            {
                currentLevel.OnLevelCompleted += HandleLevelCompleted;
                currentLevel.OnLevelFailed += HandleLevelFailed;
            }
        }
        
        private void UnsubscribeFromEvents()
        {
            if (ballView != null)
            {
                ballView.OnBallOutOfBounds -= HandleBallOutOfBounds;
                ballView.OnBallCollision -= HandleBallCollision;
            }
            
            foreach (var obstacle in obstacleViews)
            {
                if (obstacle != null)
                {
                    obstacle.OnObstacleTapped -= HandleObstacleTapped;
                    obstacle.OnRotationCompleted -= HandleRotationCompleted;
                }
            }
            
            if (targetZoneView != null)
            {
                targetZoneView.OnSuccessTriggered -= HandleTargetReached;
            }
            
            if (currentLevel != null)
            {
                currentLevel.OnLevelCompleted -= HandleLevelCompleted;
                currentLevel.OnLevelFailed -= HandleLevelFailed;
            }
        }
        
        private void Update()
        {
            if (!isLevelActive || currentLevel == null)
                return;
                
            currentLevel.UpdateTime(Time.deltaTime);
            
            if (ballView != null && currentLevel.bounds != null)
            {
                ballView.CheckBounds(currentLevel.bounds);
            }
        }
        
        private void OnDestroy()
        {
            CleanupLevel();
        }
        
        public BallState GetBallState()
        {
            return ballModel?.currentState ?? BallState.Idle;
        }
        
        public int GetStarRating()
        {
            return currentLevel?.CalculateStarRating() ?? 0;
        }
        
        public void PauseGame()
        {
            Time.timeScale = 0f;
        }
        
        public void ResumeGame()
        {
            Time.timeScale = 1f;
        }
    }
}