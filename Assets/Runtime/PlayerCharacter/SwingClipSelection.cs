using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Picks the swing clip for a chain step. A missing later clip falls back to the first.
    /// </summary>
    public static class SwingClipSelection
    {
        public static AnimationClip ForChain(
            AnimationClip first,
            AnimationClip second,
            AnimationClip third,
            int step)
        {
            var chosen = step switch
            {
                1 => second,
                2 => third,
                _ => first,
            };

            return chosen != null ? chosen : first;
        }
    }
}
