using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Pure timer for a periodic slash window.
    /// </summary>
    public sealed class SlashAttackScheduler
    {
        private float cooldownRemaining;
        private float activeRemaining;

        public bool IsActive => this.activeRemaining > 0f;
        public bool JustActivated { get; private set; }
        public bool JustDeactivated { get; private set; }

        public SlashAttackScheduler(float initialDelay = 0f)
        {
            this.cooldownRemaining = Mathf.Max(0f, initialDelay);
        }

        public void Tick(float deltaTime, float interval, float activeDuration)
        {
            this.JustActivated = false;
            this.JustDeactivated = false;

            var safeInterval = Mathf.Max(0.01f, interval);
            var safeDuration = Mathf.Max(0.01f, activeDuration);

            if (this.IsActive)
            {
                this.activeRemaining -= deltaTime;
                if (this.activeRemaining <= 0f)
                {
                    this.activeRemaining = 0f;
                    this.JustDeactivated = true;
                    this.cooldownRemaining = safeInterval;
                }

                return;
            }

            this.cooldownRemaining -= deltaTime;
            if (this.cooldownRemaining > 0f)
            {
                return;
            }

            this.activeRemaining = safeDuration;
            this.cooldownRemaining = 0f;
            this.JustActivated = true;
        }
    }
}
