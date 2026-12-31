using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Maps a telegraphed verb onto the shared Mecanim pose. A charge uses the held dash
    /// while it is moving. A leap leaves the airborne blend to the motor. Other verbs
    /// play the swing across the time still left before impact, then the rest of the clip
    /// across the hit and recovery.
    /// </summary>
    public static class AiCharacterPose
    {
        public static void Apply(
            CombatMoveId move,
            AttackExecutionPhase phase,
            float phaseRemaining,
            float recoveryDuration,
            ref bool isSwinging,
            ref bool isDashing,
            ref SwingTiming timing)
        {
            if (phase == AttackExecutionPhase.Idle)
            {
                return;
            }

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
                        timing = SwingTiming.Approach(phaseRemaining);
                    }

                    return;
                case CombatMoveId.LeapSlam:
                    if (phase == AttackExecutionPhase.Telegraph)
                    {
                        isSwinging = true;
                        timing = SwingTiming.Approach(phaseRemaining);
                    }

                    return;
                default:
                    isSwinging = true;
                    timing = phase == AttackExecutionPhase.Telegraph
                        ? SwingTiming.Approach(phaseRemaining)
                        : SwingTiming.Follow(phaseRemaining + (phase == AttackExecutionPhase.Active ? recoveryDuration : 0f));
                    return;
            }
        }
    }
}
