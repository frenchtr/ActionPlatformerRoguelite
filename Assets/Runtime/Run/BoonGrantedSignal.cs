using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public readonly struct BoonGrantedSignal
    {
        public string Id { get; init; }

        public string DisplayName { get; init; }

        public string Description { get; init; }

        public Sprite Icon { get; init; }

        public RunChoiceSource Source { get; init; }

        public bool ShowRarity { get; init; }

        public BoonRarity Rarity { get; init; }

        public int Rank { get; init; }

        public int RankCap { get; init; }
    }
}
