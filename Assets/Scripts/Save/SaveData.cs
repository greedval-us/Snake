using System;
using System.Collections.Generic;

namespace SnakeWords
{
    [Serializable]
    public sealed class ModeRecord
    {
        public int mode;
        public int highScore;
        public int words;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int schemaVersion = SaveManager.CurrentSchemaVersion;
        public int highScore;
        public int maxSnakeLength;
        public int wordsCompleted;
        public int gamesPlayed;
        public List<SaveManager.CloudCount> cloudCounts = new List<SaveManager.CloudCount>();
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool vibrationEnabled = true;
        public int controlType = 1;
        public bool tutorialCompleted;
        public bool hardDifficulty;
        public bool wrapWalls = true;
        public List<ModeRecord> modeRecords = new List<ModeRecord>();
        public ProgressionData progression = new ProgressionData();
        public CommerceData commerce = new CommerceData();
    }
}
