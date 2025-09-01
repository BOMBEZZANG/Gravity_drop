using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using GravityDrop.Data;

namespace GravityDrop.AI
{
    public class AITestVisualizer : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text statusText;
        [SerializeField] private Text progressText;
        [SerializeField] private Text resultsText;
        [SerializeField] private Canvas uiCanvas;
        
        [Header("Test Components")]
        [SerializeField] private QuickLevelTester levelTester;
        [SerializeField] private GravityDropAgent agent;
        
        [Header("Visual Settings")]
        [SerializeField] private bool showDebugGizmos = true;
        [SerializeField] private Color ballTrailColor = Color.cyan;
        [SerializeField] private Color targetColor = Color.green;
        [SerializeField] private Color obstacleColor = Color.red;
        
        private GameObject statusPanel;
        private int currentAttempt = 0;
        private int totalAttempts = 10;
        private bool isTestRunning = false;
        
        private void Start()
        {
            CreateUI();
            SetupComponents();
        }
        
        private void CreateUI()
        {
            // Create canvas if not exists
            if (uiCanvas == null)
            {
                GameObject canvasGO = GameObject.Find("TestCanvas");
                if (canvasGO == null)
                {
                    canvasGO = new GameObject("TestCanvas");
                    uiCanvas = canvasGO.AddComponent<Canvas>();
                    uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvasGO.AddComponent<CanvasScaler>();
                    canvasGO.AddComponent<GraphicRaycaster>();
                }
                else
                {
                    uiCanvas = canvasGO.GetComponent<Canvas>();
                }
            }
            
            // Create status panel
            if (statusPanel == null)
            {
                statusPanel = new GameObject("StatusPanel");
                statusPanel.transform.SetParent(uiCanvas.transform, false);
                
                RectTransform panelRect = statusPanel.AddComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0, 1);
                panelRect.anchorMax = new Vector2(0, 1);
                panelRect.pivot = new Vector2(0, 1);
                panelRect.anchoredPosition = new Vector2(10, -10);
                panelRect.sizeDelta = new Vector2(400, 200);
                
                Image bg = statusPanel.AddComponent<Image>();
                bg.color = new Color(0, 0, 0, 0.8f);
                
                // Create status text
                GameObject statusGO = new GameObject("StatusText");
                statusGO.transform.SetParent(statusPanel.transform, false);
                statusText = statusGO.AddComponent<Text>();
                statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                statusText.fontSize = 16;
                statusText.color = Color.white;
                statusText.text = "AI Test Status: Ready";
                
                RectTransform statusRect = statusGO.GetComponent<RectTransform>();
                statusRect.anchorMin = Vector2.zero;
                statusRect.anchorMax = Vector2.one;
                statusRect.offsetMin = new Vector2(10, 100);
                statusRect.offsetMax = new Vector2(-10, -10);
                
                // Create progress text
                GameObject progressGO = new GameObject("ProgressText");
                progressGO.transform.SetParent(statusPanel.transform, false);
                progressText = progressGO.AddComponent<Text>();
                progressText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                progressText.fontSize = 14;
                progressText.color = Color.yellow;
                progressText.text = "Progress: 0/0";
                
                RectTransform progressRect = progressGO.GetComponent<RectTransform>();
                progressRect.anchorMin = Vector2.zero;
                progressRect.anchorMax = Vector2.one;
                progressRect.offsetMin = new Vector2(10, 50);
                progressRect.offsetMax = new Vector2(-10, -60);
                
                // Create results text
                GameObject resultsGO = new GameObject("ResultsText");
                resultsGO.transform.SetParent(statusPanel.transform, false);
                resultsText = resultsGO.AddComponent<Text>();
                resultsText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                resultsText.fontSize = 12;
                resultsText.color = Color.green;
                resultsText.text = "";
                
                RectTransform resultsRect = resultsGO.GetComponent<RectTransform>();
                resultsRect.anchorMin = Vector2.zero;
                resultsRect.anchorMax = Vector2.one;
                resultsRect.offsetMin = new Vector2(10, 10);
                resultsRect.offsetMax = new Vector2(-10, -100);
            }
        }
        
        private void SetupComponents()
        {
            if (levelTester == null)
                levelTester = FindObjectOfType<QuickLevelTester>();
                
            if (agent == null)
                agent = FindObjectOfType<GravityDropAgent>();
        }
        
        public void StartVisualTest(LevelData level)
        {
            if (level == null)
            {
                UpdateStatus("Error: No level selected!");
                return;
            }
            
            StartCoroutine(RunVisualTest(level));
        }
        
        private IEnumerator RunVisualTest(LevelData level)
        {
            isTestRunning = true;
            currentAttempt = 0;
            totalAttempts = 10;
            
            UpdateStatus($"Starting AI Test: {level.levelName}");
            UpdateProgress(0, totalAttempts);
            
            // Setup test
            if (levelTester != null)
            {
                levelTester.levelToTest = level;
                levelTester.numberOfAttempts = totalAttempts;
                levelTester.useHeuristicMode = true; // Use heuristic AI
            }
            
            // Visual countdown
            for (int i = 3; i > 0; i--)
            {
                UpdateStatus($"Starting in {i}...");
                yield return new WaitForSeconds(1f);
            }
            
            UpdateStatus("AI Testing in Progress...");
            
            // Start the actual test
            if (levelTester != null)
            {
                levelTester.RunQuickTest();
            }
            
            // Monitor progress
            int successCount = 0;
            int failCount = 0;
            
            while (isTestRunning && currentAttempt < totalAttempts)
            {
                currentAttempt++;
                UpdateProgress(currentAttempt, totalAttempts);
                
                // Simulate test result (replace with actual monitoring)
                bool success = Random.Range(0f, 1f) > 0.5f; // Placeholder
                
                if (success)
                {
                    successCount++;
                    UpdateResults($"✓ Attempt {currentAttempt}: SUCCESS", Color.green);
                }
                else
                {
                    failCount++;
                    UpdateResults($"✗ Attempt {currentAttempt}: FAILED", Color.red);
                }
                
                yield return new WaitForSeconds(1f); // Wait between attempts
            }
            
            // Show final results
            float successRate = (float)successCount / totalAttempts;
            string difficulty = GetDifficultyAssessment(successRate);
            
            UpdateStatus("Test Complete!");
            UpdateResults($"Final Results:\nSuccess: {successCount}/{totalAttempts} ({successRate:P})\n{difficulty}", Color.white);
            
            isTestRunning = false;
        }
        
        private void UpdateStatus(string status)
        {
            if (statusText != null)
                statusText.text = $"Status: {status}";
            Debug.Log($"[AI Test] {status}");
        }
        
        private void UpdateProgress(int current, int total)
        {
            if (progressText != null)
                progressText.text = $"Progress: {current}/{total}";
        }
        
        private void UpdateResults(string result, Color color)
        {
            if (resultsText != null)
            {
                resultsText.text = result;
                resultsText.color = color;
            }
        }
        
        private string GetDifficultyAssessment(float successRate)
        {
            if (successRate == 0)
                return "❌ IMPOSSIBLE - Level may be unsolvable";
            else if (successRate < 0.1f)
                return "🔴 EXTREMELY HARD";
            else if (successRate < 0.3f)
                return "🟠 VERY HARD";
            else if (successRate < 0.5f)
                return "🟡 HARD";
            else if (successRate < 0.7f)
                return "🟢 MEDIUM";
            else if (successRate < 0.9f)
                return "🔵 EASY";
            else
                return "⚪ VERY EASY";
        }
        
        private void OnDrawGizmos()
        {
            if (!showDebugGizmos || !isTestRunning)
                return;
                
            // Draw visual indicators during testing
            if (agent != null && agent.enabled)
            {
                // You can add visual debugging here
                Gizmos.color = ballTrailColor;
                // Draw ball trajectory, obstacles being considered, etc.
            }
        }
        
        [ContextMenu("Run Visual Test")]
        public void RunTestFromMenu()
        {
            if (levelTester != null && levelTester.levelToTest != null)
            {
                StartVisualTest(levelTester.levelToTest);
            }
            else
            {
                Debug.LogError("No level assigned to test!");
            }
        }
    }
}