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
        private readonly Texture2D _pixel;

        // Словарь для кулдауна урона от тайлов (кактусы)
        private readonly Dictionary<Enemy, float> _tileEffectCooldowns = new();
        private const float CactusDamageInterval = 1.0f;

        public PlayingState(GraphicsDevice gd, EventBus eventBus, MapType mapType)
        {
            _gd = gd; _eventBus = eventBus;
            _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });
            
            _map = new TileMap(gd); _economy = new Economy(eventBus); _waveManager = new WaveManager();
            _selector = new TowerSelector(gd, _economy, mapType);
            _upgradePanel = new TowerUpgradePanel(gd); _pauseMenu = new PauseMenu(gd);
            _config = GenerateMapConfig(mapType);
            _map.LoadMap(_config);
            _waveManager.InitializePath(_config);
            _eventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
        }

        // Генерация одной из четырёх карт (Лес, Пустыня, Вулкан, Тест)
        private MapConfig GenerateMapConfig(MapType type)
        {
            var cfg = new MapConfig { Type = type };
            if (type == MapType.Test)
            {
                cfg.ThemeColor = new Color(50, 50, 60);
                cfg.Waypoints = new List<Vector2> { new(0,5), new(4,5), new(4,9), new(8,9), new(8,2), new(12,2), new(12,6), new(19,6) };
                for(int y=0; y<11; y++) cfg.TileGrid[new Point(4,y)] = TileType.River;
                for(int y=5; y<=9; y++) cfg.TileGrid[new Point(4,y)] = TileType.Bridge; 
                cfg.TileGrid[new Point(6,9)] = TileType.Quicksand; 
                cfg.TileGrid[new Point(7,9)] = TileType.Cactus;
                for(int x=10; x<19; x++) for(int y=0; y<11; y++) if(!cfg.Waypoints.Any(w=>(int)w.X==x && (int)w.Y==y)) cfg.TileGrid[new Point(x,y)] = TileType.Lava;
                cfg.TileGrid[new Point(10,4)] = TileType.Rock; cfg.TileGrid[new Point(14,4)] = TileType.Rock;
                AddRoadToGrid(cfg);
            }
            else if (type == MapType.Forest)
            {
                cfg.ThemeColor = new Color(42, 157, 122);
                cfg.Waypoints = new List<Vector2> { new(0,2), new(5,2), new(5,8), new(10,8), new(10,2), new(15,2), new(15,8), new(19,8) };
                for (int i = 0; i < 20; i++) { int y = 9 - (i / 3); if (y >= 0 && y < 11) { Point p = new Point(i, y); cfg.TileGrid[p] = IsPointOnRoad(cfg.Waypoints, p) ? TileType.Bridge : TileType.River; } }
                ExpandBridges(cfg); AddRoadToGrid(cfg);
            }
            else if (type == MapType.Desert)
            {
                cfg.ThemeColor = new Color(252, 221, 118);
                cfg.Waypoints = new List<Vector2> { new(10,2), new(10,6), new(4,6), new(4,10), new(14,10), new(14,4), new(8,4), new(8,7) };
                cfg.TileGrid[new Point(10,4)] = TileType.Cactus; cfg.TileGrid[new Point(4,8)] = TileType.Cactus;
                cfg.TileGrid[new Point(10,5)] = TileType.Quicksand; cfg.TileGrid[new Point(4,7)] = TileType.Quicksand; cfg.TileGrid[new Point(14,8)] = TileType.Quicksand;
                AddRoadToGrid(cfg);
            }
            else
            {
                cfg.ThemeColor = new Color(219, 118, 26);
                cfg.TowerDamageBuff = 1.25f; cfg.TowerRangeBuff = 1.20f; cfg.TowerFireRateBuff = 1.10f;
                cfg.Waypoints = new List<Vector2> { new(0,2), new(3,2), new(3,6), new(10,6), new(10,10), new(16,10), new(16,4), new(19,4) };
                for(int x=0; x<20; x++) for(int y=0; y<11; y++) cfg.TileGrid[new Point(x,y)] = TileType.Lava;
                cfg.TileGrid[new Point(1,4)] = TileType.Rock; cfg.TileGrid[new Point(2,8)] = TileType.Rock; cfg.TileGrid[new Point(5,3)] = TileType.Rock; cfg.TileGrid[new Point(7,8)] = TileType.Rock;
                cfg.TileGrid[new Point(12,3)] = TileType.Rock; cfg.TileGrid[new Point(13,8)] = TileType.Rock; cfg.TileGrid[new Point(18,7)] = TileType.Rock; cfg.TileGrid[new Point(8,0)] = TileType.Rock;
                AddRoadToGrid(cfg);
            }
            return cfg;
        }

        private void ExpandBridges(MapConfig cfg)
        {
            var bridges = cfg.TileGrid.Where(kvp => kvp.Value == TileType.Bridge).ToList();
            foreach (var b in bridges) { Point p = b.Key; foreach (var d in new[] { new Point(1,0), new Point(-1,0), new Point(0,1), new Point(0,-1) }) { Point n = new Point(p.X + d.X, p.Y + d.Y); if (cfg.TileGrid.TryGetValue(n, out var t) && t == TileType.Road) cfg.TileGrid[n] = TileType.Bridge; } }
        }
        
        private bool IsPointOnRoad(List<Vector2> wp, Point p) 
        { 
            for(int i=0; i<wp.Count-1; i++) 
            { 
                Point s=new((int)wp[i].X,(int)wp[i].Y), e=new((int)wp[i+1].X,(int)wp[i+1].Y), c=s; 
                while(c!=e){if(c==p)return true; if(c.X<e.X)c.X++;else if(c.X>e.X)c.X--;else if(c.Y<e.Y)c.Y++;else if(c.Y>e.Y)c.Y--;} 
                if(c==p)return true; 
            } 
            return false; 
        }
        
        // Добавляет клетки дороги в TileGrid
        private void AddRoadToGrid(MapConfig cfg) 
        { 
            for(int i=0; i<cfg.Waypoints.Count-1; i++) 
            { 
                Point s=new((int)cfg.Waypoints[i].X,(int)cfg.Waypoints[i].Y), e=new((int)cfg.Waypoints[i+1].X,(int)cfg.Waypoints[i+1].Y); 
                while(s!=e){if(!cfg.TileGrid.ContainsKey(s)||cfg.TileGrid[s]==TileType.Lava)cfg.TileGrid[s]=TileType.Road; if(s.X<e.X)s.X++;else if(s.X>e.X)s.X--;else if(s.Y<e.Y)s.Y++;else if(s.Y>e.Y)s.Y--;} 
                if(!cfg.TileGrid.ContainsKey(e)||cfg.TileGrid[e]==TileType.Lava)cfg.TileGrid[e]=TileType.Road; 
            } 
        }

        public override void Enter() 
        { 
            _enemies.Clear(); _towers.Clear(); _projectiles.Clear(); _upgradePanel.Hide(); _isPaused = false; 
            _tileEffectCooldowns.Clear(); 
            _pixelPath.Clear(); 
            foreach(var p in _waveManager.Waypoints) _pixelPath.Add(_map.GetTileCenter((int)p.X, (int)p.Y)); 
            if(_config.Type==MapType.Test)_economy.AddGold(500); 
            _waveManager.StartNextWave(); 
        }

        public override void Update(GameTime gt)
        {
            var mouse = Mouse.GetState();
            bool isClicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
            if (Keyboard.GetState().IsKeyDown(Keys.Escape) && !_isPaused) { _isPaused = true; _pauseMenu.IsVisible = true; _mouseBeforePause = mouse; }
            if (_isPaused) { int c = _pauseMenu.HandleClick(mouse); if(c==1){_isPaused=false;_pauseMenu.IsVisible=false;_prevMouse=mouse;return;} else if(c==2)OnStateChangeRequested?.Invoke(new MenuState(_gd)); return; }

            // Обработка кликов: прокачка, продажа, постройка башен
            if (isClicked)
            {
                if (_upgradePanel.IsVisible) 
                { 
                    int c=_upgradePanel.HandleClick(mouse,_economy.Gold); 
                    if(c==1){var t=_upgradePanel.GetType().GetField("_selectedTower",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; if(t!=null&&_economy.TrySpend(t.GetDamageUpgradeCost()))t.UpgradeDamage();} 
                    else if(c==2){var t=_upgradePanel.GetType().GetField("_selectedTower",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; if(t!=null&&_economy.TrySpend(t.GetSpeedUpgradeCost()))t.UpgradeSpeed();} 
                    else if(c==4){var t=_upgradePanel.GetType().GetField("_selectedTower",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(_upgradePanel) as Tower; if(t!=null){_economy.AddGold(t.GetSellPrice());_towers.Remove(t);_upgradePanel.Hide();}} 
                    else if(c==3)_upgradePanel.Hide(); 
                    else if(c==0){if(!_upgradePanel.GetPanelBounds().Contains(mouse.X,mouse.Y))_upgradePanel.Hide();else{_prevMouse=mouse;return;}} 
                }
                var sel=_selector.HandleClick(mouse); 
                if(sel.HasValue){_selector.SelectedType=sel.Value;if(_upgradePanel.IsVisible)_upgradePanel.Hide();} 
                else if(_selector.SelectedType.HasValue) 
                { 
                    int tx=mouse.X/TileMap.TileSize,ty=mouse.Y/TileMap.TileSize; 
                    if(ty==0){_prevMouse=mouse;return;} 
                    bool onMap=tx>=0&&tx<TileMap.GridWidth&&ty>=0&&ty<TileMap.GridHeight; 
                    var eff=_map.GetTileEffect(tx,ty); 
                    bool notRoad=onMap&&!_waveManager.RoadCells.Contains(new Point(tx,ty)); 
                    var pos=_map.GetTileCenter(tx,ty); 
                    bool occ=false; 
                    if(onMap)foreach(var t in _towers)if(Vector2.Distance(t.Position,pos)<10f){occ=true;break;} 
                    if(onMap&&notRoad&&!occ&&!eff.BlocksTower&&_economy.TrySpend(Economy.GetTowerCost(_selector.SelectedType.Value)))
                    {
                        _towers.Add(new Tower(_gd,_selector.SelectedType.Value,pos,_config));
                        _eventBus.Publish(new TowerPlacedEvent(_selector.SelectedType.Value,pos));
                        _selector.SelectedType=null;
                    } 
                } 
                else 
                { 
                    var cp=new Vector2(mouse.X,mouse.Y); 
                    foreach(var t in _towers)if(Vector2.Distance(t.Position,cp)<30f){_upgradePanel.Show(t,t.Position);break;} 
                }
            }
            _prevMouse = mouse;

            // Спавн врагов
            if(_config.Type==MapType.Test){if(_waveManager.CurrentWave<=5)_waveManager.Update(gt,(t,s,b)=>_enemies.Add(new Enemy(_gd,t,_pixelPath.First(),_pixelPath,s,b,1.4f)));}
            else _waveManager.Update(gt,(t,s,b)=>_enemies.Add(new Enemy(_gd,t,_pixelPath.First(),_pixelPath,s,b,1.4f)));

            foreach(var e in _enemies)e.Update(gt);
            
            // Применение эффектов местности (замедление мостов/песка, урон кактусов)
            foreach(var e in _enemies)
            {
                int tx=(int)System.Math.Clamp(e.Position.X/TileMap.TileSize,0,TileMap.GridWidth-1),ty=(int)System.Math.Clamp(e.Position.Y/TileMap.TileSize,0,TileMap.GridHeight-1); 
                var eff=_map.GetTileEffect(tx,ty); 
                if(eff.Type=="slow")e.ApplyEffect(new StatusEffect("slow",1.5f,0f,eff.Value)); 
                if(eff.Type=="damage")
                {
                    if(!_tileEffectCooldowns.ContainsKey(e))_tileEffectCooldowns[e]=0f; 
                    float now=(float)gt.TotalGameTime.TotalSeconds; 
                    if(now-_tileEffectCooldowns[e]>=CactusDamageInterval)
                    {
                        int dmg=(int)(e.Health*eff.Value);
                        if(dmg>0)e.TakeDamage(dmg);
                        _tileEffectCooldowns[e]=now;
                    }
                }
            }

            // Логика башен: поиск цели, применение эффектов (огонь, стан, отскок и т.д.)
            foreach(var tower in _towers)
            {
                tower.Update(gt); if(!tower.CanFire)continue; 
                var target=tower.FindTarget(_enemies); if(target==null)continue;
                int fd=tower.Damage; ProjectileType pt=ProjectileType.Normal; float ml=1f; string et=null, et2=null; float ed=0f, edm=0f, ed2=0f;
                
                if(tower.Type==TowerType.Cannon){if(tower.SpeedLevel>=5)et="critical";else if(tower.DamageLevel>=5){pt=ProjectileType.AoeExplosion;ml=0.7f;}else if(tower.SpeedLevel>=4){et="slow";ed=2f;}else if(tower.DamageLevel>=4){pt=ProjectileType.Bounce;ml=0.5f;}}
                else if(tower.Type==TowerType.Mage)
                {
                    fd = 0;
                    if(tower.DamageLevel>=5)
                    {
                        et="burn"; ed=4f; edm=30f; et2=null; ed2=0f;
                    }
                    else if(tower.SpeedLevel>=5)
                    {
                        et="burn"; ed=3f; edm=20f; et2="stun"; ed2=0.25f;
                    }
                    else
                    {
                        et="burn"; ed=3f; edm=20f; et2=null; ed2=0f;
                    }
                }
                else if(tower.Type==TowerType.Sniper){if(tower.DamageLevel>=5){pt=ProjectileType.ShieldBreak;ml=1.2f;}else if(tower.SpeedLevel>=5){et="marked";ed=5f;}else if(tower.DamageLevel>=4){et="slow";ed=1.5f;}}
                
                _projectiles.Add(new Projectile(_gd,tower.Position,target,fd,300f,tower.Color,pt,ml,et,ed,edm,et2,ed2)); 
                tower.Fire();
            }

            for(int i=_projectiles.Count-1;i>=0;i--){_projectiles[i].Update(gt,_enemies);if(_projectiles[i].IsOffScreen())_projectiles.RemoveAt(i);}
            // Удаление мёртвых врагов и начисление наград
            _enemies.RemoveAll(e=>{if(e.IsDead){int r=e.IsBoss&&_waveManager.CurrentWave==20?0:(e.IsBoss?100:(e.Type==EnemyType.Tank?25:(e.Type==EnemyType.Fast?8:15)));_economy.AddGold(r);_tileEffectCooldowns.Remove(e);_eventBus.Publish(new EnemyKilledEvent(r));return true;}return false;});

            // Условия победы/поражения
            if(_config.Type==MapType.Test){if(_waveManager.CurrentWave>5&&_enemies.Count==0){OnStateChangeRequested?.Invoke(new GameOverState(_gd,true));return;}if(!_waveManager.IsWaveActive&&_enemies.Count==0&&_waveManager.CurrentWave<=5)_waveManager.OnWaveCleared();}
            else{if(_waveManager.IsVictory&&_enemies.Count==0){OnStateChangeRequested?.Invoke(new GameOverState(_gd,true));return;}if(!_waveManager.IsWaveActive&&_enemies.Count==0)_waveManager.OnWaveCleared();}
            if(_enemies.Any(e=>e.HasReachedEnd))OnStateChangeRequested?.Invoke(new GameOverState(_gd,false)); 
            _map.Update(gt);
        }

        public override void Draw(GameTime gt, SpriteBatch sb)
        {
            _map.Draw(sb); 
            if(_pixelPath.Count>0){DrawPortal(sb,gt,_pixelPath.First());DrawBase(sb,gt,_pixelPath.Last());}
            var cm=Mouse.GetState(); 
            foreach(var t in _towers)t.Draw(sb,cm); 
            foreach(var p in _projectiles)p.Draw(sb); 
            foreach(var e in _enemies)e.Draw(sb); 
            _selector.Draw(sb);
            _upgradePanel.Draw(sb);
            _pauseMenu.Draw(sb);

            // Отображение статистики уровня
            int uiX = 280, uiY = 15, uiW = 210, uiH = 75;
            sb.Draw(_pixel, new Rectangle(uiX, uiY, uiW, uiH), Color.Black);
            BitmapFont.DrawString(sb, $"GOLD: {_economy.Gold}", new Vector2(uiX + 10, uiY + 8), Color.Gold, 1.8f);
            string wt = _config.Type == MapType.Test ? $"WAVE: {_waveManager.CurrentWave}/5" : $"WAVE: {_waveManager.CurrentWave}/20";
            BitmapFont.DrawString(sb, wt, new Vector2(uiX + 10, uiY + 30), Color.White, 1.8f);
            BitmapFont.DrawString(sb, $"MAP: {_config.Type}", new Vector2(uiX + 10, uiY + 52), Color.LightGray, 1.5f);
        }

        // Анимированный портал (красные пульсирующие кольца)
        private void DrawPortal(SpriteBatch sb, GameTime gt, Vector2 pos)
        {
            var p=new Texture2D(_gd,1,1);
            p.SetData(new[]{Color.White});
            float pl=System.MathF.Sin((float)gt.TotalGameTime.TotalMilliseconds/200f)*0.2f+0.8f;
            sb.Draw(p,new Rectangle((int)pos.X-20,(int)pos.Y-20,40,40),Color.DarkRed*0.5f*pl);
            sb.Draw(p,new Rectangle((int)pos.X-12,(int)pos.Y-12,24,24),Color.Red);
            sb.Draw(p,new Rectangle((int)pos.X-4,(int)pos.Y-4,8,8),Color.White);
        }
        
        // Анимированная база (зелёные пульсирующие круги)
        private void DrawBase(SpriteBatch sb, GameTime gt, Vector2 pos)
        {
            var p=new Texture2D(_gd,1,1);
            p.SetData(new[]{Color.White});
            float pl=System.MathF.Sin((float)gt.TotalGameTime.TotalMilliseconds/300f)*0.15f+0.85f;
            sb.Draw(p,new Rectangle((int)pos.X-24,(int)pos.Y-24,48,48),Color.DarkGreen*0.4f*pl);
            sb.Draw(p,new Rectangle((int)pos.X-16,(int)pos.Y-16,32,32),Color.Lime*0.6f);
            sb.Draw(p,new Rectangle((int)pos.X-8,(int)pos.Y-8,16,16),Color.White);
        }
        
        public override void Exit(){_eventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);} 
        private void OnEnemyKilled(EnemyKilledEvent e){}
    }
}