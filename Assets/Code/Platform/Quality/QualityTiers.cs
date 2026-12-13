using UnityEngine;

namespace Bubbling.Platform.Quality
{
    /// <summary>Applies a quality tier: its quality level (and so its URP asset) and its target frame rate.</summary>
    public static class QualityTiers
    {
        private const int StandardFrameRate = 60;
        private const int BatterySaverFrameRate = 30;

        /// <summary>The frame rate <paramref name="tier"/> asks for. Phones run at 30 fps unless told otherwise, so Boot always sets it.</summary>
        public static int TargetFrameRate(QualityTier tier)
        {
            return tier == QualityTier.BatterySaver ? BatterySaverFrameRate : StandardFrameRate;
        }

        /// <summary>Switches to <paramref name="tier"/>'s quality level and frame rate. Safe to call during play.</summary>
        public static void Apply(QualityTier tier)
        {
            QualitySettings.SetQualityLevel((int)tier, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate(tier);
        }
    }
}
