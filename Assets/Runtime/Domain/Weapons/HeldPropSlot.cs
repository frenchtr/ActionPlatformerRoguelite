using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// A mount locked to one hand bone.
    /// Grip children under it hold each weapon class. Drop a wieldable under the matching grip and reset it.
    /// </summary>
    public sealed class HeldPropSlot : MonoBehaviour
    {
        [SerializeField]
        private HandSide hand;

        public HandSide Hand => this.hand;

        internal void SetHand(HandSide side)
        {
            this.hand = side;
        }

        public HandGrip FindGrip(GripClass grip)
        {
            for (var i = 0; i < this.transform.childCount; i++)
            {
                var child = this.transform.GetChild(i);
                var handGrip = child.GetComponent<HandGrip>();
                if (handGrip != null && handGrip.Grip == grip)
                {
                    return handGrip;
                }
            }

            return null;
        }
    }
}
