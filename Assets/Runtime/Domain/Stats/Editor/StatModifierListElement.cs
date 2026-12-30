using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Stats
{
    /// <summary>
    /// Renders an <see cref="IStat"/>'s modifiers with remove actions.
    /// Rebuilds rows only when the modifier set identity changes.
    /// </summary>
    public sealed class StatModifierListElement : VisualElement
    {
        private readonly VisualElement list;
        private readonly Label emptyLabel;
        private readonly List<StatModifier> renderedModifiers = new();

        private IStat stat;

        public StatModifierListElement()
        {
            this.AddToClassList("stat-modifier-list");

            this.emptyLabel = new Label("No modifiers");
            this.emptyLabel.AddToClassList("stat-modifier-list__empty");

            this.list = new VisualElement();
            this.list.AddToClassList("stat-modifier-list__items");

            this.Add(this.emptyLabel);
            this.Add(this.list);
            this.Refresh();
        }

        public IStat Stat
        {
            get => this.stat;
            set
            {
                if (ReferenceEquals(this.stat, value))
                {
                    return;
                }

                this.stat = value;
                this.renderedModifiers.Clear();
                this.Refresh();
            }
        }

        public void Refresh()
        {
            if (this.stat == null)
            {
                this.renderedModifiers.Clear();
                this.list.Clear();
                this.emptyLabel.style.display = DisplayStyle.Flex;
                return;
            }

            IReadOnlyList<StatModifier> modifiers = this.stat.Modifiers;
            if (!this.HasModifierSetChanged(modifiers))
            {
                return;
            }

            this.renderedModifiers.Clear();
            this.list.Clear();

            if (modifiers.Count == 0)
            {
                this.emptyLabel.style.display = DisplayStyle.Flex;
                return;
            }

            this.emptyLabel.style.display = DisplayStyle.None;

            for (var i = 0; i < modifiers.Count; i++)
            {
                var modifier = modifiers[i];
                this.renderedModifiers.Add(modifier);
                this.list.Add(this.CreateRow(modifier));
            }
        }

        private bool HasModifierSetChanged(IReadOnlyList<StatModifier> modifiers)
        {
            if (modifiers.Count != this.renderedModifiers.Count)
            {
                return true;
            }

            for (var i = 0; i < modifiers.Count; i++)
            {
                if (!ReferenceEquals(modifiers[i], this.renderedModifiers[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private VisualElement CreateRow(StatModifier modifier)
        {
            var row = new VisualElement();
            row.AddToClassList("stat-modifier-row");

            var modeBadge = new Label(FormatModeBadge(modifier.Mode));
            modeBadge.AddToClassList("stat-modifier-row__mode");
            modeBadge.AddToClassList(GetModeClass(modifier.Mode));

            var valueLabel = new Label(FormatValue(modifier.Mode, modifier.Value));
            valueLabel.AddToClassList("stat-modifier-row__value");

            var priorityLabel = new Label($"P{modifier.Group.Priority}");
            priorityLabel.AddToClassList("stat-modifier-row__priority");

            var removeButton = new Button(() => this.stat?.RemoveModifier(modifier))
            {
                text = "Remove",
            };
            removeButton.AddToClassList("stat-modifier-row__remove");

            row.Add(modeBadge);
            row.Add(valueLabel);
            row.Add(priorityLabel);
            row.Add(removeButton);
            return row;
        }

        private static string FormatModeBadge(ModifierStackingMode mode)
        {
            return mode switch
            {
                ModifierStackingMode.Additive => "ADD",
                ModifierStackingMode.PercentAdditive => "%ADD",
                ModifierStackingMode.Multiplicative => "MULT",
                ModifierStackingMode.Override => "OVR",
                _ => mode.ToString(),
            };
        }

        private static string GetModeClass(ModifierStackingMode mode)
        {
            return mode switch
            {
                ModifierStackingMode.Additive => "stat-modifier-row__mode--additive",
                ModifierStackingMode.PercentAdditive => "stat-modifier-row__mode--percent",
                ModifierStackingMode.Multiplicative => "stat-modifier-row__mode--mult",
                ModifierStackingMode.Override => "stat-modifier-row__mode--override",
                _ => string.Empty,
            };
        }

        private static string FormatValue(ModifierStackingMode mode, float value)
        {
            return mode switch
            {
                ModifierStackingMode.PercentAdditive => $"{value:+0.##%;-0.##%;0%}",
                ModifierStackingMode.Multiplicative => $"×{value:0.##}",
                ModifierStackingMode.Override => $"={value:0.##}",
                _ => $"{value:+0.##;-0.##;0}",
            };
        }
    }
}
