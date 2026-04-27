using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Entities;
using GeoGuard.Systems;

namespace GeoGuard.UI
{
    /// <summary>
    /// Панель выбора башен для постройки (4 кнопки вверху слева).
    /// </summary>
    public class TowerSelector
    {
        public TowerType? SelectedType { get; set; }
        private readonly Texture2D _pixel;
        private readonly Economy _economy;
        private readonly Rectangle[] _rects;
        private readonly TowerType[] _types;
        private readonly Color[] _colors;

        public TowerSelector(GraphicsDevice gd, Economy economy)
        {
            _economy = economy; _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });
            _rects = new[] { new Rectangle(10, 10, 60, 60), new Rectangle(80, 10, 60, 60), new Rectangle(150, 10, 60, 60), new Rectangle(220, 10, 60, 60) };
            _types = new[] { TowerType.Cannon, TowerType.Sniper, TowerType.Summoner, TowerType.Mage };
            _colors = new[] { Color.Red, Color.DarkBlue, Color.Cyan, Color.Purple };
        }

        // Проверка клика по кнопке башни
        public TowerType? HandleClick(MouseState mouse)
        {
            for (int i = 0; i < _rects.Length; i++) if (_rects[i].Contains(mouse.X, mouse.Y) && _economy.CanAfford(_types[i])) return _types[i];
            return null;
        }

        // Отрисовка кнопок
        public void Draw(SpriteBatch sb)
        {
            for (int i = 0; i < _rects.Length; i++)
            {
                var r = _rects[i];
                sb.Draw(_pixel, r, _colors[i] * 0.3f);
                sb.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, 1), Color.White);
                sb.Draw(_pixel, new Rectangle(r.X, r.Y, 1, r.Height), Color.White);
                sb.Draw(_pixel, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Color.White);
                sb.Draw(_pixel, new Rectangle(r.Right - 1, r.Y, 1, r.Height), Color.White);
                if (SelectedType == _types[i]) sb.Draw(_pixel, new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), Color.Yellow * 0.6f);
            }
        }
    }
}