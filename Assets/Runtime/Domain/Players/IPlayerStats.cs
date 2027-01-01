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

        event Action Changed;
    }
}
