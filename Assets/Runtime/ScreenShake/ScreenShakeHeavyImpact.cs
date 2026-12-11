using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
{
    /// <summary>
    /// Boss slam detonations get a dedicated impulse, including when the slam misses.
    /// </summary>
    public static class ScreenShakeHeavyImpact
    {
        public static bool IsSlam(CombatMoveId moveId)
        {
            return moveId == CombatMoveId.GroundSlam
                || moveId == CombatMoveId.LeapSlam
                || moveId == CombatMoveId.SlamBarrage;
        }

        public static bool ShouldShake(EnemyAttackPhaseSignal signal)
        {
            return signal.Phase == AttackExecutionPhase.Active
                && IsSlam(signal.MoveId)
                && ScreenShakeClassifier.ResolveEnemyTier(signal.Source) == ScreenShakeEnemyTier.Boss;
        }
    }
}
