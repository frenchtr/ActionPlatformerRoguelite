using TravisRFrench.ActionPlatformerRoguelite.Editor.Core;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Experience
{
    [CustomEditor(typeof(ExperienceBehaviour))]
    public sealed class ExperienceBehaviourEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Assets/Runtime/Experience/Editor/ExperienceBehaviourEditor.uxml";

        private VisualElement root;
        private HelpBox playModeHelp;
        private VisualElement actions;
        private VisualElement statsSection;
        private Label levelLabel;
        private ProgressBar experienceBar;
        private FloatField amountField;
        private Button gainButton;
        private Button resetButton;
        private StatElement requiredStatElement;
        private StatElement currentStatElement;

        private IExperience boundExperience;
        private IStat boundCurrent;
        private IStat boundRequired;

        public override VisualElement CreateInspectorGUI()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            this.root = visualTree.CloneTree();

            var scriptField = new PropertyField(this.serializedObject.FindProperty("m_Script"));
            scriptField.SetEnabled(false);
            this.root.Q<VisualElement>("script-field").Add(scriptField);

            var configFields = this.root.Q<VisualElement>("config-fields");
            configFields.Add(new PropertyField(this.serializedObject.FindProperty("baseRequired")));
            configFields.Add(new PropertyField(this.serializedObject.FindProperty("startingLevel")));
            configFields.Add(new PropertyField(this.serializedObject.FindProperty("signalBus")));
            this.root.Bind(this.serializedObject);

            this.playModeHelp = this.root.Q<HelpBox>("play-mode-help");
            this.actions = this.root.Q<VisualElement>("actions");
            this.statsSection = this.root.Q<VisualElement>("stats");
            this.levelLabel = this.root.Q<Label>("level-label");
            this.experienceBar = this.root.Q<ProgressBar>("experience-bar");
            this.amountField = this.root.Q<FloatField>("amount-field");
            this.gainButton = this.root.Q<Button>("gain-button");
            this.resetButton = this.root.Q<Button>("reset-button");

            this.requiredStatElement = new StatElement
            {
                DisplayName = "Required",
                ModifierSource = this,
            };
            this.currentStatElement = new StatElement
            {
                DisplayName = "Current",
                ModifierSource = this,
            };

            var statCards = this.root.Q<VisualElement>("stat-cards");
            statCards.Add(this.requiredStatElement);
            statCards.Add(this.currentStatElement);

            this.gainButton.clicked += this.OnGainClicked;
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
            this.UnbindLiveExperience();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            this.RefreshInspector();
        }

        private void OnGainClicked()
        {
            this.boundExperience?.Gain(null, this.amountField.value);
        }

        private void OnResetClicked()
        {
            this.boundExperience?.Reset();
        }

        private void RefreshInspector()
        {
            if (this.root == null)
            {
                return;
            }

            this.SyncLiveBinding();

            var hasLiveExperience = this.boundExperience != null;
            this.playModeHelp.style.display = hasLiveExperience ? DisplayStyle.None : DisplayStyle.Flex;
            this.actions.style.display = hasLiveExperience ? DisplayStyle.Flex : DisplayStyle.None;
            this.statsSection.style.display = hasLiveExperience ? DisplayStyle.Flex : DisplayStyle.None;

            float current;
            float required;
            int level;

            if (hasLiveExperience)
            {
                current = this.boundCurrent.Value;
                required = this.boundRequired.Value;
                level = this.boundExperience.Level;
            }
            else
            {
                this.serializedObject.Update();
                required = this.serializedObject.FindProperty("baseRequired").floatValue;
                level = this.serializedObject.FindProperty("startingLevel").intValue;
                required = Mathf.Max(0f, required) * Mathf.Max(1, level);
                current = 0f;
            }

            this.levelLabel.text = $"Level {level}";
            this.experienceBar.lowValue = 0f;
            this.experienceBar.highValue = Mathf.Max(required, 0.0001f);
            this.experienceBar.value = Mathf.Clamp(current, 0f, this.experienceBar.highValue);
            this.experienceBar.title = $"{current:0.#} / {required:0.#}";
        }

        private void SyncLiveBinding()
        {
            if (!Application.isPlaying || this.target is not ExperienceBehaviour behaviour)
            {
                this.UnbindLiveExperience();
                return;
            }

            var experience = behaviour.Experience;
            if (experience == null)
            {
                this.UnbindLiveExperience();
                return;
            }

            if (ReferenceEquals(this.boundExperience, experience))
            {
                return;
            }

            this.UnbindLiveExperience();
            this.boundExperience = experience;
            this.boundCurrent = experience.Current;
            this.boundRequired = experience.Required;
            this.boundCurrent.Changed += this.OnLiveStatChanged;
            this.boundRequired.Changed += this.OnLiveStatChanged;

            this.requiredStatElement.Stat = this.boundRequired;
            this.currentStatElement.Stat = this.boundCurrent;
        }

        private void UnbindLiveExperience()
        {
            if (this.boundCurrent != null)
            {
                this.boundCurrent.Changed -= this.OnLiveStatChanged;
            }

            if (this.boundRequired != null)
            {
                this.boundRequired.Changed -= this.OnLiveStatChanged;
            }

            this.boundExperience = null;
            this.boundCurrent = null;
            this.boundRequired = null;

            if (this.requiredStatElement != null)
            {
                this.requiredStatElement.Stat = null;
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
