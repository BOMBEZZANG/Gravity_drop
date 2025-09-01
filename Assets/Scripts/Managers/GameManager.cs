using UnityEngine;
using System;
using System.Collections;
using GravityDrop.Models;
using GravityDrop.Presenters;

namespace GravityDrop.Managers
{
    public class GameManager : MonoBehaviour
    {
        private static GameManager instance;
        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<GameManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("GameManager");
                        instance = go.AddComponent<GameManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }
        
        public enum GameState
        {
            Initializing,
            MainMenu,
            Ready,
            Playing,
            Paused,
            Success,
            Failed,
            Loading
        }
        
        [Header("Current State")]
        [SerializeField] private GameState currentState = GameState.Initializing;
        [SerializeField] private GameState previousState;
        
        [Header("References")]
        private GamePresenter gamePresenter;
        private LevelPresenter levelPresenter;
        private InputManager inputManager;
        private LevelManager levelManager;
        
        [Header("Settings")]
        [SerializeField] private bool autoStartLevel = true;
        [SerializeField] private float levelStartDelay = 1f;
        [SerializeField] private float restartDelay = 2f;
        
        public GameState CurrentState => currentState;
        public GameState PreviousState => previousState;
        public bool IsPlaying => currentState == GameState.Playing;
        public bool IsPaused => currentState == GameState.Paused;
        
        public event Action<GameState, GameState> OnGameStateChanged;
        public event Action OnGameInitialized;
        public event Action OnLevelStarted;
        public event Action OnLevelCompleted;
        public event Action OnLevelFailed;
        public event Action OnGamePaused;
        public event Action OnGameResumed;
        
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializeGame();
        }
        
        private void InitializeGame()
        {
            UpdateGameState(GameState.Initializing);
            
            InitializeManagers();
            InitializePresenters();
            SubscribeToEvents();
            
            StartCoroutine(CompleteInitialization());
        }
        
        private void InitializeManagers()
        {
            inputManager = InputManager.Instance;
            levelManager = LevelManager.Instance;
            
            if (inputManager == null)
            {
                GameObject inputGO = new GameObject("InputManager");
                inputManager = inputGO.AddComponent<InputManager>();
                inputGO.transform.SetParent(transform);
            }
            
            if (levelManager == null)
            {
                GameObject levelGO = new GameObject("LevelManager");
                levelManager = levelGO.AddComponent<LevelManager>();
                levelGO.transform.SetParent(transform);
            }
        }
        
        private void InitializePresenters()
        {
            GameObject presenterGO = new GameObject("GamePresenters");
            presenterGO.transform.SetParent(transform);
            
            gamePresenter = presenterGO.AddComponent<GamePresenter>();
            levelPresenter = presenterGO.AddComponent<LevelPresenter>();
        }
        
        private void SubscribeToEvents()
        {
            if (gamePresenter != null)
            {
                gamePresenter.OnLevelInitialized += HandleLevelInitialized;
                gamePresenter.OnLevelStarted += HandleLevelStarted;
                gamePresenter.OnLevelCompleted += HandleLevelCompleted;
                gamePresenter.OnLevelFailed += HandleLevelFailed;
            }
            
            if (levelPresenter != null)
            {
                levelPresenter.OnLevelLoaded += HandleLevelLoaded;
                levelPresenter.OnAllLevelsCompleted += HandleAllLevelsCompleted;
            }
            
            if (inputManager != null)
            {
                inputManager.OnPausePressed += TogglePause;
                inputManager.OnRestartPressed += RestartLevel;
            }
        }
        
        private IEnumerator CompleteInitialization()
        {
            yield return new WaitForSeconds(0.5f);
            
            OnGameInitialized?.Invoke();
            UpdateGameState(GameState.Ready);
            
            LoadFirstLevel();
        }
        
        public void LoadFirstLevel()
        {
            UpdateGameState(GameState.Loading);
            
            if (levelPresenter != null)
            {
                levelPresenter.LoadLevel(0);
            }
        }
        
        public void StartLevel()
        {
            if (currentState != GameState.Ready)
                return;
                
            StartCoroutine(StartLevelSequence());
        }
        
        private IEnumerator StartLevelSequence()
        {
            UpdateGameState(GameState.Playing);
            
            if (levelStartDelay > 0)
            {
                yield return new WaitForSeconds(levelStartDelay);
            }
            
            if (gamePresenter != null)
            {
                gamePresenter.StartLevel();
            }
            
            OnLevelStarted?.Invoke();
        }
        
        public void RestartLevel()
        {
            if (currentState == GameState.Playing || currentState == GameState.Failed || currentState == GameState.Success)
            {
                StartCoroutine(RestartLevelSequence());
            }
        }
        
        private IEnumerator RestartLevelSequence()
        {
            UpdateGameState(GameState.Loading);
            
            if (gamePresenter != null)
            {
                gamePresenter.RestartLevel();
            }
            
            yield return new WaitForSeconds(0.5f);
            
            UpdateGameState(GameState.Ready);
            
            if (autoStartLevel)
            {
                StartLevel();
            }
        }
        
        public void LoadNextLevel()
        {
            if (currentState != GameState.Success)
                return;
                
            UpdateGameState(GameState.Loading);
            
            if (levelPresenter != null)
            {
                levelPresenter.LoadNextLevel();
            }
        }
        
        public void LoadLevel(int levelIndex)
        {
            UpdateGameState(GameState.Loading);
            
            if (levelPresenter != null)
            {
                levelPresenter.LoadLevel(levelIndex);
            }
        }
        
        private void HandleLevelInitialized(LevelModel level)
        {
            
        }
        
        private void HandleLevelLoaded(LevelModel level)
        {
            UpdateGameState(GameState.Ready);
            
            if (autoStartLevel)
            {
                StartLevel();
            }
        }
        
        private void HandleLevelStarted()
        {
            
        }
        
        private void HandleLevelCompleted()
        {
            UpdateGameState(GameState.Success);
            OnLevelCompleted?.Invoke();
            
            StartCoroutine(AutoProgressSequence());
        }
        
        private void HandleLevelFailed()
        {
            UpdateGameState(GameState.Failed);
            OnLevelFailed?.Invoke();
            
            if (autoStartLevel)
            {
                StartCoroutine(AutoRestartSequence());
            }
        }
        
        private IEnumerator AutoProgressSequence()
        {
            yield return new WaitForSeconds(restartDelay);
            
            if (currentState == GameState.Success)
            {
                LoadNextLevel();
            }
        }
        
        private IEnumerator AutoRestartSequence()
        {
            yield return new WaitForSeconds(restartDelay);
            
            if (currentState == GameState.Failed)
            {
                RestartLevel();
            }
        }
        
        private void HandleAllLevelsCompleted()
        {
            UnityEngine.Debug.Log("All levels completed!");
            UpdateGameState(GameState.MainMenu);
        }
        
        public void PauseGame()
        {
            if (currentState != GameState.Playing)
                return;
                
            UpdateGameState(GameState.Paused);
            Time.timeScale = 0f;
            OnGamePaused?.Invoke();
        }
        
        public void ResumeGame()
        {
            if (currentState != GameState.Paused)
                return;
                
            UpdateGameState(previousState);
            Time.timeScale = 1f;
            OnGameResumed?.Invoke();
        }
        
        public void TogglePause()
        {
            if (currentState == GameState.Playing)
            {
                PauseGame();
            }
            else if (currentState == GameState.Paused)
            {
                ResumeGame();
            }
        }
        
        public void UpdateGameState(GameState newState)
        {
            if (currentState == newState)
                return;
                
            previousState = currentState;
            currentState = newState;
            
            OnGameStateChanged?.Invoke(previousState, currentState);
            
            UnityEngine.Debug.Log($"Game State Changed: {previousState} -> {currentState}");
        }
        
        public void QuitGame()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && currentState == GameState.Playing)
            {
                PauseGame();
            }
        }
        
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && currentState == GameState.Playing)
            {
                PauseGame();
            }
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            
            if (instance == this)
            {
                instance = null;
            }
        }
        
        private void UnsubscribeFromEvents()
        {
            if (gamePresenter != null)
            {
                gamePresenter.OnLevelInitialized -= HandleLevelInitialized;
                gamePresenter.OnLevelStarted -= HandleLevelStarted;
                gamePresenter.OnLevelCompleted -= HandleLevelCompleted;
                gamePresenter.OnLevelFailed -= HandleLevelFailed;
            }
            
            if (levelPresenter != null)
            {
                levelPresenter.OnLevelLoaded -= HandleLevelLoaded;
                levelPresenter.OnAllLevelsCompleted -= HandleAllLevelsCompleted;
            }
            
            if (inputManager != null)
            {
                inputManager.OnPausePressed -= TogglePause;
                inputManager.OnRestartPressed -= RestartLevel;
            }
        }
        
        public void SetAutoStart(bool autoStart)
        {
            autoStartLevel = autoStart;
        }
        
        public void SetLevelStartDelay(float delay)
        {
            levelStartDelay = Mathf.Max(0, delay);
        }
        
        public void SetRestartDelay(float delay)
        {
            restartDelay = Mathf.Max(0, delay);
        }
    }
}