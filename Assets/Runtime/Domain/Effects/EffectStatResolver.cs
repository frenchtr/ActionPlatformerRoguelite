using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Resolves an <see cref="EffectStatTarget"/> from the typed effect host.
    /// Target resolution lives in the Effects module.
    /// </summary>
    public static class EffectStatResolver
    {
        public static IStat ResolveStat(IEffectHost host, EffectStatTarget target)
        {
            if (host == null)
            {
                return null;
            }

            switch (target)
            {
                case EffectStatTarget.MoveSpeed:
                    return host.MoveSpeedOwner?.MoveSpeed;
                case EffectStatTarget.MaximumHealth:
                    return host.Health?.Maximum;
                case EffectStatTarget.AttackPower:
                    return WritableStat(host.PlayerStats?.AttackPower)
                        ?? WritableStat(host.WeaponLoadout?.Damage);
                case EffectStatTarget.MaximumMana:
                    return host.Mana?.Maximum;
                case EffectStatTarget.AbilityPower:
                    return WritableStat(host.PlayerStats?.AbilityPower)
                        ?? WritableStat(host.AbilityLoadout?.Damage);
                case EffectStatTarget.AbilityRadius:
                    return WritableStat(host.PlayerStats?.AbilityRadius)
                        ?? WritableStat(host.AbilityLoadout?.Radius);
                case EffectStatTarget.XpGainMultiplier:
                    return host.RewardScalars?.XpGain;
                case EffectStatTarget.GoldGainMultiplier:
                    return host.RewardScalars?.GoldGain;
                case EffectStatTarget.ShopPriceMultiplier:
                    return host.RewardScalars?.ShopPrice;
                default:
                    return null;
            }
        }

        private static IStat WritableStat(IStat stat)
        {
            return stat is StatView ? null : stat;
        }
    }
}
