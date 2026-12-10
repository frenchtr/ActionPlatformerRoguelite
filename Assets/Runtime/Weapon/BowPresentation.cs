using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Clip played while the bow is equipped, in place of the melee swing.
    /// </summary>
    public sealed class BowPresentation : MonoBehaviour
    {
        [SerializeField]
        private AnimationClip looseClip;

        public AnimationClip LooseClip => this.looseClip;
    }
}
