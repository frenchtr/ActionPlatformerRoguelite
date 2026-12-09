using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Reads the verbs on this body and forwards them to <see cref="CharacterAnimator"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AiCharacterPoseSource : MonoBehaviour, ICharacterActionPose
    {
        public void Contribute(ref bool isSwinging, ref bool isDashing, ref float swingWindow)
        {
            var verbs = this.GetComponents<AICombatBehaviourBase>();
            for (var i = 0; i < verbs.Length; i++)
            {
                verbs[i].ContributeActionPose(ref isSwinging, ref isDashing, ref swingWindow);
            }
        }
    }
}
