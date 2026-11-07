using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CharacterModule : MonoBehaviour
    {
        public virtual void Register(CharacterStateMachine machine)
        {
        }
    }
}
