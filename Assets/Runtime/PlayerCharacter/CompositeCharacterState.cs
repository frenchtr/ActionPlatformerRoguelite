using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CompositeCharacterState : CharacterState
    {
        public CharacterState ActiveChild { get; private set; }

        public override void Enter(CharacterSimulationContext context)
        {
        }

        public override void Update(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.ActiveChild?.Update(context, ref velocity);
        }

        public override void Exit(CharacterSimulationContext context)
        {
            if (this.ActiveChild == null)
            {
                return;
            }

            this.ActiveChild.Exit(context);
            this.ActiveChild = null;
        }

        public virtual void EvaluateTransitions(CharacterSimulationContext context, ref Vector3 velocity)
        {
        }

        internal void EnterChild(CharacterState child, CharacterSimulationContext context)
        {
            this.ActiveChild = child;
            child.Enter(context);
        }

        internal void ClearActiveChild()
        {
            this.ActiveChild = null;
        }
    }
}
