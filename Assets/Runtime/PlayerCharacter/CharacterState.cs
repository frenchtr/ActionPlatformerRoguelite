using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CharacterState : ICharacterState
    {
        public CharacterState ParentState { get; private set; }

        public ICharacterState Parent => this.ParentState;

        internal void SetParent(CharacterState parent)
        {
            this.ParentState = parent;
        }

        public virtual void Enter(CharacterSimulationContext context)
        {
        }

        public abstract void Update(CharacterSimulationContext context, ref Vector3 velocity);

        public virtual void Exit(CharacterSimulationContext context)
        {
        }
    }
}
