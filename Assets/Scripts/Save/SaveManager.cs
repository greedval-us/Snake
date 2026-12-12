using System;
using UnityEngine;

namespace SnakeWords
{
    public sealed class SaveManager
    {
        public const int CurrentSchemaVersion = 4;
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";

        public SaveData Data { get; private set; }
        public bool HasPendingChanges { get; private set; }
        public bool HasCompletedFirstWord => Data.wordsCompleted > 0
            || Data.modeRecords.Exists(record => record != null && record.words > 0)
            || Data.progression.levels?.Exists(level => level != null && level.bestStars > 0) == true;

        public SaveManager()
        {
            Data = Read(PlayerPrefs.GetString(SaveKey, string.Empty)) ??
                   Read(PlayerPrefs.GetString(BackupKey, string.Empty)) ?? new SaveData();
            bool migrateControls = Data.schemaVersion < 4;
            if (migrateControls) Data.controlType = 1;
            Data.highScore = Mathf.Max(0, Data.highScore);
            Data.maxSnakeLength = Mathf.Max(0, Data.maxSnakeLength);
            Data.wordsCompleted = Mathf.Max(0, Data.wordsCompleted);
            Data.gamesPlayed = Mathf.Max(0, Data.gamesPlayed);
            Data.controlType = Mathf.Clamp(Data.controlType, 0, 1);
            if (Data.modeRecords == null) Data.modeRecords = new System.Collections.Generic.List<ModeRecord>();
            if (Data.progression == null) Data.progression = new ProgressionData();
            if (Data.commerce == null) Data.commerce = new CommerceData();
            if (Data.commerce.ownedProductIds == null) Data.commerce.ownedProductIds = new System.Collections.Generic.List<string>();
            if (Data.commerce.processedTransactionIds == null) Data.commerce.processedTransactionIds = new System.Collections.Generic.List<string>();
            Data.schemaVersion = Mathf.Max(Data.schemaVersion, CurrentSchemaVersion);
            if (migrateControls) Save();
        }

        static SaveData Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{")) return null;
            try
            {
                // Missing version fields identify saves written before schema versioning.
                var result = new SaveData { schemaVersion = 0 };
                JsonUtility.FromJsonOverwrite(json, result);
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void Save()
        {
            Data.schemaVersion = Mathf.Max(Data.schemaVersion, CurrentSchemaVersion);
            string json = JsonUtility.ToJson(Data);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.SetString(BackupKey, json);
            PlayerPrefs.Save();
            HasPendingChanges = false;
        }

        // Small gameplay updates stay in memory until a word, pause, or session boundary.
        // Transactions and settings continue to call Save() for immediate persistence.
        public void RequestSave() => HasPendingChanges = true;

        public void FlushPending()
        {
            if (HasPendingChanges) Save();
        }

        public void BeginGame()
        {
            Data.gamesPlayed++;
            Save();
        }

        public void RecordGame(int score, int maxLength, int words, GameMode mode, int previouslyRecordedWords = 0)
        {
            score = Mathf.Max(0, score);
            words = Mathf.Max(0, words);
            Data.highScore = Mathf.Max(Data.highScore, score);
            Data.maxSnakeLength = Mathf.Max(Data.maxSnakeLength, maxLength);
            CountNewWords(words, previouslyRecordedWords);
            ModeRecord record = Data.modeRecords.Find(item => item != null && item.mode == (int)mode);
            if (record == null)
            {
                record = new ModeRecord { mode = (int)mode };
                Data.modeRecords.Add(record);
            }
            record.highScore = Mathf.Max(record.highScore, score);
            record.words = Mathf.Max(record.words, words);
            Save();
        }

        public int BestForMode(GameMode mode)
        {
            ModeRecord record = Data.modeRecords.Find(item => item != null && item.mode == (int)mode);
            return record == null ? 0 : record.highScore;
        }

        internal void CountNewWords(int words, int previouslyRecordedWords)
        {
            int delta = Mathf.Max(0, words - Mathf.Max(0, previouslyRecordedWords));
            Data.wordsCompleted = (int)Math.Min(int.MaxValue, (long)Data.wordsCompleted + delta);
        }
    }
}
