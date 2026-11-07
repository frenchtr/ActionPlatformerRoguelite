using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public abstract class AbilityDefinition : ScriptableObject, IAbility
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private float cooldown = 1f;

        public string Id => string.IsNullOrWhiteSpace(this.id) ? this.name : this.id;

        public float Cooldown => Mathf.Max(0f, this.cooldown);

        public abstract AbilityCastResult TryCast(in AbilityCastContext context);
    }
}
