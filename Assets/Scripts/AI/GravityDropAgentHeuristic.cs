using UnityEngine;
using Unity.MLAgents.Actuators;
using System.Collections.Generic;
using GravityDrop.Views;

namespace GravityDrop.AI
{
    public partial class GravityDropAgent
    {
        [Header("Heuristic Settings")]
        [SerializeField] private bool enableHeuristicDebugLogs = false;
        [SerializeField] private float heuristicDecisionInterval = 0.5f;
        
        private float lastHeuristicDecisionTime = 0f;
        private int lastSelectedObstacle = -1;
        
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var discreteActions = actionsOut.DiscreteActions;
            
            // Default action: do nothing
            discreteActions[0] = 0;
            
            // Check if we should make a decision
            if (Time.time - lastHeuristicDecisionTime < heuristicDecisionInterval)
                return;
                
            // Ensure we have necessary components
            if (currentBall == null || targetZone == null || rotatableObstacles == null || rotatableObstacles.Count == 0)
                return;
            
            // Get current state
            Vector2 ballPos = currentBall.Position;
            Vector2 ballVel = currentBall.Velocity;
            Vector2 targetPos = targetZone.transform.position;
            
            // Strategy: Find the obstacle that most blocks the path to the target
            int bestObstacleIndex = SelectBestObstacleToRotate(ballPos, ballVel, targetPos);
            
            if (bestObstacleIndex >= 0)
            {
                discreteActions[0] = bestObstacleIndex;
                lastHeuristicDecisionTime = Time.time;
                lastSelectedObstacle = bestObstacleIndex;
                
                if (enableHeuristicDebugLogs)
                {
                    Debug.Log($"Heuristic: Rotating obstacle {bestObstacleIndex} at position {rotatableObstacles[bestObstacleIndex].transform.position}");
                }
            }
        }
        
        private int SelectBestObstacleToRotate(Vector2 ballPos, Vector2 ballVel, Vector2 targetPos)
        {
            int bestObstacle = -1;
            float bestScore = float.MinValue;
            
            // Calculate predicted ball path
            Vector2 predictedPath = ballPos + ballVel.normalized * 5f; // Look 5 units ahead
            
            for (int i = 0; i < rotatableObstacles.Count; i++)
            {
                if (rotatableObstacles[i] == null || !rotatableObstacles[i].CanRotate)
                    continue;
                
                // Don't select the same obstacle repeatedly
                if (i == lastSelectedObstacle && Time.time - lastHeuristicDecisionTime < 2f)
                    continue;
                
                float score = CalculateObstacleScore(rotatableObstacles[i], ballPos, ballVel, targetPos, predictedPath);
                
                if (score > bestScore)
                {
                    bestScore = score;
                    bestObstacle = i;
                }
            }
            
            return bestObstacle;
        }
        
        private float CalculateObstacleScore(ObstacleView obstacle, Vector2 ballPos, Vector2 ballVel, Vector2 targetPos, Vector2 predictedPath)
        {
            Vector2 obstaclePos = obstacle.transform.position;
            float score = 0f;
            
            // 1. Priority to obstacles near the ball's predicted path
            float distanceToPath = DistancePointToLine(obstaclePos, ballPos, predictedPath);
            if (distanceToPath < 2f) // Within 2 units of path
            {
                score += (2f - distanceToPath) * 10f;
            }
            
            // 2. Priority to obstacles between ball and target
            if (IsObstacleBetweenPoints(obstaclePos, ballPos, targetPos))
            {
                score += 15f;
            }
            
            // 3. Priority to obstacles below the ball (they can affect gravity drop)
            if (obstaclePos.y < ballPos.y && obstaclePos.y > targetPos.y)
            {
                score += 8f;
            }
            
            // 4. Consider ball velocity - prioritize obstacles in movement direction
            Vector2 toBall = obstaclePos - ballPos;
            float velocityAlignment = Vector2.Dot(ballVel.normalized, toBall.normalized);
            if (velocityAlignment > 0.5f) // Obstacle is in front of ball
            {
                score += velocityAlignment * 5f;
            }
            
            // 5. Penalty for obstacles too far from action
            float distanceToBall = Vector2.Distance(obstaclePos, ballPos);
            if (distanceToBall > 5f)
            {
                score -= (distanceToBall - 5f) * 2f;
            }
            
            // 6. Bonus for obstacles that haven't been rotated recently
            if (obstacle.GetComponent<ObstacleRotationTracker>() != null)
            {
                var tracker = obstacle.GetComponent<ObstacleRotationTracker>();
                float timeSinceRotation = Time.time - tracker.lastRotationTime;
                score += Mathf.Min(timeSinceRotation * 0.5f, 5f);
            }
            
            return score;
        }
        
        private bool IsObstacleBetweenPoints(Vector2 obstaclePos, Vector2 point1, Vector2 point2)
        {
            // Check if obstacle is roughly between two points
            float minX = Mathf.Min(point1.x, point2.x);
            float maxX = Mathf.Max(point1.x, point2.x);
            float minY = Mathf.Min(point1.y, point2.y);
            float maxY = Mathf.Max(point1.y, point2.y);
            
            return obstaclePos.x >= minX - 1f && obstaclePos.x <= maxX + 1f &&
                   obstaclePos.y >= minY - 1f && obstaclePos.y <= maxY + 1f;
        }
        
        private float DistancePointToLine(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            Vector2 lineVec = lineEnd - lineStart;
            Vector2 pointVec = point - lineStart;
            
            float lineLengthSquared = lineVec.sqrMagnitude;
            if (lineLengthSquared == 0)
                return Vector2.Distance(point, lineStart);
            
            float t = Mathf.Max(0, Mathf.Min(1, Vector2.Dot(pointVec, lineVec) / lineLengthSquared));
            Vector2 projection = lineStart + t * lineVec;
            
            return Vector2.Distance(point, projection);
        }
    }
    
    // Helper component to track obstacle rotations
    public class ObstacleRotationTracker : MonoBehaviour
    {
        public float lastRotationTime = 0f;
        public int rotationCount = 0;
        
        public void RecordRotation()
        {
            lastRotationTime = Time.time;
            rotationCount++;
        }
    }
}