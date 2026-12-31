using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Stats
{
    /// <summary>
    /// Compact form to add a debug <see cref="StatModifier"/> to a bound <see cref="IStat"/>.
    /// </summary>
    public sealed class AddStatModifierElement : VisualElement
    {
        private readonly EnumField modeField;
        private readonly FloatField valueField;
        private readonly IntegerField priorityField;
        private readonly Button addButton;
        private readonly Label valueHint;

        private IStat stat;
        private object modifierSource;

        public AddStatModifierElement()
        {
            this.AddToClassList("add-stat-modifier");

            this.modeField = new EnumField("Mode", ModifierStackingMode.Additive);
            this.modeField.AddToClassList("add-stat-modifier__mode");

            this.valueField = new FloatField("Value") { value = 10f };
            this.valueField.AddToClassList("add-stat-modifier__value");

            this.valueHint = new Label();
            this.valueHint.AddToClassList("add-stat-modifier__hint");

            this.priorityField = new IntegerField("Priority") { value = 0 };
            this.priorityField.AddToClassList("add-stat-modifier__priority");

            this.addButton = new Button(this.OnAddClicked) { text = "Add" };
            this.addButton.AddToClassList("add-stat-modifier__add");

            var row = new VisualElement();
            row.AddToClassList("add-stat-modifier__row");
            row.Add(this.modeField);
            row.Add(this.valueField);
            row.Add(this.priorityField);
            row.Add(this.addButton);

            this.Add(row);
            this.Add(this.valueHint);

            this.modeField.RegisterValueChangedCallback(_ => this.UpdateValueHint());
            this.UpdateValueHint();
        }

        public IStat Stat
        {
            get => this.stat;
            set => this.stat = value;
        }

        public object ModifierSource
        {
            get => this.modifierSource;
            set => this.modifierSource = value;
        }

        private void OnAddClicked()
        {
            if (this.stat == null)
            {
                return;
            }

            var mode = (ModifierStackingMode)this.modeField.value;
            var modifier = new StatModifier(
                new DebugModifierGroup { Priority = this.priorityField.value },
                mode,
                this.valueField.value,
                this.modifierSource);

            this.stat.AddModifier(modifier);
        }

        private void UpdateValueHint()
        {
            var mode = (ModifierStackingMode)this.modeField.value;
            this.valueHint.text = mode switch
            {
                ModifierStackingMode.PercentAdditive => "Use fractions (0.1 = +10%).",
                ModifierStackingMode.Multiplicative => "Use factors (1.1 = ×1.1).",
                ModifierStackingMode.Override => "Replaces the running value for this group.",
                _ => "Flat addition to the running value.",
            };
        }
    }
}
