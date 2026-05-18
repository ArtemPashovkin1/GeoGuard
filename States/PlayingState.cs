using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;
using GeoGuard.Core.Events;
using GeoGuard.Systems;
using GeoGuard.Entities;
using GeoGuard.UI;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;

namespace GeoGuard.States
{
    /// <summary>
    /// Основное игровое состояние.
    /// Управляет генерацией карт, спавном врагов, логикой башен и эффектами местности.
    /// </summary>
    public class PlayingState : GameState
    {
        public override GameStateType Type => GameStateType.Playing;
        private readonly GraphicsDevice _gd;
        private readonly EventBus _eventBus;
        private readonly TileMap _map;
        private readonly WaveManager _waveManager;
        private readonly Economy _economy;
        private readonly TowerSelector _selector;
        private readonly TowerUpgradePanel _upgradePanel;
        private readonly PauseMenu _pauseMenu;
        private readonly MapConfig _config; // Конфигурация текущей карты
        
        private readonly List<Enemy> _enemies = new();
        private readonly List<Tower> _towers = new();
        private readonly List<Projectile> _projectiles = new();
        private List<Vector2> _pixelPath = new List<Vector2>();
        private MouseState _prevMouse;
        private bool _isPaused = false;
        private MouseState _mouseBeforePause;
        
        // Кулдаун урона от кактусов (чтобы не убивали мгновенно)
        private readonly Dictionary<Enemy, float> _cactusDamageCooldowns = new();
        private const float CactusDamageInterval = 1.5f;

        public PlayingState(GraphicsDevice gd, EventBus eventBus, MapType mapType)
        {
            _gd = gd; _eventBus = eventBus;
            _map = new TileMap(gd); _economy = new Economy(eventBus); _waveManager = new WaveManager();
            _selector = new TowerSelector(gd, _economy); _upgradePanel = new TowerUpgradePanel(gd); _pauseMenu = new PauseMenu(gd);
            _config = GenerateMapConfig(mapType);
            _map.LoadMap(_config);
            _waveManager.InitializePath(_config);
            _eventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
        }

        /// <summary>
        /// Генерация одной из трёх карт с уникальными механиками.
        /// </summary>
        private MapConfig GenerateMapConfig(MapType type)
        {
            var cfg = new MapConfig { Type = type };
            if (type == MapType.Forest)
            {
                cfg.ThemeColor = new Color(42, 157, 122); // Зелёная трава
                // Дорога: зигзаг через всю карту
                cfg.Waypoints = new List<Vector2> { new(0,2), new(5,2), new(5,8), new(10,8), new(10,2), new(15,2), new(15,8), new(19,8) };
                
                // Река идёт диагонально через всю карту, пересекая дорогу
                for (int i = 0; i < 20; i++)
                {
                    int y = 9 - (i / 3); 
                    if (y >= 0 && y < 11)
                    {
                        Point riverPos = new Point(i, y);
                        bool isRoad = IsPointOnRoad(cfg.Waypoints, riverPos);
                        // На пересечении с дорогой ставим мост, иначе реку
                        cfg.TileGrid[riverPos] = isRoad ? TileType.Bridge : TileType.River;
                    }
                }
                // Расширяем мосты до 3 клеток (1 исходная + 1 спереди + 1 сзади)
                ExpandBridges(cfg);
                AddRoadToGrid(cfg);
            }
            else if (type == MapType.Desert)
            {
                cfg.ThemeColor = new Color(252, 221, 118); // Жёлтый песок
                // Дорога: петля в центре (сдвинута на 1 блок вниз)
                cfg.Waypoints = new List<Vector2> { new(10,2), new(10,6), new(4,6), new(4,10), new(14,10), new(14,4), new(8,4), new(8,7) };
                
                // 2 кактуса на дороге (наносят 15% урона от текущего HP)
                cfg.TileGrid[new Point(10,4)] = TileType.Cactus;
                cfg.TileGrid[new Point(4,8)] = TileType.Cactus;
                
                // 3 зыбучих песка на дороге (замедляют на 50%)
                cfg.TileGrid[new Point(10,5)] = TileType.Quicksand;
                cfg.TileGrid[new Point(4,7)] = TileType.Quicksand;
                cfg.TileGrid[new Point(14,8)] = TileType.Quicksand;
                
                AddRoadToGrid(cfg);
            }
            else // Volcano
            {
                cfg.ThemeColor = new Color(219, 118, 26); // Оранжевая лава
                // Баффы для башен на вулкане (+25% урон, +20% дальность, +10% скорострельность)
                cfg.TowerDamageBuff = 1.25f; cfg.TowerRangeBuff = 1.20f; cfg.TowerFireRateBuff = 1.10f;
                // Дорога опущена на 1 блок вниз
                cfg.Waypoints = new List<Vector2> { new(0,2), new(3,2), new(3,6), new(10,6), new(10,10), new(16,10), new(16,4), new(19,4) };
                // Вся карта - лава (нельзя строить)
                for(int x=0; x<20; x++) for(int y=0; y<11; y++) cfg.TileGrid[new Point(x,y)] = TileType.Lava;
                // Камни разбросаны вокруг (на них можно ставить башни)
                cfg.TileGrid[new Point(1,4)] = TileType.Rock; cfg.TileGrid[new Point(2,8)] = TileType.Rock;
                cfg.TileGrid[new Point(5,3)] = TileType.Rock; cfg.TileGrid[new Point(7,8)] = TileType.Rock;
                cfg.TileGrid[new Point(12,3)] = TileType.Rock; cfg.TileGrid[new Point(13,8)] = TileType.Rock;
                cfg.TileGrid[new Point(18,7)] = TileType.Rock; cfg.TileGrid[new Point(8,0)] = TileType.Rock;
                AddRoadToGrid(cfg);
            }
            return cfg;
        }

        /// <summary>
        /// Расширяет мосты до 3 клеток вдоль дороги.
        /// Ищет соседние клетки дороги и превращает их в мост.
        /// </summary>
        private void ExpandBridges(MapConfig cfg)
        {
            var currentBridges = cfg.TileGrid.Where(kvp => kvp.Value == TileType.Bridge).ToList();
            foreach (var bridge in currentBridges)
            {
                Point p = bridge.Key;
                // Проверяем 4 направления и расширяем на 1 клетку в каждую сторону
                Point[] dirs = { new Point(1,0), new Point(-1,0), new Point(0,1), new Point(0,-1) };
                foreach (var d in dirs)
                {
                    Point n = new Point(p.X + d.X, p.Y + d.Y);
                    if (cfg.TileGrid.TryGetValue(n, out var type) && type == TileType.Road)
                        cfg.TileGrid[n] = TileType.Bridge;
                }
            }
        }

        // Проверка, лежит ли точка на дороге
        private bool IsPointOnRoad(List<Vector2> waypoints, Point p)
        {
            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                Point start = new Point((int)waypoints[i].X, (int)waypoints[i].Y);
                Point end = new Point((int)waypoints[i + 1].X, (int)waypoints[i + 1].Y);
                Point current = start;
                while (current != end)
                {
                    if (current == p) return true;
                    if (current.X < end.X) current.X++; else if (current.X > end.X) current.X--;
                    else if (current.Y < end.Y) current.Y++; else if (current.Y > end.Y) current.Y--;
                }
                if (current == p) return true;
            }
            return false;
        }

        // Добавляет клетки дороги в TileGrid
        private void AddRoadToGrid(MapConfig cfg)
        {
            for (int i = 0; i < cfg.Waypoints.Count - 1; i++)
            {
                Point start = new Point((int)cfg.Waypoints[i].X, (int)cfg.Waypoints[i].Y);
                Point end = new Point((int)cfg.Waypoints[i + 1].X, (int)cfg.Waypoints[i + 1].Y);
                while (start != end)
                {
                    if (!cfg.TileGrid.ContainsKey(start) || cfg.TileGrid[start] == TileType.Lava)
                        cfg.TileGrid[start] = TileType.Road;
                    if (start.X < end.X) start.X++; else if (start.X > end.X) start.X--;
                    else if (start.Y < end.Y) start.Y++; else if (start.Y > end.Y) start.Y--;
                }
                if (!cfg.TileGrid.ContainsKey(end) || cfg.TileGrid[end] == TileType.Lava)
                    cfg.TileGrid[end] = TileType.Road;
            }
        }

        public override void Enter()
        {
            _enemies.Clear(); _towers.Clear(); _projectiles.Clear(); _upgradePanel.Hide(); _isPaused = false;
            _cactusDamageCooldowns.Clear();
            _pixelPath.Clear();
            foreach(var point in _waveManager.Waypoints) _pixelPath.Add(_map.GetTileCenter((int)point.X, (int)point.Y));
            _waveManager.StartNextWave();
        }

        public override void Update(GameTime gt)
        {
            var mouse = Mouse.GetState();
            bool isClicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

            // Пауза по Esc
            if (Keyboard.GetState().IsKeyDown(Keys.Escape) && !_isPaused) 
            { _isPaused = true; _pauseMenu.IsVisible = true; _mouseBeforePause = mouse; }
            
            if (_isPaused)
            {
                int choice = _pauseMenu.HandleClick(mouse);
                if (choice == 1) { _isPaused = false; _pauseMenu.IsVisible = false; _prevMouse = mouse; return; }
                else if (choice == 2) OnStateChangeRequested?.Invoke(new MenuState(_gd));
                return;
            }

            // Обработка кликов (постройка, прокачка, продажа)
            if (isClicked)
            {
                if (_upgradePanel.IsVisible)
                {
                    int choice = _upgradePanel.HandleClick(mouse, _economy.Gold);
                    if (choice == 1) { var t = _upgradePanel.GetType().GetField("_selectedTower", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; if (t != null && _economy.TrySpend(t.GetDamageUpgradeCost())) t.UpgradeDamage(); }
                    else if (choice == 2) { var t = _upgradePanel.GetType().GetField("_selectedTower", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; if (t != null && _economy.TrySpend(t.GetSpeedUpgradeCost())) t.UpgradeSpeed(); }
                    else if (choice == 4) { var t = _upgradePanel.GetType().GetField("_selectedTower", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; if (t != null) { _economy.AddGold(t.GetSellPrice()); _towers.Remove(t); _upgradePanel.Hide(); } }
                    else if (choice == 3) _upgradePanel.Hide();
                    else if (choice == 0) { if (!_upgradePanel.GetPanelBounds().Contains(mouse.X, mouse.Y)) _upgradePanel.Hide(); else { _prevMouse = mouse; return; } }
                }
                
                var selected = _selector.HandleClick(mouse);
                if (selected.HasValue) { _selector.SelectedType = selected.Value; if (_upgradePanel.IsVisible) _upgradePanel.Hide(); }
                else if (_selector.SelectedType.HasValue)
                {
                    int tx = mouse.X / TileMap.TileSize, ty = mouse.Y / TileMap.TileSize;
                    if (ty == 0) { _prevMouse = mouse; return; }
                    bool onMap = tx >= 0 && tx < TileMap.GridWidth && ty >= 0 && ty < TileMap.GridHeight;
                    var effect = _map.GetTileEffect(tx, ty);
                    bool notOnRoad = onMap && !_waveManager.RoadCells.Contains(new Point(tx, ty));
                    var targetPos = _map.GetTileCenter(tx, ty); bool isOccupied = false;
                    if (onMap) foreach (var t in _towers) if (Vector2.Distance(t.Position, targetPos) < 10f) { isOccupied = true; break; }
                    if (onMap && notOnRoad && !isOccupied && !effect.BlocksTower && _economy.TrySpend(Economy.GetTowerCost(_selector.SelectedType.Value)))
                    {
                        _towers.Add(new Tower(_gd, _selector.SelectedType.Value, targetPos, _config));
                        _eventBus.Publish(new TowerPlacedEvent(_selector.SelectedType.Value, targetPos));
                        _selector.SelectedType = null;
                    }
                }
                else
                {
                    Vector2 clickPos = new Vector2(mouse.X, mouse.Y);
                    foreach (var tower in _towers) if (Vector2.Distance(tower.Position, clickPos) < 30f) { _upgradePanel.Show(tower, tower.Position); break; }
                }
            }
            _prevMouse = mouse;

            // Спавн врагов
            _waveManager.Update(gt, (type, shield, boss) => _enemies.Add(new Enemy(_gd, type, _pixelPath.First(), _pixelPath, shield, boss, 1.4f)));
            foreach (var e in _enemies) e.Update(gt);

            // ✅ Применение эффектов местности (замедление мостов/песка, урон кактусов)
            foreach (var e in _enemies)
            {
                // Безопасное получение координат клетки (с проверкой границ)
                int tx = (int)System.Math.Clamp(e.Position.X / TileMap.TileSize, 0, TileMap.GridWidth - 1);
                int ty = (int)System.Math.Clamp(e.Position.Y / TileMap.TileSize, 0, TileMap.GridHeight - 1);
                var effect = _map.GetTileEffect(tx, ty);
                
                // Замедление от мостов и зыбучих песков (длительность 1.5с для стабильности)
                if (effect.Type == "slow") 
                {
                    e.ApplyEffect(new StatusEffect("tile_slow", 1.5f, 0f, effect.Value));
                }
                
                // Урон от кактусов (15% от текущего HP с кулдауном 1.5с)
                if (effect.Type == "damage")
                {
                    if (!_cactusDamageCooldowns.ContainsKey(e)) _cactusDamageCooldowns[e] = 0f;
                    float currentTime = (float)gt.TotalGameTime.TotalSeconds;
                    if (currentTime - _cactusDamageCooldowns[e] >= CactusDamageInterval)
                    {
                        e.TakeDamage((int)(e.Health * effect.Value));
                        _cactusDamageCooldowns[e] = currentTime;
                    }
                }
            }

            // Логика башен (стрельба по врагам)
            foreach (var tower in _towers)
            {
                tower.Update(gt);
                if (tower.CanFire)
                {
                    var target = tower.FindTarget(_enemies);
                    if (target != null)
                    {
                        int finalDamage = tower.Damage;
                        ProjectileType pType = ProjectileType.Normal; float mult = 1f; string effectType = null; float effectDur = 0f, effectDmg = 0f;
                        if (tower.Type == TowerType.Cannon) { if (tower.SpeedLevel >= 5) { effectType = "slow"; effectDur = 2.0f; } else if (tower.DamageLevel >= 5) { pType = ProjectileType.Bounce; mult = 0.5f; } }
                        else if (tower.Type == TowerType.Mage) { if (tower.DamageLevel >= 5) { pType = ProjectileType.Poison; effectType = "poison"; effectDur = 5.0f; effectDmg = 5.0f; finalDamage = 0; } else if (tower.SpeedLevel >= 5) { pType = ProjectileType.ChainLightning; mult = 0.75f; } else { effectType = "burn"; effectDur = 3.0f; effectDmg = 3.0f; } }
                        _projectiles.Add(new Projectile(_gd, tower.Position, target, finalDamage, 300f, tower.Color, pType, mult, effectType, effectDur, effectDmg));
                        tower.Fire();
                    }
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--) { _projectiles[i].Update(gt, _enemies); if (_projectiles[i].IsOffScreen()) _projectiles.RemoveAt(i); }
            _enemies.RemoveAll(e => { if (e.IsDead) { _cactusDamageCooldowns.Remove(e); _economy.AddGold(15); _eventBus.Publish(new EnemyKilledEvent(15)); return true; } return false; });

            // Проверка победы/поражения
            if (_waveManager.IsVictory && _enemies.Count == 0) { OnStateChangeRequested?.Invoke(new GameOverState(_gd, true)); return; }
            if (!_waveManager.IsWaveActive && _enemies.Count == 0) _waveManager.OnWaveCleared();
            if (_enemies.Any(e => e.HasReachedEnd)) OnStateChangeRequested?.Invoke(new GameOverState(_gd, false));
            _map.Update(gt);
        }

        public override void Draw(GameTime gt, SpriteBatch sb)
        {
            _map.Draw(sb);
            if (_pixelPath.Count > 0) { DrawPortal(sb, gt, _pixelPath.First()); DrawBase(sb, gt, _pixelPath.Last()); }

            var currentMouse = Mouse.GetState();
            foreach (var t in _towers) t.Draw(sb, currentMouse);
            foreach (var p in _projectiles) p.Draw(sb);
            foreach (var e in _enemies) e.Draw(sb);
            _selector.Draw(sb); _upgradePanel.Draw(sb); _pauseMenu.Draw(sb);

            BitmapFont.DrawString(sb, $"GOLD: {_economy.Gold}", new Vector2(15, 125), Color.Gold, 2.5f);
            BitmapFont.DrawString(sb, $"WAVE: {_waveManager.CurrentWave}/20", new Vector2(15, 165), Color.White, 2.5f);
            BitmapFont.DrawString(sb, $"MAP: {_config.Type}", new Vector2(15, 205), Color.LightGray, 1.5f);
        }

        // Анимированный портал (красные пульсирующие кольца)
        private void DrawPortal(SpriteBatch sb, GameTime gt, Vector2 pos)
        {
            var p = new Texture2D(_gd, 1, 1); p.SetData(new[] { Color.White });
            float pulse = System.MathF.Sin((float)gt.TotalGameTime.TotalMilliseconds / 200f) * 0.2f + 0.8f;
            sb.Draw(p, new Rectangle((int)pos.X - 20, (int)pos.Y - 20, 40, 40), Color.DarkRed * 0.5f * pulse);
            sb.Draw(p, new Rectangle((int)pos.X - 12, (int)pos.Y - 12, 24, 24), Color.Red);
            sb.Draw(p, new Rectangle((int)pos.X - 4, (int)pos.Y - 4, 8, 8), Color.White);
        }

        // Анимированная база (зелёные пульсирующие круги)
        private void DrawBase(SpriteBatch sb, GameTime gt, Vector2 pos)
        {
            var p = new Texture2D(_gd, 1, 1); p.SetData(new[] { Color.White });
            float pulse = System.MathF.Sin((float)gt.TotalGameTime.TotalMilliseconds / 300f) * 0.15f + 0.85f;
            sb.Draw(p, new Rectangle((int)pos.X - 24, (int)pos.Y - 24, 48, 48), Color.DarkGreen * 0.4f * pulse);
            sb.Draw(p, new Rectangle((int)pos.X - 16, (int)pos.Y - 16, 32, 32), Color.Lime * 0.6f);
            sb.Draw(p, new Rectangle((int)pos.X - 8, (int)pos.Y - 8, 16, 16), Color.White);
        }

        public override void Exit() { _eventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled); }
        private void OnEnemyKilled(EnemyKilledEvent e) { }
    }
}