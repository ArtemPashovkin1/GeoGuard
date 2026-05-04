using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Entities;
using GeoGuard.Systems;
using GeoGuard.Core;

namespace GeoGuard.UI
{
    /// <summary>
    /// Панель выбора башен (стиль PvZ).
    /// Расположена сверху, показывает доступные башни и их цену.
    /// </summary>
    public class TowerSelector
    {
        public TowerType? SelectedType { get; set; }
        private readonly GraphicsDevice _gd;
        private readonly Texture2D _pixel;
        private readonly Economy _economy;
        
        private readonly Rectangle[] _slots;
        private readonly TowerType[] _types;
        private readonly Color[] _colors;
        private readonly int[] _prices;

        public TowerSelector(GraphicsDevice gd, Economy economy)
        {
            _gd = gd; _economy = economy;
            _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });

            // Создаем 3 слота под башни
            int slotWidth = 80; int slotHeight = 90; int spacing = 10; int startX = 10; int startY = 10;
            _slots = new Rectangle[3];
            for (int i = 0; i < 3; i++) _slots[i] = new Rectangle(startX + i * (slotWidth + spacing), startY, slotWidth, slotHeight);

            _types = new[] { TowerType.Cannon, TowerType.Sniper, TowerType.Mage };
            _colors = new[] { Color.Red, Color.DarkBlue, Color.Purple };
            _prices = new[] { 50, 100, 70 };
        }

        public TowerType? HandleClick(MouseState mouse)
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Contains(mouse.X, mouse.Y) && _economy.CanAfford(_types[i])) return _types[i];
            return null;
        }

        public void Draw(SpriteBatch sb)
        {
            sb.Draw(_pixel, new Rectangle(0, 0, _gd.Viewport.Width, 105), Color.Brown * 0.85f);
            for (int i = 0; i < _slots.Length; i++)
            {
                var r = _slots[i]; bool canAfford = _economy.CanAfford(_types[i]);
                Color bgColor = SelectedType == _types[i] ? Color.LightYellow : Color.SaddleBrown;
                sb.Draw(_pixel, r, bgColor * 0.9f);
                
                sb.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, 2), Color.Goldenrod);
                sb.Draw(_pixel, new Rectangle(r.X, r.Bottom - 2, r.Width, 2), Color.Goldenrod);
                sb.Draw(_pixel, new Rectangle(r.X, r.Y, 2, r.Height), Color.Goldenrod);
                sb.Draw(_pixel, new Rectangle(r.Right - 2, r.Y, 2, r.Height), Color.Goldenrod);

                int iconSize = 40; int iconX = r.X + (r.Width - iconSize) / 2; int iconY = r.Y + 5;
                Color iconColor = canAfford ? _colors[i] : _colors[i] * 0.4f;
                sb.Draw(_pixel, new Rectangle(iconX, iconY, iconSize, iconSize), iconColor);

                string priceText = _prices[i].ToString();
                BitmapFont.DrawString(sb, priceText, new Vector2(r.X + 25, r.Y + 55), Color.Gold, 1.2f);

                if (!canAfford) sb.Draw(_pixel, r, Color.Black * 0.5f);
            }
        }
    }
}