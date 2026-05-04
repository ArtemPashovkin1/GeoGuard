using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GeoGuard.Entities
{
    // Три типа врагов: Обычный, Быстрый (слабый), Танк (медленный, живучий)
    public enum EnemyType { Normal, Fast, Tank }

    // Класс для эффектов (замедление, горение, яд)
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

    /// <summary>
    /// Класс Врага.
    /// Управляет движением по пути, здоровьем и получением урона/эффектов.
    /// </summary>
    public class Enemy
    {
        public EnemyType Type { get; private set; }
        public Vector2 Position { get; private set; }
        public float Speed { get; private set; }
        public float BaseSpeed { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        
        private List<StatusEffect> _effects = new List<StatusEffect>();
        private readonly Texture2D _shapeTexture;
        private readonly Texture2D _pixel;
        private readonly Color _color;
        private readonly List<Vector2> _path;
        private int _currentWaypointIndex = 0;

        public Enemy(GraphicsDevice gd, EnemyType type, Vector2 startPos, List<Vector2> path)
        {
            Type = type; 
            Position = startPos;
            _path = path; 
            _currentWaypointIndex = 0;

            // Настройка характеристик в зависимости от типа врага
            switch (type)
            {
                case EnemyType.Normal:
                    MaxHealth = Health = 100; BaseSpeed = Speed = 60f; _color = Color.LimeGreen; break;
                case EnemyType.Fast:
                    MaxHealth = Health = 60; BaseSpeed = Speed = 100f; _color = Color.Yellow; break;
                case EnemyType.Tank:
                    MaxHealth = Health = 180; BaseSpeed = Speed = 35f; _color = Color.Red; break;
                default:
                    MaxHealth = Health = 100; BaseSpeed = Speed = 60f; _color = Color.White; break;
            }

            _shapeTexture = CreateShapeTexture(gd, type, _color);
            _pixel = new Texture2D(gd, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }

        // Генерация текстуры формы врага (круг, квадрат, треугольник)
        private Texture2D CreateShapeTexture(GraphicsDevice gd, EnemyType type, Color color)
        {
            int size = 24; 
            Texture2D tex = new Texture2D(gd, size, size); 
            Color[] data = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - size / 2f, dy = y - size / 2f;
                    bool inside = type switch 
                    { 
                        EnemyType.Normal => dx * dx + dy * dy < (size / 2f) * (size / 2f),
                        EnemyType.Fast => System.Math.Abs(dx) + System.Math.Abs(dy) < size / 2f,
                        EnemyType.Tank => true, 
                        _ => false 
                    };
                    data[y * size + x] = inside ? color : Color.Transparent;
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

        // Обновление эффектов (время жизни и урон)
        public void UpdateEffects(GameTime gameTime)
        {
            float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i]; effect.TimeRemaining -= delta;
                if (effect.DamagePerSecond > 0) Health -= (int)(effect.DamagePerSecond * delta);
                if (effect.TimeRemaining <= 0) _effects.RemoveAt(i);
            }
            _RecalculateSpeed();
        }

        private void _RecalculateSpeed()
        {
            Speed = BaseSpeed;
            foreach (var effect in _effects) if (effect.Type == "slow") Speed *= effect.SlowFactor;
        }

        // Движение к следующей точке пути
        public void Update(GameTime gameTime)
        {
            UpdateEffects(gameTime);
            if (_currentWaypointIndex >= _path.Count) return;
            Vector2 target = _path[_currentWaypointIndex];
            Vector2 direction = target - Position;
            if (direction.Length() < 4f) _currentWaypointIndex++;
            else { direction.Normalize(); Position += direction * Speed * (float)gameTime.ElapsedGameTime.TotalSeconds; }
        }

        public void TakeDamage(int dmg) => Health -= dmg;

        // Отрисовка врага и его статуса
        public void Draw(SpriteBatch sb)
        {
            int size = 24;
            sb.Draw(_shapeTexture, new Rectangle((int)(Position.X - size / 2), (int)(Position.Y - size / 2), size, size), _color);
            int hpW = (int)(size * (Health / (float)MaxHealth));
            sb.Draw(_pixel, new Rectangle((int)Position.X - size / 2, (int)Position.Y - size / 2 - 8, hpW, 4), Color.Lime);
        }

        public bool IsDead => Health <= 0;
        public bool HasReachedEnd => _currentWaypointIndex >= _path.Count;
    }
}