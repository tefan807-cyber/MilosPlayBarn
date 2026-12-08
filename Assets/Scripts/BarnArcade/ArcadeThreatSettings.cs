using UnityEngine;

namespace PlayBarn
{
    public sealed class ArcadeThreatSettings : ScriptableObject
    {
        [Range(1.2f, 2f)] public float scareSeconds = 1.65f;
        [Range(0.2f, 0.5f)] public float switchBlackoutSeconds = 0.33f;
        [Min(0)] public float regainSeconds = 2.2f;
        [Min(0.1f)] public float patrolSpeed = 1.9f;
        [Min(0.1f)] public float chaseSpeed = 3.7f;
        [Min(0.1f)] public float retreatSpeed = 2.65f;
        [Min(0.1f)] public float retreatMetres = 5.5f;
        [Min(0.1f)] public float sightMetres = 19f;
        [Min(0.1f)] public float catchMetres = 1.2f;
        [Min(0.1f)] public float closeLineMetres = 5.5f;
        [Min(0.01f)] public float stepMetres = 0.72f;
        [Range(0, 1)] public float idleGain = 0.22f;
        [Range(0, 0.8f)] public float tellGain = 0.66f;
        [Range(0, 0.8f)] public float stepGain = 0.51f;
        [Min(0.1f)] public float clawFeedSeconds = 12f;
        [Min(0.1f)] public float clawOfficeSeconds = 5.5f;
        [Min(0.1f)] public float clawLightSeconds = 0.65f;
        [Min(0.1f)] public float clawResetSeconds = 13f;
        [Min(0.1f)] public float switchWatchSeconds = 1.35f;
        [Min(0)] public float firstAppearanceSeconds = 26f;
        [Min(0)] public float watchedStepMetres = 0.95f;
        [Min(0)] public float handRetreatMetres = 1.25f;
        [Range(0, 1)] public float clawInterference = 0.78f;
        [Range(0, 1)] public float switchInterference = 0.32f;
        [Min(0.05f)] public float switchInterferenceSeconds = 0.28f;
        [Min(1)] public float warningFlickerHz = 24f;
        [Min(0.01f)] public float switchLeverHitSeconds = 0.19f;
        [Min(0)] public float cameraLiftMetres = 0.64f;
        [Min(0)] public float cameraSideMetres = 0.39f;
        [Min(0.1f)] public float clawReengageMultiplier = 1.12f;
        [Min(0.1f)] public float flashlightBatterySeconds = 120f;
        [Min(0.01f)] public float flashlightRechargeRate = 0.35f;
        [Range(0.01f, 1f)] public float flashlightRestartFraction = 0.08f;

        private static ArcadeThreatSettings settings;

        internal static ArcadeThreatSettings Load()
        {
            if (settings == null)
                settings = Resources.Load<ArcadeThreatSettings>("BarnArcade/ArcadeThreatSettings") ??
                    CreateInstance<ArcadeThreatSettings>();
            return settings;
        }
    }
}
