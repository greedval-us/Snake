using System;
using System.Collections.Generic;

namespace SnakeWords
{
    [Serializable]
    public sealed class LevelProgressData
    {
        public int level;
        public int bestStars;
    }

    [Serializable]
    public sealed class ProgressionData
    {
        public bool initialized;
        public int energy;
        public long energyRegenAnchorUtc;
        public long lastObservedUtc;
        public List<LevelProgressData> levels = new List<LevelProgressData>();
        public List<string> completedAttemptIds = new List<string>();
        public long seasonStartUtc;
        public int seasonXp;
        public List<int> claimedPassTiers = new List<int>();
        public int highestBadgeTier;
        public long dailyUtcDay;
        public int dailyGameXp;
        public int dailyWords;
        public int dailyCorrectLetters;
        public int dailyLevels;
        public List<int> claimedDailyTasks = new List<int>();
        public int rewardedAdsUsed;
        public List<string> rewardedAdRequestIds = new List<string>();
    }
}
