using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Clips played while the bow is equipped. Raise, draw, and loose are separate
    /// takes so the shot is not one frozen frame of a mismatched swing.
    /// </summary>
    public sealed class BowPresentation : MonoBehaviour
    {
        [SerializeField]
        private AnimationClip raiseClip;

        [SerializeField]
        private AnimationClip drawClip;

        [SerializeField]
        private AnimationClip looseClip;

        [SerializeField]
        private AnimationClip moveClip;

        public AnimationClip RaiseClip => this.raiseClip;

        public AnimationClip DrawClip => this.drawClip;

        public AnimationClip LooseClip => this.looseClip;

        public AnimationClip MoveClip => this.moveClip;
    }
}
