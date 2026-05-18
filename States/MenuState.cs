using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;

namespace GeoGuard.States
{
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
            _mapTypes = new[] { MapType.Forest, MapType.Desert, MapType.Volcano };
            _mapButtons = new Rectangle[3];
            for (int i = 0; i < 3; i++) _mapButtons[i] = new Rectangle(gd.Viewport.Width / 2 - 100, gd.Viewport.Height / 2 + i * 60, 200, 45);
        }

        public override void Enter() 
        { 
            _prevMouse = Mouse.GetState();
        }
        
        public override void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            bool isClicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
            
            if (isClicked)
            {
                for (int i = 0; i < 3; i++)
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
            BitmapFont.DrawString(sb, "SELECT MAP", new Vector2(_gd.Viewport.Width / 2 - 50, 160), Color.LightBlue, 2f);
            var mouse = Mouse.GetState();
            string[] names = { "FOREST", "DESERT", "VOLCANO" };
            for (int i = 0; i < 3; i++)
            {
                bool hover = _mapButtons[i].Contains(mouse.X, mouse.Y);
                sb.Draw(p, _mapButtons[i], hover ? Color.Green : Color.DarkGreen);
                sb.Draw(p, new Rectangle(_mapButtons[i].X, _mapButtons[i].Y, _mapButtons[i].Width, 2), Color.White);
                sb.Draw(p, new Rectangle(_mapButtons[i].X, _mapButtons[i].Bottom - 2, _mapButtons[i].Width, 2), Color.White);
                sb.Draw(p, new Rectangle(_mapButtons[i].X, _mapButtons[i].Y, 2, _mapButtons[i].Height), Color.White);
                sb.Draw(p, new Rectangle(_mapButtons[i].Right - 2, _mapButtons[i].Y, 2, _mapButtons[i].Height), Color.White);
                BitmapFont.DrawString(sb, names[i], new Vector2(_mapButtons[i].X + 50, _mapButtons[i].Y + 12), Color.White, 1.5f);
            }
        }
        public override void Exit() { }
    }
}