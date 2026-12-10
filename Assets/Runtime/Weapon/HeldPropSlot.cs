using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Which bone-locked mount a held mesh belongs on.
    /// A weapon class that cannot share a grip adds a value and a new constrained transform.
    /// </summary>
    public enum HeldPropSlotId
    {
        Weapon = 0,
        Shield = 1,
    }

    /// <summary>
    /// A mount whose transform is locked to a character bone.
    /// Drop a mesh under it and reset that mesh to this transform.
    /// </summary>
    public sealed class HeldPropSlot : MonoBehaviour
    {
        [SerializeField]
        private HeldPropSlotId id;

        public HeldPropSlotId Id => this.id;

        internal void SetId(HeldPropSlotId slotId)
        {
            this.id = slotId;
        }
    }
}
