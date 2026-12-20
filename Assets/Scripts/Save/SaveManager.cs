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
        [Serializable] public sealed class CloudCount
        {
            public string device;
            public int words, games;
        }

        [Serializable] private sealed class CloudData
        {
            public int version, best, length, badge, xp, dailyWords, letters, dailyLevels, dailyXp;
            public long season, day;
            public bool tutorial;
            public CloudCount[] counts;
            public ModeRecord[] modes;
            public LevelProgressData[] levels;
            public int[] tasks, tiers;
        }

        private static void Require(bool valid)
        {
            if (!valid) throw new ArgumentException("Unsupported cloud save");
        }

        private static CloudData Decode(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            var c = JsonUtility.FromJson<CloudData>(raw);
            Require(c != null && c.version == 1 && c.counts != null && c.modes != null && c.levels != null &&
                c.tasks != null && c.tiers != null && c.badge >= 0 && c.badge <= ProgressionService.PassTiers);
            foreach (var d in c.counts) Require(d != null && (d.device == "base" || Guid.TryParseExact(d.device,"N",out _)) && d.words >= 0 && d.games >= 0);
            foreach (var m in c.modes) Require(m != null && Enum.IsDefined(typeof(GameMode),m.mode) && m.highScore >= 0 && m.words >= 0);
            foreach (var l in c.levels) Require(l != null && l.level > 0 && l.level <= ProgressionService.LevelCount && l.bestStars >= 1 && l.bestStars <= 3);
            foreach (int i in c.tiers) Require(i > 0 && i <= ProgressionService.PassTiers);
            foreach (int i in c.tasks) Require(i >= 0 && i < 3);
            Require(c.dailyWords >= 0 && c.dailyWords <= 3 && c.letters >= 0 && c.letters <= 15 && c.dailyLevels >= 0 && c.dailyLevels <= 1 && c.dailyXp >= 0 && c.dailyXp <= ProgressionService.DailyGameXpCap);
            return c;
        }

        // Per-installation grow-only counters preserve concurrent offline gains without double counting retries.
        public string MergeCloud(string left, string right, string device)
        {
            var a = Decode(left);
            var b = Decode(right);
            Require(Guid.TryParseExact(device,"N",out _));
            var s = Data;
            var p = s.progression;
            var counts = s.cloudCounts ??= new System.Collections.Generic.List<CloudCount>();
            long words = 0, games = 0;
            foreach (var d in counts) { words += d.words; games += d.games; }
            var own = counts.Find(d => d.device == device);
            if (own == null) { own = new CloudCount { device = device }; counts.Add(own); }
            own.words += (int)Math.Max(0, s.wordsCompleted - words);
            own.games += (int)Math.Max(0, s.gamesPlayed - games);
            foreach (var c in new[] {a,b})
            {
                if (c == null) continue;
                foreach (var d in c.counts)
                {
                    var t = counts.Find(x => x.device == d.device);
                    if (t == null) counts.Add(d);
                    else { t.words = Math.Max(t.words,d.words); t.games = Math.Max(t.games,d.games); }
                }
                s.highScore = Math.Max(s.highScore,c.best);
                s.maxSnakeLength = Math.Max(s.maxSnakeLength,c.length);
                s.tutorialCompleted |= c.tutorial;
                p.highestBadgeTier = Math.Max(p.highestBadgeTier,c.badge);
                foreach (var l in c.levels)
                {
                    var old = p.levels.Find(x => x.level == l.level);
                    if (old == null) p.levels.Add(l);
                    else old.bestStars = Math.Max(old.bestStars,l.bestStars);
                }
                foreach (var m in c.modes)
                {
                    var old = s.modeRecords.Find(x => x.mode == m.mode);
                    if (old == null) s.modeRecords.Add(m);
                    else { old.highScore = Math.Max(old.highScore,m.highScore); old.words = Math.Max(old.words,m.words); }
                }
                if (p.dailyUtcDay == c.day)
                {
                    p.dailyWords = Math.Max(p.dailyWords,c.dailyWords);
                    p.dailyCorrectLetters = Math.Max(p.dailyCorrectLetters,c.letters);
                    p.dailyLevels = Math.Max(p.dailyLevels,c.dailyLevels);
                    p.dailyGameXp = Math.Max(p.dailyGameXp,c.dailyXp);
                    foreach (int i in c.tasks) if (!p.claimedDailyTasks.Contains(i)) p.claimedDailyTasks.Add(i);
                }
                if (c.season > 0 && c.season <= p.lastObservedUtc && p.lastObservedUtc - c.season < 30L * 86400)
                {
                    p.seasonStartUtc = Math.Min(p.seasonStartUtc,c.season);
                    p.seasonXp = Math.Max(p.seasonXp,c.xp);
                    foreach (int i in c.tiers) if (!p.claimedPassTiers.Contains(i)) p.claimedPassTiers.Add(i);
                }
            }
            words = games = 0;
            foreach (var d in counts) { words += d.words; games += d.games; }
            s.wordsCompleted = (int)Math.Min(int.MaxValue,words);
            s.gamesPlayed = (int)Math.Min(int.MaxValue,games);
            counts.Sort((x,y)=>string.CompareOrdinal(x.device,y.device));
            p.levels.Sort((x,y)=>x.level.CompareTo(y.level));
            s.modeRecords.Sort((x,y)=>x.mode.CompareTo(y.mode));
            p.claimedDailyTasks.Sort(); p.claimedPassTiers.Sort();
            Save();
            return JsonUtility.ToJson(new CloudData {
                version=1, best=s.highScore, length=s.maxSnakeLength, tutorial=s.tutorialCompleted,
                counts=counts.ToArray(), modes=s.modeRecords.ToArray(), levels=p.levels.ToArray(),
                badge=p.highestBadgeTier, season=p.seasonStartUtc, xp=p.seasonXp, tiers=p.claimedPassTiers.ToArray(),
                day=p.dailyUtcDay, dailyWords=p.dailyWords, letters=p.dailyCorrectLetters, dailyLevels=p.dailyLevels,
                dailyXp=p.dailyGameXp, tasks=p.claimedDailyTasks.ToArray()
            });
        }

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
