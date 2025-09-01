using UnityEngine;
using System;

namespace GravityDrop.Models
{
    [Serializable]
    public class ObstacleModel
    {
        public string obstacleId;
        public ObstacleType type;
        public float currentRotation;
        public float targetRotation;
        public float rotationSpeed = 180f;
        public float rotationIncrement = 45f;
        public bool isRotatable;
        public int rotationLimit = -1;
        public int currentRotations = 0;
        public Vector2 position;
        public Vector2 size = Vector2.one;
        public float bounciness = 0.7f;
        public float friction = 0.3f;
        
        private bool isRotating;
        public event Action<float> OnRotationChanged;
        public event Action OnRotationComplete;
        
        public bool IsRotating => isRotating;
        
        public bool CanRotate()
        {
            if (!isRotatable || isRotating)
                return false;
                
            if (rotationLimit > 0 && currentRotations >= rotationLimit)
                return false;
                
            return true;
        }
        
        public void StartRotation()
        {
            if (!CanRotate())
                return;
                
            targetRotation = currentRotation + rotationIncrement;
            targetRotation = NormalizeAngle(targetRotation);
            isRotating = true;
            currentRotations++;
        }
        
        public void UpdateRotation(float deltaTime)
        {
            if (!isRotating)
                return;
                
            float rotationDelta = rotationSpeed * deltaTime;
            float angleDifference = Mathf.DeltaAngle(currentRotation, targetRotation);
            
            if (Mathf.Abs(angleDifference) <= rotationDelta)
            {
                currentRotation = targetRotation;
                isRotating = false;
                OnRotationComplete?.Invoke();
            }
            else
            {
                currentRotation += Mathf.Sign(angleDifference) * rotationDelta;
            }
            
            currentRotation = NormalizeAngle(currentRotation);
            OnRotationChanged?.Invoke(currentRotation);
        }
        
        private float NormalizeAngle(float angle)
        {
            while (angle < 0f)
                angle += 360f;
            while (angle >= 360f)
                angle -= 360f;
            return angle;
        }
        
        public void ResetRotationCount()
        {
            currentRotations = 0;
        }
        
        public ObstacleModel Clone()
        {
            return new ObstacleModel
            {
                obstacleId = this.obstacleId,
                type = this.type,
                currentRotation = this.currentRotation,
                targetRotation = this.targetRotation,
                rotationSpeed = this.rotationSpeed,
                rotationIncrement = this.rotationIncrement,
                isRotatable = this.isRotatable,
                rotationLimit = this.rotationLimit,
                currentRotations = this.currentRotations,
                position = this.position,
                size = this.size,
                bounciness = this.bounciness,
                friction = this.friction
            };
        }
    }
    
    public enum ObstacleType
    {
        Static,
        Rotating,
        Moving,
        Breakable
    }
}