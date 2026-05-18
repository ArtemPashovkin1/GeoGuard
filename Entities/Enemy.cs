using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GeoGuard.Entities
{
    // Обычный, быстрый (хрупкий), танк (медленный, живучий)
    public enum EnemyType { Normal, Fast, Tank }

    // Дебаффы: замедление, горение, яд
    public class StatusEffect
    {
        public string Type { get; set; }
        public float Duration { get; set; }
        public float DamagePerSecond { get; set; }
        public float SlowFactor { get; set; }
        public float TimeRemaining { get; set; }
        public StatusEffect(string type, float duration, float dps = 0f, float slow = 1f)
        {
            Type = type; Duration = duration; TimeRemaining = duration;
            DamagePerSecond = dps; SlowFactor = slow;
        }
    }

    // Враг с поддержкой щитов и механикой босса
    public class Enemy
    {
        public EnemyType Type { get; private set; }
        public Vector2 Position { get; private set; }
        public float Speed { get; private set; }
        public float BaseSpeed { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        
        // Щит поглощает урон первым, рисуется голубой полоской
        public int ShieldHP { get; private set; }
        public int MaxShieldHP { get; private set; }
        
        // Босс ускоряется, когда теряет здоровье
        public bool IsBoss { get; private set; }
        public float BossSpeedMultiplier { get; private set; } = 1.0f;

        private List<StatusEffect> _effects = new List<StatusEffect>();
        private readonly Texture2D _shapeTexture;
        private readonly Texture2D _pixel;
        private readonly Color _color;
        private readonly List<Vector2> _path;
        private int _currentWaypointIndex = 0;

        public Enemy(GraphicsDevice gd, EnemyType type, Vector2 startPos, List<Vector2> path, 
                     bool hasShield = false, bool isBoss = false, float bossSpeedScale = 0f)
        {
            Type = type; Position = startPos; _path = path; _currentWaypointIndex = 0;
            IsBoss = isBoss;

            // Базовые статы врагов
            switch (type)
            {
                case EnemyType.Normal: MaxHealth = 100; BaseSpeed = 60f; _color = Color.LimeGreen; break;
                case EnemyType.Fast: MaxHealth = 60; BaseSpeed = 100f; _color = Color.Yellow; break;
                case EnemyType.Tank: MaxHealth = 180; BaseSpeed = 35f; _color = Color.Red; break;
                default: MaxHealth = 100; BaseSpeed = 60f; _color = Color.White; break;
            }

            // Босс: фиолетовый, много здоровья, ускоряется к концу
            if (isBoss) { MaxHealth = 800; BaseSpeed = 55f; _color = Color.Magenta; BossSpeedMultiplier = 1.0f + bossSpeedScale; }
            
            // Щит 75% от HP
            if (hasShield) { int shieldAmount = isBoss ? (int)(MaxHealth * 0.75f) : (int)(MaxHealth * 0.75f); MaxShieldHP = ShieldHP = shieldAmount; }

            Health = MaxHealth; Speed = BaseSpeed;
            _shapeTexture = CreateShapeTexture(gd, type, _color, isBoss);
            _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });
        }

        // Генерируем форму врага
        private Texture2D CreateShapeTexture(GraphicsDevice gd, EnemyType type, Color color, bool isBoss)
        {
            int size = isBoss ? 32 : 24; 
            Texture2D tex = new Texture2D(gd, size, size); 
            Color[] data = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - size / 2f, dy = y - size / 2f;
                    bool inside = type switch { EnemyType.Normal => dx * dx + dy * dy < (size / 2f) * (size / 2f), EnemyType.Fast => System.Math.Abs(dx) + System.Math.Abs(dy) < size / 2f, EnemyType.Tank => true, _ => false };
                    float dist = (float)System.Math.Sqrt(dx * dx + dy * dy);
                    bool border = isBoss && dist > size / 2f - 3 && dist < size / 2f;
                    data[y * size + x] = inside ? color : (border ? Color.Gold : Color.Transparent);
                }
            tex.SetData(data); return tex;
        }

        public void ApplyEffect(StatusEffect effect)
        {
            var existing = _effects.Find(e => e.Type == effect.Type);
            if (existing != null) { existing.TimeRemaining = effect.Duration; existing.DamagePerSecond = effect.DamagePerSecond; existing.SlowFactor = effect.SlowFactor; }
            else _effects.Add(effect);
            _RecalculateSpeed();
        }

        // Тикаем эффекты: отнимаем время и урон
        public void UpdateEffects(GameTime gameTime)
        {
            float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i]; effect.TimeRemaining -= delta;
                if (effect.DamagePerSecond > 0) TakeDamage((int)(effect.DamagePerSecond * delta));
                if (effect.TimeRemaining <= 0) _effects.RemoveAt(i);
            }
            _RecalculateSpeed();
        }

        // Босс разгоняется по мере потери HP
        private void _UpdateBossSpeed()
        {
            if (!IsBoss) return;
            float hpRatio = (float)Health / MaxHealth;
            Speed = BaseSpeed * (1f + (1f - hpRatio) * (BossSpeedMultiplier - 1f));
        }

        private void _RecalculateSpeed() { _UpdateBossSpeed(); foreach (var effect in _effects) if (effect.Type == "slow") Speed *= effect.SlowFactor; }

        // Движение к следующей точке
        public void Update(GameTime gameTime)
        {
            UpdateEffects(gameTime);
            if (_currentWaypointIndex >= _path.Count) return;
            Vector2 target = _path[_currentWaypointIndex];
            Vector2 direction = target - Position;
            if (direction.Length() < 4f) _currentWaypointIndex++;
            else { direction.Normalize(); Position += direction * Speed * (float)gameTime.ElapsedGameTime.TotalSeconds; }
        }

        // Урон сначала сносит щит, потом здоровье
        public void TakeDamage(int dmg)
        {
            if (ShieldHP > 0) { int shieldDmg = System.Math.Min(ShieldHP, dmg); ShieldHP -= shieldDmg; dmg -= shieldDmg; if (dmg <= 0) return; }
            Health -= dmg;
        }

        // Отрисовка: тело, HP, щит, иконки эффектов
        public void Draw(SpriteBatch sb)
        {
            int size = IsBoss ? 32 : 24;
            sb.Draw(_shapeTexture, new Rectangle((int)(Position.X - size / 2), (int)(Position.Y - size / 2), size, size), _color);
            int hpW = (int)(size * (Health / (float)MaxHealth));
            sb.Draw(_pixel, new Rectangle((int)Position.X - size / 2, (int)Position.Y - size / 2 - 8, hpW, 4), Color.Lime);
            if (ShieldHP > 0) { int shW = (int)(size * (ShieldHP / (float)MaxShieldHP)); sb.Draw(_pixel, new Rectangle((int)Position.X - size / 2, (int)Position.Y - size / 2 - 12, shW, 3), Color.Cyan); }
            int effectX = (int)Position.X - size / 2;
            foreach (var effect in _effects) { Color effectColor = effect.Type switch { "slow" => Color.Cyan, "burn" => Color.Orange, "poison" => Color.Purple, _ => Color.Gray }; sb.Draw(_pixel, new Rectangle(effectX, (int)Position.Y + size / 2 - 4, 6, 6), effectColor); effectX += 8; }
        }

        public bool IsDead => Health <= 0;
        public bool HasReachedEnd => _currentWaypointIndex >= _path.Count;
    }
}