using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat
{
    /// <summary>
    /// One follow-up swing after a guard break plays the riposte pose (APR-242).
    /// The window matches <see cref="GuardBreak.OpenSeconds"/>.
    /// </summary>
    public sealed class RiposteFollowUp
    {
        private float remaining;

        public bool IsArmed => this.remaining > 0f;

        public void Arm()
        {
            this.remaining = GuardBreak.OpenSeconds;
        }

        public void Tick(float deltaTime, bool pause)
        {
            if (pause || this.remaining <= 0f)
            {
                return;
            }

            this.remaining = Mathf.Max(0f, this.remaining - Mathf.Max(0f, deltaTime));
        }

        public bool Consume()
        {
            if (this.remaining <= 0f)
            {
                return false;
            }

            this.remaining = 0f;
            return true;
        }

        public void Clear()
        {
            this.remaining = 0f;
        }
    }
}
