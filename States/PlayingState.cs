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
    /// Основное игровое состояние. Управляет всеми игровыми объектами,
    /// обработкой ввода, боевой системой и UI.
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
        private readonly List<Enemy> _enemies = new();
        private readonly List<Tower> _towers = new();
        private readonly List<Projectile> _projectiles = new();
        private readonly List<AllyUnit> _allyUnits = new();
        private List<Vector2> _pixelPath = new List<Vector2>();
        private MouseState _prevMouse;

        public PlayingState(GraphicsDevice gd, EventBus eventBus)
        {
            _gd = gd; _eventBus = eventBus;
            _map = new TileMap(gd); _economy = new Economy(eventBus); _waveManager = new WaveManager(eventBus);
            _selector = new TowerSelector(gd, _economy); _upgradePanel = new TowerUpgradePanel(gd);
            _eventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
        }

        public override void Enter()
        {
            _enemies.Clear(); _towers.Clear(); _projectiles.Clear(); _allyUnits.Clear(); _upgradePanel.Hide();
            _waveManager.InitializePath(); _pixelPath.Clear();
            foreach(var point in _waveManager.Waypoints) _pixelPath.Add(_map.GetTileCenter((int)point.X, (int)point.Y));
            _waveManager.StartNextWave();
        }

        public override void Update(GameTime gt)
        {
            var mouse = Mouse.GetState();
            bool isClicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

            // --- ОБРАБОТКА КЛИКОВ МЫШИ ---
            if (isClicked)
            {
                if (_upgradePanel.IsVisible)
                {
                    int choice = _upgradePanel.HandleClick(mouse, _economy.Gold);
                    
                    // 1 = Улучшить урон
                    if (choice == 1) 
                    { 
                        var tower = _upgradePanel.GetType().GetField("_selectedTower", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; 
                        if (tower != null && _economy.TrySpend(tower.GetDamageUpgradeCost())) tower.UpgradeDamage(); 
                    }
                    // 2 = Улучшить скорость
                    else if (choice == 2) 
                    { 
                        var tower = _upgradePanel.GetType().GetField("_selectedTower", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; 
                        if (tower != null && _economy.TrySpend(tower.GetSpeedUpgradeCost())) tower.UpgradeSpeed(); 
                    }
                    // 4 = Продать башню
                    else if (choice == 4)
                    {
                        var tower = _upgradePanel.GetType().GetField("_selectedTower", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower;
                        if (tower != null)
                        {
                            _economy.AddGold(tower.GetSellPrice());
                            _towers.Remove(tower);
                            _upgradePanel.Hide();
                        }
                    }
                    // 3 = Закрыть панель
                    else if (choice == 3) 
                    { 
                        _upgradePanel.Hide(); 
                    }
                    else if (choice == 0)
                    {
                        if (!_upgradePanel.GetPanelBounds().Contains(mouse.X, mouse.Y)) _upgradePanel.Hide();
                        else { _prevMouse = mouse; return; }
                    }
                }
                
                // Выбор башни для постройки
                var selected = _selector.HandleClick(mouse);
                if (selected.HasValue) { _selector.SelectedType = selected.Value; if (_upgradePanel.IsVisible) _upgradePanel.Hide(); }
                else if (_selector.SelectedType.HasValue)
                {
                    // Попытка построить башню
                    int tx = mouse.X / TileMap.TileSize, ty = mouse.Y / TileMap.TileSize;
                    bool onMap = tx >= 0 && tx < TileMap.GridWidth && ty >= 0 && ty < TileMap.GridHeight;
                    bool notOnRoad = onMap && !_waveManager.RoadCells.Contains(new Point(tx, ty));
                    var targetPos = _map.GetTileCenter(tx, ty); bool isOccupied = false;
                    if (onMap) foreach (var t in _towers) if (Vector2.Distance(t.Position, targetPos) < 10f) { isOccupied = true; break; }
                    if (onMap && notOnRoad && !isOccupied && _economy.TrySpend(Economy.GetTowerCost(_selector.SelectedType.Value)))
                    {
                        _towers.Add(new Tower(_gd, _selector.SelectedType.Value, targetPos));
                        _eventBus.Publish(new TowerPlacedEvent(_selector.SelectedType.Value, targetPos));
                        _selector.SelectedType = null;
                    }
                }
                else
                {
                    // Открытие панели улучшений при клике на башню
                    Vector2 clickPos = new Vector2(mouse.X, mouse.Y);
                    foreach (var tower in _towers) if (Vector2.Distance(tower.Position, clickPos) < 30f) { _upgradePanel.Show(tower, tower.Position); break; }
                }
            }
            _prevMouse = mouse;

            // --- ИГРОВАЯ ЛОГИКА ---
            
            // Спавн врагов
            _waveManager.Update(gt, (type, _) => _enemies.Add(new Enemy(_gd, type, _pixelPath.First(), _pixelPath)));
            foreach (var e in _enemies) e.Update(gt);
            foreach (var ally in _allyUnits) ally.Update(gt, _enemies);

            // Логика башен (стрельба и призыв)
            foreach (var tower in _towers)
            {
                tower.Update(gt);
                if (tower.CanFire)
                {
                    // Призыватель создаёт союзников
                    if (tower.Type == TowerType.Summoner)
                    {
                        bool maxDamage = tower.DamageLevel == 5; 
                        bool maxSpeed  = tower.SpeedLevel == 5;  
                        
                        int hp = 150;
                        int dmg = 100;
                        float speed = 65f;
                        bool canShoot = false;

                        if (maxDamage) { dmg = 180; canShoot = false; } 
                        if (maxSpeed)  { dmg = 100; canShoot = true;  } 
                        
                        _allyUnits.Add(new AllyUnit(_gd, _pixelPath.Last(), _pixelPath.AsEnumerable().Reverse().ToList(), hp, dmg, speed, canShoot));
                        tower.Fire(); continue;
                    }

                    // Поиск цели с учётом бонусов от снайпера
                    float bonusRange = 0; int bonusDamage = 0;
                    foreach (var neighbor in _towers)
                    {
                        if (neighbor != tower && neighbor.Type == TowerType.Sniper)
                        {
                            float dist = Vector2.Distance(tower.Position, neighbor.Position);
                            if (dist < neighbor.Range) { if (neighbor.DamageLevel >= 5) bonusRange += 50f; if (neighbor.SpeedLevel >= 5) bonusDamage += 10; }
                        }
                    }

                    var target = tower.FindTarget(_enemies, bonusRange);
                    if (target != null)
                    {
                        int finalDamage = tower.Damage + bonusDamage;
                        ProjectileType pType = ProjectileType.Normal; float mult = 1f; string effect = null; float effectDur = 0f, effectDmg = 0f;
                        
                        // Уникальные эффекты башен
                        if (tower.Type == TowerType.Cannon) { if (tower.SpeedLevel >= 5) { effect = "slow"; effectDur = 2.0f; } else if (tower.DamageLevel >= 5) { pType = ProjectileType.Bounce; mult = 0.5f; } }
                        else if (tower.Type == TowerType.Mage) { if (tower.DamageLevel >= 5) { pType = ProjectileType.Poison; effect = "poison"; effectDur = 5.0f; effectDmg = 5.0f; finalDamage = 0; } else if (tower.SpeedLevel >= 5) { pType = ProjectileType.ChainLightning; mult = 0.75f; } else { effect = "burn"; effectDur = 3.0f; effectDmg = 3.0f; } }
                        
                        _projectiles.Add(new Projectile(_gd, tower.Position, target, finalDamage, 300f, tower.Color, pType, mult, effect, effectDur, effectDmg));
                        tower.Fire();
                    }
                }
            }

            // Обновление снарядов
            for (int i = _projectiles.Count - 1; i >= 0; i--) { _projectiles[i].Update(gt, _enemies); if (_projectiles[i].IsOffScreen()) _projectiles.RemoveAt(i); }
            
            // Удаление мёртвых юнитов и врагов
            _allyUnits.RemoveAll(u => u.IsDead);
            _enemies.RemoveAll(e => { if (e.IsDead) { _economy.AddGold(15); _eventBus.Publish(new EnemyKilledEvent(15)); return true; } return false; });

            // Проверка конца волны и поражения
            if (!_waveManager.IsWaveActive && _enemies.Count == 0) _waveManager.OnWaveCleared();
            if (_enemies.Any(e => e.HasReachedEnd)) OnStateChangeRequested?.Invoke(new GameOverState(_gd, false));
        }

        public override void Draw(GameTime gt, SpriteBatch sb)
        {
            _map.Draw(sb);
            var pixelField = typeof(TowerSelector).GetField("_pixel", BindingFlags.NonPublic | BindingFlags.Instance);
            var pixel = pixelField?.GetValue(_selector) as Texture2D;
            if (pixel != null)
            {
                // Отрисовка дороги
                foreach (var cell in _waveManager.RoadCells) sb.Draw(pixel, new Rectangle(cell.X * 64, cell.Y * 64, 64, 64), Color.DarkGray * 0.6f);
                
                // Портал врагов (начало пути)
                if (_pixelPath.Count > 0)
                {
                    var portalPos = _pixelPath.First();
                    sb.Draw(pixel, new Rectangle((int)portalPos.X - 24, (int)portalPos.Y - 24, 48, 48), Color.DarkRed * 0.7f);
                    sb.Draw(pixel, new Rectangle((int)portalPos.X - 16, (int)portalPos.Y - 16, 32, 32), Color.Red * 0.5f);
                    sb.Draw(pixel, new Rectangle((int)portalPos.X - 8, (int)portalPos.Y - 8, 16, 16), Color.DarkRed * 0.9f);
                    
                    // Лагерь союзников (конец пути)
                    var campPos = _pixelPath.Last();
                    sb.Draw(pixel, new Rectangle((int)campPos.X - 28, (int)campPos.Y - 28, 56, 56), Color.DarkGreen * 0.7f);
                    sb.Draw(pixel, new Rectangle((int)campPos.X - 20, (int)campPos.Y - 20, 40, 40), Color.Lime * 0.5f);
                    sb.Draw(pixel, new Rectangle((int)campPos.X - 10, (int)campPos.Y - 10, 20, 20), Color.DarkGreen * 0.9f);
                }
            }

            // Отрисовка всех объектов
            var currentMouse = Mouse.GetState();
            foreach (var t in _towers) t.Draw(sb, currentMouse);
            foreach (var ally in _allyUnits) ally.Draw(sb);
            foreach (var p in _projectiles) p.Draw(sb);
            foreach (var e in _enemies) e.Draw(sb);
            _selector.Draw(sb); 
            _upgradePanel.Draw(sb);

            // Интерфейс
            BitmapFont.DrawString(sb, $"GOLD: {_economy.Gold}", new Vector2(15, 225), Color.Gold, 1.5f);
            BitmapFont.DrawString(sb, $"WAVE: {_waveManager.CurrentWave}", new Vector2(15, 250), Color.White, 1.5f);
            BitmapFont.DrawString(sb, $"ALLIES: {_allyUnits.Count}", new Vector2(15, 275), Color.Cyan, 1.5f);
        }

        public override void Exit() { _eventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled); _enemies.Clear(); _towers.Clear(); _projectiles.Clear(); _allyUnits.Clear(); }
        private void OnEnemyKilled(EnemyKilledEvent e) { }
    }
}