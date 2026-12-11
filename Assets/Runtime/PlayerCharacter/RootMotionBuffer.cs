using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Collects animator root deltas for the motor. Implementing OnAnimatorMove
    /// stops Unity from writing the transform, so the kinematic motor stays the only mover.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class RootMotionBuffer : MonoBehaviour
    {
        private Animator animator;
        private Vector3 pending;

        private void Awake()
        {
            this.animator = this.GetComponent<Animator>();
        }

        private void OnAnimatorMove()
        {
            if (this.animator == null)
            {
                this.animator = this.GetComponent<Animator>();
            }

            if (this.animator == null)
            {
                return;
            }

            this.pending += this.animator.deltaPosition;
        }

        public Vector3 Consume()
        {
            var delta = this.pending;
            this.pending = Vector3.zero;
            return delta;
        }

        public void Clear()
        {
            this.pending = Vector3.zero;
        }
    }
}
