using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
{
    /// <summary>
    /// Tunable placeholders for
    /// <c>force = attackBase * enemyTierScalar * (damage / referenceDamage)</c>.
    /// </summary>
    [Serializable]
    public sealed class ScreenShakeIntensitySettings
    {
        [Header("Attack bases")]
        public float IncomingContactBase = 0.85f;

        public float IncomingStrikeBase = 1f;

        public float IncomingGenericBase = 0.9f;

        public float OutgoingHitBase = 0.45f;

        [Header("Enemy tier scalars (Boss > Elite > Normal)")]
        public float BossTierScalar = 1f;

        public float EliteTierScalar = 0.65f;

        public float NormalTierScalar = 0.35f;

        [Header("Damage scaling")]
        public float ReferenceDamage = 20f;

        public float MinForce = 0.05f;

        public float MaxForce = 1.5f;

        public float ResolveAttackBase(ScreenShakeAttackKind kind)
        {
            return kind switch
            {
                ScreenShakeAttackKind.IncomingContact => this.IncomingContactBase,
                ScreenShakeAttackKind.IncomingStrike => this.IncomingStrikeBase,
                ScreenShakeAttackKind.IncomingGeneric => this.IncomingGenericBase,
                ScreenShakeAttackKind.OutgoingHit => this.OutgoingHitBase,
                _ => 0f,
            };
        }

        public float ResolveTierScalar(ScreenShakeEnemyTier tier)
        {
            return tier switch
            {
                ScreenShakeEnemyTier.Boss => this.BossTierScalar,
                ScreenShakeEnemyTier.Elite => this.EliteTierScalar,
                ScreenShakeEnemyTier.Normal => this.NormalTierScalar,
                _ => 0f,
            };
        }
    }
}
