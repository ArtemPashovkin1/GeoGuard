using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;

namespace GeoGuard.UI
{
    // Меню паузы: затемняет экран и даёт кнопки возврата
    public class PauseMenu
    {
        public bool IsVisible { get; set; }
        private readonly GraphicsDevice _gd;
        private readonly Texture2D _pixel;
        private Rectangle _resumeRect, _menuRect;

        public PauseMenu(GraphicsDevice gd)
        {
            _gd = gd;
            _pixel = new Texture2D(gd, 1, 1);
            _pixel.SetData(new[] { Color.White });
            _resumeRect = new Rectangle(gd.Viewport.Width / 2 - 100, gd.Viewport.Height / 2 - 40, 200, 50);
            _menuRect = new Rectangle(gd.Viewport.Width / 2 - 100, gd.Viewport.Height / 2 + 20, 200, 50);
        }

        // 1 = продолжить, 2 = в главное меню, 0 = мимо
        public int HandleClick(MouseState mouse)
        {
            if (!IsVisible) return 0;
            if (mouse.LeftButton == ButtonState.Pressed)
            {
                if (_resumeRect.Contains(mouse.X, mouse.Y)) return 1;
                if (_menuRect.Contains(mouse.X, mouse.Y)) return 2;
            }
            return 0;
        }

        public void Draw(SpriteBatch sb)
        {
            if (!IsVisible) return;
            sb.Draw(_pixel, new Rectangle(0, 0, _gd.Viewport.Width, _gd.Viewport.Height), Color.Black * 0.7f);
            BitmapFont.DrawString(sb, "PAUSED", new Vector2(_gd.Viewport.Width / 2 - 40, 150), Color.White, 3f);

            var mouse = Mouse.GetState();
            DrawButton(sb, _resumeRect, "RESUME", mouse);
            DrawButton(sb, _menuRect, "MAIN MENU", mouse);
        }

        private void DrawButton(SpriteBatch sb, Rectangle rect, string text, MouseState mouse)
        {
            bool hover = rect.Contains(mouse.X, mouse.Y);
            sb.Draw(_pixel, rect, hover ? Color.DarkSlateBlue : Color.SlateGray);
            // Рамка кнопки
            sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), Color.White);
            sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), Color.White);
            sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), Color.White);
            sb.Draw(_pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), Color.White);
            BitmapFont.DrawString(sb, text, new Vector2(rect.X + 35, rect.Y + 15), Color.White, 1.5f);
        }
    }
}