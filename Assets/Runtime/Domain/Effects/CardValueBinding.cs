using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// One indexed placeholder binding. The number comes from the bound source, never from the text.
    /// </summary>
    [Serializable]
    public sealed class CardValueBinding
    {
        [SerializeField]
        private int index;

        [SerializeField]
        private CardBindingKind kind;

        [SerializeField]
        private int effectIndex;

        [SerializeField]
        private int slot;

        [SerializeField]
        private CardAbilityOutput abilityOutput;

        [SerializeField]
        private CardStatId stat;

        [SerializeField]
        private string format = "0.##";

        [SerializeField]
        private string icon;

        [SerializeField]
        private string color = "#F0D27A";

        [SerializeField]
        private bool absolute;

        public int Index => this.index;

        public CardBindingKind Kind => this.kind;

        public int EffectIndex => this.effectIndex;

        public int Slot => this.slot;

        public CardAbilityOutput AbilityOutput => this.abilityOutput;

        public CardStatId Stat => this.stat;

        public string Format => string.IsNullOrEmpty(this.format) ? "0.##" : this.format;

        public string Icon => this.icon ?? string.Empty;

        public string Color => this.color ?? string.Empty;

        public bool Absolute => this.absolute;

        public static CardValueBinding Effect(
            int index,
            int effectIndex,
            string format = "0.##",
            int slot = 0,
            bool absolute = false,
            string icon = null)
        {
            return new CardValueBinding
            {
                index = index,
                kind = CardBindingKind.Effect,
                effectIndex = effectIndex,
                slot = slot,
                format = format,
                absolute = absolute,
                icon = icon,
            };
        }

        public static CardValueBinding ForStat(
            int index,
            CardStatId stat,
            CardBindingKind kind = CardBindingKind.Stat,
            string format = "0.##",
            string icon = null)
        {
            return new CardValueBinding
            {
                index = index,
                kind = kind,
                stat = stat,
                format = format,
                icon = icon,
            };
        }

        public static CardValueBinding Ability(
            int index,
            CardAbilityOutput output,
            string format = "0.##",
            string icon = null)
        {
            return new CardValueBinding
            {
                index = index,
                kind = CardBindingKind.AbilityOutput,
                abilityOutput = output,
                format = format,
                icon = icon,
            };
        }

        public static CardValueBinding RankValue(
            int index,
            string format = "percent",
            string icon = null)
        {
            return new CardValueBinding
            {
                index = index,
                kind = CardBindingKind.RankValue,
                format = format,
                icon = icon,
            };
        }

        public static CardValueBinding ManaStrikeCost(int index, string format = "0.##")
        {
            return new CardValueBinding
            {
                index = index,
                kind = CardBindingKind.LiveManaStrikeCost,
                format = format,
            };
        }

        public static CardValueBinding RankNumber(int index)
        {
            return new CardValueBinding
            {
                index = index,
                kind = CardBindingKind.Rank,
                format = "integer",
                color = string.Empty,
            };
        }

        public CardValueBinding WithEffectIndex(int nextEffectIndex)
        {
            return new CardValueBinding
            {
                index = this.index,
                kind = this.kind,
                effectIndex = nextEffectIndex,
                slot = this.slot,
                abilityOutput = this.abilityOutput,
                stat = this.stat,
                format = this.format,
                icon = this.icon,
                color = this.color,
                absolute = this.absolute,
            };
        }
    }
}
