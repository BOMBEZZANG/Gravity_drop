using UnityEngine;
using System;
using System.Collections;
using GravityDrop.Models;

namespace GravityDrop.Views
{
    public class TargetZoneView : MonoBehaviour
    {
        [Header("Components")]
        private BoxCollider2D targetCollider;
        private SpriteRenderer spriteRenderer;
        
        [Header("Visual Settings")]
        [SerializeField] private Color zoneColor = new Color(0, 1, 0, 0.3f);
        [SerializeField] private Color activeColor = new Color(0, 1, 0, 0.6f);
        [SerializeField] private float pulseSpeed = 2f;
        [SerializeField] private float pulseAmount = 0.1f;
        
        [Header("Success Detection")]
        private float successDelay = 0.5f;
        private float currentStayTime = 0f;
        private bool ballInZone = false;
        private BallView currentBall;
        
        private TargetZoneData data;
        private Vector3 originalScale;
        private Coroutine pulseCoroutine;
        
        public event Action<BallView> OnBallEntered;
        public event Action<BallView> OnBallExited;
        public event Action OnSuccessTriggered;
        
        public bool IsBallInZone => ballInZone;
        public float Progress => successDelay > 0 ? currentStayTime / successDelay : 0f;
        
        private void Awake()
        {
            InitializeComponents();
        }
        
        private void InitializeComponents()
        {
            targetCollider = GetComponent<BoxCollider2D>();
            if (!targetCollider)
                targetCollider = gameObject.AddComponent<BoxCollider2D>();
                
            targetCollider.isTrigger = true;
            
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (!spriteRenderer)
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                
            gameObject.tag = "TargetZone";
            gameObject.layer = LayerMask.NameToLayer("TargetZone");
            
            originalScale = transform.localScale;
        }
        
        public void Initialize(TargetZoneData targetData)
        {
            if (targetData == null)
            {
                UnityEngine.Debug.LogError("TargetZoneView: Cannot initialize with null data");
                return;
            }
            
            data = targetData;
            ApplyDataToView();
            StartPulseEffect();
        }
        
        private void ApplyDataToView()
        {
            if (data == null)
                return;
                
            transform.position = data.position;
            transform.localScale = new Vector3(data.size.x, data.size.y, 1f);
            originalScale = transform.localScale;
            
            targetCollider.size = Vector2.one;
            
            successDelay = data.successDelay;
            zoneColor = data.zoneColor;
            
            if (spriteRenderer)
            {
                spriteRenderer.color = zoneColor;
                CreateVisualIndicator();
            }
        }
        
        private void CreateVisualIndicator()
        {
            GameObject border = new GameObject("Border");
            border.transform.SetParent(transform);
            border.transform.localPosition = Vector3.zero;
            border.transform.localScale = Vector3.one;
            
            LineRenderer lineRenderer = border.AddComponent<LineRenderer>();
            lineRenderer.startWidth = 0.05f;
            lineRenderer.endWidth = 0.05f;
            lineRenderer.loop = true;
            lineRenderer.useWorldSpace = false;
            
            Vector3[] corners = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0),
                new Vector3(0.5f, -0.5f, 0),
                new Vector3(0.5f, 0.5f, 0),
                new Vector3(-0.5f, 0.5f, 0)
            };
            
            lineRenderer.positionCount = corners.Length;
            lineRenderer.SetPositions(corners);
            
            Color borderColor = zoneColor;
            borderColor.a = 1f;
            lineRenderer.startColor = borderColor;
            lineRenderer.endColor = borderColor;
        }
        
        private void OnTriggerEnter2D(Collider2D other)
        {
            BallView ball = other.GetComponent<BallView>();
            if (ball != null && ball.Model != null && ball.Model.currentState == BallState.Falling)
            {
                HandleBallEnter(ball);
            }
        }
        
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!ballInZone)
                return;
                
            BallView ball = other.GetComponent<BallView>();
            if (ball != null && ball == currentBall)
            {
                UpdateSuccessTimer(Time.deltaTime);
            }
        }
        
        private void OnTriggerExit2D(Collider2D other)
        {
            BallView ball = other.GetComponent<BallView>();
            if (ball != null && ball == currentBall)
            {
                HandleBallExit(ball);
            }
        }
        
        private void HandleBallEnter(BallView ball)
        {
            ballInZone = true;
            currentBall = ball;
            currentStayTime = 0f;
            
            OnBallEntered?.Invoke(ball);
            
            if (spriteRenderer)
                spriteRenderer.color = activeColor;
                
            StopPulseEffect();
            StartCoroutine(EnterEffect());
        }
        
        private void HandleBallExit(BallView ball)
        {
            ballInZone = false;
            currentBall = null;
            currentStayTime = 0f;
            
            OnBallExited?.Invoke(ball);
            
            if (spriteRenderer)
                spriteRenderer.color = zoneColor;
                
            StartPulseEffect();
        }
        
        private void UpdateSuccessTimer(float deltaTime)
        {
            currentStayTime += deltaTime;
            
            if (currentStayTime >= successDelay)
            {
                TriggerSuccess();
            }
            else
            {
                UpdateProgressVisual();
            }
        }
        
        private void UpdateProgressVisual()
        {
            float progress = Progress;
            
            if (spriteRenderer)
            {
                Color color = Color.Lerp(activeColor, Color.green, progress);
                spriteRenderer.color = color;
            }
            
            float scaleMultiplier = 1f + (pulseAmount * progress);
            transform.localScale = originalScale * scaleMultiplier;
        }
        
        private void TriggerSuccess()
        {
            if (currentBall != null && currentBall.Model != null)
            {
                currentBall.Model.SetState(BallState.Success);
            }
            
            OnSuccessTriggered?.Invoke();
            StartCoroutine(SuccessEffect());
        }
        
        private IEnumerator EnterEffect()
        {
            float duration = 0.2f;
            float elapsed = 0f;
            Vector3 startScale = originalScale * 1.2f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.localScale = Vector3.Lerp(startScale, originalScale, t);
                yield return null;
            }
            
            transform.localScale = originalScale;
        }
        
        private IEnumerator SuccessEffect()
        {
            float duration = 0.5f;
            float elapsed = 0f;
            
            GameObject successBurst = CreateSuccessBurst();
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                float scale = Mathf.Lerp(1f, 1.5f, t);
                transform.localScale = originalScale * scale;
                
                if (spriteRenderer)
                {
                    Color color = Color.Lerp(Color.green, Color.white, t);
                    color.a = Mathf.Lerp(0.6f, 0f, t);
                    spriteRenderer.color = color;
                }
                
                yield return null;
            }
            
            Destroy(successBurst);
        }
        
        private GameObject CreateSuccessBurst()
        {
            GameObject burst = new GameObject("SuccessBurst");
            burst.transform.SetParent(transform);
            burst.transform.localPosition = Vector3.zero;
            
            ParticleSystem particles = burst.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.startLifetime = 1f;
            main.startSpeed = 5f;
            main.startSize = 0.3f;
            main.startColor = Color.green;
            
            var emission = particles.emission;
            emission.SetBursts(new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0f, 20)
            });
            
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.5f;
            
            particles.Play();
            
            return burst;
        }
        
        private void StartPulseEffect()
        {
            if (pulseCoroutine != null)
                StopCoroutine(pulseCoroutine);
                
            pulseCoroutine = StartCoroutine(PulseEffect());
        }
        
        private void StopPulseEffect()
        {
            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
            }
            
            transform.localScale = originalScale;
        }
        
        private IEnumerator PulseEffect()
        {
            while (true)
            {
                float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
                transform.localScale = originalScale * scale;
                
                if (spriteRenderer)
                {
                    Color color = zoneColor;
                    color.a = 0.3f + Mathf.Sin(Time.time * pulseSpeed) * 0.1f;
                    spriteRenderer.color = color;
                }
                
                yield return null;
            }
        }
        
        public void Reset()
        {
            ballInZone = false;
            currentBall = null;
            currentStayTime = 0f;
            
            if (spriteRenderer)
                spriteRenderer.color = zoneColor;
                
            transform.localScale = originalScale;
            StartPulseEffect();
        }
        
        private void OnDestroy()
        {
            StopPulseEffect();
        }
        
        public bool ValidateSuccess(BallView ball)
        {
            if (ball == null || ball.Model == null)
                return false;
                
            if (ball.Model.currentState != BallState.Falling)
                return false;
                
            if (ball.Velocity.magnitude > 2f)
                return false;
                
            return true;
        }
    }
}