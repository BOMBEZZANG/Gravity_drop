using UnityEngine;
using GravityDrop.Models;
using GravityDrop.Data;
using System.Collections.Generic;

namespace GravityDrop.Utils
{
    public static class LevelConversionExtensions
    {
        public static LevelData ToLevelData(this LevelModel model)
        {
            if (model == null)
                return null;
            
            var levelData = ScriptableObject.CreateInstance<LevelData>();
            
            levelData.levelId = model.levelId;
            levelData.levelName = model.levelName;
            levelData.difficulty = model.difficulty;
            levelData.ballSpawnPosition = model.ballSpawnPosition;
            levelData.timeLimit = model.timeLimit;
            levelData.parRotations = model.parRotations;
            levelData.gravity = model.gravity;
            
            levelData.obstacles = new List<ObstacleData>();
            if (model.obstacles != null)
            {
                foreach (var obstacle in model.obstacles)
                {
                    levelData.obstacles.Add(obstacle.Clone());
                }
            }
            
            levelData.targetZone = model.targetZone?.Clone();
            levelData.bounds = model.bounds?.Clone();
            
            return levelData;
        }
        
        public static LevelModel ToLevelModel(this LevelData data)
        {
            if (data == null)
                return null;
            
            var model = new LevelModel
            {
                levelId = data.levelId,
                levelName = data.levelName,
                difficulty = data.difficulty,
                ballSpawnPosition = data.ballSpawnPosition,
                timeLimit = data.timeLimit,
                parRotations = data.parRotations,
                gravity = data.gravity,
                bounds = data.bounds?.Clone()
            };
            
            if (data.obstacles != null)
            {
                foreach (var obstacle in data.obstacles)
                {
                    model.obstacles.Add(obstacle.Clone());
                }
            }
            
            model.targetZone = data.targetZone?.Clone();
            
            return model;
        }
        
        public static void InitializeFromLevelData(this LevelModel model, LevelData data)
        {
            if (model == null || data == null)
                return;
            
            model.levelId = data.levelId;
            model.levelName = data.levelName;
            model.difficulty = data.difficulty;
            model.ballSpawnPosition = data.ballSpawnPosition;
            model.timeLimit = data.timeLimit;
            model.parRotations = data.parRotations;
            model.gravity = data.gravity;
            
            model.obstacles.Clear();
            if (data.obstacles != null)
            {
                foreach (var obstacle in data.obstacles)
                {
                    model.obstacles.Add(obstacle.Clone());
                }
            }
            
            model.targetZone = data.targetZone?.Clone();
            model.bounds = data.bounds?.Clone();
            
            model.ResetLevel();
        }
    }
}