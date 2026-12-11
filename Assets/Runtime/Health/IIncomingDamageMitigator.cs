namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    /// <summary>
    /// Optional hit-path hook that can reduce or nullify incoming damage before it is applied.
    /// Registered mitigators run in registration order; the first that drives amount to &lt;= 0 stops the chain.
    /// </summary>
    public interface IIncomingDamageMitigator
    {
        /// <summary>
        /// Returns the amount that should actually be applied (may be zero for a full block).
        /// </summary>
        float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type);
    }
}
