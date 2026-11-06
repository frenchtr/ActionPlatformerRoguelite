using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CharacterModule : MonoBehaviour
    {
        public abstract int Priority { get; }

        public virtual void BeforeUpdate(CharacterSimulationContext context)
        {
        }

        public virtual void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
        }

        public virtual void AfterUpdate(CharacterSimulationContext context)
        {
        }
    }
}
