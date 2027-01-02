using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Live sources a card resolver reads: effects, stats, rank, and Ability outputs.
    /// </summary>
    public sealed class CardTextContext
    {
        public IReadOnlyList<EffectTemplate> Effects { get; set; }

        public IPlayerStats Stats { get; set; }

        public IRunHost Host { get; set; }

        public int Rank { get; set; } = 1;

        public IReadOnlyList<float> RankValues { get; set; }

        public AbilityScaling AbilityScaling { get; set; }

        public GameObject AbilityOwner { get; set; }

        public float AuthoredRadius { get; set; }

        public int BaseCount { get; set; }

        public IBoon Boon { get; set; }

        public static CardTextContext FromHost(IRunHost host, int rank = 1)
        {
            IPlayerStats stats = null;
            host?.TryGet(out stats);
            if (stats == null)
            {
                stats = Object.FindFirstObjectByType<PlayerStatGraphBehaviour>();
            }

            return new CardTextContext
            {
                Host = host,
                Stats = stats,
                Rank = rank < 1 ? 1 : rank,
                AbilityOwner = stats is Component component ? component.gameObject : null,
            };
        }
    }
}
