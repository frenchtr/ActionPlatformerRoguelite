using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Stats
{
    /// <summary>
    /// Inspector card for one <see cref="IStat"/>: value readout, modifier list, and add form.
    /// </summary>
    public sealed class StatElement : VisualElement
    {
        private readonly Label nameLabel;
        private readonly Label valueLabel;
        private readonly Label baseLabel;
        private readonly Label deltaLabel;
        private readonly Foldout modifiersFoldout;
        private readonly StatModifierListElement modifierList;
        private readonly AddStatModifierElement addModifier;
        private readonly Button clearButton;

        private IStat stat;
        private string displayName = "Stat";

        public StatElement()
        {
            this.AddToClassList("stat-element");

            var header = new VisualElement();
            header.AddToClassList("stat-element__header");

            this.nameLabel = new Label(this.displayName);
            this.nameLabel.AddToClassList("stat-element__name");

            this.valueLabel = new Label("—");
            this.valueLabel.AddToClassList("stat-element__value");

            this.baseLabel = new Label("Base —");
            this.baseLabel.AddToClassList("stat-element__base");

            this.deltaLabel = new Label();
            this.deltaLabel.AddToClassList("stat-element__delta");

            var values = new VisualElement();
            values.AddToClassList("stat-element__values");
            values.Add(this.valueLabel);
            values.Add(this.baseLabel);
            values.Add(this.deltaLabel);

            header.Add(this.nameLabel);
            header.Add(values);
            this.Add(header);

            this.modifiersFoldout = new Foldout { text = "Modifiers", value = true };
            this.modifiersFoldout.AddToClassList("stat-element__modifiers");

            this.modifierList = new StatModifierListElement();
            this.addModifier = new AddStatModifierElement();

            var clearRow = new VisualElement();
            clearRow.AddToClassList("stat-element__clear-row");
            this.clearButton = new Button(this.OnClearClicked) { text = "Clear" };
            this.clearButton.AddToClassList("stat-element__clear");
            clearRow.Add(this.clearButton);

            this.modifiersFoldout.Add(this.modifierList);
            this.modifiersFoldout.Add(this.addModifier);
            this.modifiersFoldout.Add(clearRow);
            this.Add(this.modifiersFoldout);

            this.RegisterCallback<DetachFromPanelEvent>(_ => this.Stat = null);
            this.Refresh();
        }

        public string DisplayName
        {
            get => this.displayName;
            set
            {
                this.displayName = value ?? "Stat";
                this.nameLabel.text = this.displayName;
            }
        }

        public object ModifierSource
        {
            get => this.addModifier.ModifierSource;
            set => this.addModifier.ModifierSource = value;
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

                if (this.stat != null)
                {
                    this.stat.Changed -= this.OnStatChanged;
                }

                this.stat = value;
                this.modifierList.Stat = value;
                this.addModifier.Stat = value;

                if (this.stat != null)
                {
                    this.stat.Changed += this.OnStatChanged;
                }

                this.Refresh();
            }
        }

        public void Refresh()
        {
            if (this.stat == null)
            {
                this.valueLabel.text = "—";
                this.baseLabel.text = "Base —";
                this.deltaLabel.style.display = DisplayStyle.None;
                this.modifiersFoldout.text = "Modifiers";
                this.modifierList.Stat = null;
                this.SetEnabled(false);
                return;
            }

            this.SetEnabled(true);

            var baseValue = this.stat.Base;
            var value = this.stat.Value;
            var delta = value - baseValue;

            this.valueLabel.text = value.ToString("0.##");
            this.baseLabel.text = $"Base {baseValue:0.##}";

            if (UnityEngine.Mathf.Abs(delta) > 0.0001f)
            {
                this.deltaLabel.text = $"{delta:+0.##;-0.##;0}";
                this.deltaLabel.style.display = DisplayStyle.Flex;
            }
            else
            {
                this.deltaLabel.style.display = DisplayStyle.None;
            }

            var count = this.stat.Modifiers.Count;
            this.modifiersFoldout.text = count > 0 ? $"Modifiers ({count})" : "Modifiers";
            this.modifierList.Refresh();
        }

        private void OnStatChanged()
        {
            this.Refresh();
        }

        private void OnClearClicked()
        {
            this.stat?.ClearModifiers();
        }
    }
}
