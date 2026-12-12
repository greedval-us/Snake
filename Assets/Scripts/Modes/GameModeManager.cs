using System;
using UnityEngine;

namespace SnakeWords
{
    public enum GameMode { Classic, Levels, Timed, Daily }

    public sealed class GameModeManager
    {
        private const int ShortestWord = 3;
        private const int LongestWord = 8;
        public GameMode Mode { get; private set; }
        public int Level { get; private set; } = 1;
        public float DurationSeconds { get; private set; }
        public float RemainingSeconds { get; private set; }
        public float TickInterval { get; private set; }
        public int LetterCount { get; private set; }
        public int MinimumWordLength { get; private set; } = 3;
        public int MaximumWordLength { get; private set; } = 5;
        public bool WrapWalls { get; private set; }
        public int Seed { get; private set; }
        public int RequiredWords { get; private set; }
        public int ObstacleCount { get; private set; }

        public void Configure(GameMode mode, float baseTick, int baseLetters, DateTime date)
        {
            if (!Enum.IsDefined(typeof(GameMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            if (mode == GameMode.Levels)
            {
                ConfigureCampaign(CampaignCatalog.Get(1), date);
                return;
            }
            Mode = mode;
            Level = 1;
            TickInterval = Mathf.Clamp(baseTick, 0.06f, 1f);
            LetterCount = Mathf.Clamp(baseLetters, 1, 20);
            MinimumWordLength = ShortestWord;
            MaximumWordLength = mode == GameMode.Classic ? ShortestWord : LongestWord;
            DurationSeconds = mode == GameMode.Timed ? 120f : 0f;
            RemainingSeconds = DurationSeconds;
            WrapWalls = mode == GameMode.Classic || mode == GameMode.Daily;
            Seed = DailySeed(date);
            RequiredWords = 0;
            ObstacleCount = mode == GameMode.Classic ? 12 : 8;
        }

        public void ConfigureCampaign(CampaignLevelDefinition level, DateTime date)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            Mode = GameMode.Levels;
            Level = level.Id;
            TickInterval = level.TickInterval;
            LetterCount = level.LetterCount;
            MinimumWordLength = level.MinimumWordLength;
            MaximumWordLength = level.MaximumWordLength;
            DurationSeconds = 0f;
            RemainingSeconds = 0f;
            WrapWalls = true;
            Seed = DailySeed(date);
            RequiredWords = level.RequiredWords;
            ObstacleCount = level.ObstacleCount;
        }

        public void OnWordCompleted(int total)
        {
            if (Mode != GameMode.Classic) return;
            int nextLength = ShortestWord + Mathf.Clamp(total, 0, LongestWord - ShortestWord);
            MinimumWordLength = MaximumWordLength = nextLength;
        }

        public bool AdvanceTime(float elapsedSeconds)
        {
            if (Mode != GameMode.Timed) return false;
            if (elapsedSeconds > 0f && !float.IsNaN(elapsedSeconds))
                RemainingSeconds = Mathf.Max(0f, RemainingSeconds - elapsedSeconds);
            return RemainingSeconds <= 0f;
        }

        public void EnsureTimeRemaining(float minimumSeconds)
        {
            if (Mode == GameMode.Timed && minimumSeconds > 0f && !float.IsInfinity(minimumSeconds))
                RemainingSeconds = Mathf.Max(RemainingSeconds, minimumSeconds);
        }

        public static int DailySeed(DateTime date)
        {
            return date.Year * 10000 + date.Month * 100 + date.Day;
        }
    }
}
