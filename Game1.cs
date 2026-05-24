using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using GeoGuard.Core;
using GeoGuard.States;

namespace GeoGuard
{
    /// <summary>
    /// Главный класс игры.
    /// Инициализирует графику, управляет игровым циклом и переключением состояний.
    /// </summary>
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private GameState _currentState;
        private const int TargetFPS = 60;
        private bool _isFullScreen = false;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
            TargetElapsedTime = System.TimeSpan.FromMilliseconds(1000f / TargetFPS);
            IsFixedTimeStep = true;
        }

        protected override void Initialize()
        {
            _graphics.PreferredBackBufferWidth = 1280;
            _graphics.PreferredBackBufferHeight = 720;
            _graphics.ApplyChanges();
            BitmapFont.Initialize(GraphicsDevice);
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            ChangeState(new MenuState(GraphicsDevice));
        }

        // Переключение между состояниями (меню → игра → геймовер)
        public void ChangeState(GameState newState)
        {
            if (_currentState != null) _currentState.Exit();
            _currentState = newState;
            _currentState.OnStateChangeRequested = ChangeState;
            _currentState.Enter();
        }

        protected override void Update(GameTime gameTime)
        {
            // Полноэкранный режим по нажатию F11
            if (Keyboard.GetState().IsKeyDown(Keys.F11))
            {
                _isFullScreen = !_isFullScreen;
                _graphics.ToggleFullScreen();
                _graphics.ApplyChanges();
            }
            
            _currentState?.Update(gameTime);
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);
            _spriteBatch.Begin();
            _currentState?.Draw(gameTime, _spriteBatch);
            _spriteBatch.End();
            base.Draw(gameTime);
        }
    }
}