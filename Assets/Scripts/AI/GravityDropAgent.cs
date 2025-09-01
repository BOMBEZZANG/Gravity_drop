using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System.Collections.Generic;
using System.Linq;
using GravityDrop.Models;
using GravityDrop.Views;
using GravityDrop.Presenters;
using GravityDrop.Data;
using GravityDrop.Utils;

namespace GravityDrop.AI
{
    public partial class GravityDropAgent : Agent
    {
        [Header("Game Components")]
        [SerializeField] private GamePresenter gamePresenter;
        [SerializeField] private GameView gameView;
        
        [Header("AI Settings")]
        [SerializeField] private float maxEpisodeTime = 30f;
        [SerializeField] private float rotationCooldown = 0.5f;
        [SerializeField] private bool enableDetailedLogging = false;
        
        [Header("Reward Settings")]
        [SerializeField] private float successReward = 1.0f;
        [SerializeField] private float rotationPenalty = -0.01f;
        [SerializeField] private float progressReward = 0.1f;
        [SerializeField] private float stuckPenalty = -0.05f;
        
        private LevelData currentLevel;
        private List<ObstacleView> rotatableObstacles;
        private BallView currentBall;
        private TargetZoneView targetZone;
        
        private float episodeTimer;
        private float lastRotationTime;
        private Vector2 lastBallPosition;
        private float ballStuckTimer;
        private int totalRotations;
        private bool levelCompleted;
        
        // Analytics data
        private List<Vector2> ballTrajectory;
        private List<FailurePoint> failurePoints;
        private float closestDistanceToTarget;
        
        public System.Action<AgentAnalytics> OnEpisodeComplete;
        
        public struct FailurePoint
        {
            public Vector2 ballPosition;
            public float timeStuck;
            public List<float> obstacleRotations;
            public string reason;
            public float timestamp;
        }
        
        public struct AgentAnalytics
        {
            public bool success;
            public float episodeTime;
            public int rotationsUsed;
            public float closestDistance;
            public List<FailurePoint> failures;
            public List<Vector2> trajectory;
            public float efficiency; // success reward / rotations used
        }

        public override void Initialize()
        {
            // Find game components if not assigned
            if (!gamePresenter)
                gamePresenter = FindObjectOfType<GamePresenter>();
            if (!gameView)
                gameView = FindObjectOfType<GameView>();
                
            ballTrajectory = new List<Vector2>();
            failurePoints = new List<FailurePoint>();
            
            // Subscribe to game events
            if (gamePresenter != null)
            {
                gamePresenter.OnLevelCompleted += HandleLevelCompleted;
                gamePresenter.OnLevelFailed += HandleLevelFailed;
            }
        }

        public override void OnEpisodeBegin()
        {
            // Reset episode data
            episodeTimer = 0f;
            lastRotationTime = -rotationCooldown;
            ballStuckTimer = 0f;
            totalRotations = 0;
            levelCompleted = false;
            closestDistanceToTarget = float.MaxValue;
            
            ballTrajectory.Clear();
            failurePoints.Clear();
            
            // Get current level components
            currentLevel = gamePresenter?.CurrentLevel?.ToLevelData();
            rotatableObstacles = gameView?.Obstacles?.Where(o => o.IsRotatable).ToList() ?? new List<ObstacleView>();
            currentBall = gameView?.CurrentBall;
            targetZone = gameView?.TargetZone;
            
            if (currentBall != null)
            {
                lastBallPosition = currentBall.Position;
            }
            
            if (enableDetailedLogging)
            {
                Debug.Log($"AI Episode started - Level: {currentLevel?.levelName}, Rotatable obstacles: {rotatableObstacles.Count}");
            }
            
            // Start the level if not already started
            if (gamePresenter != null && !gamePresenter.IsLevelActive)
            {
                gamePresenter.StartLevel();
            }
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            if (currentBall == null || targetZone == null)
            {
                // Add dummy observations if components not ready
                for (int i = 0; i < GetObservationSpaceSize(); i++)
                {
                    sensor.AddObservation(0f);
                }
                return;
            }
            
            // Ball state (position, velocity) - 4 observations
            Vector2 ballPos = currentBall.Position;
            Vector2 ballVel = currentBall.Velocity;
            sensor.AddObservation(ballPos.x);
            sensor.AddObservation(ballPos.y);
            sensor.AddObservation(ballVel.x);
            sensor.AddObservation(ballVel.y);
            
            // Target zone state (position, size) - 4 observations  
            Vector2 targetPos = targetZone.transform.position;
            Vector2 targetSize = Vector2.one; // Default size
            if (currentLevel?.targetZone != null)
            {
                targetSize = currentLevel.targetZone.size;
            }
            sensor.AddObservation(targetPos.x);
            sensor.AddObservation(targetPos.y);
            sensor.AddObservation(targetSize.x);
            sensor.AddObservation(targetSize.y);
            
            // Distance and direction to target - 2 observations
            Vector2 directionToTarget = targetPos - ballPos;
            sensor.AddObservation(directionToTarget.magnitude);
            sensor.AddObservation(Vector2.Angle(Vector2.down, directionToTarget) / 180f);
            
            // Obstacle states (position, rotation, rotatable) - up to 10 obstacles * 4 = 40 observations
            int maxObstacles = 10;
            for (int i = 0; i < maxObstacles; i++)
            {
                if (i < rotatableObstacles.Count)
                {
                    var obstacle = rotatableObstacles[i];
                    sensor.AddObservation(obstacle.transform.position.x);
                    sensor.AddObservation(obstacle.transform.position.y);
                    sensor.AddObservation(obstacle.transform.rotation.eulerAngles.z / 360f);
                    sensor.AddObservation(obstacle.CanRotate ? 1f : 0f);
                }
                else
                {
                    // Pad with zeros for unused obstacle slots
                    sensor.AddObservation(0f);
                    sensor.AddObservation(0f);
                    sensor.AddObservation(0f);
                    sensor.AddObservation(0f);
                }
            }
            
            // Episode state - 3 observations
            sensor.AddObservation(episodeTimer / maxEpisodeTime);
            sensor.AddObservation(totalRotations / 10f); // Normalized by expected max
            sensor.AddObservation((Time.time - lastRotationTime) / rotationCooldown);
            
            // Total observations: 4 + 4 + 2 + 40 + 3 = 53
        }
        
        private int GetObservationSpaceSize()
        {
            return 53; // As calculated above
        }

        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            if (levelCompleted || rotatableObstacles == null || rotatableObstacles.Count == 0)
                return;
                
            // Action: which obstacle to rotate (discrete action)
            int obstacleIndex = actionBuffers.DiscreteActions[0];
            
            // Check cooldown
            if (Time.time - lastRotationTime < rotationCooldown)
            {
                AddReward(-0.001f); // Small penalty for trying to act too quickly
                return;
            }
            
            // Validate action
            if (obstacleIndex < rotatableObstacles.Count)
            {
                var obstacle = rotatableObstacles[obstacleIndex];
                
                if (obstacle != null && obstacle.CanRotate)
                {
                    // Perform rotation
                    obstacle.HandleTap();
                    lastRotationTime = Time.time;
                    totalRotations++;
                    
                    // Apply rotation penalty
                    AddReward(rotationPenalty);
                    
                    if (enableDetailedLogging)
                    {
                        Debug.Log($"AI rotated obstacle {obstacleIndex} (total: {totalRotations})");
                    }
                }
            }
        }


        private void FixedUpdate()
        {
            if (levelCompleted)
                return;
                
            episodeTimer += Time.fixedDeltaTime;
            
            // Track ball trajectory
            if (currentBall != null)
            {
                Vector2 ballPos = currentBall.Position;
                ballTrajectory.Add(ballPos);
                
                // Calculate distance to target
                if (targetZone != null)
                {
                    float distanceToTarget = Vector2.Distance(ballPos, targetZone.transform.position);
                    if (distanceToTarget < closestDistanceToTarget)
                    {
                        closestDistanceToTarget = distanceToTarget;
                        AddReward(progressReward * 0.01f); // Small reward for getting closer
                    }
                }
                
                // Check if ball is stuck
                float distanceMoved = Vector2.Distance(ballPos, lastBallPosition);
                if (distanceMoved < 0.1f && currentBall.Velocity.magnitude < 0.5f)
                {
                    ballStuckTimer += Time.fixedDeltaTime;
                    if (ballStuckTimer > 3f) // Stuck for 3 seconds
                    {
                        RecordFailurePoint(ballPos, ballStuckTimer, "stuck");
                        AddReward(stuckPenalty);
                        ballStuckTimer = 0f; // Reset to avoid continuous penalties
                    }
                }
                else
                {
                    ballStuckTimer = 0f;
                }
                
                lastBallPosition = ballPos;
            }
            
            // Check episode timeout
            if (episodeTimer >= maxEpisodeTime)
            {
                RecordFailurePoint(lastBallPosition, episodeTimer, "timeout");
                EndEpisode();
            }
        }

        private void HandleLevelCompleted()
        {
            if (levelCompleted) return;
            
            levelCompleted = true;
            AddReward(successReward);
            
            // Efficiency bonus - fewer rotations is better
            float efficiencyBonus = Mathf.Max(0, (10 - totalRotations) * 0.1f);
            AddReward(efficiencyBonus);
            
            if (enableDetailedLogging)
            {
                Debug.Log($"AI solved level in {episodeTimer:F2}s with {totalRotations} rotations");
            }
            
            SendAnalytics(true);
            EndEpisode();
        }

        private void HandleLevelFailed()
        {
            if (levelCompleted) return;
            
            levelCompleted = true;
            RecordFailurePoint(lastBallPosition, episodeTimer, "level_failed");
            
            SendAnalytics(false);
            EndEpisode();
        }
        
        private void RecordFailurePoint(Vector2 position, float time, string reason)
        {
            var failurePoint = new FailurePoint
            {
                ballPosition = position,
                timeStuck = time,
                obstacleRotations = rotatableObstacles?.Select(o => o.transform.rotation.eulerAngles.z).ToList() ?? new List<float>(),
                reason = reason,
                timestamp = episodeTimer
            };
            
            failurePoints.Add(failurePoint);
        }
        
        private void SendAnalytics(bool success)
        {
            var analytics = new AgentAnalytics
            {
                success = success,
                episodeTime = episodeTimer,
                rotationsUsed = totalRotations,
                closestDistance = closestDistanceToTarget,
                failures = new List<FailurePoint>(failurePoints),
                trajectory = new List<Vector2>(ballTrajectory),
                efficiency = totalRotations > 0 ? (success ? 1f : 0f) / totalRotations : 0f
            };
            
            OnEpisodeComplete?.Invoke(analytics);
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            if (gamePresenter != null)
            {
                gamePresenter.OnLevelCompleted -= HandleLevelCompleted;
                gamePresenter.OnLevelFailed -= HandleLevelFailed;
            }
        }
    }
}