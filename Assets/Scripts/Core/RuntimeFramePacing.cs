using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnakeWords
{
    /// <summary>Keep frames aligned with the display instead of forcing 60 on a 90 Hz phone.</summary>
    public static class RuntimeFramePacing
    {
        public static int MobileTarget(double refreshRate)
        {
            if (double.IsNaN(refreshRate) || double.IsInfinity(refreshRate) || refreshRate < 1d)
                return 60;
            // Round the reported 119.88/120.00 Hz family to its nominal rate.
            refreshRate = Math.Min(1000d, refreshRate);
            int native = (int)Math.Round(refreshRate);
            int divisor = Math.Max(1, (int)Math.Ceiling(native / 120d));
            // Do not request a fraction below the actual rate (e.g. 90.003 Hz):
            // mobile pacing can otherwise select an extra display interval.
            return (int)Math.Ceiling(refreshRate / divisor);
        }

        public static void Apply()
        {
            OnDemandRendering.renderFrameInterval = 1;
#if UNITY_EDITOR
            Application.targetFrameRate = 60;
#elif UNITY_ANDROID || UNITY_IOS
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = MobileTarget(Screen.currentResolution.refreshRateRatio.value);
#else
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#endif
        }
    }
}
