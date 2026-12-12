using System;

namespace SnakeWords
{
    public sealed class ScoreManager
    {
        public int Score { get; private set; }
        public int Combo { get; private set; } = 1;
        public int WordsCompleted { get; private set; }
        public int LastWordBonus { get; private set; }
        public event Action Changed;

        public void Reset()
        {
            Score = 0;
            Combo = 1;
            WordsCompleted = 0;
            LastWordBonus = 0;
            Changed?.Invoke();
        }

        public void ProcessLetter(LetterResult result)
        {
            LastWordBonus = 0;
            switch (result)
            {
                case LetterResult.Correct:
                    AddScore(10);
                    break;
                case LetterResult.WordCompleted:
                    AddScore(10);
                    LastWordBonus = (int)Math.Min(int.MaxValue, (long)100 * Combo);
                    AddScore(LastWordBonus);
                    if (WordsCompleted < int.MaxValue) WordsCompleted++;
                    if (Combo < int.MaxValue) Combo++;
                    break;
                case LetterResult.Wrong:
                    Combo = 1;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result));
            }
            Changed?.Invoke();
        }

        private void AddScore(int value)
        {
            Score = (int)Math.Min(int.MaxValue, (long)Score + value);
        }
    }
}
