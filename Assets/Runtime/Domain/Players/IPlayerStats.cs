using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Player-owned Might, Attack Power, Ability Power, and Ability Radius.
    /// </summary>
    public interface IPlayerStats
    {
        IStat Might { get; }

        IStat AttackPower { get; }

        IStat AbilityPower { get; }

        IStat AbilityRadius { get; }

        /// <summary>
        /// Player layer for one keyword. Creates the layer on first use.
        /// Base starts at 0. Flat, additive, and multiplicative terms use the settled stat order.
        /// </summary>
        IStat GetKeyword(IKeyword keyword);

        /// <summary>
        /// Scales a live keyword value: (base + flat) * (1 + additive) * multiplicative.
        /// </summary>
        float ScaleKeyword(IKeyword keyword, float baseValue);

        event Action Changed;
    }
}
