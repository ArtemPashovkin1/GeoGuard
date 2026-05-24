using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace GeoGuard.Entities
{
    // Типы снарядов: обычный, отскакивающий, цепная молния, яд, взрыв, крит, пробивающий щит
    public enum ProjectileType { Normal, Bounce, ChainLightning, Poison, AoeExplosion, Critical, ShieldBreak }

    // Класс снаряда: летит к цели, наносит урон, применяет эффекты
    public class Projectile
    {
        public Vector2 Position { get; private set; }
        public ProjectileType Type { get; private set; }
        public int Damage { get; private set; }
        public float DamageMultiplier { get; private set; } // Множитель урона для цепных/отскоков
        public string EffectType { get; private set; }      // Основной эффект (огонь, стан)
        public float EffectDuration { get; private set; }
        public float EffectDamage { get; private set; }
        public string EffectType2 { get; private set; }     // Второй эффект (для комбинаций)
        public float EffectDuration2 { get; private set; }
        
        private Enemy _target;
        private List<Enemy> _alreadyHit = new List<Enemy>(); // Для отскоков, чтобы не бить одного дважды
        private readonly float _speed;
        private readonly Texture2D _pixel;
        private readonly Color _color;
        private int _bounceCount = 0;
        private const int MaxBounces = 2;

        public Projectile(GraphicsDevice gd, Vector2 start, Enemy target, int damage, float speed, Color color, 
            ProjectileType type = ProjectileType.Normal, float multiplier = 1f, string effect = null, float effectDur = 0f, float effectDmg = 0f, string effect2 = null, float effect2Dur = 0f)
        {
            Position = start; _target = target; Damage = damage; _speed = speed; _color = color;
            Type = type; DamageMultiplier = multiplier; 
            EffectType = effect; EffectDuration = effectDur; EffectDamage = effectDmg;
            EffectType2 = effect2; EffectDuration2 = effect2Dur;
            _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });
        }

        public void Update(GameTime gameTime, List<Enemy> allEnemies)
        {
            
            if (_target == null || _target.IsDead)
            {
                if (Type == ProjectileType.Bounce || Type == ProjectileType.ChainLightning)
                {
                    Enemy newTarget = null; float minDist = Type == ProjectileType.Bounce ? 150f : 200f;
                    foreach (var enemy in allEnemies)
                    {
                        if (!_alreadyHit.Contains(enemy) && !enemy.IsDead)
                        {
                            float dist = Vector2.Distance(Position, enemy.Position);
                            if (dist < minDist) { minDist = dist; newTarget = enemy; }
                        }
                    }
                    if (newTarget != null && _bounceCount < MaxBounces)
                    {
                        _target = newTarget; _alreadyHit.Add(_target); _bounceCount++;
                        Damage = (int)(Damage * DamageMultiplier);
                    }
                    else { Position = new Vector2(-1000, -1000); return; }
                }
                else { Position = new Vector2(-1000, -1000); return; }
            }

            // Движение к цели
            var direction = _target.Position - Position;
            if (direction.Length() < 10f) // Попадание
            {
                // Наносим базовый урон
                if (Damage > 0)
                {
                    if (Type == ProjectileType.AoeExplosion) // Взрыв по области
                    {
                        foreach (var enemy in allEnemies)
                            if (Vector2.Distance(Position, enemy.Position) < 60f)
                                enemy.TakeDamage((int)(Damage * DamageMultiplier));
                    }
                    else if (Type == ProjectileType.ShieldBreak) // Игнор щита
                        _target.TakeDamage(Damage, shieldBreaker: true);
                    else
                        _target.TakeDamage(Damage);
                }

                // Применяем эффекты (огонь, стан, замедление)
                if (!string.IsNullOrEmpty(EffectType))
                {
                    var eff = new StatusEffect(EffectType, EffectDuration, EffectType == "stun" ? 0 : EffectDamage, EffectType == "slow" ? 0.5f : 1f);
                    _target.ApplyEffect(eff);
                }
                // Второй эффект (для комбинаций типа "огонь+стан")
                if (!string.IsNullOrEmpty(EffectType2))
                {
                    var eff2 = new StatusEffect(EffectType2, EffectDuration2, 0, 1f);
                    _target.ApplyEffect(eff2);
                }
                
                Position = new Vector2(-1000, -1000); 
                return;
            }
            direction.Normalize();
            Position += direction * _speed * (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        public bool IsOffScreen() => Position.X < -50 || Position.X > 1330 || Position.Y < -50 || Position.Y > 770;

        // Отрисовка снаряда (цвет зависит от типа)
        public void Draw(SpriteBatch sb)
        {
            if (!IsOffScreen())
            {
                Color drawColor = Type switch 
                { 
                    ProjectileType.Bounce => Color.Orange, ProjectileType.ChainLightning => Color.Cyan, 
                    ProjectileType.Poison => Color.Purple, ProjectileType.AoeExplosion => Color.Red,
                    ProjectileType.Critical => Color.Gold, ProjectileType.ShieldBreak => Color.Silver, _ => _color 
                };
                sb.Draw(_pixel, new Rectangle((int)Position.X - 3, (int)Position.Y - 3, 6, 6), drawColor);
            }
        }
    }
}