using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public abstract class CharacterCommandSource : MonoBehaviour
    {
        public abstract CharacterCommand Consume();
    }
}
