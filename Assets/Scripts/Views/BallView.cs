using UnityEngine;
using System;
using System.Collections;
using GravityDrop.Models;

namespace GravityDrop.Views
{
    public class BallView : MonoBehaviour
    {
        [Header("Components")]
        private Rigidbody2D rb;
        private CircleCollider2D circleCollider;
        private SpriteRenderer spriteRenderer;
        private TrailRenderer trailRenderer;
        
        [Header("Physics Material")]
        [SerializeField] private PhysicsMaterial2D ballPhysicsMaterial;
        
        [Header("Visual Settings")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color successColor = Color.green;
        [SerializeField] private Color failColor = Color.red;
        
        private BallModel model;
        private Vector2 lastVelocity;
        private bool isInitialized = false;
        
        public event Action<Collision2D> OnBallCollision;
        public event Action OnBallOutOfBounds;
        public event Action OnVelocityExceeded;
        
        public BallModel Model => model;
        public Vector2 Velocity => rb ? rb.linearVelocity : Vector2.zero;
        public Vector2 Position => transform.position;
        
        private void Awake()
        {
            InitializeComponents();
        }
        
        private void InitializeComponents()
        {
            try
            {
                rb = GetComponent<Rigidbody2D>();
                if (rb == null)
                    rb = gameObject.AddComponent<Rigidbody2D>();
                    
                circleCollider = GetComponent<CircleCollider2D>();
                if (circleCollider == null)
                    circleCollider = gameObject.AddComponent<CircleCollider2D>();
                    
                spriteRenderer = GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    // Don't add SpriteRenderer if MeshRenderer exists
                    if (GetComponent<MeshRenderer>() == null)
                        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
                    
                trailRenderer = GetComponent<TrailRenderer>();
                
                ConfigurePhysics();
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"BallView: Failed to initialize components: {e.Message}");
            }
        }
        
        private void ConfigurePhysics()
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = false;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            
            circleCollider.radius = 0.25f;
            
            if (!ballPhysicsMaterial)
            {
                ballPhysicsMaterial = new PhysicsMaterial2D("BallPhysics");
                ballPhysicsMaterial.friction = 0.2f;
                ballPhysicsMaterial.bounciness = 0.6f;
            }
            
            circleCollider.sharedMaterial = ballPhysicsMaterial;
        }
        
        public void Initialize(BallModel ballModel)
        {
            if (ballModel == null)
            {
                UnityEngine.Debug.LogError("BallView: Cannot initialize with null model");
                return;
            }
            
            model = ballModel;
            ApplyModelToPhysics();
            ResetPosition();
            
            if (model != null)
            {
                model.OnStateChanged += HandleStateChanged;
            }
            
            isInitialized = true;
        }
        
        private void ApplyModelToPhysics()
        {
            if (model == null || rb == null || ballPhysicsMaterial == null)
                return;
                
            rb.mass = model.mass;
            rb.gravityScale = model.gravityScale;
            rb.linearDamping = model.linearDrag;
            rb.angularDamping = model.angularDrag;
            
            ballPhysicsMaterial.friction = model.friction;
            ballPhysicsMaterial.bounciness = model.bounciness;
            
            circleCollider.sharedMaterial = ballPhysicsMaterial;
        }
        
        public void StartFalling()
        {
            if (!isInitialized || model == null)
                return;
                
            model.SetState(BallState.Falling);
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            
            if (trailRenderer)
            {
                trailRenderer.Clear();
                trailRenderer.enabled = true;
            }
        }
        
        public void ResetPosition()
        {
            if (model == null)
                return;
                
            transform.position = model.startPosition;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
            
            if (trailRenderer)
            {
                trailRenderer.Clear();
                trailRenderer.enabled = false;
            }
            
            model.SetState(BallState.Idle);
        }
        
        public void Stop()
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
        }
        
        private void FixedUpdate()
        {
            if (!isInitialized || model == null || model.currentState != BallState.Falling)
                return;
                
            CheckVelocityLimits();
            lastVelocity = rb.linearVelocity;
        }
        
        private void CheckVelocityLimits()
        {
            if (rb.linearVelocity.magnitude > model.maxVelocity)
            {
                rb.linearVelocity = rb.linearVelocity.normalized * model.maxVelocity;
                OnVelocityExceeded?.Invoke();
            }
        }
        
        private void OnCollisionEnter2D(Collision2D collision)
        {
            OnBallCollision?.Invoke(collision);
            
            if (collision.gameObject.CompareTag("Obstacle"))
            {
                ApplyBounceEffect();
            }
        }
        
        private void ApplyBounceEffect()
        {
            StartCoroutine(BounceVisualEffect());
        }
        
        private IEnumerator BounceVisualEffect()
        {
            float originalScale = transform.localScale.x;
            float squashScale = originalScale * 0.8f;
            float stretchScale = originalScale * 1.1f;
            
            transform.localScale = new Vector3(stretchScale, squashScale, 1f);
            yield return new WaitForSeconds(0.05f);
            
            transform.localScale = new Vector3(squashScale, stretchScale, 1f);
            yield return new WaitForSeconds(0.05f);
            
            transform.localScale = Vector3.one * originalScale;
        }
        
        private void HandleStateChanged(BallState previousState, BallState newState)
        {
            UpdateVisualState(newState);
            
            switch (newState)
            {
                case BallState.Success:
                    StartCoroutine(SuccessEffect());
                    break;
                case BallState.Failed:
                    StartCoroutine(FailEffect());
                    break;
            }
        }
        
        private void UpdateVisualState(BallState state)
        {
            if (!spriteRenderer)
                return;
                
            switch (state)
            {
                case BallState.Idle:
                case BallState.Falling:
                    spriteRenderer.color = normalColor;
                    break;
                case BallState.Success:
                    spriteRenderer.color = successColor;
                    break;
                case BallState.Failed:
                    spriteRenderer.color = failColor;
                    break;
            }
        }
        
        private IEnumerator SuccessEffect()
        {
            Stop();
            
            float duration = 0.5f;
            float elapsed = 0f;
            Vector3 originalScale = transform.localScale;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = Mathf.Lerp(1f, 1.2f, Mathf.PingPong(t * 4f, 1f));
                transform.localScale = originalScale * scale;
                yield return null;
            }
            
            transform.localScale = originalScale;
        }
        
        private IEnumerator FailEffect()
        {
            Stop();
            
            float duration = 0.3f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float alpha = Mathf.Lerp(1f, 0f, t);
                
                if (spriteRenderer)
                {
                    Color color = spriteRenderer.color;
                    color.a = alpha;
                    spriteRenderer.color = color;
                }
                
                yield return null;
            }
        }
        
        public void CheckBounds(LevelBounds bounds)
        {
            if (bounds != null && bounds.IsOutOfBounds(transform.position))
            {
                model.SetState(BallState.Failed);
                OnBallOutOfBounds?.Invoke();
            }
        }
        
        private void OnDestroy()
        {
            if (model != null)
            {
                model.OnStateChanged -= HandleStateChanged;
            }
        }
        
        public void SetPhysicsMaterial(PhysicsMaterial2D material)
        {
            ballPhysicsMaterial = material;
            if (circleCollider)
                circleCollider.sharedMaterial = material;
        }
        
        public void EnableTrail(bool enable)
        {
            if (trailRenderer)
                trailRenderer.enabled = enable;
        }
    }
}