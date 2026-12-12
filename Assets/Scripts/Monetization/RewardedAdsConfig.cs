using UnityEngine;

namespace SnakeWords
{
    [CreateAssetMenu(fileName = "RewardedAdsConfig", menuName = "Snake Words/Rewarded Ads Config")]
    public sealed class RewardedAdsConfig : ScriptableObject
    {
        [Header("Ad placements")]
        [SerializeField, Tooltip("Enables ad entry points in a player build. A real provider is still required to display ads.")]
        bool enableAdsInPlayer;
        [SerializeField] bool enableRewardedRevive = true;
        [SerializeField] bool enableRewardedEnergy = true;
        [SerializeField] bool enableInterstitial = true;
        [SerializeField, Tooltip("Logical placement for the optional continue on the game-over screen.")]
        string rewardedRevivePlacement = AdPlacements.RewardedRevive;
        [SerializeField, Tooltip("Logical placement for an optional energy refill.")]
        string rewardedEnergyPlacement = AdPlacements.RewardedEnergy;
        [SerializeField, Tooltip("Logical placement used only when leaving a completed run result.")]
        string interstitialPlacement = AdPlacements.Interstitial;

        [Header("Provider configuration")]
        [SerializeField, Tooltip("LevelPlay Android app key. IDs alone do not enable a production provider.")]
        string appKey = string.Empty;
        [SerializeField, Tooltip("LevelPlay rewarded ad unit ID.")]
        string rewardedAdUnitId = string.Empty;
        [SerializeField, Tooltip("LevelPlay interstitial ad unit ID. Leave empty until the Android app is registered.")]
        string interstitialAdUnitId = string.Empty;
        [SerializeField, Min(2), Tooltip("Completed attempts between interstitial ads.")]
        int interstitialGamesInterval = 3;
        [SerializeField, Min(60), Tooltip("Minimum seconds between full-screen ads.")]
        float interstitialCooldownSeconds = 120f;
        [SerializeField, Min(60), Tooltip("Ad-free time after launching the game.")]
        float interstitialGraceSeconds = 120f;
        [SerializeField, Tooltip("Explicit Reward / Cancel / Error choices in the Unity Editor only.")]
        bool editorTestMode = true;

        public bool EnableAdsInPlayer => enableAdsInPlayer;
        public bool EnableRewardedRevive => enableRewardedRevive;
        public bool EnableRewardedEnergy => enableRewardedEnergy;
        public bool EnableInterstitial => enableInterstitial;
        public string RewardedRevivePlacement => AdPlacements.Normalize(rewardedRevivePlacement, AdPlacements.RewardedRevive);
        public string RewardedEnergyPlacement => AdPlacements.Normalize(rewardedEnergyPlacement, AdPlacements.RewardedEnergy);
        public string InterstitialPlacement => AdPlacements.Normalize(interstitialPlacement, AdPlacements.Interstitial);
        public string AppKey => appKey;
        public string RewardedAdUnitId => rewardedAdUnitId;
        public string InterstitialAdUnitId => interstitialAdUnitId;
        public int InterstitialGamesInterval => Mathf.Max(2, interstitialGamesInterval);
        public double InterstitialCooldownSeconds => Mathf.Max(60f, interstitialCooldownSeconds);
        public double InterstitialGraceSeconds => Mathf.Max(60f, interstitialGraceSeconds);
        public bool IsInterstitialConfigured => !string.IsNullOrWhiteSpace(appKey) && !string.IsNullOrWhiteSpace(interstitialAdUnitId);
        public bool EditorTestMode => editorTestMode;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(appKey) && !string.IsNullOrWhiteSpace(rewardedAdUnitId);
    }
}
