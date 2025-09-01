using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using GravityDrop.Data;
using GravityDrop.Models;

namespace GravityDrop.AI
{
    /// <summary>
    /// Simplified level tester that simulates the game without requiring full setup
    /// </summary>
    public class SimpleLevelTester : MonoBehaviour
    {
        [Header("Test Configuration")]
        [SerializeField] private LevelData levelToTest;
        [SerializeField] private int numberOfSimulations = 10;
        [SerializeField] private bool showVisualSimulation = true;
        [SerializeField] private float simulationSpeed = 0.5f;
        
        [Header("Simulation Objects")]
        private GameObject ball;
        private GameObject targetZone;
        private List<GameObject> obstacles = new List<GameObject>();
        
        [Header("Results")]
        public int successCount = 0;
        public int failureCount = 0;
        public float successRate = 0f;
        public string difficultyAssessment = "";
        
        private bool isSimulating = false;
        
        [ContextMenu("Run Simple Test")]
        public void RunSimpleTest()
        {
            if (levelToTest == null)
            {
                Debug.LogError("Please assign a level to test!");
                return;
            }
            
            if (isSimulating)
            {
                Debug.LogWarning("Simulation already in progress!");
                return;
            }
            
            StartCoroutine(SimulateLevel());
        }
        
        private IEnumerator SimulateLevel()
        {
            isSimulating = true;
            successCount = 0;
            failureCount = 0;
            
            Debug.Log($"========== STARTING SIMPLE LEVEL TEST ==========");
            Debug.Log($"Testing Level: {levelToTest.levelName}");
            Debug.Log($"Difficulty Setting: {levelToTest.difficulty}");
            Debug.Log($"Par Rotations: {levelToTest.parRotations}");
            Debug.Log($"Number of Obstacles: {levelToTest.obstacles.Count}");
            Debug.Log($"Running {numberOfSimulations} simulations...");
            Debug.Log("================================================");
            
            for (int i = 0; i < numberOfSimulations; i++)
            {
                Debug.Log($"\n--- Simulation {i + 1}/{numberOfSimulations} ---");
                
                if (showVisualSimulation)
                {
                    CreateSimulationObjects();
                    yield return new WaitForSeconds(simulationSpeed);
                }
                
                // Simulate the level
                bool success = SimulateLevelPhysics();
                
                if (success)
                {
                    successCount++;
                    Debug.Log($"✓ Simulation {i + 1}: SUCCESS");
                }
                else
                {
                    failureCount++;
                    Debug.Log($"✗ Simulation {i + 1}: FAILED");
                }
                
                if (showVisualSimulation)
                {
                    CleanupSimulationObjects();
                    yield return new WaitForSeconds(simulationSpeed * 0.5f);
                }
            }
            
            // Calculate results
            successRate = (float)successCount / numberOfSimulations;
            difficultyAssessment = GetDifficultyAssessment(successRate);
            
            // Display final results
            DisplayResults();
            
            // Save results to file
            SaveTestResults();
            
            isSimulating = false;
        }
        
        private void CreateSimulationObjects()
        {
            // Create ball
            ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "SimulatedBall";
            ball.transform.position = new Vector3(
                levelToTest.ballSpawnPosition.x,
                levelToTest.ballSpawnPosition.y,
                0
            );
            ball.transform.localScale = Vector3.one * 0.5f;
            
            // Remove default 3D collider and add 2D physics
            DestroyImmediate(ball.GetComponent<SphereCollider>());
            var rb = ball.AddComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = Mathf.Abs(levelToTest.gravity) / 9.81f;
            }
            ball.AddComponent<CircleCollider2D>();
            
            // Set ball color safely
            var renderer = ball.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = new Material(Shader.Find("Standard"));
                renderer.sharedMaterial.color = Color.blue;
            }
            
            // Create target zone
            targetZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            targetZone.name = "SimulatedTarget";
            if (levelToTest.targetZone != null)
            {
                targetZone.transform.position = new Vector3(
                    levelToTest.targetZone.position.x,
                    levelToTest.targetZone.position.y,
                    0
                );
                targetZone.transform.localScale = new Vector3(
                    levelToTest.targetZone.size.x,
                    levelToTest.targetZone.size.y,
                    0.2f
                );
            }
            else
            {
                targetZone.transform.position = new Vector3(0, -5, 0);
                targetZone.transform.localScale = new Vector3(2, 1, 0.2f);
            }
            
            var targetRenderer = targetZone.GetComponent<Renderer>();
            if (targetRenderer != null)
            {
                targetRenderer.sharedMaterial = new Material(Shader.Find("Standard"));
                targetRenderer.sharedMaterial.color = Color.green;
            }
            
            // Create obstacles
            obstacles.Clear();
            if (levelToTest.obstacles != null)
            {
                foreach (var obstacleData in levelToTest.obstacles)
                {
                    var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    obstacle.name = $"Obstacle_{obstacleData.id}";
                    obstacle.transform.position = new Vector3(
                        obstacleData.position.x,
                        obstacleData.position.y,
                        0
                    );
                    obstacle.transform.localScale = new Vector3(
                        obstacleData.size.x,
                        obstacleData.size.y,
                        0.3f
                    );
                    obstacle.transform.rotation = Quaternion.Euler(0, 0, obstacleData.initialRotation);
                    
                    var obstacleRenderer = obstacle.GetComponent<Renderer>();
                    if (obstacleRenderer != null)
                    {
                        obstacleRenderer.sharedMaterial = new Material(Shader.Find("Standard"));
                        obstacleRenderer.sharedMaterial.color = obstacleData.isRotatable ? Color.yellow : Color.red;
                    }
                    
                    obstacle.AddComponent<BoxCollider2D>();
                    obstacles.Add(obstacle);
                }
            }
        }
        
        private void CleanupSimulationObjects()
        {
            if (ball != null) DestroyImmediate(ball);
            if (targetZone != null) DestroyImmediate(targetZone);
            foreach (var obstacle in obstacles)
            {
                if (obstacle != null) DestroyImmediate(obstacle);
            }
            obstacles.Clear();
        }
        
        private bool SimulateLevelPhysics()
        {
            // Simple heuristic-based simulation
            // This is a simplified physics simulation without actual Unity physics
            
            float ballX = levelToTest.ballSpawnPosition.x;
            float ballY = levelToTest.ballSpawnPosition.y;
            float targetX = levelToTest.targetZone?.position.x ?? 0;
            float targetY = levelToTest.targetZone?.position.y ?? -5;
            
            // Count obstacles between ball and target
            int obstaclesBetween = 0;
            int rotatableObstacles = 0;
            
            foreach (var obstacle in levelToTest.obstacles)
            {
                // Check if obstacle is between ball and target
                if (obstacle.position.y < ballY && obstacle.position.y > targetY)
                {
                    if (Mathf.Abs(obstacle.position.x - ballX) < 2f)
                    {
                        obstaclesBetween++;
                        if (obstacle.isRotatable)
                            rotatableObstacles++;
                    }
                }
            }
            
            // Simple success calculation based on level design
            float successChance = 0.5f; // Base 50% chance
            
            // Adjust based on obstacles
            successChance -= obstaclesBetween * 0.1f;
            successChance += rotatableObstacles * 0.15f;
            
            // Adjust based on distance
            float distance = Vector2.Distance(
                new Vector2(ballX, ballY),
                new Vector2(targetX, targetY)
            );
            if (distance > 10f) successChance -= 0.2f;
            if (distance < 5f) successChance += 0.1f;
            
            // Adjust based on target size
            if (levelToTest.targetZone != null)
            {
                float targetArea = levelToTest.targetZone.size.x * levelToTest.targetZone.size.y;
                if (targetArea > 4f) successChance += 0.1f;
                if (targetArea < 1f) successChance -= 0.2f;
            }
            
            // Clamp between 0 and 1
            successChance = Mathf.Clamp01(successChance);
            
            // Add some randomness
            float randomFactor = Random.Range(-0.2f, 0.2f);
            successChance += randomFactor;
            
            // Determine success
            bool success = Random.Range(0f, 1f) < successChance;
            
            Debug.Log($"  Physics simulation: Success chance = {successChance:P}, Result = {(success ? "SUCCESS" : "FAIL")}");
            
            return success;
        }
        
        private void DisplayResults()
        {
            Debug.Log($"\n========== TEST RESULTS ==========");
            Debug.Log($"Level: {levelToTest.levelName}");
            Debug.Log($"Simulations Run: {numberOfSimulations}");
            Debug.Log($"Successes: {successCount}");
            Debug.Log($"Failures: {failureCount}");
            Debug.Log($"Success Rate: {successRate:P1}");
            Debug.Log($"Difficulty Assessment: {difficultyAssessment}");
            
            // Provide recommendations
            Debug.Log($"\n--- RECOMMENDATIONS ---");
            if (successRate == 0)
            {
                Debug.Log("⚠️ Level appears impossible or has major issues");
                Debug.Log("   - Check obstacle placement");
                Debug.Log("   - Ensure target is reachable");
                Debug.Log("   - Add more rotatable obstacles");
            }
            else if (successRate < 0.3f)
            {
                Debug.Log("📊 Level is very difficult");
                Debug.Log("   - Consider increasing target size");
                Debug.Log("   - Reduce number of obstacles");
                Debug.Log("   - Make more obstacles rotatable");
            }
            else if (successRate > 0.7f)
            {
                Debug.Log("📊 Level may be too easy");
                Debug.Log("   - Consider adding more obstacles");
                Debug.Log("   - Reduce target zone size");
                Debug.Log("   - Add time limit");
            }
            else
            {
                Debug.Log("✅ Level difficulty appears well-balanced");
            }
            
            Debug.Log("==================================\n");
        }
        
        private string GetDifficultyAssessment(float rate)
        {
            if (rate == 0) return "❌ IMPOSSIBLE";
            if (rate < 0.1f) return "🔴 EXTREMELY HARD";
            if (rate < 0.3f) return "🟠 VERY HARD";
            if (rate < 0.5f) return "🟡 HARD";
            if (rate < 0.7f) return "🟢 MEDIUM";
            if (rate < 0.9f) return "🔵 EASY";
            return "⚪ VERY EASY";
        }
        
        private void SaveTestResults()
        {
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"simple_test_{levelToTest.levelName}_{timestamp}.txt";
            string path = System.IO.Path.Combine(Application.dataPath, "Data", "Training", fileName);
            
            // Ensure directory exists
            string directory = System.IO.Path.GetDirectoryName(path);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }
            
            // Write results
            string content = $"Simple Level Test Results\n";
            content += $"========================\n";
            content += $"Date: {System.DateTime.Now}\n";
            content += $"Level: {levelToTest.levelName}\n";
            content += $"Simulations: {numberOfSimulations}\n";
            content += $"Success Rate: {successRate:P1}\n";
            content += $"Difficulty: {difficultyAssessment}\n";
            content += $"\nDetails:\n";
            content += $"- Successes: {successCount}\n";
            content += $"- Failures: {failureCount}\n";
            content += $"- Obstacles: {levelToTest.obstacles.Count}\n";
            content += $"- Par Rotations: {levelToTest.parRotations}\n";
            
            System.IO.File.WriteAllText(path, content);
            Debug.Log($"Test results saved to: {path}");
        }
        
        private void OnDrawGizmos()
        {
            if (!isSimulating || levelToTest == null) return;
            
            // Draw level bounds
            if (levelToTest.bounds != null)
            {
                Gizmos.color = Color.white;
                Vector3 center = new Vector3(
                    (levelToTest.bounds.leftBound + levelToTest.bounds.rightBound) / 2,
                    (levelToTest.bounds.topBound + levelToTest.bounds.bottomBound) / 2,
                    0
                );
                Vector3 size = new Vector3(
                    levelToTest.bounds.rightBound - levelToTest.bounds.leftBound,
                    levelToTest.bounds.topBound - levelToTest.bounds.bottomBound,
                    0.1f
                );
                Gizmos.DrawWireCube(center, size);
            }
            
            // Draw spawn point
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(new Vector3(levelToTest.ballSpawnPosition.x, levelToTest.ballSpawnPosition.y, 0), 0.3f);
            
            // Draw target
            if (levelToTest.targetZone != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(
                    new Vector3(levelToTest.targetZone.position.x, levelToTest.targetZone.position.y, 0),
                    new Vector3(levelToTest.targetZone.size.x, levelToTest.targetZone.size.y, 0.1f)
                );
            }
        }
    }
}