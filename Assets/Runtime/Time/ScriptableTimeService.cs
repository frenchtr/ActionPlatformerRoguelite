using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Humble ScriptableObject host for <see cref="TimeClock"/>. Forwards initialize and dispose.
    /// Contains no scale logic of its own.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Services/Time Service")]
    public sealed class ScriptableTimeService : ScriptableObject, ITimeService
    {
        private TimeClock gameplay;

        public TimeClock Gameplay => this.gameplay;

        public void Initialize()
        {
            if (this.gameplay != null)
            {
                return;
            }

            this.gameplay = new TimeClock();
            this.gameplay.Start();
        }

        public void Dispose()
        {
            this.gameplay?.Dispose();
            this.gameplay = null;
        }
    }
}
