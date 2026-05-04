using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using GeoGuard.Core;
using GeoGuard.Core.Events;
using GeoGuard.Entities;

namespace GeoGuard.Systems
{
    /// <summary>
    /// Менеджер Волн.
    /// Управляет расписанием появления врагов, путем их движения и определяет победу.
    /// </summary>
    public class WaveManager
    {
        public int CurrentWave { get; private set; } = 1;
        public bool IsWaveActive { get; private set; }
        public bool IsVictory { get; private set; } = false; // Флаг победы
        private float _spawnTimer;
        private int _enemiesToSpawn;
        private int _enemiesSpawned;
        private readonly EventBus _eventBus;
        private readonly Random _random = new();
        public List<Vector2> Waypoints { get; private set; } = new List<Vector2>();
        public HashSet<Point> RoadCells { get; private set; } = new HashSet<Point>();
        
        // Конфигурация 5 волн
        private readonly Dictionary<int, WaveConfig> _configs = new()
        {
            { 1, new WaveConfig(5, 2.0f, new[] { EnemyType.Normal }) },
            { 2, new WaveConfig(8, 1.5f, new[] { EnemyType.Normal, EnemyType.Fast }) },
            { 3, new WaveConfig(10, 1.2f, new[] { EnemyType.Normal, EnemyType.Fast, EnemyType.Tank }) },
            { 4, new WaveConfig(12, 1.0f, new[] { EnemyType.Fast, EnemyType.Tank }) },
            { 5, new WaveConfig(15, 0.8f, new[] { EnemyType.Normal, EnemyType.Fast, EnemyType.Tank }) },
        };
        private record WaveConfig(int Count, float Interval, EnemyType[] Types);

        public WaveManager(EventBus eventBus) => _eventBus = eventBus;

        // Создание пути врагов и разметка дороги
        public void InitializePath()
        {
            Waypoints.Clear(); RoadCells.Clear();
            Waypoints.Add(new Vector2(0, 6)); Waypoints.Add(new Vector2(6, 6)); Waypoints.Add(new Vector2(6, 3));
            Waypoints.Add(new Vector2(13, 3)); Waypoints.Add(new Vector2(13, 9)); Waypoints.Add(new Vector2(19, 9));
            
            for (int i = 0; i < Waypoints.Count - 1; i++)
            {
                Point start = new Point((int)Waypoints[i].X, (int)Waypoints[i].Y);
                Point end = new Point((int)Waypoints[i + 1].X, (int)Waypoints[i + 1].Y);
                while (start != end) { RoadCells.Add(start); if (start.X < end.X) start.X++; else if (start.X > end.X) start.X--; else if (start.Y < end.Y) start.Y++; else if (start.Y > end.Y) start.Y--; }
                RoadCells.Add(end);
            }
        }

        public bool StartNextWave()
        {
            if (!_configs.ContainsKey(CurrentWave)) { IsVictory = true; return false; }
            var cfg = _configs[CurrentWave]; _enemiesToSpawn = cfg.Count; _enemiesSpawned = 0; _spawnTimer = 0; IsWaveActive = true;
            _eventBus.Publish(new WaveStartedEvent(CurrentWave)); return true;
        }

        public void Update(GameTime gameTime, Action<EnemyType, List<Vector2>> spawnCallback)
        {
            if (!IsWaveActive) return;
            var cfg = _configs[CurrentWave]; _spawnTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_enemiesSpawned < _enemiesToSpawn && _spawnTimer >= cfg.Interval)
            {
                _spawnTimer = 0; var type = cfg.Types[_random.Next(cfg.Types.Length)]; spawnCallback(type, Waypoints); _enemiesSpawned++;
            }
            if (_enemiesSpawned >= _enemiesToSpawn) IsWaveActive = false;
        }

        // Переход к следующей волне или победа
        public void OnWaveCleared() 
        { 
            _eventBus.Publish(new WaveCompletedEvent(CurrentWave)); 
            CurrentWave++; 
            if (CurrentWave > 5) IsVictory = true; else StartNextWave(); 
        }
    }
}