namespace SnakeWords
{
    /// <summary>Logical locations, independent of an advertising SDK or its ad unit IDs.</summary>
    public static class AdPlacements
    {
        public const string RewardedRevive = "revive_continue";
        public const string RewardedEnergy = "energy_refill";
        public const string Interstitial = "between_runs";

        internal static string Normalize(string placementName, string fallback) =>
            string.IsNullOrWhiteSpace(placementName) ? fallback : placementName.Trim();
    }
}
