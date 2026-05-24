using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Entities;
using GeoGuard.Core;

namespace GeoGuard.UI
{
    // Панель прокачки башни (появляется при клике на башню)
    public class TowerUpgradePanel
    {
        public bool IsVisible { get; private set; }
        private Tower? _selectedTower;
        private readonly GraphicsDevice _gd;
        private readonly Texture2D _pixel;
        private Rectangle _damageBtnRect, _speedBtnRect, _sellBtnRect, _closeBtnRect;

        public TowerUpgradePanel(GraphicsDevice gd) 
        { 
            _gd = gd; _pixel = new Texture2D(gd, 1, 1); _pixel.SetData(new[] { Color.White }); 
        }

        // Показ панели: позиция зависит от положения башни (слева/справа от неё)
        public void Show(Tower tower, Vector2 position)
        {
            _selectedTower = tower; IsVisible = true;
            
            int x = (int)position.X;
            int y = (int)position.Y - 60;
            
            // Панель появляется слева, если башня справа, и наоборот
            if (position.X > _gd.Viewport.Width / 2)
            {
                x = (int)position.X - 160;
            }
            else
            {
                x = (int)position.X + 40;
            }
            
            _damageBtnRect = new Rectangle(x, y, 120, 45);
            _speedBtnRect = new Rectangle(x, y + 50, 120, 45);
            _sellBtnRect = new Rectangle(x, y + 100, 120, 45);
            _closeBtnRect = new Rectangle(x, y + 155, 120, 35);
        }

        public void Hide() { IsVisible = false; _selectedTower = null; }
        public Rectangle GetPanelBounds() { if (!IsVisible) return Rectangle.Empty; return new Rectangle(_damageBtnRect.X - 5, _damageBtnRect.Y - 5, 130, 200); }

        // Обработка кликов: 1=урон, 2=скорость, 3=закрыть, 4=продать
        public int HandleClick(MouseState mouse, int gold)
        {
            if (!IsVisible || _selectedTower == null) return 0;
            if (_damageBtnRect.Contains(mouse.X, mouse.Y) && gold >= _selectedTower.GetDamageUpgradeCost() && _selectedTower.CanUpgradeDamage) return 1;
            if (_speedBtnRect.Contains(mouse.X, mouse.Y) && gold >= _selectedTower.GetSpeedUpgradeCost() && _selectedTower.CanUpgradeSpeed) return 2;
            if (_sellBtnRect.Contains(mouse.X, mouse.Y)) return 4;
            if (_closeBtnRect.Contains(mouse.X, mouse.Y)) return 3;
            return 0;
        }

        public void Draw(SpriteBatch sb)
        {
            if (!IsVisible || _selectedTower == null) return;
            
            sb.Draw(_pixel, new Rectangle(_damageBtnRect.X - 5, _damageBtnRect.Y - 5, 130, 200), Color.DarkSlateGray);
            sb.Draw(_pixel, _damageBtnRect, _selectedTower.CanUpgradeDamage ? Color.DarkRed : Color.Gray); DrawBorder(sb, _damageBtnRect);
            sb.Draw(_pixel, _speedBtnRect, _selectedTower.CanUpgradeSpeed ? Color.DarkBlue : Color.Gray); DrawBorder(sb, _speedBtnRect);
            sb.Draw(_pixel, _sellBtnRect, Color.Brown); DrawBorder(sb, _sellBtnRect);
            sb.Draw(_pixel, _closeBtnRect, Color.DarkGoldenrod); DrawBorder(sb, _closeBtnRect);

            string dmgText = "DMG +30%";
            string spdText = _selectedTower.Type == TowerType.Mage ? "EFFECT+" : "SPD +20%";
            
            BitmapFont.DrawString(sb, dmgText, new Vector2(_damageBtnRect.X + 10, _damageBtnRect.Y + 10), Color.White, 1f);
            BitmapFont.DrawString(sb, $"COST: {_selectedTower.GetDamageUpgradeCost()}", new Vector2(_damageBtnRect.X + 10, _damageBtnRect.Y + 25), Color.Yellow, 1f);
            
            BitmapFont.DrawString(sb, spdText, new Vector2(_speedBtnRect.X + 10, _speedBtnRect.Y + 10), Color.White, 1f);
            BitmapFont.DrawString(sb, $"COST: {_selectedTower.GetSpeedUpgradeCost()}", new Vector2(_speedBtnRect.X + 10, _speedBtnRect.Y + 25), Color.Yellow, 1f);

            BitmapFont.DrawString(sb, "SELL", new Vector2(_sellBtnRect.X + 35, _sellBtnRect.Y + 10), Color.White, 1.2f);
            BitmapFont.DrawString(sb, $"+{_selectedTower.GetSellPrice()}", new Vector2(_sellBtnRect.X + 15, _sellBtnRect.Y + 25), Color.Gold, 1f);
            BitmapFont.DrawString(sb, "CLOSE", new Vector2(_closeBtnRect.X + 35, _closeBtnRect.Y + 8), Color.Black, 1f);
        }

        private void DrawBorder(SpriteBatch sb, Rectangle rect)
        {
            sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), Color.White);
            sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), Color.White);
            sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), Color.White);
            sb.Draw(_pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), Color.White);
        }
    }
}