using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Which bone-locked hand a grip belongs to.
    /// </summary>
    public enum HandSide
    {
        Left = 0,
        Right = 1,
    }

    /// <summary>
    /// Which hands an object occupies. Both still has one mesh.
    /// </summary>
    public enum WieldHands
    {
        Left = 0,
        Right = 1,
        Both = 2,
    }

    /// <summary>
    /// The grip child a held object resets under.
    /// Classes that share a mesh share a grip.
    /// </summary>
    public enum GripClass
    {
        Sword = 0,
        Shield = 1,
        Greatsword = 2,
        Bow = 3,
    }

    /// <summary>
    /// An object that can be placed in the left hand, the right hand, or both.
    /// The hand slot's matching grip child is the pose. This object resets to identity there.
    /// </summary>
    public sealed class Wieldable : MonoBehaviour
    {
        [SerializeField]
        private WieldHands hands;

        [SerializeField]
        private GripClass grip;

        [SerializeField]
        private HandSide mountHand;

        public WieldHands Hands => this.hands;

        public GripClass Grip => this.grip;

        /// <summary>
        /// The hand whose grip receives the mesh.
        /// Both still mounts once, on <see cref="mountHand"/>.
        /// </summary>
        public HandSide MountHand
        {
            get
            {
                if (this.hands == WieldHands.Left)
                {
                    return HandSide.Left;
                }

                if (this.hands == WieldHands.Right)
                {
                    return HandSide.Right;
                }

                return this.mountHand;
            }
        }

        internal void Configure(WieldHands wieldHands, GripClass gripClass, HandSide mountedOn)
        {
            this.hands = wieldHands;
            this.grip = gripClass;
            this.mountHand = mountedOn;
        }
    }
}
