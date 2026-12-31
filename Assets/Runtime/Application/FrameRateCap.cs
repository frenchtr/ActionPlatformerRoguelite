using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application
{
    /// <summary>
    /// Caps the player loop at 60 FPS. VSync stays off so the cap is independent of display refresh.
    /// Quantum Console <c>max-fps</c> can still override <see cref="UnityEngine.Application.targetFrameRate"/>
    /// in debug builds.
    /// </summary>
    public static class FrameRateCap
    {
        public const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            UnityEngine.Application.targetFrameRate = TargetFrameRate;
        }
    }
}
