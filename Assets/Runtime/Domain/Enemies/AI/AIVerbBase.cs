using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Polymorphic base component for executable AI verbs. Works with both direct
    /// <c>GetComponent</c> verb actions and Blackboard-assigned verb slots such as
    /// <c>IdleVerb</c> and <c>PhaseTransitionVerb</c>.
    /// </summary>
    public abstract class AIVerbBase : MonoBehaviour, IAIVerb
    {
        [Header("Verb Policy")]
        [SerializeField]
        protected VerbFacingPolicy facingPolicy = VerbFacingPolicy.None;

        public VerbFacingPolicy FacingPolicy => this.facingPolicy;

        public abstract bool IsRunning { get; }

        public virtual bool CanActivate => this.isActiveAndEnabled && !this.IsRunning;

        public abstract bool TryBegin();

        public abstract void Cancel();
    }
}
