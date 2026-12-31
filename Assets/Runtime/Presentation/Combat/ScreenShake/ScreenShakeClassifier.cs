using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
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

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Maps damage and defense-impact signals to attack kind + enemy tier for shake intensity.
    /// </summary>
    public static class ScreenShakeClassifier
    {
        public readonly struct Result
        {
            public Result(ScreenShakeAttackKind kind, ScreenShakeEnemyTier tier, float amount)
                : this(kind, tier, amount, Vector3.zero)
            {
            }

            public Result(
                ScreenShakeAttackKind kind,
                ScreenShakeEnemyTier tier,
                float amount,
                Vector3 direction)
            {
                this.Kind = kind;
                this.Tier = tier;
                this.Amount = amount;
                this.Direction = direction;
            }

            public ScreenShakeAttackKind Kind { get; }

            public ScreenShakeEnemyTier Tier { get; }

            public float Amount { get; }

            /// <summary>
            /// Unit axis the hit travels along, or zero when the kick stays a random sample.
            /// </summary>
            public Vector3 Direction { get; }

            public bool ShouldShake =>
                this.Kind != ScreenShakeAttackKind.None
                && this.Tier != ScreenShakeEnemyTier.None
                && this.Amount > 0f;
        }

        public static Result Classify(DamagedSignal signal, IPlayerService playerService)
        {
            if (signal.Target == null || signal.Amount <= 0f)
            {
                return default;
            }

            var playerHealth = VitalsAccess.PlayerHealth(playerService);
            if (playerHealth != null && ReferenceEquals(signal.Target, playerHealth))
            {
                var fromSource = ResolveEnemyTier(signal.Source as Component);
                return new Result(
                    ResolveIncomingKind(signal.Source),
                    fromSource != ScreenShakeEnemyTier.None
                        ? fromSource
                        : ScreenShakeEnemyTier.Normal,
                    signal.Amount,
                    ScreenShakeDirection.ForHit(signal.Source, signal.Target as Component));
            }

            if (!IsPlayerAuthored(signal.Source, playerService))
            {
                return default;
            }

            var targetTier = ResolveEnemyTier(signal.Target as Component);
            if (targetTier == ScreenShakeEnemyTier.None)
            {
                return default;
            }

            return new Result(
                ScreenShakeAttackKind.OutgoingHit,
                targetTier,
                signal.Amount,
                ScreenShakeDirection.ForHit(signal.Source, signal.Target as Component));
        }

        public static Result Classify(
            CombatImpactSignal signal,
            IPlayerService playerService,
            float parryReferenceAmount)
        {
            if (signal.Kind == CombatImpactKind.None || signal.Amount <= 0f)
            {
                return default;
            }

            var playerHealth = VitalsAccess.PlayerHealth(playerService);
            if (playerHealth != null
                && signal.Target != null
                && !ReferenceEquals(signal.Target, playerHealth))
            {
                return default;
            }

            var tier = ResolveEnemyTier(signal.Source as Component);
            if (tier == ScreenShakeEnemyTier.None)
            {
                tier = ScreenShakeEnemyTier.Normal;
            }

            var target = (signal.Target as Component) ?? playerHealth;
            var direction = ScreenShakeDirection.ForHit(signal.Source, target);
            return signal.Kind switch
            {
                CombatImpactKind.TimedBlock => new Result(
                    ScreenShakeAttackKind.TimedBlock,
                    tier,
                    signal.Amount,
                    direction),
                CombatImpactKind.ParryDeflect => new Result(
                    ScreenShakeAttackKind.ParryDeflect,
                    tier,
                    signal.Amount > 0f ? signal.Amount : Mathf.Max(0f, parryReferenceAmount),
                    direction),
                _ => default,
            };
        }

        public static Result Classify(
            AttackDeflectedSignal signal,
            float parryReferenceAmount)
        {
            if (signal.AttackSource == null || parryReferenceAmount <= 0f)
            {
                return default;
            }

            var tier = ResolveEnemyTier(signal.AttackSource);
            if (tier == ScreenShakeEnemyTier.None)
            {
                tier = ScreenShakeEnemyTier.Normal;
            }

            return new Result(
                ScreenShakeAttackKind.ParryDeflect,
                tier,
                parryReferenceAmount,
                ScreenShakeDirection.ForDeflect(signal));
        }

        internal static ScreenShakeAttackKind ResolveIncomingKind(IDamageSource source)
        {
            return source switch
            {
                AICombatBehaviourBase => ScreenShakeAttackKind.IncomingStrike,
                _ => ScreenShakeAttackKind.IncomingGeneric,
            };
        }

        internal static ScreenShakeEnemyTier ResolveEnemyTier(Component component)
        {
            if (component == null)
            {
                return ScreenShakeEnemyTier.None;
            }

            if (component.GetComponentInParent<BossMarker>() != null
                || component.GetComponentInParent<IBoss>() != null)
            {
                return ScreenShakeEnemyTier.Boss;
            }

            if (component.GetComponentInParent<EliteMarker>() != null)
            {
                return ScreenShakeEnemyTier.Elite;
            }

            // Damaging combatants that are not player/boss/elite count as normals.
            if (component.GetComponentInParent<HealthBehaviour>() != null)
            {
                return ScreenShakeEnemyTier.Normal;
            }

            return ScreenShakeEnemyTier.None;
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
