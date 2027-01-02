using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics
{
    public interface IRelic
    {
        string Id { get; }
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }

        BoonRuleId Rule { get; }

        IReadOnlyList<EffectTemplate> Effects { get; }

        void OnAcquired(IRunHost host);
    }
}
