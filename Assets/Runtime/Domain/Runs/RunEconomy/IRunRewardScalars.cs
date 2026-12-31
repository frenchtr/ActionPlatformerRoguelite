using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy
{
    /// <summary>
    /// Run-scoped multipliers for XP gain, gold gain, and shop list prices.
    /// Bases are 1; offerings apply additive modifiers (e.g. +0.15 → 1.15).
    /// </summary>
    public interface IRunRewardScalars
    {
        IStat XpGain { get; }

        IStat GoldGain { get; }

        IStat ShopPrice { get; }

        void Reset();
    }
}