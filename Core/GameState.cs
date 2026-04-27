using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace GeoGuard.Core
{
    // Типы игровых состояний
    public enum GameStateType { Menu, Playing, Paused, GameOver, Victory }

    /// <summary>
    /// Базовый класс для всех игровых состояний (меню, игра, game over).
    /// Использует паттерн State для управления экранами.
    /// </summary>
    public abstract class GameState
    {
        public abstract GameStateType Type { get; }
        public Action<GameState> OnStateChangeRequested { get; set; }

        public abstract void Enter();
        public abstract void Update(GameTime gameTime);
        public abstract void Draw(GameTime gameTime, SpriteBatch spriteBatch);
        public abstract void Exit();
    }
}