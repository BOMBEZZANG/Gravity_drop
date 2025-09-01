using UnityEngine;
using System;
using System.Collections;

namespace GravityDrop.Managers
{
    public class InputManager : MonoBehaviour
    {
        private static InputManager instance;
        public static InputManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<InputManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("InputManager");
                        instance = go.AddComponent<InputManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }
        
        [Header("Input Settings")]
        [SerializeField] private LayerMask obstacleLayer = -1;
        [SerializeField] private float tapThreshold = 0.2f;
        [SerializeField] private float doubleTapThreshold = 0.3f;
        [SerializeField] private float maxTouchDistance = 0.5f;
        
        [Header("Camera")]
        private Camera gameCamera;
        
        [Header("Touch State")]
        private Vector2 touchStartPosition;
        private float touchStartTime;
        private bool isTouching = false;
        private float lastTapTime = 0f;
        
        public event Action<Vector2> OnTapDetected;
        public event Action<Vector2> OnDoubleTapDetected;
        public event Action<GameObject> OnObstacleTapped;
        public event Action OnPausePressed;
        public event Action OnRestartPressed;
        
        public bool IsTouching => isTouching;
        public Vector2 CurrentTouchPosition { get; private set; }
        
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            instance = this;
            DontDestroyOnLoad(gameObject);
            
            Initialize();
        }
        
        private void Initialize()
        {
            gameCamera = Camera.main;
            if (!gameCamera)
                gameCamera = FindObjectOfType<Camera>();
        }
        
        private void Update()
        {
            HandleInput();
        }
        
        private void HandleInput()
        {
            #if UNITY_EDITOR || UNITY_STANDALONE
                HandleMouseInput();
            #elif UNITY_ANDROID || UNITY_IOS
                HandleTouchInput();
            #endif
            
            HandleKeyboardInput();
        }
        
        #if UNITY_EDITOR || UNITY_STANDALONE
        private void HandleMouseInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                Vector2 mousePosition = Input.mousePosition;
                HandleTouchStart(mousePosition);
            }
            
            if (Input.GetMouseButton(0))
            {
                Vector2 mousePosition = Input.mousePosition;
                HandleTouchStay(mousePosition);
            }
            
            if (Input.GetMouseButtonUp(0))
            {
                Vector2 mousePosition = Input.mousePosition;
                HandleTouchEnd(mousePosition);
            }
        }
        #endif
        
        #if UNITY_ANDROID || UNITY_IOS
        private void HandleTouchInput()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        HandleTouchStart(touch.position);
                        break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        HandleTouchStay(touch.position);
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        HandleTouchEnd(touch.position);
                        break;
                }
            }
        }
        #endif
        
        private void HandleKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
            {
                OnPausePressed?.Invoke();
            }
            
            if (Input.GetKeyDown(KeyCode.R))
            {
                OnRestartPressed?.Invoke();
            }
        }
        
        private void HandleTouchStart(Vector2 screenPosition)
        {
            touchStartPosition = screenPosition;
            touchStartTime = Time.time;
            isTouching = true;
            CurrentTouchPosition = screenPosition;
        }
        
        private void HandleTouchStay(Vector2 screenPosition)
        {
            CurrentTouchPosition = screenPosition;
        }
        
        private void HandleTouchEnd(Vector2 screenPosition)
        {
            if (!isTouching)
                return;
                
            isTouching = false;
            CurrentTouchPosition = screenPosition;
            
            float touchDuration = Time.time - touchStartTime;
            float touchDistance = Vector2.Distance(touchStartPosition, screenPosition);
            
            if (IsValidTap(touchDuration, touchDistance))
            {
                ProcessTap(screenPosition);
            }
        }
        
        private bool IsValidTap(float duration, float distance)
        {
            return duration <= tapThreshold && distance <= maxTouchDistance;
        }
        
        private void ProcessTap(Vector2 screenPosition)
        {
            Vector2 worldPosition = ScreenToWorldPoint(screenPosition);
            
            bool isDoubleTap = (Time.time - lastTapTime) < doubleTapThreshold;
            lastTapTime = Time.time;
            
            if (isDoubleTap)
            {
                OnDoubleTapDetected?.Invoke(worldPosition);
            }
            else
            {
                OnTapDetected?.Invoke(worldPosition);
                
                GameObject tappedObject = GetObjectAtPosition(worldPosition);
                if (tappedObject != null && IsObstacle(tappedObject))
                {
                    HandleObstacleInteraction(tappedObject);
                }
            }
        }
        
        private Vector2 ScreenToWorldPoint(Vector2 screenPosition)
        {
            if (!gameCamera)
                return Vector2.zero;
                
            Vector3 worldPoint = gameCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, gameCamera.nearClipPlane));
            return new Vector2(worldPoint.x, worldPoint.y);
        }
        
        private GameObject GetObjectAtPosition(Vector2 worldPosition)
        {
            RaycastHit2D hit = Physics2D.Raycast(worldPosition, Vector2.zero, Mathf.Infinity, obstacleLayer);
            
            if (hit.collider != null)
            {
                return hit.collider.gameObject;
            }
            
            Collider2D[] colliders = Physics2D.OverlapPointAll(worldPosition, obstacleLayer);
            if (colliders.Length > 0)
            {
                return colliders[0].gameObject;
            }
            
            return null;
        }
        
        private bool IsObstacle(GameObject obj)
        {
            return obj.CompareTag("Obstacle") || obj.GetComponent<Views.ObstacleView>() != null;
        }
        
        private void HandleObstacleInteraction(GameObject obstacle)
        {
            Views.ObstacleView obstacleView = obstacle.GetComponent<Views.ObstacleView>();
            
            if (obstacleView != null && obstacleView.IsRotatable && obstacleView.CanRotate)
            {
                OnObstacleTapped?.Invoke(obstacle);
                obstacleView.HandleTap();
            }
            else
            {
                StartCoroutine(InvalidTapFeedback());
            }
        }
        
        private IEnumerator InvalidTapFeedback()
        {
            yield return null;
        }
        
        public void SetObstacleLayer(LayerMask layer)
        {
            obstacleLayer = layer;
        }
        
        public void SetTapThreshold(float threshold)
        {
            tapThreshold = Mathf.Max(0.05f, threshold);
        }
        
        public void SetDoubleTapThreshold(float threshold)
        {
            doubleTapThreshold = Mathf.Max(0.1f, threshold);
        }
        
        public void SetMaxTouchDistance(float distance)
        {
            maxTouchDistance = Mathf.Max(0.1f, distance);
        }
        
        public void SetCamera(Camera camera)
        {
            gameCamera = camera;
        }
        
        public bool IsPositionOverUI(Vector2 screenPosition)
        {
            #if UNITY_UGUI
            return UnityEngine.EventSystems.EventSystem.current != null && 
                   UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            #else
            return false;
            #endif
        }
        
        public void EnableInput(bool enable)
        {
            enabled = enable;
        }
        
        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
        
        private void OnDrawGizmos()
        {
            if (isTouching)
            {
                Gizmos.color = Color.red;
                Vector2 worldPos = ScreenToWorldPoint(CurrentTouchPosition);
                Gizmos.DrawWireSphere(new Vector3(worldPos.x, worldPos.y, 0), 0.2f);
            }
        }
    }
}