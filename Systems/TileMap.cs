using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GeoGuard.Systems
{
    /// <summary>
    /// Сетка карты. Отрисовывает фон и помогает позиционировать объекты.
    /// </summary>
    public class TileMap
    {
        public const int TileSize = 64;
        public const int GridWidth = 20;
        public const int GridHeight = 11;
        private readonly Texture2D _pixel;
        private readonly Color _gridColor = new Color(50, 50, 50);

        public TileMap(GraphicsDevice graphicsDevice)
        {
            _pixel = new Texture2D(graphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }

        // Отрисовка сетки
        public void Draw(SpriteBatch spriteBatch)
        {
            for (int x = 0; x < GridWidth; x++)
                for (int y = 0; y < GridHeight; y++)
                    spriteBatch.Draw(_pixel, new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize), _gridColor * 0.2f);
            for (int x = 0; x <= GridWidth; x++)
                spriteBatch.Draw(_pixel, new Rectangle(x * TileSize, 0, 1, GridHeight * TileSize), _gridColor);
            for (int y = 0; y <= GridHeight; y++)
                spriteBatch.Draw(_pixel, new Rectangle(0, y * TileSize, GridWidth * TileSize, 1), _gridColor);
        }

        // Получение центра клетки
        public Vector2 GetTileCenter(int x, int y) => new Vector2(x * TileSize + TileSize / 2f, y * TileSize + TileSize / 2f);
    }
}