namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    /// <summary>
    /// Final damage-type layer. Untagged damage resolves to Physical.
    /// No type multipliers are authored yet, so the live value is unchanged.
    /// </summary>
    public static class DamageTypeLayer
    {
        public static float Apply(float amount, IDamageType type)
        {
            DamageTypes.Resolve(type);
            return amount;
        }
    }
}
