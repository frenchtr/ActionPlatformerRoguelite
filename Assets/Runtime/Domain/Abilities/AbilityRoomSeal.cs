using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Once seals the ability for the rest of the room. This is not attack suppression.
    /// </summary>
    public sealed class AbilityRoomSeal : MonoBehaviour
    {
        public bool Sealed { get; private set; }

        public void Seal()
        {
            this.Sealed = true;
        }

        public void Unseal()
        {
            this.Sealed = false;
        }
    }
}
