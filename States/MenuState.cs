using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;

namespace GeoGuard.States
{
    // Главное меню с выбором карты
    public class MenuState : GameState
    {
        public override GameStateType Type => GameStateType.Menu;
        private readonly GraphicsDevice _gd;
        private Rectangle[] _mapButtons;
        private MapType[] _mapTypes;
        private MouseState _prevMouse;

        public MenuState(GraphicsDevice gd)
        {
            _gd = gd;
            _mapTypes = new[] { MapType.Forest, MapType.Desert, MapType.Volcano, MapType.Test };
            _mapButtons = new Rectangle[4];
            
            // Расположение кнопок: 3 основных + 1 тестовая (справа внизу)
            for (int i = 0; i < 3; i++) 
                _mapButtons[i] = new Rectangle(gd.Viewport.Width / 2 - 100, gd.Viewport.Height / 2 - 60 + i * 50, 200, 40);
            _mapButtons[3] = new Rectangle(gd.Viewport.Width - 160, gd.Viewport.Height - 60, 150, 40);
        }

        public override void Enter() { _prevMouse = Mouse.GetState(); }
        
        public override void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            bool isClicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
            
            if (isClicked)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (_mapButtons[i].Contains(mouse.X, mouse.Y))
                    { 
                        OnStateChangeRequested?.Invoke(new PlayingState(_gd, new EventBus(), _mapTypes[i])); 
                        return; 
                    }
                }
            }
            _prevMouse = mouse;
        }

        public override void Draw(GameTime gameTime, SpriteBatch sb)
        {
            var p = new Texture2D(_gd, 1, 1); p.SetData(new[] { Color.White });
            sb.Draw(p, new Rectangle(0, 0, _gd.Viewport.Width, _gd.Viewport.Height), Color.DarkSlateBlue);
            BitmapFont.DrawString(sb, "GEO GUARD", new Vector2(_gd.Viewport.Width / 2 - 75, 100), Color.Gold, 3f);
            
            // Основные кнопки
            string[] names = { "FOREST", "DESERT", "VOLCANO" };
            var mouseState = Mouse.GetState();
            for (int i = 0; i < 3; i++)
            {
                bool isHover = _mapButtons[i].Contains(mouseState.X, mouseState.Y);
                sb.Draw(p, _mapButtons[i], isHover ? Color.Green : Color.DarkGreen);
                BitmapFont.DrawString(sb, names[i], new Vector2(_mapButtons[i].X + 55, _mapButtons[i].Y + 10), Color.White, 1.5f);
            }

            // Кнопка тестового уровня
            bool testHover = _mapButtons[3].Contains(mouseState.X, mouseState.Y);
            sb.Draw(p, _mapButtons[3], testHover ? Color.Goldenrod : Color.DarkGoldenrod);
            BitmapFont.DrawString(sb, "TEST LEVEL", new Vector2(_mapButtons[3].X + 25, _mapButtons[3].Y + 10), Color.Black, 1.2f);
        }
        
        public override void Exit() { }
    }
}