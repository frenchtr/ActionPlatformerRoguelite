using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Maps a telegraphed verb onto the shared Mecanim pose. A charge uses the held dash
    /// while it is moving. A leap leaves the airborne blend to the motor. Other verbs
    /// play their swing across the telegraph so the strike lands as the hit begins.
    /// </summary>
    public static class AiCharacterPose
    {
        public static void Apply(
            CombatMoveId move,
            AttackExecutionPhase phase,
            float telegraphDuration,
            ref bool isSwinging,
            ref bool isDashing,
            ref float swingWindow)
        {
            if (phase == AttackExecutionPhase.Idle)
            {
                return;
            }

            var window = Mathf.Max(0.05f, telegraphDuration);
            switch (move)
            {
                case CombatMoveId.ChargeAttack:
                    if (phase == AttackExecutionPhase.Active)
                    {
                        isDashing = true;
                    }
                    else if (phase == AttackExecutionPhase.Telegraph)
                    {
                        isSwinging = true;
                        swingWindow = window;
                    }

                    return;
                case CombatMoveId.LeapSlam:
                    if (phase == AttackExecutionPhase.Telegraph)
                    {
                        isSwinging = true;
                        swingWindow = window;
                    }

                    return;
                default:
                    isSwinging = true;
                    swingWindow = window;
                    return;
            }
        }
    }
}
