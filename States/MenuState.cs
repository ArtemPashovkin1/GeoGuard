using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;

namespace GeoGuard.States
{
    /// <summary>
    /// Состояние Главного Меню.
    /// Отрисовывает заголовок и кнопку старта.
    /// </summary>
    public class MenuState : GameState
    {
        public override GameStateType Type => GameStateType.Menu;
        private readonly GraphicsDevice _gd;
        private Rectangle _playButtonRect;

        public MenuState(GraphicsDevice gd)
        {
            _gd = gd;
            _playButtonRect = new Rectangle(gd.Viewport.Width / 2 - 100, gd.Viewport.Height / 2, 200, 50);
        }

        public override void Enter() { }
        
        public override void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            if (mouse.LeftButton == ButtonState.Pressed && _playButtonRect.Contains(mouse.X, mouse.Y))
                OnStateChangeRequested?.Invoke(new PlayingState(_gd, new EventBus()));
        }

        public override void Draw(GameTime gameTime, SpriteBatch sb)
        {
            var pixel = new Texture2D(_gd, 1, 1); pixel.SetData(new[] { Color.White });
            sb.Draw(pixel, new Rectangle(0, 0, _gd.Viewport.Width, _gd.Viewport.Height), Color.DarkSlateBlue);
            
            // Заголовки
            BitmapFont.DrawString(sb, "GEO GUARD", new Vector2(_gd.Viewport.Width / 2 - 75, 120), Color.Gold, 3f);
            BitmapFont.DrawString(sb, "TOWER DEFENSE", new Vector2(_gd.Viewport.Width / 2 - 85, 190), Color.LightBlue, 2f);
            
            var mouse = Mouse.GetState(); bool isHover = _playButtonRect.Contains(mouse.X, mouse.Y);
            sb.Draw(pixel, _playButtonRect, isHover ? Color.Green : Color.DarkGreen);
            // Рисуем рамку кнопки
            sb.Draw(pixel, new Rectangle(_playButtonRect.X, _playButtonRect.Y, _playButtonRect.Width, 2), Color.White);
            sb.Draw(pixel, new Rectangle(_playButtonRect.X, _playButtonRect.Bottom - 2, _playButtonRect.Width, 2), Color.White);
            sb.Draw(pixel, new Rectangle(_playButtonRect.X, _playButtonRect.Y, 2, _playButtonRect.Height), Color.White);
            sb.Draw(pixel, new Rectangle(_playButtonRect.Right - 2, _playButtonRect.Y, 2, _playButtonRect.Height), Color.White);
            BitmapFont.DrawString(sb, "START GAME", new Vector2(_playButtonRect.X + 40, _playButtonRect.Y + 18), Color.White, 2f);
        }
        public override void Exit() { }
    }
}