using UnityEngine;
using System;
using System.Collections;
using GravityDrop.Models;

namespace GravityDrop.Views
{
    public class ObstacleView : MonoBehaviour
    {
        [Header("Components")]
        private Collider2D obstacleCollider;
        private SpriteRenderer spriteRenderer;
        
        [Header("Physics Material")]
        [SerializeField] private PhysicsMaterial2D obstacleMaterial;
        
        [Header("Visual Settings")]
        [SerializeField] private Color normalColor = Color.gray;
        [SerializeField] private Color highlightColor = Color.yellow;
        [SerializeField] private Color rotatingColor = Color.cyan;
        [SerializeField] private float rotationDuration = 0.3f;
        
        [Header("Interaction")]
        [SerializeField] private GameObject rotationPreview;
        [SerializeField] private float previewAlpha = 0.3f;
        
        private ObstacleModel model;
        private bool isHighlighted = false;
        private bool isRotating = false;
        private Coroutine rotationCoroutine;
        
        public event Action<ObstacleView> OnObstacleTapped;
        public event Action<ObstacleView> OnRotationStarted;
        public event Action<ObstacleView> OnRotationCompleted;
        
        public ObstacleModel Model => model;
        public string ObstacleId => model?.obstacleId;
        public bool IsRotatable => model?.isRotatable ?? false;
        public bool CanRotate => model?.CanRotate() ?? false;
        
        private void Awake()
        {
            InitializeComponents();
        }
        
        private void InitializeComponents()
        {
            try
            {
                obstacleCollider = GetComponent<Collider2D>();
                if (obstacleCollider == null)
                {
                    BoxCollider2D boxCollider = gameObject.AddComponent<BoxCollider2D>();
                    obstacleCollider = boxCollider;
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"ObstacleView: Failed to initialize collider components: {e.Message}");
            }
            
            try
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    // Don't add SpriteRenderer if MeshRenderer exists
                    if (GetComponent<MeshRenderer>() == null)
                        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"ObstacleView: Failed to initialize renderer components: {e.Message}");
            }
                
            try
            {
                ConfigurePhysics();
                gameObject.tag = "Obstacle";
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"ObstacleView: Failed to configure physics or tag: {e.Message}");
            }
        }
        
        private void ConfigurePhysics()
        {
            if (!obstacleMaterial)
            {
                obstacleMaterial = new PhysicsMaterial2D("ObstaclePhysics");
                obstacleMaterial.friction = 0.3f;
                obstacleMaterial.bounciness = 0.7f;
            }
            
            if (obstacleCollider is BoxCollider2D boxCollider)
            {
                boxCollider.sharedMaterial = obstacleMaterial;
            }
            else if (obstacleCollider is PolygonCollider2D polyCollider)
            {
                polyCollider.sharedMaterial = obstacleMaterial;
            }
        }
        
        public void Initialize(ObstacleModel obstacleModel)
        {
            if (obstacleModel == null)
            {
                UnityEngine.Debug.LogError("ObstacleView: Cannot initialize with null model");
                return;
            }
            
            model = obstacleModel;
            ApplyModelToView();
            SetupRotationPreview();
            
            if (model != null)
            {
                model.OnRotationChanged += HandleRotationChanged;
                model.OnRotationComplete += HandleRotationComplete;
            }
            
            UpdateVisualState();
        }
        
        private void ApplyModelToView()
        {
            if (model == null)
                return;
                
            transform.position = model.position;
            transform.localScale = new Vector3(model.size.x, model.size.y, 1f);
            transform.rotation = Quaternion.Euler(0, 0, model.currentRotation);
            
            if (obstacleMaterial)
            {
                obstacleMaterial.friction = model.friction;
                obstacleMaterial.bounciness = model.bounciness;
            }
            
            if (!model.isRotatable && spriteRenderer)
            {
                spriteRenderer.color = normalColor;
            }
        }
        
        private void SetupRotationPreview()
        {
            if (!model.isRotatable || rotationPreview == null)
                return;
                
            rotationPreview.SetActive(false);
            
            SpriteRenderer previewRenderer = rotationPreview.GetComponent<SpriteRenderer>();
            if (previewRenderer && spriteRenderer)
            {
                previewRenderer.sprite = spriteRenderer.sprite;
                Color previewColor = spriteRenderer.color;
                previewColor.a = previewAlpha;
                previewRenderer.color = previewColor;
            }
        }
        
        private void OnMouseDown()
        {
            if (model == null || !model.isRotatable)
                return;
                
            HandleTap();
        }
        
        private void OnMouseEnter()
        {
            if (model == null || !model.isRotatable)
                return;
                
            SetHighlight(true);
            ShowRotationPreview(true);
        }
        
        private void OnMouseExit()
        {
            SetHighlight(false);
            ShowRotationPreview(false);
        }
        
        public void HandleTap()
        {
            if (!CanRotate)
            {
                PlayCannotRotateEffect();
                return;
            }
            
            OnObstacleTapped?.Invoke(this);
            RotateObstacle();
        }
        
        public void RotateObstacle()
        {
            if (!CanRotate)
                return;
                
            model.StartRotation();
            OnRotationStarted?.Invoke(this);
            
            if (rotationCoroutine != null)
                StopCoroutine(rotationCoroutine);
                
            rotationCoroutine = StartCoroutine(SmoothRotation(model.targetRotation));
        }
        
        private IEnumerator SmoothRotation(float targetAngle)
        {
            isRotating = true;
            UpdateVisualState();
            
            float startAngle = transform.rotation.eulerAngles.z;
            float endAngle = targetAngle;
            float elapsed = 0f;
            
            while (elapsed < rotationDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / rotationDuration;
                t = Mathf.SmoothStep(0, 1, t);
                
                float currentAngle = Mathf.LerpAngle(startAngle, endAngle, t);
                transform.rotation = Quaternion.Euler(0, 0, currentAngle);
                
                yield return null;
            }
            
            transform.rotation = Quaternion.Euler(0, 0, endAngle);
            model.currentRotation = endAngle;
            
            isRotating = false;
            UpdateVisualState();
            OnRotationCompleted?.Invoke(this);
        }
        
        private void HandleRotationChanged(float newRotation)
        {
            if (!isRotating)
            {
                transform.rotation = Quaternion.Euler(0, 0, newRotation);
            }
        }
        
        private void HandleRotationComplete()
        {
            UpdateVisualState();
            ShowRotationPreview(isHighlighted);
        }
        
        private void SetHighlight(bool highlight)
        {
            isHighlighted = highlight;
            UpdateVisualState();
        }
        
        private void ShowRotationPreview(bool show)
        {
            if (!rotationPreview || !model.isRotatable)
                return;
                
            if (show && CanRotate)
            {
                rotationPreview.SetActive(true);
                float previewAngle = model.currentRotation + model.rotationIncrement;
                rotationPreview.transform.rotation = Quaternion.Euler(0, 0, previewAngle);
            }
            else
            {
                rotationPreview.SetActive(false);
            }
        }
        
        private void UpdateVisualState()
        {
            if (spriteRenderer == null)
            {
                // Try using MeshRenderer instead
                MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
                if (meshRenderer != null && meshRenderer.material != null)
                {
                    UpdateMeshRendererColor(meshRenderer);
                }
                return;
            }
                
            if (!model.isRotatable)
            {
                spriteRenderer.color = normalColor;
            }
            else if (isRotating)
            {
                spriteRenderer.color = rotatingColor;
            }
            else if (isHighlighted)
            {
                spriteRenderer.color = highlightColor;
            }
            else
            {
                spriteRenderer.color = model.CanRotate() ? Color.white : Color.gray;
            }
        }
        
        private void UpdateMeshRendererColor(MeshRenderer meshRenderer)
        {
            Color targetColor;
            
            if (!model.isRotatable)
            {
                targetColor = normalColor;
            }
            else if (isRotating)
            {
                targetColor = rotatingColor;
            }
            else if (isHighlighted)
            {
                targetColor = highlightColor;
            }
            else
            {
                targetColor = model.CanRotate() ? Color.white : Color.gray;
            }
            
            meshRenderer.material.color = targetColor;
        }
        
        private void PlayCannotRotateEffect()
        {
            StartCoroutine(ShakeEffect());
        }
        
        private IEnumerator ShakeEffect()
        {
            Vector3 originalPosition = transform.position;
            float duration = 0.2f;
            float magnitude = 0.1f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float x = originalPosition.x + UnityEngine.Random.Range(-magnitude, magnitude);
                transform.position = new Vector3(x, originalPosition.y, originalPosition.z);
                yield return null;
            }
            
            transform.position = originalPosition;
        }
        
        public void ResetRotation()
        {
            if (model == null)
                return;
                
            model.currentRotation = 0f;
            model.targetRotation = 0f;
            model.ResetRotationCount();
            transform.rotation = Quaternion.identity;
            UpdateVisualState();
        }
        
        private void Update()
        {
            if (model != null && model.IsRotating)
            {
                model.UpdateRotation(Time.deltaTime);
            }
        }
        
        private void OnDestroy()
        {
            if (model != null)
            {
                model.OnRotationChanged -= HandleRotationChanged;
                model.OnRotationComplete -= HandleRotationComplete;
            }
            
            if (rotationCoroutine != null)
            {
                StopCoroutine(rotationCoroutine);
            }
        }
        
        public void SetPhysicsMaterial(PhysicsMaterial2D material)
        {
            obstacleMaterial = material;
            
            if (obstacleCollider is BoxCollider2D boxCollider)
            {
                boxCollider.sharedMaterial = material;
            }
            else if (obstacleCollider is PolygonCollider2D polyCollider)
            {
                polyCollider.sharedMaterial = material;
            }
        }
        
        public void SetInteractable(bool interactable)
        {
            enabled = interactable;
            if (!interactable)
            {
                SetHighlight(false);
                ShowRotationPreview(false);
            }
        }
    }
}