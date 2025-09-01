namespace GravityDrop.Utils
{
    public static class Constants
    {
        public static class Physics
        {
            public const float DEFAULT_GRAVITY = -9.81f;
            public const float BALL_MASS = 1.0f;
            public const float BALL_BOUNCINESS = 0.6f;
            public const float BALL_FRICTION = 0.2f;
            public const float BALL_LINEAR_DRAG = 0.1f;
            public const float BALL_ANGULAR_DRAG = 0.05f;
            public const float MAX_BALL_VELOCITY = 20f;
            
            public const float OBSTACLE_BOUNCINESS = 0.7f;
            public const float OBSTACLE_FRICTION = 0.3f;
            
            public const float ROTATION_INCREMENT = 45f;
            public const float ROTATION_SPEED = 180f;
            public const float ROTATION_DURATION = 0.3f;
            
            public const float FIXED_TIMESTEP = 0.02f;
            public const int VELOCITY_ITERATIONS = 8;
            public const int POSITION_ITERATIONS = 3;
        }
        
        public static class Input
        {
            public const float TAP_THRESHOLD = 0.2f;
            public const float DOUBLE_TAP_THRESHOLD = 0.3f;
            public const float MAX_TOUCH_DISTANCE = 0.5f;
        }
        
        public static class GameSettings
        {
            public const float LEVEL_START_DELAY = 1f;
            public const float RESTART_DELAY = 2f;
            public const float TARGET_SUCCESS_DELAY = 0.5f;
            
            public const int MAX_LEVELS = 12;
            public const int EASY_LEVELS = 4;
            public const int MEDIUM_LEVELS = 4;
            public const int HARD_LEVELS = 4;
        }
        
        public static class UI
        {
            public const float CAMERA_ORTHO_SIZE = 10f;
            public const float ANIMATION_DURATION = 0.3f;
            public const float FADE_DURATION = 0.5f;
        }
        
        public static class Audio
        {
            public const float DEFAULT_SFX_VOLUME = 1f;
            public const float DEFAULT_MUSIC_VOLUME = 0.5f;
        }
        
        public static class Colors
        {
            public static readonly UnityEngine.Color BALL_NORMAL = UnityEngine.Color.white;
            public static readonly UnityEngine.Color BALL_SUCCESS = UnityEngine.Color.green;
            public static readonly UnityEngine.Color BALL_FAILED = UnityEngine.Color.red;
            
            public static readonly UnityEngine.Color OBSTACLE_NORMAL = UnityEngine.Color.gray;
            public static readonly UnityEngine.Color OBSTACLE_HIGHLIGHT = UnityEngine.Color.yellow;
            public static readonly UnityEngine.Color OBSTACLE_ROTATING = UnityEngine.Color.cyan;
            
            public static readonly UnityEngine.Color TARGET_ZONE = new UnityEngine.Color(0, 1, 0, 0.3f);
            public static readonly UnityEngine.Color TARGET_ACTIVE = new UnityEngine.Color(0, 1, 0, 0.6f);
            
            public static readonly UnityEngine.Color BACKGROUND = new UnityEngine.Color(0.17f, 0.24f, 0.31f);
        }
        
        public static class Tags
        {
            public const string BALL = "Ball";
            public const string OBSTACLE = "Obstacle";
            public const string TARGET_ZONE = "TargetZone";
            public const string KILL_ZONE = "KillZone";
            public const string BOUNDARY = "Boundary";
        }
        
        public static class Layers
        {
            public const int DEFAULT = 0;
            public const int BALL = 6;
            public const int OBSTACLE = 7;
            public const int TARGET_ZONE = 8;
            public const int BOUNDARY = 9;
            public const int UI = 10;
            
            public const string BALL_NAME = "Ball";
            public const string OBSTACLE_NAME = "Obstacle";
            public const string TARGET_ZONE_NAME = "TargetZone";
            public const string BOUNDARY_NAME = "Boundary";
            public const string UI_NAME = "UI";
        }
        
        public static class Scenes
        {
            public const string MAIN_GAME = "MainGame";
            public const string TEST_LEVEL = "TestLevel";
            public const string MAIN_MENU = "MainMenu";
        }
        
        public static class PlayerPrefs
        {
            public const string LEVEL_PROGRESS = "LevelProgress_";
            public const string TOTAL_STARS = "TotalStars";
            public const string SOUND_ENABLED = "SoundEnabled";
            public const string MUSIC_ENABLED = "MusicEnabled";
            public const string BEST_SCORE = "BestScore_";
            public const string FIRST_LAUNCH = "FirstLaunch";
        }
        
        public static class Validation
        {
            public const float MIN_OBSTACLE_SIZE = 0.1f;
            public const float MAX_OBSTACLE_SIZE = 10f;
            public const float MIN_TARGET_SIZE = 0.5f;
            public const float MAX_TARGET_SIZE = 5f;
            public const float MIN_BOUNDS_SIZE = 5f;
            public const float MAX_BOUNDS_SIZE = 20f;
        }
        
        public static class Performance
        {
            public const int TARGET_FPS = 60;
            public const int MIN_FPS = 30;
            public const float GARBAGE_COLLECTION_THRESHOLD = 50f; // MB
        }
        
        public static class Difficulty
        {
            public static class Easy
            {
                public const int MAX_OBSTACLES = 3;
                public const int MAX_ROTATABLE = 1;
                public const float MIN_TARGET_SIZE = 2f;
                public const int PAR_ROTATIONS = 3;
            }
            
            public static class Medium
            {
                public const int MAX_OBSTACLES = 5;
                public const int MAX_ROTATABLE = 3;
                public const float MIN_TARGET_SIZE = 1.5f;
                public const int PAR_ROTATIONS = 5;
            }
            
            public static class Hard
            {
                public const int MAX_OBSTACLES = 8;
                public const int MAX_ROTATABLE = 5;
                public const float MIN_TARGET_SIZE = 1f;
                public const int PAR_ROTATIONS = 8;
                public const float TIME_LIMIT = 30f;
            }
        }
        
        public static class GameplayConstants
        {
            public const float BALL_RADIUS = 0.25f;
            public const float OBSTACLE_MIN_LENGTH = 1f;
            public const float OBSTACLE_THICKNESS = 0.3f;
            
            public const float WORLD_BOUNDS_WIDTH = 12f;
            public const float WORLD_BOUNDS_HEIGHT = 18f;
            
            public const int THREE_STAR_THRESHOLD = 100; // Percentage of par rotations
            public const int TWO_STAR_THRESHOLD = 150;
            public const int ONE_STAR_THRESHOLD = 200;
        }
        
        public static class Debug
        {
            public const bool ENABLE_DEBUG_LOGS = true;
            public const bool ENABLE_GIZMOS = true;
            public const bool SHOW_PHYSICS_DEBUG = false;
            public const bool VALIDATE_LEVELS_ON_START = true;
        }
    }
}