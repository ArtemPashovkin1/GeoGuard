using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GeoGuard.Entities
{
    // Типы врагов: обычный, быстрый (мало HP), танк (медленный, много HP)
    public enum EnemyType { Normal, Fast, Tank }

    // Класс эффекта, который можно наложить на врага (огонь, стан, замедление)
    public class StatusEffect
    {
        public string Type { get; set; }          // Тип: "burn", "stun", "slow"
        public float Duration { get; set; }       // Длительность эффекта в секундах
        public float DamagePerSecond { get; set; } // Урон в секунду (для огня)
        public float SlowFactor { get; set; }     // Множитель скорости (для замедления)
        public float TimeRemaining { get; set; }  // Оставшееся время действия
        public bool Marked { get; set; } = false; // Флаг маркировки (для снайпера)
        public bool ShieldBreaker { get; set; } = false; // Игнорирует ли эффект щит
        
        public StatusEffect(string type, float duration, float dps = 0f, float slow = 1f, bool marked = false, bool shieldBreaker = false)
        {
            Type = type; Duration = duration; TimeRemaining = duration;
            DamagePerSecond = dps; SlowFactor = slow;
            Marked = marked; ShieldBreaker = shieldBreaker;
        }
    }

    // Класс врага с поддержкой щитов, босс-механики и системы эффектов
    public class Enemy
    {
        public EnemyType Type { get; private set; }
        public Vector2 Position { get; private set; }
        public float Speed { get; private set; }
        public float BaseSpeed { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public int ShieldHP { get; private set; }    // Щит поглощает урон первым
        public int MaxShieldHP { get; private set; }
        public bool IsBoss { get; private set; }
        public float BossSpeedMultiplier { get; private set; } = 1.0f;

        private List<StatusEffect> _effects = new List<StatusEffect>();
        private readonly Texture2D _shapeTexture;
        private readonly Texture2D _pixel;
        private readonly Color _color;
        private readonly List<Vector2> _path;
        private int _currentWaypointIndex = 0;
        private float _accumulatedDotDamage = 0f;

        public Enemy(GraphicsDevice gd, EnemyType type, Vector2 startPos, List<Vector2> path, 
                     bool hasShield = false, bool isBoss = false, float bossSpeedScale = 0f)
        {
            Type = type; Position = startPos; _path = path; _currentWaypointIndex = 0;
            IsBoss = isBoss;

            // Базовые характеристики врагов
            switch (type)
            {
                case EnemyType.Normal: MaxHealth = 100; BaseSpeed = 60f; _color = Color.LimeGreen; break;
                case EnemyType.Fast: MaxHealth = 60; BaseSpeed = 100f; _color = Color.Yellow; break;
                case EnemyType.Tank: MaxHealth = 180; BaseSpeed = 35f; _color = Color.Red; break;
                default: MaxHealth = 100; BaseSpeed = 60f; _color = Color.White; break;
            }

            // Босс: фиолетовый, 800 HP, ускоряется к концу боя
            if (isBoss) { MaxHealth = 800; BaseSpeed = 55f; _color = Color.Magenta; BossSpeedMultiplier = 1.0f + bossSpeedScale; }
            if (hasShield) { int s = isBoss ? (int)(MaxHealth * 0.5f) : (int)(MaxHealth * 0.75f); MaxShieldHP = ShieldHP = s; }

            Health = MaxHealth; Speed = BaseSpeed;
            _shapeTexture = CreateShapeTexture(gd, type, _color, isBoss);
            _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });
        }

        // Генерация формы врага: круг (обычный), ромб (быстрый), квадрат (танк) + золотая обводка для босса
        private Texture2D CreateShapeTexture(GraphicsDevice gd, EnemyType type, Color color, bool isBoss)
        {
            int size = isBoss ? 32 : 24; 
            Texture2D tex = new Texture2D(gd, size, size); 
            Color[] data = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - size / 2f, dy = y - size / 2f;
                    bool inside = type switch { 
                        EnemyType.Normal => dx * dx + dy * dy < (size / 2f) * (size / 2f), 
                        EnemyType.Fast => System.Math.Abs(dx) + System.Math.Abs(dy) < size / 2f, 
                        EnemyType.Tank => true, 
                        _ => false 
                    };
                    float dist = (float)System.Math.Sqrt(dx * dx + dy * dy);
                    bool border = isBoss && dist > size / 2f - 3 && dist < size / 2f;
                    data[y * size + x] = inside ? color : (border ? Color.Gold : Color.Transparent);
                }
            tex.SetData(data); return tex;
        }

        // Применение эффекта: если такой уже есть — обновляем, иначе добавляем новый
        public void ApplyEffect(StatusEffect effect)
        {
            var ex = _effects.Find(e => e.Type == effect.Type);
            if (ex != null) 
            { 
                ex.TimeRemaining = effect.Duration; 
                ex.DamagePerSecond = effect.DamagePerSecond; 
                ex.SlowFactor = effect.SlowFactor; 
                ex.Marked = effect.Marked; 
                ex.ShieldBreaker = effect.ShieldBreaker; 
            }
            else _effects.Add(effect);
            _RecalculateSpeed();
        }

        // Обновление эффектов: время идет, наносится урон от горения, удаляются истёкшие
        public void UpdateEffects(GameTime gameTime)
        {
            float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            foreach (var e in _effects) 
            { 
                e.TimeRemaining -= delta; 
                if (e.DamagePerSecond > 0 && e.TimeRemaining > 0) 
                    _accumulatedDotDamage += e.DamagePerSecond * delta; 
            }
            // Накопительный урон: наносим, когда набралось >= 1 целого урона
            if (_accumulatedDotDamage >= 1f) 
            { 
                int d = (int)_accumulatedDotDamage; 
                TakeDamage(d); 
                _accumulatedDotDamage -= d; 
            }
            _effects.RemoveAll(e => e.TimeRemaining <= 0);
            _RecalculateSpeed();
        }

        // Босс ускоряется по мере потери здоровья
        private void _UpdateBossSpeed() 
        { 
            if (!IsBoss) return; 
            Speed = BaseSpeed * (1f + (1f - (float)Health / MaxHealth) * (BossSpeedMultiplier - 1f)); 
        }

        // Пересчёт скорости: стан обнуляет, замедление применяет множитель
        private void _RecalculateSpeed() 
        { 
            _UpdateBossSpeed(); 
            foreach (var e in _effects) 
            { 
                if (e.Type == "stun" && e.TimeRemaining > 0) { Speed = 0; return; } 
            }
            float s = 1f; 
            foreach (var e in _effects) 
                if ((e.Type == "slow" || e.Type == "tile_slow") && e.TimeRemaining > 0) 
                    s = System.Math.Min(s, e.SlowFactor);
            Speed = BaseSpeed * s; 
        }

        // Движение врага по пути
        public void Update(GameTime gameTime)
        {
            UpdateEffects(gameTime);
            if (_currentWaypointIndex >= _path.Count) return;
            Vector2 target = _path[_currentWaypointIndex]; 
            Vector2 dir = target - Position;
            if (dir.Length() < 4f) _currentWaypointIndex++;
            else { dir.Normalize(); Position += dir * Speed * (float)gameTime.ElapsedGameTime.TotalSeconds; }
        }

        // Урон: сначала снимается щит, потом здоровье
        public void TakeDamage(int dmg, bool shieldBreaker = false)
        {
            if (ShieldHP > 0 && !shieldBreaker) 
            { 
                int sd = System.Math.Min(ShieldHP, dmg); 
                ShieldHP -= sd; 
                dmg -= sd; 
                if (dmg <= 0) return; 
            }
            Health -= dmg;
        }

        // Отрисовка: тело врага, полоски HP и щита, иконки активных эффектов
        public void Draw(SpriteBatch sb)
        {
            int size = IsBoss ? 32 : 24;
            sb.Draw(_shapeTexture, new Rectangle((int)(Position.X - size / 2), (int)(Position.Y - size / 2), size, size), _color);
            int hpW = (int)(size * (Health / (float)MaxHealth));
            sb.Draw(_pixel, new Rectangle((int)Position.X - size / 2, (int)Position.Y - size / 2 - 8, hpW, 4), Color.Lime);
            if (ShieldHP > 0) { int shW = (int)(size * (ShieldHP / (float)MaxShieldHP)); sb.Draw(_pixel, new Rectangle((int)Position.X - size / 2, (int)Position.Y - size / 2 - 12, shW, 3), Color.Cyan); }
            int ex = (int)Position.X - size / 2;
            foreach (var e in _effects) 
            { 
                Color c = e.Type switch { "slow" => Color.Cyan, "burn" => Color.Orange, "stun" => Color.White, "marked" => Color.Yellow, _ => Color.Gray };
                sb.Draw(_pixel, new Rectangle(ex, (int)Position.Y + size / 2 - 4, 6, 6), c); ex += 8; 
            }
        }

        public bool IsDead => Health <= 0;
        public bool HasReachedEnd => _currentWaypointIndex >= _path.Count;
    }
}