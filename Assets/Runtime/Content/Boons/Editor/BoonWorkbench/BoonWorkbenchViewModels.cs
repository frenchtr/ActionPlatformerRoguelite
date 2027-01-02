using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Base for bindable view models. Raises per-property change events for UI Toolkit data binding.
    /// </summary>
    public abstract class BoonObservableObject : INotifyBindablePropertyChanged
    {
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }

            field = value;
            this.Notify(propertyName);
            return true;
        }

        protected void Notify([CallerMemberName] string propertyName = null)
        {
            this.propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(propertyName ?? string.Empty));
        }
    }

    public static class BoonWorkbenchKinds
    {
        public static string Label(BoonKind kind)
        {
            switch (kind)
            {
                case BoonKind.Relic:
                    return "Passive Boon";
                case BoonKind.AbilityUpgrade:
                    return "Ability Upgrade";
                case BoonKind.WeaponUpgrade:
                    return "Weapon Upgrade";
                case BoonKind.Evolve:
                    return "Evolution";
                case BoonKind.MaxHealth:
                    return "Max Health";
                default:
                    return "Stat Upgrade";
            }
        }
    }

    /// <summary>
    /// One binding row in the preview panel.
    /// </summary>
    public sealed class BoonBindingRowViewModel
    {
        public BoonBindingRowViewModel(string text, Color color)
        {
            this.Text = text;
            this.Color = color;
        }

        [CreateProperty]
        public string Text { get; }

        [CreateProperty]
        public Color Color { get; }
    }

    /// <summary>
    /// Card preview state for the selected Boon at one rank. Changing Rank recomputes the card text.
    /// </summary>
    public sealed class BoonPreviewViewModel : BoonObservableObject
    {
        private readonly Color inkColor;
        private readonly Color mutedColor;
        private readonly Color liveColor;
        private readonly Color badColor;

        private IBoon boon;
        private BoonPresentation presentation;
        private string displayName = string.Empty;
        private string description = string.Empty;
        private string flavor = string.Empty;
        private string rankLabel = string.Empty;
        private string rankText = string.Empty;
        private Color rarityColor = Color.white;
        private Sprite icon;
        private string rankCaption = string.Empty;
        private int maxRank = 1;
        private int rank = 1;
        private List<BoonBindingRowViewModel> bindings = new List<BoonBindingRowViewModel>();

        public BoonPreviewViewModel()
        {
            // Keep in sync with the colours in BoonWorkbench.uss.
            this.inkColor = new Color32(0xE8, 0xE8, 0xE8, 0xFF);
            this.mutedColor = new Color32(0x9C, 0x9C, 0x9C, 0xFF);
            this.liveColor = new Color32(0xF0, 0xC3, 0x6B, 0xFF);
            this.badColor = new Color32(0xFF, 0x7B, 0x72, 0xFF);
        }

        [CreateProperty]
        public string DisplayName
        {
            get => this.displayName;
            private set => this.Set(ref this.displayName, value ?? string.Empty);
        }

        [CreateProperty]
        public string Description
        {
            get => this.description;
            private set => this.Set(ref this.description, value ?? string.Empty);
        }

        [CreateProperty]
        public string Flavor
        {
            get => this.flavor;
            private set => this.Set(ref this.flavor, value ?? string.Empty);
        }

        [CreateProperty]
        public string RankLabel
        {
            get => this.rankLabel;
            private set => this.Set(ref this.rankLabel, value ?? string.Empty);
        }

        [CreateProperty]
        public string RankText
        {
            get => this.rankText;
            private set => this.Set(ref this.rankText, value ?? string.Empty);
        }

        [CreateProperty]
        public Color RarityColor
        {
            get => this.rarityColor;
            private set => this.Set(ref this.rarityColor, value);
        }

        [CreateProperty]
        public Sprite Icon
        {
            get => this.icon;
            private set => this.Set(ref this.icon, value);
        }

        [CreateProperty]
        public string RankCaption
        {
            get => this.rankCaption;
            private set => this.Set(ref this.rankCaption, value ?? string.Empty);
        }

        [CreateProperty]
        public int MaxRank
        {
            get => this.maxRank;
            private set => this.Set(ref this.maxRank, Mathf.Max(1, value));
        }

        [CreateProperty]
        public int Rank
        {
            get => this.rank;
            set
            {
                var clamped = Mathf.Clamp(value, 1, Mathf.Max(1, this.maxRank));
                if (!this.Set(ref this.rank, clamped))
                {
                    return;
                }

                this.Recalculate();
            }
        }

        [CreateProperty]
        public List<BoonBindingRowViewModel> Bindings
        {
            get => this.bindings;
            private set => this.Set(ref this.bindings, value ?? new List<BoonBindingRowViewModel>());
        }

        public void SetSource(IBoon source, BoonPresentation sourcePresentation, int preferredRank = 1)
        {
            this.boon = source;
            this.presentation = sourcePresentation;
            if (source == null)
            {
                this.Clear();
                return;
            }

            var preview = BoonWorkbenchPreview.For(source, preferredRank, sourcePresentation);
            this.Apply(preview);
        }

        public void Clear()
        {
            this.boon = null;
            this.presentation = null;
            this.MaxRank = 1;
            this.rank = 1;
            this.Notify(nameof(this.Rank));
            this.DisplayName = string.Empty;
            this.Description = string.Empty;
            this.Flavor = string.Empty;
            this.RankLabel = string.Empty;
            this.RankText = string.Empty;
            this.RankCaption = string.Empty;
            this.RarityColor = Color.white;
            this.Icon = null;
            this.Bindings = new List<BoonBindingRowViewModel>();
        }

        private void Recalculate()
        {
            if (this.boon == null)
            {
                return;
            }

            this.Apply(BoonWorkbenchPreview.For(this.boon, this.rank, this.presentation));
        }

        private void Apply(BoonPreview preview)
        {
            this.MaxRank = preview.PreviewMaxRank;
            if (this.rank != preview.Rank)
            {
                this.rank = preview.Rank;
                this.Notify(nameof(this.Rank));
            }

            this.DisplayName = preview.DisplayName;
            this.Description = preview.Description;
            this.Flavor = preview.Flavor;
            this.RankLabel = preview.RankLabel;
            this.RankText = preview.RankText;
            this.RarityColor = preview.RarityColor;
            this.Icon = preview.Icon;
            this.RankCaption = preview.Uncapped
                ? "Rank " + preview.Rank + " (uncapped, preview up to " + preview.PreviewMaxRank + ")"
                : "Rank " + preview.Rank + " of " + preview.RankCap;
            this.Bindings = this.CreateRows(preview);
        }

        private List<BoonBindingRowViewModel> CreateRows(BoonPreview preview)
        {
            var rows = new List<BoonBindingRowViewModel>();
            for (var i = 0; i < preview.Bindings.Count; i++)
            {
                var binding = preview.Bindings[i];
                var text = binding.Value + "  ·  " + binding.Source;
                if (!binding.Used)
                {
                    text += "  (not in text)";
                }

                var color = this.inkColor;
                if (!binding.Used)
                {
                    color = this.mutedColor;
                }
                else if (binding.NeedsLiveContext)
                {
                    color = this.liveColor;
                }
                else if (binding.Value == CardTextResolver.MissingValue)
                {
                    color = this.badColor;
                }

                rows.Add(new BoonBindingRowViewModel(text, color));
            }

            for (var i = 0; i < preview.UnboundPlaceholders.Count; i++)
            {
                rows.Add(new BoonBindingRowViewModel(
                    "Missing binding for placeholder " + preview.UnboundPlaceholders[i],
                    this.badColor));
            }

            if (rows.Count == 0)
            {
                rows.Add(new BoonBindingRowViewModel(
                    "No value bindings. The text is authored as-is.",
                    this.mutedColor));
            }

            return rows;
        }
    }

    /// <summary>
    /// One row in the Boon list.
    /// </summary>
    public sealed class BoonListItemViewModel
    {
        public BoonListItemViewModel(BoonWorkbenchEntry entry, string issueMark = "", string issueClass = "")
        {
            this.Entry = entry;
            this.DisplayName = entry.DisplayName ?? string.Empty;
            this.KindLabel = BoonWorkbenchVisuals.ListMeta(entry);
            this.RarityLabel = entry.Rarity.ToString();
            this.KindAndRarity = string.IsNullOrEmpty(this.KindLabel)
                ? this.RarityLabel
                : this.KindLabel + "  ·  " + this.RarityLabel;
            this.RarityColor = BoonRarityColors.For(entry.Rarity);
            this.Icon = entry.Presentation != null && entry.Presentation.Icon != null
                ? entry.Presentation.Icon
                : entry.Boon != null ? entry.Boon.Icon : null;
            this.Tooltip = entry.Path + "\nId: " + entry.Id;
            this.IssueMark = issueMark ?? string.Empty;
            this.IssueClass = issueClass ?? string.Empty;
        }

        public BoonWorkbenchEntry Entry { get; }

        [CreateProperty]
        public Sprite Icon { get; }

        [CreateProperty]
        public string DisplayName { get; }

        [CreateProperty]
        public string KindLabel { get; }

        [CreateProperty]
        public string RarityLabel { get; }

        [CreateProperty]
        public string KindAndRarity { get; }

        [CreateProperty]
        public Color RarityColor { get; }

        [CreateProperty]
        public string Tooltip { get; }

        [CreateProperty]
        public string IssueMark { get; }

        [CreateProperty]
        public string IssueClass { get; }
    }

    /// <summary>
    /// One row in the pool list on the Pools tab.
    /// </summary>
    public sealed class PoolListItemViewModel
    {
        public PoolListItemViewModel(BoonPoolRef pool, string meta)
        {
            this.Pool = pool;
            this.PoolName = pool != null && !string.IsNullOrEmpty(pool.Label)
                ? pool.Label
                : pool != null && pool.Provider != null ? pool.Provider.name : "Pool";
            this.Meta = meta ?? string.Empty;
            this.Tooltip = pool != null && pool.Provider != null
                ? UnityEditor.AssetDatabase.GetAssetPath(pool.Provider)
                : string.Empty;
        }

        public BoonPoolRef Pool { get; }

        [CreateProperty]
        public string PoolName { get; }

        [CreateProperty]
        public string Meta { get; }

        [CreateProperty]
        public string Tooltip { get; }
    }

    /// <summary>
    /// One Boon row on the Pools tab. Setting IsMember writes the pool membership.
    /// </summary>
    public sealed class PoolBoonRowViewModel : BoonObservableObject
    {
        private readonly Action<PoolBoonRowViewModel, bool> onToggle;
        private bool isMember;

        public PoolBoonRowViewModel(
            BoonWorkbenchEntry entry,
            bool isMember,
            Action<PoolBoonRowViewModel, bool> onToggle)
        {
            this.Entry = entry;
            this.onToggle = onToggle;
            this.isMember = isMember;
            this.DisplayName = entry.DisplayName ?? string.Empty;
            this.KindLabel = BoonWorkbenchVisuals.ListMeta(entry);
            this.RarityLabel = entry.Rarity.ToString();
            this.KindAndRarity = string.IsNullOrEmpty(this.KindLabel)
                ? this.RarityLabel
                : this.KindLabel + "  ·  " + this.RarityLabel;
            this.RarityColor = BoonRarityColors.For(entry.Rarity);
            this.Icon = entry.Presentation != null && entry.Presentation.Icon != null
                ? entry.Presentation.Icon
                : entry.Boon != null ? entry.Boon.Icon : null;
            this.Tooltip = entry.Path + "\nId: " + entry.Id;
        }

        public BoonWorkbenchEntry Entry { get; }

        [CreateProperty]
        public Sprite Icon { get; }

        [CreateProperty]
        public string DisplayName { get; }

        [CreateProperty]
        public string KindLabel { get; }

        [CreateProperty]
        public string RarityLabel { get; }

        [CreateProperty]
        public string KindAndRarity { get; }

        [CreateProperty]
        public Color RarityColor { get; }

        [CreateProperty]
        public string Tooltip { get; }

        [CreateProperty]
        public bool IsMember
        {
            get => this.isMember;
            set
            {
                if (!this.Set(ref this.isMember, value))
                {
                    return;
                }

                this.onToggle?.Invoke(this, value);
            }
        }

        public void RevertMember(bool value)
        {
            if (this.isMember == value)
            {
                return;
            }

            this.isMember = value;
            this.Notify(nameof(this.IsMember));
        }
    }

    /// <summary>
    /// Editable authoring fields for the selected pool on the Pools tab.
    /// Membership and weights stay on the dedicated member rows.
    /// </summary>
    public sealed class PoolAuthoringViewModel : BoonObservableObject
    {
        private string name = string.Empty;
        private string description = string.Empty;
        private BoonKind kind = BoonKind.StatUpgrade;
        private MetaProgressionService metaProgression;
        private bool showKind;
        private bool showMetaProgression;
        private bool hasPool;

        [CreateProperty]
        public string Name
        {
            get => this.name;
            set => this.Set(ref this.name, value ?? string.Empty);
        }

        [CreateProperty]
        public string Description
        {
            get => this.description;
            set => this.Set(ref this.description, value ?? string.Empty);
        }

        [CreateProperty]
        public BoonKind Kind
        {
            get => this.kind;
            set => this.Set(ref this.kind, value);
        }

        [CreateProperty]
        public MetaProgressionService MetaProgression
        {
            get => this.metaProgression;
            set => this.Set(ref this.metaProgression, value);
        }

        [CreateProperty]
        public bool ShowKind
        {
            get => this.showKind;
            set => this.Set(ref this.showKind, value);
        }

        [CreateProperty]
        public bool ShowMetaProgression
        {
            get => this.showMetaProgression;
            set => this.Set(ref this.showMetaProgression, value);
        }

        [CreateProperty]
        public bool HasPool
        {
            get => this.hasPool;
            set => this.Set(ref this.hasPool, value);
        }

        public void Clear()
        {
            this.Name = string.Empty;
            this.Description = string.Empty;
            this.Kind = BoonKind.StatUpgrade;
            this.MetaProgression = null;
            this.ShowKind = false;
            this.ShowMetaProgression = false;
            this.HasPool = false;
        }
    }

    /// <summary>
    /// Window chrome state: heading, status line, counters, the filtered Boon list, and the Pools tab.
    /// </summary>
    public sealed class BoonWorkbenchViewModel : BoonObservableObject
    {
        private string title = "Boon Workbench";
        private string subtitle = "Select a Boon";
        private string countText = string.Empty;
        private string statusText = string.Empty;
        private string validateAllText = "Validate All";
        private string filterSummary = string.Empty;
        private string dirtyText = string.Empty;
        private string saveLabel = "Save Boon";
        private string poolTitle = "Select a pool";
        private string poolSubtitle = string.Empty;
        private string poolCountText = string.Empty;
        private List<BoonListItemViewModel> items = new List<BoonListItemViewModel>();
        private List<PoolListItemViewModel> pools = new List<PoolListItemViewModel>();
        private List<PoolBoonRowViewModel> poolBoons = new List<PoolBoonRowViewModel>();

        public BoonWorkbenchViewModel()
        {
            this.Preview = new BoonPreviewViewModel();
            this.PoolAuthoring = new PoolAuthoringViewModel();
        }

        [CreateProperty]
        public BoonPreviewViewModel Preview { get; }

        [CreateProperty]
        public PoolAuthoringViewModel PoolAuthoring { get; }

        [CreateProperty]
        public string Title
        {
            get => this.title;
            set => this.Set(ref this.title, value ?? string.Empty);
        }

        [CreateProperty]
        public string Subtitle
        {
            get => this.subtitle;
            set => this.Set(ref this.subtitle, value ?? string.Empty);
        }

        [CreateProperty]
        public string CountText
        {
            get => this.countText;
            set => this.Set(ref this.countText, value ?? string.Empty);
        }

        [CreateProperty]
        public string StatusText
        {
            get => this.statusText;
            set => this.Set(ref this.statusText, value ?? string.Empty);
        }

        [CreateProperty]
        public string ValidateAllText
        {
            get => this.validateAllText;
            set => this.Set(ref this.validateAllText, value ?? string.Empty);
        }

        [CreateProperty]
        public string FilterSummary
        {
            get => this.filterSummary;
            set => this.Set(ref this.filterSummary, value ?? string.Empty);
        }

        [CreateProperty]
        public string DirtyText
        {
            get => this.dirtyText;
            set => this.Set(ref this.dirtyText, value ?? string.Empty);
        }

        [CreateProperty]
        public string SaveLabel
        {
            get => this.saveLabel;
            set => this.Set(ref this.saveLabel, value ?? string.Empty);
        }

        [CreateProperty]
        public List<BoonListItemViewModel> Items
        {
            get => this.items;
            set => this.Set(ref this.items, value ?? new List<BoonListItemViewModel>());
        }

        [CreateProperty]
        public List<PoolListItemViewModel> Pools
        {
            get => this.pools;
            set => this.Set(ref this.pools, value ?? new List<PoolListItemViewModel>());
        }

        [CreateProperty]
        public string PoolTitle
        {
            get => this.poolTitle;
            set => this.Set(ref this.poolTitle, value ?? string.Empty);
        }

        [CreateProperty]
        public string PoolSubtitle
        {
            get => this.poolSubtitle;
            set => this.Set(ref this.poolSubtitle, value ?? string.Empty);
        }

        [CreateProperty]
        public string PoolCountText
        {
            get => this.poolCountText;
            set => this.Set(ref this.poolCountText, value ?? string.Empty);
        }

        [CreateProperty]
        public List<PoolBoonRowViewModel> PoolBoons
        {
            get => this.poolBoons;
            set => this.Set(ref this.poolBoons, value ?? new List<PoolBoonRowViewModel>());
        }
    }

    /// <summary>
    /// State for the New Boon and Duplicate Boon dialog.
    /// </summary>
    public sealed class NewBoonDialogViewModel : BoonObservableObject
    {
        private string errorText = string.Empty;
        private string confirmLabel = "Create";

        [CreateProperty]
        public string ErrorText
        {
            get => this.errorText;
            set => this.Set(ref this.errorText, value ?? string.Empty);
        }

        [CreateProperty]
        public string ConfirmLabel
        {
            get => this.confirmLabel;
            set => this.Set(ref this.confirmLabel, value ?? string.Empty);
        }
    }
}
