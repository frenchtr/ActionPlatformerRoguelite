namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense
{
    /// <summary>
    /// Resolves Attack damage against a post-deflect riposte vulnerability window (APR-146).
    /// </summary>
    public static class RiposteDamage
    {
        public const float DefaultMultiplier = 1.5f;

        public static float Resolve(
            float baseDamage,
            float riposteMultiplier,
            IRiposteVulnerable target,
            out bool wasRiposte)
        {
            wasRiposte = false;
            if (target == null || !target.TryConsumeRiposte())
            {
                return baseDamage;
            }

            wasRiposte = true;
            var multiplier = riposteMultiplier > 0f ? riposteMultiplier : DefaultMultiplier;
            return baseDamage * multiplier;
        }
    }
}
