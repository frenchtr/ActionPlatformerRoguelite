using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Pure intensity math for hit screen shake.
    /// </summary>
    public static class ScreenShakeIntensity
    {
        public static float ComputeForce(
            ScreenShakeAttackKind kind,
            ScreenShakeEnemyTier tier,
            float damageAmount,
            ScreenShakeIntensitySettings settings)
        {
            if (settings == null
                || kind == ScreenShakeAttackKind.None
                || tier == ScreenShakeEnemyTier.None)
            {
                return 0f;
            }

            var attackBase = settings.ResolveAttackBase(kind);
            var tierScalar = settings.ResolveTierScalar(tier);
            if (attackBase <= 0f || tierScalar <= 0f || damageAmount <= 0f)
            {
                return 0f;
            }

            var reference = Mathf.Max(0.0001f, settings.ReferenceDamage);
            var raw = attackBase * tierScalar * (damageAmount / reference);
            if (raw < settings.MinForce)
            {
                return 0f;
            }

            return Mathf.Min(raw, Mathf.Max(settings.MinForce, settings.MaxForce));
        }
    }
}
