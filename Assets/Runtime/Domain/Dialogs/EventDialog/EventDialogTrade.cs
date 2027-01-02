using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs
{
    /// <summary>
    /// The two boons on a trade screen. Absent on every other dialog beat.
    /// </summary>
    public readonly struct EventDialogTrade
    {
        public const string DefaultPrompt = "Trade";

        public EventDialogTrade(
            Sprite sacrifice,
            string sacrificeName,
            Sprite replacement,
            string replacementName,
            string prompt)
            : this(
                sacrifice,
                sacrificeName,
                replacement,
                replacementName,
                prompt,
                default,
                default)
        {
        }

        public EventDialogTrade(
            Sprite sacrifice,
            string sacrificeName,
            Sprite replacement,
            string replacementName,
            string prompt,
            EventDialogTradeCopy sacrificeCopy,
            EventDialogTradeCopy replacementCopy)
        {
            this.Sacrifice = sacrifice;
            this.SacrificeName = sacrificeName ?? string.Empty;
            this.Replacement = replacement;
            this.ReplacementName = replacementName ?? string.Empty;
            this.Prompt = string.IsNullOrWhiteSpace(prompt) ? DefaultPrompt : prompt;
            this.SacrificeCopy = sacrificeCopy;
            this.ReplacementCopy = replacementCopy;
            this.IsShown = true;
        }

        public Sprite Sacrifice { get; }

        public string SacrificeName { get; }

        public Sprite Replacement { get; }

        public string ReplacementName { get; }

        public string Prompt { get; }

        public EventDialogTradeCopy SacrificeCopy { get; }

        public EventDialogTradeCopy ReplacementCopy { get; }

        public bool IsShown { get; }
    }

    /// <summary>
    /// Rank-aware card copy for one Trade plate.
    /// </summary>
    public readonly struct EventDialogTradeCopy
    {
        public EventDialogTradeCopy(
            bool showRarity,
            BoonRarity rarity,
            int rank,
            int rankCap,
            string description)
        {
            this.ShowRarity = showRarity;
            this.Rarity = rarity;
            this.Rank = rank < 1 ? 1 : rank;
            this.RankCap = rankCap;
            this.Description = description ?? string.Empty;
        }

        public bool ShowRarity { get; }

        public BoonRarity Rarity { get; }

        public int Rank { get; }

        public int RankCap { get; }

        public string Description { get; }

        public static EventDialogTradeCopy FromBoon(IBoon boon, int rank)
        {
            if (boon == null)
            {
                return default;
            }

            var shown = rank < 1 ? 1 : rank;
            return new EventDialogTradeCopy(
                true,
                boon.Rarity,
                shown,
                boon.RankCap,
                boon.DescribeRank(shown));
        }
    }
}
