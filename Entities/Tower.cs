using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using GeoGuard.Core;
using GeoGuard.Systems;

namespace GeoGuard.Entities
{
    /// <summary>
    /// Башня игрока. Имеет 4 типа, систему прокачки 5-2/2-5 и продажу.
    /// </summary>
    public class Tower
    {
        public TowerType Type { get; private set; }
        public Vector2 Position { get; private set; }
        public int Damage { get; private set; }
        public float Range { get; private set; }
        public float FireRate { get; private set; }
        public Color Color => _color;
        
        public int DamageLevel { get; private set; } = 0; // Уровень верхней ветки
        public int SpeedLevel { get; private set; } = 0;  // Уровень нижней ветки
        
        private float _cooldown;
        private readonly Texture2D _pixel;
        private readonly Texture2D _rangeCircle;
        private readonly Color _color;
        
        private readonly int _baseDamage;
        private readonly float _baseFireRate;
        private readonly float _baseRange;

        public Tower(GraphicsDevice gd, TowerType type, Vector2 pos)
        {
            Type = type; 
            Position = pos;
            
            // Инициализация характеристик для каждого типа башни
            switch (type)
            {
                case TowerType.Cannon: 
                    _baseDamage = 20; _baseRange = 150f; _baseFireRate = 1.0f; _color = Color.Red; 
                    break;
                case TowerType.Sniper: 
                    _baseDamage = 50; _baseRange = 300f; _baseFireRate = 2.0f; _color = Color.DarkBlue; 
                    break;
                case TowerType.Summoner: 
                    _baseDamage = 0; _baseRange = 120f; _baseFireRate = 4.0f; _color = Color.Cyan; 
                    break;
                case TowerType.Mage: 
                    _baseDamage = 15; _baseRange = 180f; _baseFireRate = 0.8f; _color = Color.Purple; 
                    break;
                default: 
                    _baseDamage = 15; _baseRange = 150f; _baseFireRate = 1.0f; _color = Color.Gray; 
                    break;
            }
            
            Damage = _baseDamage;
            Range = _baseRange;
            FireRate = _baseFireRate;
            
            _pixel = new Texture2D(gd, 1, 1);
            _pixel.SetData(new[] { Color.White });
            _rangeCircle = CreateCircleTexture(gd, (int)Range * 2, _color);
        }

        // Создание текстуры круга (радиус башни)
        private Texture2D CreateCircleTexture(GraphicsDevice gd, int diameter, Color color)
        {
            Texture2D tex = new Texture2D(gd, diameter, diameter);
            Color[] data = new Color[diameter * diameter];
            float radius = diameter / 2f, center = radius;

            for (int y = 0; y < diameter; y++)
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - center, dy = y - center, dist = (float)System.Math.Sqrt(dx * dx + dy * dy);
                    if (dist < radius)
                        data[y * diameter + x] = dist > radius - 2.5f ? color * 0.8f : color * 0.15f;
                    else 
                        data[y * diameter + x] = Color.Transparent;
                }
            tex.SetData(data);
            return tex;
        }

        public void Update(GameTime gt) => _cooldown += (float)gt.ElapsedGameTime.TotalSeconds;
        public bool CanFire => _cooldown >= FireRate;
        public void Fire() => _cooldown = 0;

        // Проверка возможности прокачки урона (ограничение 5-2)
        public bool CanUpgradeDamage => DamageLevel < 5 && (SpeedLevel < 3 || DamageLevel < 2);
        public int GetDamageUpgradeCost() => 30 * (DamageLevel + 1);
        
        // Прокачка урона
        public void UpgradeDamage()
        {
            if (CanUpgradeDamage)
            {
                DamageLevel++;
                Damage = Type switch 
                { 
                    TowerType.Cannon => (int)(_baseDamage * (1 + DamageLevel * 0.3f)), 
                    TowerType.Sniper => (int)(_baseDamage * (1 + DamageLevel * 0.4f)), 
                    _ => Damage 
                };
            }
        }

        // Проверка возможности прокачки скорости (ограничение 5-2)
        public bool CanUpgradeSpeed => SpeedLevel < 5 && (DamageLevel < 3 || SpeedLevel < 2);
        public int GetSpeedUpgradeCost() => 40 * (SpeedLevel + 1);
        
        // Прокачка скорости атаки
        public void UpgradeSpeed()
        {
            if (CanUpgradeSpeed)
            {
                SpeedLevel++;
                FireRate = Type switch 
                { 
                    TowerType.Cannon => _baseFireRate / (1 + SpeedLevel * 0.2f), 
                    TowerType.Sniper => _baseFireRate / (1 + SpeedLevel * 0.15f), 
                    TowerType.Mage => _baseFireRate / (1 + SpeedLevel * 0.2f), 
                    TowerType.Summoner => _baseFireRate / (1 + SpeedLevel * 0.25f), 
                    _ => FireRate 
                };
            }
        }

        // Вычисление общей суммы, потраченной на башню
        public int GetTotalSpent()
        {
            int baseCost = Economy.GetTowerCost(Type);
            int damageSpent = 0;
            for (int i = 0; i < DamageLevel; i++) damageSpent += 30 * (i + 1);
            
            int speedSpent = 0;
            for (int i = 0; i < SpeedLevel; i++) speedSpent += 40 * (i + 1);
            
            return baseCost + damageSpent + speedSpent;
        }

        // Цена продажи (70% от потраченного)
        public int GetSellPrice() => (int)(GetTotalSpent() * 0.7f);

        // Поиск ближайшей цели в радиусе
        public Enemy? FindTarget(List<Enemy> enemies, float bonusRange = 0)
        {
            if (Type == TowerType.Summoner) return null;
            Enemy? closest = null; float minDist = float.MaxValue; float effectiveRange = Range + bonusRange;
            foreach (var e in enemies)
            {
                float dist = Vector2.Distance(Position, e.Position);
                if (dist <= effectiveRange && dist < minDist) { minDist = dist; closest = e; }
            }
            return closest;
        }

        // Отрисовка башни и уровня "x-y"
        public void Draw(SpriteBatch sb, MouseState mouse)
        {
            Vector2 mousePos = new Vector2(mouse.X, mouse.Y);
            bool isHovered = Vector2.Distance(Position, mousePos) < 30f;
            if (isHovered) sb.Draw(_rangeCircle, Position, null, Color.White, 0f, new Vector2(_rangeCircle.Width / 2f), 1f, SpriteEffects.None, 0f);
            
            int size = Type == TowerType.Sniper ? 36 : 32;
            sb.Draw(_pixel, new Rectangle((int)(Position.X - size/2), (int)(Position.Y - size/2), size, size), _color);

            string levelText = $"{DamageLevel}-{SpeedLevel}";
            BitmapFont.DrawString(sb, levelText, new Vector2(Position.X - 15, Position.Y - size / 2 - 10), Color.White, 1.2f);
        }
    }
}