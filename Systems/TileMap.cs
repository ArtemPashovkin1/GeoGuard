using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using GeoGuard.Core;

namespace GeoGuard.Systems
{
    // Отрисовка карты: фон, тайлы, декорации (кактусы, сетка)
    public class TileMap
    {
        public const int TileSize = 64;
        public const int GridWidth = 20;
        public const int GridHeight = 11;
        private readonly Texture2D _pixel;
        private MapConfig _currentConfig;
        private float _time; // Для анимации воды, лавы, песка

        // Цвета
        private static readonly Color ColorRiver = new Color(29, 82, 185);    // Глубокая синяя вода
        private static readonly Color ColorLava = new Color(219, 118, 26);   // Насыщенная оранжевая лава
        private static readonly Color ColorGrass = new Color(42, 157, 122);  // Изумрудная трава
        private static readonly Color ColorRock = new Color(87, 96, 94);     // Серый камень
        private static readonly Color ColorCactus = new Color(91, 111, 85);  // Приглушённый зелёный кактус
        private static readonly Color ColorNeedles = new Color(14, 35, 8);   // Тёмные иглы
        private static readonly Color ColorSand = new Color(252, 221, 118);  // Тёплый жёлтый песок
        private static readonly Color ColorBridge = new Color(139, 90, 43);  // Коричневый мост

        public TileMap(GraphicsDevice graphicsDevice) { _pixel = new Texture2D(graphicsDevice, 1, 1); _pixel.SetData(new[] { Color.White }); }
        public void LoadMap(MapConfig config) { _currentConfig = config; _time = 0f; }
        public void Update(GameTime gt) => _time += (float)gt.ElapsedGameTime.TotalSeconds;
        public TileEffect GetTileEffect(int x, int y) => _currentConfig?.GetEffectAt(new Point(x, y)) ?? new TileEffect();

        // Возвращает центр клетки для позиционирования объектов
        public Vector2 GetTileCenter(int x, int y) => new Vector2(x * TileSize + TileSize / 2f, y * TileSize + TileSize / 2f);

        public void Draw(SpriteBatch spriteBatch)
        {
            if (_currentConfig == null) return;
            // Рисуем фон карты
            spriteBatch.Draw(_pixel, new Rectangle(0, 0, GridWidth * TileSize, GridHeight * TileSize), _currentConfig.ThemeColor * 0.85f);

            // Рисуем все тайлы
            for (int x = 0; x < GridWidth; x++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    Point p = new Point(x, y);
                    if (!_currentConfig.TileGrid.ContainsKey(p)) continue;
                    
                    var type = _currentConfig.TileGrid[p];
                    Rectangle rect = new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize);
                    Color c = Color.White;

                    switch (type)
                    {
                        case TileType.Road: c = new Color(80, 80, 80); break;
                        case TileType.River: c = ColorRiver * (0.9f + 0.1f * System.MathF.Sin(_time * 2f + x * 0.5f)); break; // Мерцание воды
                        case TileType.Rock: c = ColorRock; break;
                        case TileType.Cactus: c = ColorCactus; break;
                        case TileType.Quicksand: c = ColorSand * (0.85f + 0.15f * System.MathF.Sin(_time * 3f + y * 0.3f)); break; // Пульсация песка
                        case TileType.Lava: c = ColorLava * (0.7f + 0.3f * System.MathF.Sin(_time * 2f + x * 0.3f + y * 0.3f)); break; // Волновой эффект лавы
                        case TileType.Bridge: c = ColorBridge; break;
                        default: c = Color.Transparent; break;
                    }
                    spriteBatch.Draw(_pixel, rect, c);
                    
                    // 4 иглы кактуса по углам клетки
                    if (type == TileType.Cactus)
                    {
                        int s = 14, offset = 6;
                        spriteBatch.Draw(_pixel, new Rectangle(rect.X + offset, rect.Y + offset, s, s), ColorNeedles);
                        spriteBatch.Draw(_pixel, new Rectangle(rect.Right - offset - s, rect.Y + offset, s, s), ColorNeedles);
                        spriteBatch.Draw(_pixel, new Rectangle(rect.X + offset, rect.Bottom - offset - s, s, s), ColorNeedles);
                        spriteBatch.Draw(_pixel, new Rectangle(rect.Right - offset - s, rect.Bottom - offset - s, s, s), ColorNeedles);
                    }
                }
            }
            // Тонкая сетка для визуального разделения клеток
            for (int x = 0; x <= GridWidth; x++) spriteBatch.Draw(_pixel, new Rectangle(x * TileSize, 0, 1, GridHeight * TileSize), Color.Black * 0.15f);
            for (int y = 0; y <= GridHeight; y++) spriteBatch.Draw(_pixel, new Rectangle(0, y * TileSize, GridWidth * TileSize, 1), Color.Black * 0.15f);
        }
    }
}