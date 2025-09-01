using UnityEngine;

namespace GravityDrop.Utils
{
    [CreateAssetMenu(fileName = "Physics Setup", menuName = "Gravity Drop/Physics Setup")]
    public class PhysicsSetup : ScriptableObject
    {
        [Header("Ball Physics")]
        public PhysicsMaterial2D ballMaterial;
        
        [Header("Obstacle Physics")]
        public PhysicsMaterial2D obstacleMaterial;
        
        [Header("Boundary Physics")]
        public PhysicsMaterial2D boundaryMaterial;
        
        [System.Serializable]
        public class PhysicsMaterialSettings
        {
            public string materialName;
            public float friction;
            public float bounciness;
        }
        
        [Header("Material Settings")]
        public PhysicsMaterialSettings ballSettings = new PhysicsMaterialSettings
        {
            materialName = "BallPhysics",
            friction = Constants.Physics.BALL_FRICTION,
            bounciness = Constants.Physics.BALL_BOUNCINESS
        };
        
        public PhysicsMaterialSettings obstacleSettings = new PhysicsMaterialSettings
        {
            materialName = "ObstaclePhysics",
            friction = Constants.Physics.OBSTACLE_FRICTION,
            bounciness = Constants.Physics.OBSTACLE_BOUNCINESS
        };
        
        public PhysicsMaterialSettings boundarySettings = new PhysicsMaterialSettings
        {
            materialName = "BoundaryPhysics",
            friction = 0.5f,
            bounciness = 0.8f
        };
        
        public void CreatePhysicsMaterials()
        {
            ballMaterial = CreateMaterial(ballSettings);
            obstacleMaterial = CreateMaterial(obstacleSettings);
            boundaryMaterial = CreateMaterial(boundarySettings);
            
            #if UNITY_EDITOR
            SaveMaterialsAsAssets();
            #endif
            
            UnityEngine.Debug.Log("Physics materials created successfully!");
        }
        
        private PhysicsMaterial2D CreateMaterial(PhysicsMaterialSettings settings)
        {
            PhysicsMaterial2D material = new PhysicsMaterial2D(settings.materialName);
            material.friction = settings.friction;
            material.bounciness = settings.bounciness;
            return material;
        }
        
        #if UNITY_EDITOR
        private void SaveMaterialsAsAssets()
        {
            string path = "Assets/Materials/PhysicsMaterials/";
            
            if (!UnityEditor.AssetDatabase.IsValidFolder(path))
            {
                UnityEditor.AssetDatabase.CreateFolder("Assets/Materials", "PhysicsMaterials");
            }
            
            SaveMaterialAsAsset(ballMaterial, path + "BallPhysics.physicsMaterial2D");
            SaveMaterialAsAsset(obstacleMaterial, path + "ObstaclePhysics.physicsMaterial2D");
            SaveMaterialAsAsset(boundaryMaterial, path + "BoundaryPhysics.physicsMaterial2D");
            
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
        }
        
        private void SaveMaterialAsAsset(PhysicsMaterial2D material, string assetPath)
        {
            PhysicsMaterial2D existingMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(assetPath);
            
            if (existingMaterial != null)
            {
                existingMaterial.friction = material.friction;
                existingMaterial.bounciness = material.bounciness;
                UnityEditor.EditorUtility.SetDirty(existingMaterial);
            }
            else
            {
                UnityEditor.AssetDatabase.CreateAsset(material, assetPath);
            }
        }
        #endif
        
        public void ValidateMaterials()
        {
            if (ballMaterial == null)
                ballMaterial = CreateMaterial(ballSettings);
                
            if (obstacleMaterial == null)
                obstacleMaterial = CreateMaterial(obstacleSettings);
                
            if (boundaryMaterial == null)
                boundaryMaterial = CreateMaterial(boundarySettings);
        }
        
        public static void SetupPhysicsSettings()
        {
            Physics2D.gravity = new Vector2(0, Constants.Physics.DEFAULT_GRAVITY);
            Physics2D.velocityIterations = Constants.Physics.VELOCITY_ITERATIONS;
            Physics2D.positionIterations = Constants.Physics.POSITION_ITERATIONS;
            
            Time.fixedDeltaTime = Constants.Physics.FIXED_TIMESTEP;
            
            GameUtility.SetupPhysicsLayers();
            
            UnityEngine.Debug.Log("Physics settings configured successfully!");
        }
    }
}