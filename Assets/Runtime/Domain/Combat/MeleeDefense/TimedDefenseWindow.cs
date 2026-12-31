using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense
{
    /// <summary>
    /// Pure countdown window used by riposte vulnerability timing (no stamina).
    /// </summary>
    public sealed class TimedDefenseWindow
    {
        private float remaining;

        public bool IsOpen => this.remaining > 0f;

        public float Remaining => this.remaining;

        public void Open(float duration)
        {
            this.remaining = Mathf.Max(0f, duration);
        }

        public void Tick(float deltaTime)
        {
            if (this.remaining <= 0f || deltaTime <= 0f)
            {
                return;
            }

            this.remaining = Mathf.Max(0f, this.remaining - deltaTime);
        }

        public void Close()
        {
            this.remaining = 0f;
        }

        public bool TryConsume()
        {
            if (!this.IsOpen)
            {
                return false;
            }

            this.Close();
            return true;
        }
    }
}
