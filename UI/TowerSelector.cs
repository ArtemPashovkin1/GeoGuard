using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Entities;
using GeoGuard.Systems;
using GeoGuard.Core;

namespace GeoGuard.UI
{
    // Панель выбора башен (вверху слева)
    public class TowerSelector
    {
        public TowerType? SelectedType { get; set; }
        private readonly GraphicsDevice _gd;
        private readonly Texture2D _pixel;
        private readonly Economy _economy;
        private readonly MapType _mapType; // Для стилизации под карту
        
        private readonly Rectangle[] _slots; // Позиции кнопок
        private readonly TowerType[] _types;
        private readonly Color[] _colors;
        private readonly int[] _prices;

        public TowerSelector(GraphicsDevice gd, Economy economy, MapType mapType)
        {
            _gd = gd; _economy = economy; _mapType = mapType;
            _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White });

            int slotWidth = 80; int slotHeight = 90; int spacing = 10; int startX = 10; int startY = 10;
            _slots = new Rectangle[3];
            for (int i = 0; i < 3; i++) _slots[i] = new Rectangle(startX + i * (slotWidth + spacing), startY, slotWidth, slotHeight);

            _types = new[] { TowerType.Cannon, TowerType.Sniper, TowerType.Mage };
            _colors = new[] { Color.Red, Color.DarkBlue, Color.Purple };
            _prices = new[] { 65, 120, 85 };
        }

        public TowerType? HandleClick(MouseState mouse)
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Contains(mouse.X, mouse.Y) && _economy.CanAfford(_types[i])) return _types[i];
            return null;
        }

        public void Draw(SpriteBatch sb)
        {
            // Стилизованный фон под тип карты
            Color bgColor = _mapType switch
            {
                MapType.Forest => new Color(30, 100, 60),
                MapType.Desert => new Color(180, 140, 60),
                MapType.Volcano => new Color(120, 40, 20),
                _ => Color.DarkSlateGray
            };
            sb.Draw(_pixel, new Rectangle(0, 0, _gd.Viewport.Width, 105), bgColor);
            
            for (int i = 0; i < _slots.Length; i++)
            {
                var r = _slots[i]; bool canAfford = _economy.CanAfford(_types[i]);
                Color slotBg = SelectedType == _types[i] ? Color.LightYellow : Color.SaddleBrown;
                sb.Draw(_pixel, r, slotBg * 0.9f);
                
                // Рамка кнопки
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