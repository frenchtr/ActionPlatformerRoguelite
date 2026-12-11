using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Extra seconds added to the shared pre-impact window used by parry and timed block.
    /// Keen Guard remains the range scalar.
    /// </summary>
    public sealed class DefenseWindowGrace : MonoBehaviour
    {
        public const float MaxExtra = 0.2f;

        public static float Extra { get; private set; }

        private float extra;

        public float Seconds => this.extra;

        public void Add(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            this.extra = Mathf.Min(MaxExtra, this.extra + amount);
            Extra = this.extra;
        }

        public void ResetTuning()
        {
            this.extra = 0f;
            Extra = 0f;
        }

        private void OnEnable()
        {
            Extra = this.extra;
        }

        private void OnDisable()
        {
            if (Mathf.Approximately(Extra, this.extra))
            {
                Extra = 0f;
            }
        }
    }
}
