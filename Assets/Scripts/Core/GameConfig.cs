using UnityEngine;

namespace SnakeWords
{
    [CreateAssetMenu(menuName = "Snake Words/Game Configuration")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField, Min(6)] int gridWidth = 12;
        [SerializeField, Min(8)] int gridHeight = 16;
        [SerializeField, Min(2)] int initialLength = 4;
        [SerializeField, Range(0.08f, 0.4f)] float tickInterval = 0.32f;
        [SerializeField, Range(1, 12)] int letterCount = 6;

        public int Width => gridWidth;
        public int Height => gridHeight;
        public int InitialLength => initialLength;
        public float TickInterval => tickInterval;
        public int LetterCount => letterCount;

        void OnValidate()
        {
            gridWidth = Mathf.Max(6, gridWidth);
            gridHeight = Mathf.Max(8, gridHeight);
            initialLength = Mathf.Clamp(initialLength, 2, gridWidth - 1);
            tickInterval = Mathf.Clamp(tickInterval, 0.08f, 0.4f);
            letterCount = Mathf.Clamp(letterCount, 1, 12);
        }
    }
}
