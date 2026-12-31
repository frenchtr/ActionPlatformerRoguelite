using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Slows the enemy's next swings for a duration. Tempo reads this without consuming it,
    /// because a swing samples tempo more than once.
    /// </summary>
    public sealed class ChillMark : MonoBehaviour
    {
        private float remaining;
        private float scale = 1f;

        public bool Active => this.remaining > 0f;

        public float Scale => this.Active ? this.scale : 1f;

        public static void Arm(GameObject host, float duration, float scale)
        {
            if (host == null || duration <= 0f)
            {
                return;
            }

            var mark = host.GetComponent<ChillMark>();
            if (mark == null)
            {
                mark = host.AddComponent<ChillMark>();
            }

            mark.remaining = Mathf.Max(mark.remaining, duration);
            mark.scale = scale > 1f ? scale : 1.4f;
        }

        public static void Clear(GameObject host)
        {
            if (host == null)
            {
                return;
            }

            var mark = host.GetComponent<ChillMark>();
            if (mark != null)
            {
                mark.remaining = 0f;
            }
        }

        private void Update()
        {
            if (this.remaining > 0f)
            {
                this.remaining = Mathf.Max(0f, this.remaining - UnityEngine.Time.deltaTime);
            }
        }
    }
}
