using UnityEngine;

namespace GravityDrop.Utils
{
    #if UNITY_EDITOR
    using UnityEditor;
    
    public static class ProjectSetup
    {
        [MenuItem("Gravity Drop/Setup Project")]
        public static void SetupProject()
        {
            SetupTags();
            SetupLayers();
            SetupPhysicsSettings();
            CreateFolders();
            
            UnityEngine.Debug.Log("Gravity Drop project setup complete!");
            EditorUtility.DisplayDialog("Setup Complete", "Gravity Drop project has been set up successfully!", "OK");
        }
        
        [MenuItem("Gravity Drop/Setup Tags")]
        public static void SetupTags()
        {
            CreateTag(Constants.Tags.BALL);
            CreateTag(Constants.Tags.OBSTACLE);
            CreateTag(Constants.Tags.TARGET_ZONE);
            CreateTag(Constants.Tags.KILL_ZONE);
            CreateTag(Constants.Tags.BOUNDARY);
            
            UnityEngine.Debug.Log("Tags setup complete!");
        }
        
        [MenuItem("Gravity Drop/Setup Layers")]
        public static void SetupLayers()
        {
            CreateLayer(Constants.Layers.BALL, Constants.Layers.BALL_NAME);
            CreateLayer(Constants.Layers.OBSTACLE, Constants.Layers.OBSTACLE_NAME);
            CreateLayer(Constants.Layers.TARGET_ZONE, Constants.Layers.TARGET_ZONE_NAME);
            CreateLayer(Constants.Layers.BOUNDARY, Constants.Layers.BOUNDARY_NAME);
            CreateLayer(Constants.Layers.UI, Constants.Layers.UI_NAME);
            
            UnityEngine.Debug.Log("Layers setup complete!");
        }
        
        [MenuItem("Gravity Drop/Setup Physics")]
        public static void SetupPhysicsSettings()
        {
            PhysicsSetup.SetupPhysicsSettings();
        }
        
        [MenuItem("Gravity Drop/Create Folders")]
        public static void CreateFolders()
        {
            CreateFolderIfNotExists("Assets/Prefabs");
            CreateFolderIfNotExists("Assets/Prefabs/Obstacles");
            CreateFolderIfNotExists("Assets/Materials");
            CreateFolderIfNotExists("Assets/Materials/PhysicsMaterials");
            CreateFolderIfNotExists("Assets/Materials/RenderMaterials");
            CreateFolderIfNotExists("Assets/Sprites");
            CreateFolderIfNotExists("Assets/Sprites/Ball");
            CreateFolderIfNotExists("Assets/Sprites/Obstacles");
            CreateFolderIfNotExists("Assets/Sprites/Environment");
            CreateFolderIfNotExists("Assets/Scenes");
            CreateFolderIfNotExists("Assets/Resources");
            CreateFolderIfNotExists("Assets/Resources/LevelData");
            
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log("Folder structure created!");
        }
        
        private static void CreateTag(string tagName)
        {
            if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tagName) < 0)
            {
                SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
                SerializedProperty tagsProp = tagManager.FindProperty("tags");
                
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
                        return;
                }
                
                tagsProp.InsertArrayElementAtIndex(0);
                SerializedProperty newTagProp = tagsProp.GetArrayElementAtIndex(0);
                newTagProp.stringValue = tagName;
                tagManager.ApplyModifiedProperties();
                
                UnityEngine.Debug.Log($"Created tag: {tagName}");
            }
        }
        
        private static void CreateLayer(int layerIndex, string layerName)
        {
            if (layerIndex < 0 || layerIndex > 31)
            {
                UnityEngine.Debug.LogError($"Layer index {layerIndex} is out of range (0-31)");
                return;
            }
            
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            
            if (layersProp.GetArrayElementAtIndex(layerIndex).stringValue == "")
            {
                layersProp.GetArrayElementAtIndex(layerIndex).stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                
                UnityEngine.Debug.Log($"Created layer {layerIndex}: {layerName}");
            }
            else if (layersProp.GetArrayElementAtIndex(layerIndex).stringValue != layerName)
            {
                UnityEngine.Debug.LogWarning($"Layer {layerIndex} is already occupied by: {layersProp.GetArrayElementAtIndex(layerIndex).stringValue}");
            }
        }
        
        private static void CreateFolderIfNotExists(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string[] pathParts = path.Split('/');
                string currentPath = pathParts[0];
                
                for (int i = 1; i < pathParts.Length; i++)
                {
                    string newPath = currentPath + "/" + pathParts[i];
                    
                    if (!AssetDatabase.IsValidFolder(newPath))
                    {
                        AssetDatabase.CreateFolder(currentPath, pathParts[i]);
                    }
                    
                    currentPath = newPath;
                }
            }
        }
        
        [MenuItem("Gravity Drop/Validate Setup")]
        public static void ValidateSetup()
        {
            bool isValid = true;
            System.Text.StringBuilder report = new System.Text.StringBuilder();
            
            report.AppendLine("=== Gravity Drop Setup Validation ===\n");
            
            string[] requiredTags = { Constants.Tags.BALL, Constants.Tags.OBSTACLE, Constants.Tags.TARGET_ZONE, Constants.Tags.KILL_ZONE, Constants.Tags.BOUNDARY };
            foreach (string tag in requiredTags)
            {
                if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tag) >= 0)
                {
                    report.AppendLine($"✓ Tag '{tag}' found");
                }
                else
                {
                    report.AppendLine($"✗ Tag '{tag}' missing");
                    isValid = false;
                }
            }
            
            report.AppendLine();
            
            int[] requiredLayers = { Constants.Layers.BALL, Constants.Layers.OBSTACLE, Constants.Layers.TARGET_ZONE, Constants.Layers.BOUNDARY, Constants.Layers.UI };
            string[] requiredLayerNames = { Constants.Layers.BALL_NAME, Constants.Layers.OBSTACLE_NAME, Constants.Layers.TARGET_ZONE_NAME, Constants.Layers.BOUNDARY_NAME, Constants.Layers.UI_NAME };
            
            for (int i = 0; i < requiredLayers.Length; i++)
            {
                string layerName = LayerMask.LayerToName(requiredLayers[i]);
                if (layerName == requiredLayerNames[i])
                {
                    report.AppendLine($"✓ Layer {requiredLayers[i]} '{requiredLayerNames[i]}' found");
                }
                else
                {
                    report.AppendLine($"✗ Layer {requiredLayers[i]} should be '{requiredLayerNames[i]}' but is '{layerName}'");
                    isValid = false;
                }
            }
            
            report.AppendLine();
            
            if (Physics2D.gravity.y == Constants.Physics.DEFAULT_GRAVITY)
            {
                report.AppendLine($"✓ Gravity set to {Constants.Physics.DEFAULT_GRAVITY}");
            }
            else
            {
                report.AppendLine($"✗ Gravity should be {Constants.Physics.DEFAULT_GRAVITY} but is {Physics2D.gravity.y}");
                isValid = false;
            }
            
            if (Time.fixedDeltaTime == Constants.Physics.FIXED_TIMESTEP)
            {
                report.AppendLine($"✓ Fixed timestep set to {Constants.Physics.FIXED_TIMESTEP}");
            }
            else
            {
                report.AppendLine($"✗ Fixed timestep should be {Constants.Physics.FIXED_TIMESTEP} but is {Time.fixedDeltaTime}");
                isValid = false;
            }
            
            report.AppendLine();
            report.AppendLine(isValid ? "=== Setup is VALID ✓ ===" : "=== Setup has ISSUES ✗ ===");
            
            UnityEngine.Debug.Log(report.ToString());
            
            if (isValid)
            {
                EditorUtility.DisplayDialog("Validation Passed", "Project setup is valid!", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Validation Failed", "Project setup has issues. Check the console for details.", "OK");
            }
        }
    }
    #endif
}