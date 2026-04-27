using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;

namespace GeoGuard.States
{
    /// <summary>
    /// Состояние конца игры (поражение). Показывает кнопку рестарта.
    /// </summary>
    public class GameOverState : GameState
    {
        public override GameStateType Type => GameStateType.GameOver;
        private readonly GraphicsDevice _gd;
        private readonly bool _isVictory;
        private Rectangle _restartButtonRect;

        public GameOverState(GraphicsDevice gd, bool victory)
        {
            _gd = gd; _isVictory = victory;
            _restartButtonRect = new Rectangle(gd.Viewport.Width / 2 - 100, gd.Viewport.Height / 2 + 50, 200, 50);
        }

        public override void Enter() { }
        
        public override void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            if (mouse.LeftButton == ButtonState.Pressed && _restartButtonRect.Contains(mouse.X, mouse.Y))
                OnStateChangeRequested?.Invoke(new MenuState(_gd));
        }

        public override void Draw(GameTime gameTime, SpriteBatch sb)
        {
            var bgPixel = new Texture2D(_gd, 1, 1); bgPixel.SetData(new[] { Color.White });
            sb.Draw(bgPixel, new Rectangle(0, 0, _gd.Viewport.Width, _gd.Viewport.Height), _isVictory ? Color.DarkGreen : Color.DarkRed);
            
            string text = _isVictory ? "VICTORY!" : "GAME OVER";
            BitmapFont.DrawString(sb, text, new Vector2(_gd.Viewport.Width / 2 - 50, 150), Color.White, 2.5f);
            
            var mouse = Mouse.GetState(); bool isHover = _restartButtonRect.Contains(mouse.X, mouse.Y);
            sb.Draw(bgPixel, _restartButtonRect, isHover ? Color.Gold : Color.OrangeRed);
            sb.Draw(bgPixel, new Rectangle(_restartButtonRect.X, _restartButtonRect.Y, _restartButtonRect.Width, 2), Color.White);
            sb.Draw(bgPixel, new Rectangle(_restartButtonRect.X, _restartButtonRect.Bottom - 2, _restartButtonRect.Width, 2), Color.White);
            sb.Draw(bgPixel, new Rectangle(_restartButtonRect.X, _restartButtonRect.Y, 2, _restartButtonRect.Height), Color.White);
            sb.Draw(bgPixel, new Rectangle(_restartButtonRect.Right - 2, _restartButtonRect.Y, 2, _restartButtonRect.Height), Color.White);
            BitmapFont.DrawString(sb, "RESTART", new Vector2(_restartButtonRect.X + 45, _restartButtonRect.Y + 18), Color.Black, 1.5f);
        }
        public override void Exit() { }
    }
}