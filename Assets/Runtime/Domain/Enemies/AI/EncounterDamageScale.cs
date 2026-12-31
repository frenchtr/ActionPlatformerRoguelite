using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Encounter-depth damage factor applied on top of phase <c>DamageScale</c>.
    /// </summary>
    public sealed class EncounterDamageScale : MonoBehaviour
    {
        public float Multiplier { get; private set; } = 1f;

        public void SetMultiplier(float multiplier)
        {
            this.Multiplier = Mathf.Max(0f, multiplier);
        }

        public static float Of(Component host)
        {
            if (host == null)
            {
                return 1f;
            }

            var scale = host.GetComponentInParent<EncounterDamageScale>();
            return scale != null ? scale.Multiplier : 1f;
        }
    }
}
