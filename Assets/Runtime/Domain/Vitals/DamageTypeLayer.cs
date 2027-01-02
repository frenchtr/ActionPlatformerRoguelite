namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    /// <summary>
    /// Final damage-type layer. Untagged damage is <see cref="DamageType.None"/>.
    /// No type multipliers are authored yet, so the live value is unchanged.
    /// </summary>
    public static class DamageTypeLayer
    {
        public static float Apply(float amount, IDamageType type)
        {
            return amount;
        }
    }
}
