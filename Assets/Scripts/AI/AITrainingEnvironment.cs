using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using GravityDrop.Data;
using GravityDrop.Presenters;
using GravityDrop.Managers;
using GravityDrop.Views;
using GravityDrop.Models;
using GravityDrop.Utils;

namespace GravityDrop.AI
{
    public class AITrainingEnvironment : MonoBehaviour
    {
        [Header("Training Configuration")]
        [SerializeField] private List<LevelData> trainingLevels = new List<LevelData>();
        [SerializeField] private int attemptsPerLevel = 50;
        [SerializeField] private bool randomizeLevelOrder = true;
        [SerializeField] private float levelSwitchDelay = 1f;
        
        [Header("AI Agent")]
        [SerializeField] private GravityDropAgent agent;
        [SerializeField] private bool enableContinuousTraining = false;
        [SerializeField] private int maxTotalEpisodes = 1000;
        
        [Header("Environment Settings")]
        [SerializeField] private bool resetLevelOnFailure = true;
        [SerializeField] private bool usePhysicsTimeScale = false;
        [SerializeField] private float trainingTimeScale = 1f;
        
        [Header("Optimization")]
        [SerializeField] private AutoLevelOptimizer optimizer;
        [SerializeField] private bool enableAutoOptimization = true;
        [SerializeField] private int optimizationTriggerFailures = 10; // Optimize if 10+ consecutive failures
        
        [Header("Data Collection")]
        [SerializeField] private LevelAnalytics analytics;
        [SerializeField] private bool saveTrainingData = true;
        [SerializeField] private string trainingDataPath = "Assets/Data/Training/";
        
        private GameManager gameManager;
        private LevelManager levelManager;
        private GamePresenter gamePresenter;
        private GameView gameView;
        
        private int currentLevelIndex = 0;
        private int episodeCount = 0;
        private int consecutiveFailures = 0;
        private bool isTraining = false;
        
        private TrainingSession currentSession;
        
        [System.Serializable]
        public struct TrainingSession
        {
            public System.DateTime startTime;
            public System.DateTime endTime;
            public int totalEpisodes;
            public int successfulEpisodes;
            public Dictionary<string, LevelTrainingData> levelResults;
            public string sessionId;
        }
        
        [System.Serializable]
        public struct LevelTrainingData
        {
            public string levelName;
            public int attempts;
            public int successes;
            public float averageTime;
            public float bestTime;
            public List<string> optimizationsApplied;
            public bool wasOptimized;
        }

        private void Awake()
        {
            InitializeComponents();
            SetupTrainingEnvironment();
        }
        
        private void Start()
        {
            // Double-check initialization in Start
            if (agent == null || gamePresenter == null || gameView == null)
            {
                Debug.Log("Re-initializing components in Start");
                InitializeComponents();
            }
        }
        
        private void InitializeComponents()
        {
            // Get required components
            gameManager = GameManager.Instance;
            levelManager = LevelManager.Instance;
            
            // Find or create game presenter and view
            gamePresenter = FindObjectOfType<GamePresenter>();
            if (gamePresenter == null)
            {
                var presenterGO = new GameObject("GamePresenter");
                gamePresenter = presenterGO.AddComponent<GamePresenter>();
            }
            
            gameView = FindObjectOfType<GameView>();
            if (gameView == null)
            {
                var viewGO = new GameObject("GameView");
                gameView = viewGO.AddComponent<GameView>();
            }
            
            // Find or create AI components
            if (agent == null)
            {
                agent = GetComponent<GravityDropAgent>();
                if (agent == null)
                {
                    agent = gameObject.AddComponent<GravityDropAgent>();
                }
            }
            
            if (analytics == null)
            {
                analytics = GetComponent<LevelAnalytics>();
                if (analytics == null)
                {
                    analytics = gameObject.AddComponent<LevelAnalytics>();
                }
            }
            
            if (optimizer == null)
            {
                optimizer = GetComponent<AutoLevelOptimizer>();
                if (optimizer == null)
                {
                    optimizer = gameObject.AddComponent<AutoLevelOptimizer>();
                }
            }
        }
        
        private void SetupTrainingEnvironment()
        {
            // Set up training-optimized physics
            if (usePhysicsTimeScale)
            {
                Time.timeScale = trainingTimeScale;
                Time.fixedDeltaTime = 0.02f * Time.timeScale;
            }
            
            // Subscribe to events
            if (agent != null)
            {
                agent.OnEpisodeComplete += HandleEpisodeComplete;
            }
            
            if (optimizer != null)
            {
                optimizer.OnLevelOptimized += HandleLevelOptimized;
            }
            
            // Load training levels if not assigned
            if (trainingLevels.Count == 0 && levelManager != null)
            {
                trainingLevels.AddRange(levelManager.LevelDatabase);
            }
            
            Debug.Log($"AI Training Environment initialized with {trainingLevels.Count} levels");
        }

        // Public configuration methods for external access
        public void ConfigureTraining(List<LevelData> levels, int attempts, bool randomOrder, bool continuous)
        {
            trainingLevels = levels != null ? new List<LevelData>(levels) : new List<LevelData>();
            attemptsPerLevel = attempts;
            randomizeLevelOrder = randomOrder;
            enableContinuousTraining = continuous;
        }
        
        public void SetTrainingLevels(List<LevelData> levels)
        {
            trainingLevels = levels != null ? new List<LevelData>(levels) : new List<LevelData>();
        }
        
        public void ClearTrainingLevels()
        {
            trainingLevels.Clear();
        }
        
        public void AddTrainingLevel(LevelData level)
        {
            if (level != null)
                trainingLevels.Add(level);
        }
        
        public void SetAttemptsPerLevel(int attempts)
        {
            attemptsPerLevel = Mathf.Max(1, attempts);
        }
        
        public void SetRandomizeLevelOrder(bool randomize)
        {
            randomizeLevelOrder = randomize;
        }
        
        public void SetContinuousTraining(bool continuous)
        {
            enableContinuousTraining = continuous;
        }
        
        public bool IsTraining => isTraining;
        public int CurrentEpisodeCount => episodeCount;
        public List<LevelData> TrainingLevels => new List<LevelData>(trainingLevels);

        public void StartTraining()
        {
            if (isTraining)
            {
                Debug.LogWarning("Training is already in progress");
                return;
            }
            
            if (trainingLevels.Count == 0)
            {
                Debug.LogError("No training levels available");
                return;
            }
            
            isTraining = true;
            episodeCount = 0;
            consecutiveFailures = 0;
            
            // Initialize training session
            currentSession = new TrainingSession
            {
                startTime = System.DateTime.Now,
                totalEpisodes = 0,
                successfulEpisodes = 0,
                levelResults = new Dictionary<string, LevelTrainingData>(),
                sessionId = System.Guid.NewGuid().ToString()
            };
            
            Debug.Log($"Starting AI training session: {currentSession.sessionId}");
            
            StartCoroutine(TrainingLoop());
        }
        
        public void StopTraining()
        {
            if (!isTraining)
                return;
            
            isTraining = false;
            
            // Finalize session
            currentSession.endTime = System.DateTime.Now;
            
            Debug.Log($"Training session completed: {currentSession.totalEpisodes} episodes, " +
                     $"Success rate: {(float)currentSession.successfulEpisodes / currentSession.totalEpisodes:P2}");
            
            if (saveTrainingData)
            {
                SaveTrainingSession();
            }
            
            // Reset physics
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
        
        private IEnumerator TrainingLoop()
        {
            while (isTraining && episodeCount < maxTotalEpisodes)
            {
                // Select level to train on
                LevelData currentLevel = SelectTrainingLevel();
                
                if (currentLevel == null)
                {
                    Debug.LogError("Failed to select training level");
                    break;
                }
                
                // Load level
                yield return StartCoroutine(LoadLevelForTraining(currentLevel));
                
                // Train on this level for specified attempts
                yield return StartCoroutine(TrainOnLevel(currentLevel, attemptsPerLevel));
                
                // Check if optimization is needed
                if (enableAutoOptimization && consecutiveFailures >= optimizationTriggerFailures)
                {
                    Debug.Log($"Triggering optimization due to {consecutiveFailures} consecutive failures");
                    yield return StartCoroutine(OptimizeCurrentLevel(currentLevel));
                    consecutiveFailures = 0;
                }
                
                // Move to next level or continue with current
                if (enableContinuousTraining)
                {
                    yield return new WaitForSeconds(levelSwitchDelay);
                }
                else
                {
                    // Move to next level
                    currentLevelIndex = (currentLevelIndex + 1) % trainingLevels.Count;
                    if (currentLevelIndex == 0) // Completed all levels once
                    {
                        if (randomizeLevelOrder)
                        {
                            ShuffleTrainingLevels();
                        }
                    }
                }
            }
            
            StopTraining();
        }
        
        private LevelData SelectTrainingLevel()
        {
            if (trainingLevels.Count == 0)
                return null;
            
            if (randomizeLevelOrder)
            {
                return trainingLevels[Random.Range(0, trainingLevels.Count)];
            }
            else
            {
                return trainingLevels[currentLevelIndex];
            }
        }
        
        private IEnumerator LoadLevelForTraining(LevelData levelData)
        {
            if (gamePresenter == null || levelData == null)
                yield break;
            
            // Convert LevelData to LevelModel for presenter
            var levelModel = levelData.ToLevelModel();
            
            gamePresenter.InitializeLevel(levelModel);
            
            // Small delay to ensure level is fully loaded
            yield return new WaitForSeconds(0.1f);
        }
        
        private IEnumerator TrainOnLevel(LevelData levelData, int attempts)
        {
            string levelId = GetLevelId(levelData);
            
            // Initialize level training data
            if (!currentSession.levelResults.ContainsKey(levelId))
            {
                currentSession.levelResults[levelId] = new LevelTrainingData
                {
                    levelName = levelData.levelName,
                    attempts = 0,
                    successes = 0,
                    averageTime = 0f,
                    bestTime = float.MaxValue,
                    optimizationsApplied = new List<string>(),
                    wasOptimized = false
                };
            }
            
            var levelTrainingData = currentSession.levelResults[levelId];
            
            Debug.Log($"Training on level: {levelData.levelName} ({attempts} attempts)");
            
            // Ensure agent is initialized
            if (agent == null)
            {
                Debug.LogWarning("Agent is null - attempting to find or create one");
                InitializeComponents();
                if (agent == null)
                {
                    Debug.LogError("Failed to initialize agent - cannot continue training");
                    yield break;
                }
            }
            
            for (int i = 0; i < attempts && isTraining; i++)
            {
                // Reset level state
                if (resetLevelOnFailure || i == 0)
                {
                    if (gamePresenter != null)
                    {
                        gamePresenter.RestartLevel();
                    }
                    else
                    {
                        Debug.LogWarning("GamePresenter is null - cannot restart level. Make sure GamePresenter exists in the scene.");
                    }
                    yield return new WaitForSeconds(0.1f);
                }
                
                // Let AI agent handle this episode
                // The agent will automatically call OnEpisodeComplete when done
                bool episodeCompleted = false;
                GravityDropAgent.AgentAnalytics lastResult = default;
                
                System.Action<GravityDropAgent.AgentAnalytics> tempCallback = (result) =>
                {
                    lastResult = result;
                    episodeCompleted = true;
                };
                
                if (agent != null)
                {
                    agent.OnEpisodeComplete += tempCallback;
                }
                else
                {
                    Debug.LogError("Agent is null during episode setup");
                    yield break;
                }
                
                // Wait for episode to complete (with timeout)
                float timeout = 30f;
                float elapsed = 0f;
                
                while (!episodeCompleted && elapsed < timeout && isTraining)
                {
                    yield return new WaitForSeconds(0.1f);
                    elapsed += 0.1f;
                }
                
                if (agent != null)
                {
                    agent.OnEpisodeComplete -= tempCallback;
                }
                
                // Update statistics
                if (episodeCompleted)
                {
                    UpdateLevelTrainingData(ref levelTrainingData, lastResult);
                }
                
                // Small delay between attempts
                yield return new WaitForSeconds(0.05f);
            }
            
            // Save updated training data
            currentSession.levelResults[levelId] = levelTrainingData;
        }
        
        private void UpdateLevelTrainingData(ref LevelTrainingData data, GravityDropAgent.AgentAnalytics result)
        {
            data.attempts++;
            currentSession.totalEpisodes++;
            episodeCount++;
            
            if (result.success)
            {
                data.successes++;
                currentSession.successfulEpisodes++;
                consecutiveFailures = 0;
                
                if (result.episodeTime < data.bestTime)
                {
                    data.bestTime = result.episodeTime;
                }
                
                // Update running average
                data.averageTime = ((data.averageTime * (data.successes - 1)) + result.episodeTime) / data.successes;
            }
            else
            {
                consecutiveFailures++;
            }
        }
        
        private IEnumerator OptimizeCurrentLevel(LevelData levelData)
        {
            Debug.Log($"Starting optimization for level: {levelData.levelName}");
            
            bool optimizationComplete = false;
            AutoLevelOptimizer.OptimizationResult result = default;
            
            optimizer.OptimizeLevel(levelData, r =>
            {
                result = r;
                optimizationComplete = true;
            });
            
            // Wait for optimization to complete
            yield return new WaitUntil(() => optimizationComplete);
            
            if (result.wasOptimized)
            {
                Debug.Log($"Level optimized: {result.optimizationSummary}");
                
                // Update training data
                string levelId = GetLevelId(levelData);
                if (currentSession.levelResults.ContainsKey(levelId))
                {
                    var levelTrainingData = currentSession.levelResults[levelId];
                    levelTrainingData.wasOptimized = true;
                    levelTrainingData.optimizationsApplied.AddRange(result.changesApplied);
                    currentSession.levelResults[levelId] = levelTrainingData;
                }
                
                // Reload the optimized level
                yield return StartCoroutine(LoadLevelForTraining(levelData));
            }
        }
        
        private void HandleEpisodeComplete(GravityDropAgent.AgentAnalytics analytics)
        {
            // This is handled in TrainOnLevel coroutine
            // We just need to make sure the event is properly connected
        }
        
        private void HandleLevelOptimized(LevelData levelData, AutoLevelOptimizer.OptimizationResult result)
        {
            Debug.Log($"Level {levelData.levelName} was automatically optimized: {result.optimizationSummary}");
        }
        
        private void ShuffleTrainingLevels()
        {
            for (int i = 0; i < trainingLevels.Count; i++)
            {
                var temp = trainingLevels[i];
                int randomIndex = Random.Range(i, trainingLevels.Count);
                trainingLevels[i] = trainingLevels[randomIndex];
                trainingLevels[randomIndex] = temp;
            }
        }
        
        private string GetLevelId(LevelData levelData)
        {
            return $"{levelData.levelId}_{levelData.levelName}".Replace(" ", "_");
        }
        
        private void SaveTrainingSession()
        {
            try
            {
                if (!System.IO.Directory.Exists(trainingDataPath))
                {
                    System.IO.Directory.CreateDirectory(trainingDataPath);
                }
                
                string fileName = $"training_session_{currentSession.sessionId}_{System.DateTime.Now:yyyyMMdd_HHmmss}.json";
                string filePath = System.IO.Path.Combine(trainingDataPath, fileName);
                
                string json = JsonUtility.ToJson(currentSession, true);
                System.IO.File.WriteAllText(filePath, json);
                
                Debug.Log($"Training session saved to: {filePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save training session: {e.Message}");
            }
        }
        
        [ContextMenu("Start Training")]
        public void StartTrainingFromMenu()
        {
            StartTraining();
        }
        
        [ContextMenu("Stop Training")]
        public void StopTrainingFromMenu()
        {
            StopTraining();
        }
        
        [ContextMenu("Add All Levels to Training")]
        public void AddAllLevelsToTraining()
        {
            if (levelManager != null)
            {
                trainingLevels.Clear();
                trainingLevels.AddRange(levelManager.LevelDatabase);
                Debug.Log($"Added {trainingLevels.Count} levels to training");
            }
        }
        
        private void OnDestroy()
        {
            if (isTraining)
            {
                StopTraining();
            }
        }
        
        // Additional public API for external control
        public int CurrentEpisode => episodeCount;
        public int TotalEpisodes => maxTotalEpisodes;
        public float TrainingProgress => maxTotalEpisodes > 0 ? (float)episodeCount / maxTotalEpisodes : 0f;
        
        public TrainingSession GetCurrentSession() => currentSession;
    }
}