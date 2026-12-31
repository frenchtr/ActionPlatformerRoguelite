namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// HUD-facing charge clock for an Ability gated by charges.
    /// </summary>
    public interface IAbilityCharges
    {
        int Charges { get; }

        int MaxCharges { get; }

        float RechargeRemaining { get; }

        float RechargeDuration { get; }

        /// <summary>
        /// 1 when every charge is ready, 0 just after a charge is spent, rising toward 1 as recharge elapses.
        /// </summary>
        float GetRechargeReadyPercentage();
    }
}
