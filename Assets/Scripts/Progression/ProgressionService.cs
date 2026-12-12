using System;
using System.Collections.Generic;

namespace SnakeWords
{
    public readonly struct DailyTaskSnapshot
    {
        public string Title { get; }
        public int Progress { get; }
        public int Goal { get; }
        public int RewardXp { get; }
        public bool Claimed { get; }

        public DailyTaskSnapshot(string title, int progress, int goal, int rewardXp, bool claimed)
        {
            Title = title;
            Progress = progress;
            Goal = goal;
            RewardXp = rewardXp;
            Claimed = claimed;
        }
    }

    public sealed class ProgressionService
    {
        public const int EnergyCap = 10;
        public const int RegenIntervalSeconds = 1200;
        public const int LevelCount = CampaignCatalog.TotalLevels;
        public const int PassTiers = 20;
        public const int PassXpPerTier = 200;
        public const int SeasonDurationSeconds = 30 * 86400;
        public const int DailyGameXpCap = 100;
        public const int DailyAdLimit = 3;
        const long DaySeconds = 86400;
        const long MaxUnixSeconds = 253402300799; // Last second supported by DateTimeOffset.

        readonly SaveManager save;
        readonly IClock clock;
        readonly ProgressionData data;
        long now;

        public event Action Changed;

        public int Energy => data.energy;
        public int SecondsToNextEnergy => Energy >= EnergyCap ? 0 :
            (int)Math.Max(1, RegenIntervalSeconds - Math.Max(0, now - data.energyRegenAnchorUtc));
        public int SeasonXp => data.seasonXp;
        public int SeasonSecondsRemaining => (int)Math.Max(0, data.seasonStartUtc + SeasonDurationSeconds - now);
        public int RewardedAdsRemaining => Math.Max(0, DailyAdLimit - data.rewardedAdsUsed);
        public int DailySecondsRemaining => (int)(DaySeconds - now % DaySeconds);
        public string BadgeTitle => TitleForTier(data.highestBadgeTier);
        public int CompletedLevels => data.levels.Count;
        public bool HasEarnedThreeStars => data.levels.Exists(level => level.bestStars == 3);
        public int TotalStars
        {
            get
            {
                int total = 0;
                foreach (LevelProgressData level in data.levels) total += level.bestStars;
                return total;
            }
        }
        public int UnlockedLevel
        {
            get
            {
                for (int level = 1; level <= LevelCount; level++)
                    if (GetBestStars(level) == 0) return level;
                return LevelCount;
            }
        }

        public ProgressionService(SaveManager saveManager, IClock timeSource = null)
        {
            save = saveManager ?? throw new ArgumentNullException(nameof(saveManager));
            clock = timeSource ?? new SystemClock();
            if (save.Data.progression == null) save.Data.progression = new ProgressionData();
            data = save.Data.progression;
            now = ReadClock();
            bool changed = Normalize();
            if (!data.initialized)
            {
                data.initialized = true;
                data.energy = EnergyCap;
                data.energyRegenAnchorUtc = now;
                data.lastObservedUtc = now;
                data.seasonStartUtc = now;
                data.dailyUtcDay = now / DaySeconds;
                changed = true;
            }
            if (changed) save.Save();
            Refresh();
        }

        // Advancing the local clock is not trusted anti-fraud protection. A rollback
        // cannot repeat a UTC day or grant the same recovery interval again.
        public void Refresh()
        {
            now = Math.Max(ReadClock(), data.lastObservedUtc);
            data.lastObservedUtc = now;
            bool changed = false;
            if (data.energyRegenAnchorUtc > now)
            {
                data.energyRegenAnchorUtc = now;
                changed = true;
            }
            if (data.energy >= EnergyCap)
            {
                // This in-memory anchor is saved by the next transaction or app pause.
                data.energyRegenAnchorUtc = now;
            }
            else
            {
                long intervals = (now - data.energyRegenAnchorUtc) / RegenIntervalSeconds;
                if (intervals > 0)
                {
                    data.energy += (int)Math.Min(EnergyCap - data.energy, intervals);
                    data.energyRegenAnchorUtc = data.energy == EnergyCap ? now :
                        data.energyRegenAnchorUtc + intervals * RegenIntervalSeconds;
                    changed = true;
                }
            }
            long day = now / DaySeconds;
            if (day > data.dailyUtcDay)
            {
                data.dailyUtcDay = day;
                data.dailyGameXp = 0;
                data.dailyWords = 0;
                data.dailyCorrectLetters = 0;
                data.dailyLevels = 0;
                data.rewardedAdsUsed = 0;
                data.claimedDailyTasks.Clear();
                changed = true;
            }
            long seasons = (now - data.seasonStartUtc) / SeasonDurationSeconds;
            if (seasons > 0)
            {
                data.seasonStartUtc += seasons * SeasonDurationSeconds;
                data.seasonXp = 0;
                data.claimedPassTiers.Clear();
                changed = true;
            }
            if (changed) Commit();
        }

        public bool TrySpendEnergy()
        {
            Refresh();
            if (Energy <= 0) return false;
            if (Energy == EnergyCap) data.energyRegenAnchorUtc = now;
            data.energy--;
            Commit();
            return true;
        }

        public int GetBestStars(int level)
        {
            LevelProgressData record = data.levels.Find(item => item.level == level);
            return record == null ? 0 : record.bestStars;
        }

        public bool CompleteLevel(int level, int stars, string attemptId)
        {
            Refresh();
            if (level < 1 || level > LevelCount || level > UnlockedLevel || stars < 1 || stars > 3 ||
                string.IsNullOrWhiteSpace(attemptId) || data.completedAttemptIds.Contains(attemptId)) return false;
            LevelProgressData record = data.levels.Find(item => item.level == level);
            if (record == null)
            {
                data.levels.Add(new LevelProgressData { level = level, bestStars = stars });
                AddXp(20);
            }
            else record.bestStars = Math.Max(record.bestStars, stars);
            data.completedAttemptIds.Add(attemptId);
            data.dailyLevels = 1;
            Commit();
            return true;
        }

        public void RecordCorrectLetter()
        {
            Refresh();
            if (data.dailyCorrectLetters >= 15) return;
            data.dailyCorrectLetters++;
            // Do not serialize and synchronously write preferences on the pickup frame.
            // Completing a word still commits immediately, including these pending letters.
            save.RequestSave();
            Changed?.Invoke();
        }

        public void RecordSessionWord(int completedInSession, ref int previouslyRecordedWords)
        {
            if (completedInSession <= previouslyRecordedWords) return;
            save.CountNewWords(completedInSession, previouslyRecordedWords);
            previouslyRecordedWords = completedInSession;
            RecordWord();
        }

        public void RecordWord()
        {
            Refresh();
            int xp = Math.Min(5, DailyGameXpCap - data.dailyGameXp);
            data.dailyWords = Math.Min(3, data.dailyWords + 1);
            data.dailyGameXp += xp;
            AddXp(xp);
            Commit();
        }

        public DailyTaskSnapshot GetDailyTask(int index)
        {
            switch (index)
            {
                case 0: return new DailyTaskSnapshot(L10n.Tr("Соберите 3 слова", "Complete 3 words"), data.dailyWords, 3, 30, data.claimedDailyTasks.Contains(0));
                case 1: return new DailyTaskSnapshot(L10n.Tr("Соберите 15 верных букв", "Collect 15 correct letters"), data.dailyCorrectLetters, 15, 30, data.claimedDailyTasks.Contains(1));
                case 2: return new DailyTaskSnapshot(L10n.Tr("Пройдите 1 уровень", "Complete 1 level"), data.dailyLevels, 1, 30, data.claimedDailyTasks.Contains(2));
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        public bool ClaimDailyTask(int index)
        {
            Refresh();
            if (index < 0 || index > 2) return false;
            DailyTaskSnapshot task = GetDailyTask(index);
            if (task.Claimed || task.Progress < task.Goal) return false;
            data.claimedDailyTasks.Add(index);
            AddXp(task.RewardXp);
            Commit();
            return true;
        }

        public bool IsPassUnlocked(int tier) => tier >= 1 && tier <= PassTiers && SeasonXp >= tier * PassXpPerTier;
        public bool IsPassClaimed(int tier) => tier >= 1 && tier <= PassTiers && data.claimedPassTiers.Contains(tier);
        public string PassRewardLabel(int tier)
        {
            if (tier < 1 || tier > PassTiers) return string.Empty;
            return tier % 5 == 0 ? L10n.Tr("Титул: ", "Title: ") + TitleForTier(tier) : L10n.Tr("+2 энергии", "+2 energy");
        }

        public bool ClaimPassReward(int tier)
        {
            Refresh();
            if (!IsPassUnlocked(tier) || IsPassClaimed(tier)) return false;
            if (tier % 5 == 0) data.highestBadgeTier = Math.Max(data.highestBadgeTier, tier);
            else
            {
                if (Energy > EnergyCap - 2) return false;
                data.energy += 2;
                if (Energy == EnergyCap) data.energyRegenAnchorUtc = now;
            }
            data.claimedPassTiers.Add(tier);
            Commit();
            return true;
        }

        public bool TryGrantAdReward(string requestId)
        {
            Refresh();
            if (string.IsNullOrWhiteSpace(requestId) || data.rewardedAdRequestIds.Contains(requestId) ||
                Energy >= EnergyCap || RewardedAdsRemaining <= 0) return false;
            data.energy = Math.Min(EnergyCap, data.energy + 5);
            if (Energy == EnergyCap) data.energyRegenAnchorUtc = now;
            data.rewardedAdsUsed++;
            data.rewardedAdRequestIds.Add(requestId);
            Commit();
            return true;
        }

        void AddXp(int amount) => data.seasonXp = (int)Math.Min(int.MaxValue, (long)data.seasonXp + Math.Max(0, amount));
        long ReadClock() => Math.Max(0, Math.Min(MaxUnixSeconds, clock.UtcNowSeconds));
        void Commit()
        {
            save.Save();
            Changed?.Invoke();
        }

        static string TitleForTier(int tier)
        {
            if (tier >= 20) return L10n.Tr("Мастер слов", "Word master");
            if (tier >= 15) return L10n.Tr("Знаток слов", "Word expert");
            if (tier >= 10) return L10n.Tr("Словолов", "Word catcher");
            if (tier >= 5) return L10n.Tr("Собиратель слов", "Word collector");
            return L10n.Tr("Новичок", "Beginner");
        }

        bool Normalize()
        {
            bool changed = false;
            changed |= Clamp(ref data.energy, 0, EnergyCap);
            changed |= Clamp(ref data.seasonXp, 0, int.MaxValue);
            changed |= Clamp(ref data.highestBadgeTier, 0, PassTiers);
            changed |= Clamp(ref data.dailyGameXp, 0, DailyGameXpCap);
            changed |= Clamp(ref data.dailyWords, 0, 3);
            changed |= Clamp(ref data.dailyCorrectLetters, 0, 15);
            changed |= Clamp(ref data.dailyLevels, 0, 1);
            changed |= Clamp(ref data.rewardedAdsUsed, 0, DailyAdLimit);
            if (data.lastObservedUtc < 0 || data.lastObservedUtc > MaxUnixSeconds)
            { data.lastObservedUtc = 0; changed = true; }
            now = Math.Max(now, data.lastObservedUtc);
            if (data.initialized && (data.energyRegenAnchorUtc <= 0 || data.energyRegenAnchorUtc > now))
            { data.energyRegenAnchorUtc = now; changed = true; }
            if (data.initialized && (data.seasonStartUtc <= 0 || data.seasonStartUtc > now))
            { data.seasonStartUtc = now; changed = true; }
            if (data.dailyUtcDay < 0 || data.dailyUtcDay > now / DaySeconds)
            { data.dailyUtcDay = now / DaySeconds; changed = true; }
            if (data.levels == null) { data.levels = new List<LevelProgressData>(); changed = true; }
            var best = new Dictionary<int, int>();
            foreach (LevelProgressData level in data.levels)
            {
                if (level == null || level.level < 1 || level.level > LevelCount || level.bestStars <= 0) { changed = true; continue; }
                int stars = Math.Min(3, level.bestStars);
                if (stars != level.bestStars) changed = true;
                if (best.TryGetValue(level.level, out int existing))
                { best[level.level] = Math.Max(existing, stars); changed = true; }
                else best.Add(level.level, stars);
            }
            if (changed)
            {
                data.levels.Clear();
                foreach (KeyValuePair<int, int> item in best)
                    data.levels.Add(new LevelProgressData { level = item.Key, bestStars = item.Value });
            }
            changed |= NormalizeIds(ref data.completedAttemptIds);
            changed |= NormalizeIds(ref data.rewardedAdRequestIds);
            changed |= NormalizeClaims(ref data.claimedPassTiers, 1, PassTiers);
            changed |= NormalizeClaims(ref data.claimedDailyTasks, 0, 2);
            return changed;
        }

        static bool Clamp(ref int value, int min, int max)
        {
            int normalized = Math.Max(min, Math.Min(max, value));
            if (normalized == value) return false;
            value = normalized;
            return true;
        }

        static bool NormalizeIds(ref List<string> values)
        {
            if (values == null) { values = new List<string>(); return true; }
            var unique = new HashSet<string>();
            return values.RemoveAll(value => string.IsNullOrWhiteSpace(value) || !unique.Add(value)) > 0;
        }

        static bool NormalizeClaims(ref List<int> values, int min, int max)
        {
            if (values == null) { values = new List<int>(); return true; }
            var unique = new HashSet<int>();
            return values.RemoveAll(value => value < min || value > max || !unique.Add(value)) > 0;
        }
    }
}
