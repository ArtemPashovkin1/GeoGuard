using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using GeoGuard.Core;
using GeoGuard.Entities;

namespace GeoGuard.Systems
{
    // Менеджер волн: управляет спавном врагов, прогрессом игры, боссами
    public class WaveManager
    {
        public int CurrentWave { get; private set; } = 1;
        public bool IsWaveActive { get; private set; }
        public bool IsVictory { get; private set; } = false;
        private float _spawnTimer;
        private int _enemiesToSpawn;
        private int _enemiesSpawned;
        private readonly Random _random = new();
        public List<Vector2> Waypoints { get; private set; } = new List<Vector2>();
        public HashSet<Point> RoadCells { get; private set; } = new HashSet<Point>(); // Клетки дороги (для проверки стройки)

        // Строим путь из waypoints и помечаем клетки дороги
        public void InitializePath(MapConfig config)
        {
            Waypoints = config.Waypoints; RoadCells.Clear();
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
            if (CurrentWave > 20) { IsVictory = true; return false; }
            _enemiesToSpawn = 5 + CurrentWave * 2; _enemiesSpawned = 0; _spawnTimer = 0; IsWaveActive = true;
            return true;
        }

        // Спавн врагов с учётом волны: тип, щиты, боссы
        public void Update(GameTime gameTime, Action<EnemyType, bool, bool> spawnCallback)
        {
            if (!IsWaveActive) return;
            // Интервал уменьшается с каждой волной (быстрее спавн)
            float interval = System.Math.Max(0.4f, 2.0f - CurrentWave * 0.08f);
            _spawnTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_enemiesSpawned < _enemiesToSpawn && _spawnTimer >= interval)
            {
                _spawnTimer = 0;
                // 50% обычные, 30% быстрые, 20% танки
                EnemyType type = _random.Next(100) switch { < 50 => EnemyType.Normal, < 80 => EnemyType.Fast, _ => EnemyType.Tank };
                // Щиты после 10 волны (66% шанс)
                bool hasShield = CurrentWave > 10 && _random.Next(3) != 0;
                // Мини-босс на 10 волне (посередине волны)
                bool isMiniBoss = CurrentWave == 10 && _enemiesSpawned == _enemiesToSpawn / 2;
                // Финальный босс на 20 волне (последний враг)
                bool isFinalBoss = CurrentWave == 20 && _enemiesSpawned == _enemiesToSpawn - 1;

                spawnCallback(type, hasShield, isMiniBoss || isFinalBoss);
                _enemiesSpawned++;
                if (_enemiesSpawned >= _enemiesToSpawn) IsWaveActive = false;
            }
        }

        public void OnWaveCleared() { CurrentWave++; StartNextWave(); }
    }
}