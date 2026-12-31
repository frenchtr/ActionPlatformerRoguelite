using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Parry and block baselines for one weapon prefab.
    /// A parry range of zero cannot parry. A chip of one blocks nothing.
    /// </summary>
    public sealed class WeaponDefense : MonoBehaviour
    {
        [SerializeField]
        private float parryRange = 3.25f;

        [SerializeField]
        [Range(0f, 1f)]
        private float chipDamageFraction = 0.5f;

        public float ParryRange => this.parryRange;

        public float ChipDamageFraction => this.chipDamageFraction;

        public void SetParryRange(float value)
        {
            this.parryRange = Mathf.Max(0f, value);
        }

        public void SetChipDamageFraction(float value)
        {
            this.chipDamageFraction = Mathf.Clamp01(value);
        }
    }
}
