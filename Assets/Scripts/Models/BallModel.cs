using UnityEngine;
using System;

namespace GravityDrop.Models
{
    [Serializable]
    public class BallModel
    {
        public float mass = 1.0f;
        public float bounciness = 0.6f;
        public float friction = 0.2f;
        public float gravityScale = 1.0f;
        public float maxVelocity = 20f;
        public float linearDrag = 0.1f;
        public float angularDrag = 0.05f;
        public Vector2 startPosition;
        public BallState currentState = BallState.Idle;
        
        private BallState previousState;
        public event Action<BallState, BallState> OnStateChanged;
        
        public void SetState(BallState newState)
        {
            if (currentState != newState)
            {
                previousState = currentState;
                currentState = newState;
                OnStateChanged?.Invoke(previousState, currentState);
            }
        }
        
        public void ResetToDefault()
        {
            mass = 1.0f;
            bounciness = 0.6f;
            friction = 0.2f;
            gravityScale = 1.0f;
            maxVelocity = 20f;
            linearDrag = 0.1f;
            angularDrag = 0.05f;
            currentState = BallState.Idle;
        }
        
        public BallModel Clone()
        {
            return new BallModel
            {
                mass = this.mass,
                bounciness = this.bounciness,
                friction = this.friction,
                gravityScale = this.gravityScale,
                maxVelocity = this.maxVelocity,
                linearDrag = this.linearDrag,
                angularDrag = this.angularDrag,
                startPosition = this.startPosition,
                currentState = this.currentState
            };
        }
    }
    
    public enum BallState
    {
        Idle,
        Falling,
        Success,
        Failed
    }
}