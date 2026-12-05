using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// ScriptableObject bind point for the shared <see cref="TimeService"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Services/Time Service")]
    public sealed class ScriptableTimeService : ScriptableObject, ITimeService
    {
        private static ScriptableTimeService active;

        private TimeService impl;

        public static ScriptableTimeService Active => active;

        public float EffectiveScale => this.Impl.EffectiveScale;

        public bool IsPaused => this.Impl.IsPaused;

        private TimeService Impl => this.impl ??= new TimeService();

        private void OnEnable()
        {
            active = this;
        }

        private void OnDisable()
        {
            if (active == this)
            {
                active = null;
            }

            if (this.impl == null)
            {
                return;
            }

            this.impl.ClearScope(TimeScopeIds.UiPause);
            this.impl.ClearScope(TimeScopeIds.Hitstop);
            this.impl.ClearScope(TimeScopeIds.Debug);
            this.impl = null;
            UnityEngine.Time.timeScale = 1f;
        }

        public TimeScopeHandle BeginScope(string id, float scale, int priority)
        {
            return this.Impl.BeginScope(id, scale, priority);
        }

        public void ClearScope(string id)
        {
            this.Impl.ClearScope(id);
        }
    }
}
