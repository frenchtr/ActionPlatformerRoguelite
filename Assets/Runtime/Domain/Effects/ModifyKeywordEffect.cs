using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Adds a modifier to the player's layer for one keyword.
    /// </summary>
    public sealed class ModifyKeywordEffect : Effect
    {
        private readonly IKeyword keyword;
        private readonly ModifierStackingMode mode;
        private readonly float value;
        private readonly IModifierGroup group;

        public ModifyKeywordEffect(
            EffectPayload payload,
            IKeyword keyword,
            ModifierStackingMode mode,
            float value,
            IModifierGroup group)
            : base(payload)
        {
            this.keyword = keyword;
            this.mode = mode;
            this.value = value;
            this.group = group ?? new PriorityModifierGroup(0);
        }

        protected override void InvokeEffect()
        {
            if (this.keyword == null || this.value == 0f)
            {
                return;
            }

            var stats = this.Host.PlayerStats
                ?? this.Payload.Originator?.GetComponent<IPlayerStats>();
            var layer = stats?.GetKeyword(this.keyword);
            layer?.AddModifier(new StatModifier(this.group, this.mode, this.value, this.SourceObject));
        }
    }
}
