using UnityEngine;
using System.Collections.Generic;
using GravityDrop.Models;

namespace GravityDrop.Utils
{
    public static class GameUtility
    {
        public static Vector2 ClampToWorldBounds(Vector2 position, LevelBounds bounds)
        {
            if (bounds == null)
                return position;
                
            return new Vector2(
                Mathf.Clamp(position.x, bounds.leftBound, bounds.rightBound),
                Mathf.Clamp(position.y, bounds.bottomBound, bounds.topBound)
            );
        }
        
        public static bool IsPositionInBounds(Vector2 position, LevelBounds bounds)
        {
            if (bounds == null)
                return true;
                
            return position.x >= bounds.leftBound && position.x <= bounds.rightBound &&
                   position.y >= bounds.bottomBound && position.y <= bounds.topBound;
        }
        
        public static float CalculateBounceAngle(Vector2 incomingVelocity, Vector2 surfaceNormal)
        {
            return Vector2.Angle(Vector2.Reflect(incomingVelocity, surfaceNormal), Vector2.right);
        }
        
        public static Vector2 CalculateReflectedVelocity(Vector2 velocity, Vector2 normal, float bounciness = 0.6f)
        {
            return Vector2.Reflect(velocity, normal) * bounciness;
        }
        
        public static float NormalizeAngle(float angle)
        {
            while (angle < 0f)
                angle += 360f;
            while (angle >= 360f)
                angle -= 360f;
            return angle;
        }
        
        public static float CalculateRotationIncrement(float currentAngle, float increment = 45f)
        {
            float normalizedAngle = NormalizeAngle(currentAngle);
            float nextAngle = normalizedAngle + increment;
            return NormalizeAngle(nextAngle);
        }
        
        public static int CalculateStarRating(int rotationsUsed, int parRotations)
        {
            if (rotationsUsed <= parRotations)
                return 3;
            else if (rotationsUsed <= parRotations * 1.5f)
                return 2;
            else
                return 1;
        }
        
        public static DifficultyLevel GetDifficultyFromLevel(int levelIndex)
        {
            if (levelIndex < Constants.GameSettings.EASY_LEVELS)
                return DifficultyLevel.Easy;
            else if (levelIndex < Constants.GameSettings.EASY_LEVELS + Constants.GameSettings.MEDIUM_LEVELS)
                return DifficultyLevel.Medium;
            else
                return DifficultyLevel.Hard;
        }
        
        public static Color GetDifficultyColor(DifficultyLevel difficulty)
        {
            switch (difficulty)
            {
                case DifficultyLevel.Easy:
                    return Color.green;
                case DifficultyLevel.Medium:
                    return Color.yellow;
                case DifficultyLevel.Hard:
                    return Color.red;
                default:
                    return Color.white;
            }
        }
        
        public static Vector2 GetRandomPositionInBounds(LevelBounds bounds)
        {
            if (bounds == null)
                return Vector2.zero;
                
            return new Vector2(
                Random.Range(bounds.leftBound, bounds.rightBound),
                Random.Range(bounds.bottomBound, bounds.topBound)
            );
        }
        
        public static bool IsOverlapping(Vector2 pos1, Vector2 size1, Vector2 pos2, Vector2 size2)
        {
            return Mathf.Abs(pos1.x - pos2.x) < (size1.x + size2.x) * 0.5f &&
                   Mathf.Abs(pos1.y - pos2.y) < (size1.y + size2.y) * 0.5f;
        }
        
        public static float CalculateDistance(Vector2 pos1, Vector2 pos2)
        {
            return Vector2.Distance(pos1, pos2);
        }
        
        public static Vector2 GetDirectionVector(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
        
        public static string FormatTime(float timeInSeconds)
        {
            int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
            int seconds = Mathf.FloorToInt(timeInSeconds % 60f);
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }
        
        public static string FormatScore(int score)
        {
            return score.ToString("N0");
        }
        
        public static void SetupPhysicsLayers()
        {
            int ballLayer = Constants.Layers.BALL;
            int obstacleLayer = Constants.Layers.OBSTACLE;
            int targetZoneLayer = Constants.Layers.TARGET_ZONE;
            int boundaryLayer = Constants.Layers.BOUNDARY;
            int uiLayer = Constants.Layers.UI;
            
            Physics2D.IgnoreLayerCollision(ballLayer, ballLayer);
            Physics2D.IgnoreLayerCollision(obstacleLayer, obstacleLayer);
            Physics2D.IgnoreLayerCollision(obstacleLayer, targetZoneLayer);
            Physics2D.IgnoreLayerCollision(obstacleLayer, boundaryLayer);
            Physics2D.IgnoreLayerCollision(targetZoneLayer, targetZoneLayer);
            Physics2D.IgnoreLayerCollision(targetZoneLayer, boundaryLayer);
            Physics2D.IgnoreLayerCollision(boundaryLayer, boundaryLayer);
            Physics2D.IgnoreLayerCollision(uiLayer, ballLayer);
            Physics2D.IgnoreLayerCollision(uiLayer, obstacleLayer);
            Physics2D.IgnoreLayerCollision(uiLayer, targetZoneLayer);
            Physics2D.IgnoreLayerCollision(uiLayer, boundaryLayer);
        }
        
        public static LayerMask CreateLayerMask(params int[] layers)
        {
            LayerMask mask = 0;
            foreach (int layer in layers)
            {
                mask |= (1 << layer);
            }
            return mask;
        }
        
        public static void CreatePhysicsMaterial(string name, float friction, float bounciness, out PhysicsMaterial2D material)
        {
            material = new PhysicsMaterial2D(name);
            material.friction = friction;
            material.bounciness = bounciness;
        }
        
        public static bool ValidateObstaclePosition(Vector2 position, Vector2 size, LevelBounds bounds, List<ObstacleData> existingObstacles)
        {
            if (!IsPositionInBounds(position, bounds))
                return false;
                
            foreach (var obstacle in existingObstacles)
            {
                if (IsOverlapping(position, size, obstacle.position, obstacle.size))
                    return false;
            }
            
            return true;
        }
        
        public static Vector2 GetSafeObstaclePosition(Vector2 preferredPosition, Vector2 size, LevelBounds bounds, List<ObstacleData> existingObstacles, int maxAttempts = 10)
        {
            Vector2 position = preferredPosition;
            
            for (int i = 0; i < maxAttempts; i++)
            {
                if (ValidateObstaclePosition(position, size, bounds, existingObstacles))
                    return position;
                    
                position = GetRandomPositionInBounds(bounds);
            }
            
            UnityEngine.Debug.LogWarning("Could not find safe position for obstacle after " + maxAttempts + " attempts");
            return preferredPosition;
        }
        
        public static void DebugDrawBounds(LevelBounds bounds, Color color, float duration = 0.1f)
        {
            if (bounds == null)
                return;
                
            Vector2 bottomLeft = new Vector2(bounds.leftBound, bounds.bottomBound);
            Vector2 bottomRight = new Vector2(bounds.rightBound, bounds.bottomBound);
            Vector2 topRight = new Vector2(bounds.rightBound, bounds.topBound);
            Vector2 topLeft = new Vector2(bounds.leftBound, bounds.topBound);
            
            UnityEngine.Debug.DrawLine(bottomLeft, bottomRight, color, duration);
            UnityEngine.Debug.DrawLine(bottomRight, topRight, color, duration);
            UnityEngine.Debug.DrawLine(topRight, topLeft, color, duration);
            UnityEngine.Debug.DrawLine(topLeft, bottomLeft, color, duration);
        }
        
        public static void DebugLogGameState(string context, object data)
        {
            if (Constants.Debug.ENABLE_DEBUG_LOGS)
            {
                UnityEngine.Debug.Log($"[{context}] {data}");
            }
        }
        
        public static void DebugLogError(string context, string error)
        {
            UnityEngine.Debug.LogError($"[{context}] ERROR: {error}");
        }
        
        public static void DebugLogWarning(string context, string warning)
        {
            UnityEngine.Debug.LogWarning($"[{context}] WARNING: {warning}");
        }
    }
    
    public static class MathUtility
    {
        public static float SmoothStep(float edge0, float edge1, float x)
        {
            x = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return x * x * (3.0f - 2.0f * x);
        }
        
        public static float Bounce(float t)
        {
            if (t < (1f / 2.75f))
            {
                return 7.5625f * t * t;
            }
            else if (t < (2f / 2.75f))
            {
                return 7.5625f * (t -= (1.5f / 2.75f)) * t + 0.75f;
            }
            else if (t < (2.5f / 2.75f))
            {
                return 7.5625f * (t -= (2.25f / 2.75f)) * t + 0.9375f;
            }
            else
            {
                return 7.5625f * (t -= (2.625f / 2.75f)) * t + 0.984375f;
            }
        }
        
        public static float Elastic(float t)
        {
            return Mathf.Sin(13f * (Mathf.PI * 0.5f) * t) * Mathf.Pow(2f, 10f * (t - 1f));
        }
    }
}