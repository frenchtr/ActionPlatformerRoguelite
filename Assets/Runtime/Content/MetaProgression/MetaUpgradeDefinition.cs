using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression
{
    [CreateAssetMenu(
        fileName = "MetaUpgrade",
        menuName = "Action Platformer/Meta Progression/Upgrade")]
    public sealed class MetaUpgradeDefinition : ScriptableObject
    {
        [SerializeField]
        private string id;
        [SerializeField]
        private string displayName;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private int cost = 10;
        [SerializeField]
        private MetaUpgradeEffectType effectType;
        [SerializeField]
        private EffectTemplate[] effects;
        [SerializeField]
        private int amount = 25;
        [SerializeField]
        private RelicDefinition relic;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public int Cost => this.cost;

        public MetaUpgradeEffectType EffectType => this.effectType;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public void InvokeEffects(EffectSituation situation)
        {
            EffectTemplate.InvokeAll(this.effects, situation);
        }

        public int Amount => this.amount;

        public RelicDefinition Relic => this.relic;
    }
}
