using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.Hitstop
{
    /// <summary>
    /// Maps damage and defense signals to a <see cref="HitstopProfile"/>.
    /// Heavy enemy verbs and successful defense read as dramatic; light telegraphed hits stay notable.
    /// </summary>
    public static class HitstopClassifier
    {
        public static HitstopProfile Classify(DamagedSignal signal, IPlayerService playerService)
        {
            if (signal.Target == null || signal.Amount <= 0f)
            {
                return HitstopProfile.None;
            }

            var playerHealth = VitalsAccess.PlayerHealth(playerService);
            if (playerHealth != null && ReferenceEquals(signal.Target, playerHealth))
            {
                return ClassifyIncoming(signal.Source);
            }

            if (!IsPlayerAuthored(signal.Source, playerService))
            {
                return HitstopProfile.None;
            }

            return ResolveEnemyOutgoingProfile(signal.Target as Component);
        }

        public static HitstopProfile Classify(CombatImpactSignal signal, IPlayerService playerService)
        {
            if (signal.Kind == CombatImpactKind.None)
            {
                return HitstopProfile.None;
            }

            var playerHealth = VitalsAccess.PlayerHealth(playerService);
            if (playerHealth != null
                && signal.Target != null
                && !ReferenceEquals(signal.Target, playerHealth))
            {
                return HitstopProfile.None;
            }

            return signal.Kind switch
            {
                CombatImpactKind.TimedBlock => HitstopProfile.Dramatic,
                CombatImpactKind.ParryDeflect => HitstopProfile.Dramatic,
                _ => HitstopProfile.None,
            };
        }

        public static HitstopProfile Classify(AttackDeflectedSignal signal)
        {
            return signal.AttackSource != null
                ? HitstopProfile.Dramatic
                : HitstopProfile.None;
        }

        internal static HitstopProfile ClassifyIncoming(IDamageSource source)
        {
            if (source is IParryableAttack parryable && IsHeavyMove(parryable.MoveId))
            {
                return HitstopProfile.Dramatic;
            }

            // Melee slash and other light telegraphed hits.
            if (source is AICombatBehaviourBase)
            {
                return HitstopProfile.Notable;
            }

            return HitstopProfile.Notable;
        }

        internal static bool IsHeavyMove(CombatMoveId moveId)
        {
            return moveId is CombatMoveId.ChargeAttack
                or CombatMoveId.GroundSlam
                or CombatMoveId.LeapSlam
                or CombatMoveId.SlamBarrage
                or CombatMoveId.BeamAttack;
        }

        internal static HitstopProfile ResolveEnemyOutgoingProfile(Component target)
        {
            if (target == null)
            {
                return HitstopProfile.None;
            }

            if (target.GetComponentInParent<BossMarker>() != null
                || target.GetComponentInParent<IBoss>() != null
                || target.GetComponentInParent<EliteMarker>() != null)
            {
                return HitstopProfile.Notable;
            }

            if (target.GetComponentInParent<HealthBehaviour>() != null)
            {
                return HitstopProfile.Subtle;
            }

            return HitstopProfile.Subtle;
        }

        internal static bool IsPlayerAuthored(IDamageSource source, IPlayerService playerService)
        {
            if (source is not Component component)
            {
                return false;
            }

            var playerRoot = playerService?.Player?.Root;
            if (playerRoot == null)
            {
                return source is WeaponModule or DashContactDamageModule;
            }

            return component.transform == playerRoot
                || component.transform.IsChildOf(playerRoot);
        }
    }
}
