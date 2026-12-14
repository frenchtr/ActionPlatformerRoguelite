using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Side-view bow pose. The body stays on the locomotion clip. These weights and
    /// targets place the hands along the shot: the bow hand reaches out, and the
    /// string hand pulls back to the cheek.
    /// </summary>
    public static class BowAimPose
    {
        public const float LooseSeconds = 0.35f;
        public const float ReachShare = 0.72f;
        public const float NockShare = 0.28f;
        public const float AnchorLift = 0.1f;
        public const float AnchorBack = 0.06f;

        /// <summary>Share of the loose where the bow stays up after the string returns.</summary>
        public const float ReleaseHold = 0.72f;

        /// <summary>
        /// <paramref name="pose"/> blends locomotion arms into the hold.
        /// <paramref name="pull"/> slides the string hand from the nock to the cheek.
        /// </summary>
        public static void Weights(
            float raiseElapsed,
            float raiseWindow,
            float drawElapsed,
            float drawWindow,
            float looseRemaining,
            float looseWindow,
            bool drawing,
            bool loose,
            bool holding,
            out float pose,
            out float pull)
        {
            pose = 0f;
            pull = 0f;
            if (loose)
            {
                var window = looseWindow > CharacterAnimationPose.WeightSnap ? looseWindow : LooseSeconds;
                var along = Mathf.Clamp01(looseRemaining / window);
                var hold = Mathf.Clamp(ReleaseHold, 0.05f, 0.95f);
                pull = Mathf.Clamp01((along - hold) / (1f - hold));
                pose = Mathf.Clamp01(along / hold);
                return;
            }

            if (drawing)
            {
                pose = 1f;
                var window = drawWindow > CharacterAnimationPose.WeightSnap ? drawWindow : CharacterAnimationPose.WeightSnap;
                pull = Mathf.Clamp01(drawElapsed / window);
                return;
            }

            if (holding)
            {
                pose = 1f;
                return;
            }

            var raise = raiseWindow > CharacterAnimationPose.WeightSnap ? raiseWindow : CharacterAnimationPose.WeightSnap;
            pose = Mathf.Clamp01(raiseElapsed / raise);
        }

        public static void Targets(
            Vector3 bowShoulder,
            Vector3 drawShoulder,
            float bowReach,
            int facingSign,
            float pull,
            out Vector3 bowHand,
            out Vector3 drawHand)
        {
            var forward = facingSign < 0 ? Vector3.left : Vector3.right;
            var reach = Mathf.Max(0f, bowReach);
            bowHand = bowShoulder + (forward * (reach * ReachShare));
            var nock = bowHand - (forward * (reach * NockShare));
            var anchor = drawShoulder
                + (Vector3.up * (reach * AnchorLift))
                - (forward * (reach * AnchorBack));
            drawHand = Vector3.Lerp(nock, anchor, Mathf.Clamp01(pull));
        }
    }
}
