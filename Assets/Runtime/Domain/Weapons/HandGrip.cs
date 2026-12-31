using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// A pose under a hand slot. Its local transform is the offset for one weapon class.
    /// </summary>
    public sealed class HandGrip : MonoBehaviour
    {
        [SerializeField]
        private GripClass grip;

        public GripClass Grip => this.grip;

        internal void SetGrip(GripClass gripClass)
        {
            this.grip = gripClass;
        }
    }
}
