using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// The riposte follow-up replaces the normal swing clip. A missing riposte clip keeps the swing.
    /// </summary>
    public static class RiposteClipSelection
    {
        public static AnimationClip ForSwing(AnimationClip swing, AnimationClip riposte, bool playingRiposte)
        {
            if (playingRiposte && riposte != null)
            {
                return riposte;
            }

            return swing;
        }
    }
}
