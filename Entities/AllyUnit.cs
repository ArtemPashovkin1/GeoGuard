using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GeoGuard.Entities
{
    /// <summary>
    /// Союзный юнит, которого создаёт башня-призыватель.
    /// Движется от лагеря к порталу врагов. Умирает при контакте.
    /// При макс. прокачке скорости может стрелять перед смертью.
    /// </summary>
    public class AllyUnit
    {
        public Vector2 Position { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public int Damage { get; private set; }
        public float Speed { get; private set; }
        public bool CanShoot { get; private set; } // Может ли стрелять
        
        private readonly Texture2D _pixel;
        private readonly List<Vector2> _path;
        private int _currentWaypointIndex = 0;
        private float _shootCooldown;
        private const float ShootInterval = 1.5f;

        public AllyUnit(GraphicsDevice gd, Vector2 startPos, List<Vector2> path, int hp, int dmg, float speed, bool canShoot)
        {
            Position = startPos; 
            MaxHealth = Health = hp; 
            Damage = dmg; 
            Speed = speed;
            CanShoot = canShoot;
            _path = path; 
            _currentWaypointIndex = 0;
            _shootCooldown = 0f;
            
            _pixel = new Texture2D(gd, 1, 1); 
            _pixel.SetData(new[] { Color.White });
        }

        public void Update(GameTime gameTime, List<Enemy> enemies)
        {
            // Движение по пути (от лагеря к порталу)
            if (_currentWaypointIndex < _path.Count)
            {
                Vector2 target = _path[_currentWaypointIndex];
                Vector2 direction = target - Position;
                if (direction.Length() < 10f) _currentWaypointIndex++;
                else { direction.Normalize(); Position += direction * Speed * (float)gameTime.ElapsedGameTime.TotalSeconds; }
            }

            // Стрельба по ближайшему врагу (если прокачана скорость)
            if (CanShoot && Health > 0)
            {
                _shootCooldown += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (_shootCooldown >= ShootInterval)
                {
                    _shootCooldown = 0f;
                    Enemy nearest = null;
                    float minDist = 200f;
                    
                    foreach (var e in enemies)
                    {
                        if (!e.IsDead)
                        {
                            float dist = Vector2.Distance(Position, e.Position);
                            if (dist < minDist) { minDist = dist; nearest = e; }
                        }
                    }

                    if (nearest != null)
                    {
                        nearest.TakeDamage(Damage / 2); // Выстрел наносит 50% урона
                    }
                }
            }

            // Контакт с врагом: наносим полный урон и умираем
            foreach (var enemy in enemies)
            {
                if (Vector2.Distance(Position, enemy.Position) < 25f)
                {
                    enemy.TakeDamage(Damage);
                    Health = 0; // Мгновенная смерть
                    break;
                }
            }
        }

        public void Draw(SpriteBatch sb)
        {
            // Голубые = стрелки, оранжевые = камикадзе
            Color unitColor = CanShoot ? Color.Cyan : Color.OrangeRed;
            sb.Draw(_pixel, new Rectangle((int)Position.X - 10, (int)Position.Y - 10, 20, 20), unitColor);
            
            int hpW = (int)(20 * (Health / (float)MaxHealth));
            sb.Draw(_pixel, new Rectangle((int)Position.X - 10, (int)Position.Y - 15, hpW, 3), Color.Lime);
        }

        public bool IsDead => Health <= 0;
    }
}