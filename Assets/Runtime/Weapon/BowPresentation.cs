using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Clips played while the bow is equipped, in place of the melee swings.
    /// </summary>
    public sealed class BowPresentation : MonoBehaviour
    {
        [SerializeField]
        private AnimationClip looseClip;

        [SerializeField]
        private AnimationClip moveClip;

        public AnimationClip LooseClip => this.looseClip;

        public AnimationClip MoveClip => this.moveClip;
    }
}
