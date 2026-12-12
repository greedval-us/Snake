using UnityEngine;

namespace SnakeWords
{
    internal static class GameAnalytics
    {
        public static void FirstWordCompleted(GameMode mode, int campaignLevel)
        {
            Log("first_word_completed", mode, campaignLevel, string.Empty, false);
        }

        public static void RunFailed(GameMode mode, int campaignLevel, string reason, bool boostActive)
        {
            Log("run_failed", mode, campaignLevel, reason, boostActive);
        }

        private static void Log(string eventName, GameMode mode, int campaignLevel, string reason, bool boostActive)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string gameMode = mode == GameMode.Levels ? "campaign" : mode.ToString().ToLowerInvariant();
            try
            {
                using var bridge = new AndroidJavaClass("com.alexgreed.snakewords.analytics.GameAnalyticsBridge");
                bridge.CallStatic("log", eventName, gameMode, mode == GameMode.Levels ? campaignLevel : 0, reason, boostActive);
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning($"Firebase Analytics could not log {eventName}: {error.Message}");
            }
#endif
        }
    }
}
