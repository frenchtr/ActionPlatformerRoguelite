using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Marks one ability pipeline with the catalog id it represents.
    /// </summary>
    public sealed class SignatureAbilityIdentity : MonoBehaviour
    {
        [SerializeField]
        private string id;

        public string Id => this.id;

        public void Assign(string abilityId)
        {
            this.id = abilityId ?? string.Empty;
        }
    }
}
