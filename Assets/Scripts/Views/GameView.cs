using UnityEngine;
using System;
using System.Collections.Generic;
using GravityDrop.Models;
using GravityDrop.Utils;

namespace GravityDrop.Views
{
    public class GameView : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject ballPrefab;
        [SerializeField] private GameObject staticObstaclePrefab;
        [SerializeField] private GameObject rotatingObstaclePrefab;
        [SerializeField] private GameObject targetZonePrefab;
        [SerializeField] private GameObject boundaryPrefab;
        
        [Header("Containers")]
        [SerializeField] private Transform ballContainer;
        [SerializeField] private Transform obstaclesContainer;
        [SerializeField] private Transform environmentContainer;
        
        [Header("Camera")]
        [SerializeField] private Camera gameCamera;
        [SerializeField] private float cameraOrthoSize = 10f;
        
        private BallView currentBall;
        private List<ObstacleView> obstacles = new List<ObstacleView>();
        private TargetZoneView targetZone;
        private List<GameObject> boundaries = new List<GameObject>();
        
        public BallView CurrentBall => currentBall;
        public List<ObstacleView> Obstacles => obstacles;
        public TargetZoneView TargetZone => targetZone;
        
        public event Action<ObstacleView> OnObstacleInteraction;
        public event Action<BallView> OnBallCreated;
        public event Action OnTargetReached;
        public event Action OnBallLost;
        
        private void Awake()
        {
            InitializeContainers();
            SetupCamera();
        }
        
        private void InitializeContainers()
        {
            if (ballContainer == null)
            {
                GameObject container = new GameObject("BallContainer");
                container.transform.SetParent(transform);
                ballContainer = container.transform;
            }
            
            if (obstaclesContainer == null)
            {
                GameObject container = new GameObject("ObstaclesContainer");
                container.transform.SetParent(transform);
                obstaclesContainer = container.transform;
            }
            
            if (environmentContainer == null)
            {
                GameObject container = new GameObject("EnvironmentContainer");
                container.transform.SetParent(transform);
                environmentContainer = container.transform;
            }
        }
        
        private void SetupCamera()
        {
            if (gameCamera == null)
                gameCamera = Camera.main;
                
            if (gameCamera)
            {
                gameCamera.orthographic = true;
                gameCamera.orthographicSize = cameraOrthoSize;
                gameCamera.transform.position = new Vector3(0, 0, -10);
                gameCamera.backgroundColor = new Color(0.17f, 0.24f, 0.31f);
            }
        }
        
        public BallView SpawnBall(BallModel model)
        {
            if (currentBall != null)
            {
                DestroyBall();
            }
            
            GameObject ballObject = ballPrefab;
            if (ballObject == null)
            {
                ballObject = CreateDefaultBall();
            }
            
            if (ballObject == null)
            {
                UnityEngine.Debug.LogError("GameView: Failed to create ball prefab");
                return null;
            }
            
            GameObject ballInstance = Instantiate(ballObject, model.startPosition, Quaternion.identity, ballContainer);
            if (ballInstance == null)
            {
                UnityEngine.Debug.LogError("GameView: Failed to instantiate ball");
                return null;
            }
            
            // Ensure required components exist before adding BallView
            if (ballInstance.GetComponent<Rigidbody2D>() == null)
            {
                ballInstance.AddComponent<Rigidbody2D>();
            }
            if (ballInstance.GetComponent<CircleCollider2D>() == null)
            {
                ballInstance.AddComponent<CircleCollider2D>();
            }
            
            currentBall = ballInstance.GetComponent<BallView>();
            if (currentBall == null)
                currentBall = ballInstance.AddComponent<BallView>();
                
            if (currentBall == null)
            {
                UnityEngine.Debug.LogError("GameView: Failed to create BallView component");
                Destroy(ballInstance);
                return null;
            }
                
            currentBall.Initialize(model);
            
            currentBall.OnBallOutOfBounds += HandleBallOutOfBounds;
            currentBall.OnBallCollision += HandleBallCollision;
            
            OnBallCreated?.Invoke(currentBall);
            
            return currentBall;
        }
        
        private GameObject CreateDefaultBall()
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            ball.transform.localScale = Vector3.one * 0.5f;
            
            // Remove 3D collider and add 2D physics components
            SphereCollider sphereCollider3D = ball.GetComponent<SphereCollider>();
            if (sphereCollider3D != null)
            {
                DestroyImmediate(sphereCollider3D);
            }
            ball.AddComponent<CircleCollider2D>();
            ball.AddComponent<Rigidbody2D>();
            
            // Set the appropriate layer
            ball.layer = Constants.Layers.BALL;
            
            return ball;
        }
        
        public ObstacleView SpawnObstacle(ObstacleData data)
        {
            GameObject obstaclePrefab = GetObstaclePrefab(data.type);
            if (obstaclePrefab == null)
            {
                obstaclePrefab = CreateDefaultObstacle(data.type);
            }
            
            if (obstaclePrefab == null)
            {
                UnityEngine.Debug.LogError($"GameView: Failed to create obstacle prefab for type {data.type}");
                return null;
            }
            
            GameObject obstacleInstance = Instantiate(obstaclePrefab, data.position, 
                Quaternion.Euler(0, 0, data.initialRotation), obstaclesContainer);
                
            if (obstacleInstance == null)
            {
                UnityEngine.Debug.LogError($"GameView: Failed to instantiate obstacle for type {data.type}");
                return null;
            }
            
            // Ensure required components exist before adding ObstacleView
            if (obstacleInstance.GetComponent<Collider2D>() == null)
            {
                obstacleInstance.AddComponent<BoxCollider2D>();
            }
                
            ObstacleView obstacleView = obstacleInstance.GetComponent<ObstacleView>();
            if (obstacleView == null)
            {
                obstacleView = obstacleInstance.AddComponent<ObstacleView>();
            }
                
            if (obstacleView == null)
            {
                UnityEngine.Debug.LogError($"GameView: Failed to create ObstacleView component for type {data.type}");
                Destroy(obstacleInstance);
                return null;
            }
                
            ObstacleModel model = new ObstacleModel
            {
                obstacleId = data.id,
                type = data.type,
                position = data.position,
                size = data.size,
                currentRotation = data.initialRotation,
                targetRotation = data.initialRotation,
                isRotatable = data.isRotatable,
                rotationLimit = data.rotationLimit
            };
            
            obstacleView.Initialize(model);
            obstacleView.OnObstacleTapped += HandleObstacleTapped;
            
            obstacles.Add(obstacleView);
            
            return obstacleView;
        }
        
        private GameObject GetObstaclePrefab(ObstacleType type)
        {
            switch (type)
            {
                case ObstacleType.Static:
                    return staticObstaclePrefab;
                case ObstacleType.Rotating:
                    return rotatingObstaclePrefab;
                default:
                    return staticObstaclePrefab;
            }
        }
        
        private GameObject CreateDefaultObstacle(ObstacleType type)
        {
            GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.name = type.ToString() + "Obstacle";
            obstacle.transform.localScale = new Vector3(2f, 0.3f, 1f);
            
            // Remove 3D collider and add 2D collider
            BoxCollider boxCollider3D = obstacle.GetComponent<BoxCollider>();
            if (boxCollider3D != null)
            {
                DestroyImmediate(boxCollider3D);
            }
            obstacle.AddComponent<BoxCollider2D>();
            
            // Set the appropriate layer
            obstacle.layer = Constants.Layers.OBSTACLE;
            
            return obstacle;
        }
        
        public TargetZoneView SpawnTargetZone(TargetZoneData data)
        {
            if (targetZone != null)
            {
                Destroy(targetZone.gameObject);
            }
            
            GameObject targetPrefab = targetZonePrefab;
            if (targetPrefab == null)
            {
                targetPrefab = CreateDefaultTargetZone();
            }
            
            if (targetPrefab == null)
            {
                UnityEngine.Debug.LogError("GameView: Failed to create target zone prefab");
                return null;
            }
            
            GameObject targetInstance = Instantiate(targetPrefab, data.position, 
                Quaternion.identity, environmentContainer);
                
            if (targetInstance == null)
            {
                UnityEngine.Debug.LogError("GameView: Failed to instantiate target zone");
                return null;
            }
            
            // Ensure required components exist before adding TargetZoneView
            if (targetInstance.GetComponent<BoxCollider2D>() == null)
            {
                BoxCollider2D collider = targetInstance.AddComponent<BoxCollider2D>();
                if (collider != null)
                {
                    collider.isTrigger = true;
                }
                else
                {
                    UnityEngine.Debug.LogError("GameView: Failed to add BoxCollider2D to target zone instance");
                }
            }
                
            targetZone = targetInstance.GetComponent<TargetZoneView>();
            if (targetZone == null)
                targetZone = targetInstance.AddComponent<TargetZoneView>();
                
            if (targetZone == null)
            {
                UnityEngine.Debug.LogError("GameView: Failed to create TargetZoneView component");
                Destroy(targetInstance);
                return null;
            }
                
            targetZone.Initialize(data);
            targetZone.OnBallEntered += HandleBallEnteredTarget;
            targetZone.OnSuccessTriggered += HandleTargetSuccess;
            
            return targetZone;
        }
        
        private GameObject CreateDefaultTargetZone()
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = "TargetZone";
            
            // Remove 3D collider and replace with 2D
            BoxCollider boxCollider3D = target.GetComponent<BoxCollider>();
            if (boxCollider3D != null)
            {
                DestroyImmediate(boxCollider3D);
            }
            
            BoxCollider2D collider2D = target.AddComponent<BoxCollider2D>();
            if (collider2D != null)
            {
                collider2D.isTrigger = true;
                UnityEngine.Debug.Log("GameView: Successfully added BoxCollider2D to target zone");
            }
            else
            {
                UnityEngine.Debug.LogError("GameView: Failed to add BoxCollider2D to target zone");
            }
            
            // Set the appropriate layer
            target.layer = Constants.Layers.TARGET_ZONE;
            
            // Keep the MeshRenderer and Material for 3D appearance
            MeshRenderer meshRenderer = target.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.material.color = new Color(0, 1, 0, 0.3f);
            }
            
            return target;
        }
        
        public void CreateLevelBoundaries(LevelBounds bounds)
        {
            ClearBoundaries();
            
            CreateBoundary("LeftWall", new Vector2(bounds.leftBound - 0.5f, 0), 
                new Vector2(1, bounds.topBound - bounds.bottomBound));
                
            CreateBoundary("RightWall", new Vector2(bounds.rightBound + 0.5f, 0), 
                new Vector2(1, bounds.topBound - bounds.bottomBound));
                
            CreateBoundary("BottomKillZone", new Vector2(0, bounds.bottomBound - 0.5f), 
                new Vector2(bounds.rightBound - bounds.leftBound, 1));
        }
        
        private void CreateBoundary(string name, Vector2 position, Vector2 size)
        {
            GameObject boundary = new GameObject(name);
            boundary.transform.SetParent(environmentContainer);
            boundary.transform.position = position;
            boundary.layer = LayerMask.NameToLayer("Boundary");
            
            BoxCollider2D collider = boundary.AddComponent<BoxCollider2D>();
            collider.size = size;
            
            if (name == "BottomKillZone")
            {
                collider.isTrigger = true;
                boundary.tag = "KillZone";
            }
            
            boundaries.Add(boundary);
        }
        
        private void HandleObstacleTapped(ObstacleView obstacle)
        {
            OnObstacleInteraction?.Invoke(obstacle);
        }
        
        private void HandleBallCollision(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("KillZone"))
            {
                HandleBallOutOfBounds();
            }
        }
        
        private void HandleBallOutOfBounds()
        {
            OnBallLost?.Invoke();
        }
        
        private void HandleBallEnteredTarget(BallView ball)
        {
            
        }
        
        private void HandleTargetSuccess()
        {
            OnTargetReached?.Invoke();
        }
        
        public void ClearLevel()
        {
            DestroyBall();
            ClearObstacles();
            ClearTargetZone();
            ClearBoundaries();
        }
        
        private void DestroyBall()
        {
            if (currentBall != null)
            {
                currentBall.OnBallOutOfBounds -= HandleBallOutOfBounds;
                currentBall.OnBallCollision -= HandleBallCollision;
                Destroy(currentBall.gameObject);
                currentBall = null;
            }
        }
        
        private void ClearObstacles()
        {
            foreach (var obstacle in obstacles)
            {
                if (obstacle != null)
                {
                    obstacle.OnObstacleTapped -= HandleObstacleTapped;
                    Destroy(obstacle.gameObject);
                }
            }
            obstacles.Clear();
        }
        
        private void ClearTargetZone()
        {
            if (targetZone != null)
            {
                targetZone.OnBallEntered -= HandleBallEnteredTarget;
                targetZone.OnSuccessTriggered -= HandleTargetSuccess;
                Destroy(targetZone.gameObject);
                targetZone = null;
            }
        }
        
        private void ClearBoundaries()
        {
            foreach (var boundary in boundaries)
            {
                if (boundary != null)
                    Destroy(boundary);
            }
            boundaries.Clear();
        }
        
        public void SetCameraSize(float size)
        {
            cameraOrthoSize = size;
            if (gameCamera)
                gameCamera.orthographicSize = size;
        }
        
        public void SetBackgroundColor(Color color)
        {
            if (gameCamera)
                gameCamera.backgroundColor = color;
        }
        
        private void OnDestroy()
        {
            ClearLevel();
        }
    }
}