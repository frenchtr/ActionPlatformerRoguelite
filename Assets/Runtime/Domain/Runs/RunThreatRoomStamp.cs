using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Threat multipliers for one loaded module, written when that module's inhabitants unlock.
    /// </summary>
    public sealed class RunThreatRoomStamp : MonoBehaviour
    {
        public float HealthMultiplier { get; private set; } = 1f;

        public float DamageMultiplier { get; private set; } = 1f;

        public bool Stamped { get; private set; }

        public void Set(float healthMultiplier, float damageMultiplier)
        {
            this.HealthMultiplier = healthMultiplier;
            this.DamageMultiplier = damageMultiplier;
            this.Stamped = true;

            var scales = this.GetComponentsInChildren<RunThreatScale>(true);
            for (var i = 0; i < scales.Length; i++)
            {
                scales[i].ApplyFromRoom();
            }
        }
    }
}
