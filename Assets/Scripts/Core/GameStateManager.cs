using System;

namespace SnakeWords
{
    public enum GameState { MainMenu, Playing, Paused, WordComplete, GameOver, Tutorial, Countdown, LevelComplete, Ready }

    public sealed class GameStateManager
    {
        public GameState State { get; private set; } = GameState.MainMenu;
        public event Action<GameState> Changed;

        public void Set(GameState state)
        {
            if (State == state) return;
            State = state;
            Changed?.Invoke(state);
        }
    }
}
