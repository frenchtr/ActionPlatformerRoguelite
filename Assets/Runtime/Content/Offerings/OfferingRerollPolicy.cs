using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Offerings
{
    /// <summary>
    /// Offerings-owned reroll budget for one draft. Additional grants, such as a meta upgrade, add on top of the base.
    /// </summary>
    [CreateAssetMenu(
        fileName = "OfferingRerollPolicy",
        menuName = "Action Platformer/Offerings/Reroll Policy")]
    public sealed class OfferingRerollPolicy : ScriptableObject
    {
        [SerializeField]
        private int baseRerollsPerOffering;

        public int BaseRerollsPerOffering => this.baseRerollsPerOffering;

        public int Resolve(int additionalPerOffering)
        {
            var baseCount = this.baseRerollsPerOffering < 0 ? 0 : this.baseRerollsPerOffering;
            var additional = additionalPerOffering < 0 ? 0 : additionalPerOffering;
            return baseCount + additional;
        }
    }
}
