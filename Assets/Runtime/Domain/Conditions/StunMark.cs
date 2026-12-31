using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Stops an enemy from acting for a short duration. Enemy AI reads <see cref="IsStunned"/>
    /// through <c>EnemyActionGate</c> without consuming it, because several modules check it.
    /// </summary>
    public sealed class StunMark : MonoBehaviour
    {
        private float remaining;

        public bool IsStunned => this.remaining > 0f;

        public float Remaining => this.remaining;

        public static void Arm(GameObject host, float duration)
        {
            if (host == null || duration <= 0f)
            {
                return;
            }

            var mark = host.GetComponent<StunMark>();
            if (mark == null)
            {
                mark = host.AddComponent<StunMark>();
            }

            mark.remaining = Mathf.Max(mark.remaining, duration);
        }

        public static void Clear(GameObject host)
        {
            if (host == null)
            {
                return;
            }

            var mark = host.GetComponent<StunMark>();
            if (mark != null)
            {
                mark.remaining = 0f;
            }
        }

        public void Tick(float deltaTime)
        {
            if (this.remaining > 0f)
            {
                this.remaining = Mathf.Max(0f, this.remaining - Mathf.Max(0f, deltaTime));
            }
        }

        private void Update()
        {
            this.Tick(UnityEngine.Time.deltaTime);
        }
    }
}
