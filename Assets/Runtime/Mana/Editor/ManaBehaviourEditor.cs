using TravisRFrench.ActionPlatformerRoguelite.Editor.Core;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Mana
{
    [CustomEditor(typeof(ManaBehaviour))]
    public sealed class ManaBehaviourEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Assets/Runtime/Mana/Editor/ManaBehaviourEditor.uxml";

        private VisualElement root;
        private HelpBox playModeHelp;
        private VisualElement actions;
        private VisualElement statsSection;
        private ProgressBar manaBar;
        private FloatField amountField;
        private Button spendButton;
        private Button restoreButton;
        private Button resetButton;
        private StatElement maximumStatElement;
        private StatElement currentStatElement;

        private IMana boundMana;
        private IStat boundCurrent;
        private IStat boundMaximum;

        public override VisualElement CreateInspectorGUI()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            this.root = visualTree.CloneTree();

            var scriptField = new PropertyField(this.serializedObject.FindProperty("m_Script"));
            scriptField.SetEnabled(false);
            this.root.Q<VisualElement>("script-field").Add(scriptField);

            var configFields = this.root.Q<VisualElement>("config-fields");
            configFields.Add(new PropertyField(this.serializedObject.FindProperty("baseMaximum")));
            configFields.Add(new PropertyField(this.serializedObject.FindProperty("signalBus")));
            this.root.Bind(this.serializedObject);

            this.playModeHelp = this.root.Q<HelpBox>("play-mode-help");
            this.actions = this.root.Q<VisualElement>("actions");
            this.statsSection = this.root.Q<VisualElement>("stats");
            this.manaBar = this.root.Q<ProgressBar>("mana-bar");
            this.amountField = this.root.Q<FloatField>("amount-field");
            this.spendButton = this.root.Q<Button>("spend-button");
            this.restoreButton = this.root.Q<Button>("restore-button");
            this.resetButton = this.root.Q<Button>("reset-button");

            this.maximumStatElement = new StatElement
            {
                DisplayName = "Maximum",
                ModifierSource = this,
            };
            this.currentStatElement = new StatElement
            {
                DisplayName = "Current",
                ModifierSource = this,
            };

            var statCards = this.root.Q<VisualElement>("stat-cards");
            statCards.Add(this.maximumStatElement);
            statCards.Add(this.currentStatElement);

            this.spendButton.clicked += this.OnSpendClicked;
            this.restoreButton.clicked += this.OnRestoreClicked;
            this.resetButton.clicked += this.OnResetClicked;

            EditorApplication.playModeStateChanged += this.OnPlayModeStateChanged;
            this.root.TrackSerializedObjectValue(this.serializedObject, _ => this.RefreshInspector());
            this.RefreshInspector();
            ButtonAttributeDrawer.AppendButtons(this.root, this.targets);
            return this.root;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= this.OnPlayModeStateChanged;
            this.UnbindLiveMana();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            this.RefreshInspector();
        }

        private void OnSpendClicked()
        {
            this.boundMana?.Spend(null, this.amountField.value);
        }

        private void OnRestoreClicked()
        {
            this.boundMana?.Restore(null, this.amountField.value);
        }

        private void OnResetClicked()
        {
            this.boundMana?.Reset();
        }

        private void RefreshInspector()
        {
            if (this.root == null)
            {
                return;
            }

            this.SyncLiveBinding();

            var hasLiveMana = this.boundMana != null;
            this.playModeHelp.style.display = hasLiveMana ? DisplayStyle.None : DisplayStyle.Flex;
            this.actions.style.display = hasLiveMana ? DisplayStyle.Flex : DisplayStyle.None;
            this.statsSection.style.display = hasLiveMana ? DisplayStyle.Flex : DisplayStyle.None;

            float current;
            float maximum;

            if (hasLiveMana)
            {
                current = this.boundCurrent.Value;
                maximum = this.boundMaximum.Value;
            }
            else
            {
                this.serializedObject.Update();
                maximum = this.serializedObject.FindProperty("baseMaximum").floatValue;
                current = maximum;
            }

            this.manaBar.lowValue = 0f;
            this.manaBar.highValue = Mathf.Max(maximum, 0.0001f);
            this.manaBar.value = Mathf.Clamp(current, 0f, this.manaBar.highValue);
            this.manaBar.title = $"{current:0.#} / {maximum:0.#}";
        }

        private void SyncLiveBinding()
        {
            if (!Application.isPlaying || this.target is not ManaBehaviour behaviour)
            {
                this.UnbindLiveMana();
                return;
            }

            var mana = behaviour.Mana;
            if (mana == null)
            {
                this.UnbindLiveMana();
                return;
            }

            if (ReferenceEquals(this.boundMana, mana))
            {
                return;
            }

            this.UnbindLiveMana();
            this.boundMana = mana;
            this.boundCurrent = mana.Current;
            this.boundMaximum = mana.Maximum;
            this.boundCurrent.Changed += this.OnLiveStatChanged;
            this.boundMaximum.Changed += this.OnLiveStatChanged;

            this.maximumStatElement.Stat = this.boundMaximum;
            this.currentStatElement.Stat = this.boundCurrent;
        }

        private void UnbindLiveMana()
        {
            if (this.boundCurrent != null)
            {
                this.boundCurrent.Changed -= this.OnLiveStatChanged;
            }

            if (this.boundMaximum != null)
            {
                this.boundMaximum.Changed -= this.OnLiveStatChanged;
            }

            this.boundMana = null;
            this.boundCurrent = null;
            this.boundMaximum = null;

            if (this.maximumStatElement != null)
            {
                this.maximumStatElement.Stat = null;
            }

            if (this.currentStatElement != null)
            {
                this.currentStatElement.Stat = null;
            }
        }

        private void OnLiveStatChanged()
        {
            this.RefreshInspector();
        }
    }
}
