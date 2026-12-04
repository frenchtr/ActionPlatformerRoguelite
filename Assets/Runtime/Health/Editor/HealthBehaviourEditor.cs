using TravisRFrench.ActionPlatformerRoguelite.Editor.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Health
{
    [CustomEditor(typeof(HealthBehaviour))]
    public sealed class HealthBehaviourEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Assets/Runtime/Health/Editor/HealthBehaviourEditor.uxml";

        private VisualElement root;
        private HelpBox playModeHelp;
        private VisualElement actions;
        private VisualElement statsSection;
        private ProgressBar healthBar;
        private FloatField amountField;
        private Button damageButton;
        private Button healButton;
        private Button resetButton;
        private StatElement maximumStatElement;
        private StatElement currentStatElement;

        private IHealth boundHealth;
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
            this.DrawSerializedFields(configFields);
            this.root.Bind(this.serializedObject);

            this.playModeHelp = this.root.Q<HelpBox>("play-mode-help");
            this.actions = this.root.Q<VisualElement>("actions");
            this.statsSection = this.root.Q<VisualElement>("stats");
            this.healthBar = this.root.Q<ProgressBar>("health-bar");
            this.amountField = this.root.Q<FloatField>("amount-field");
            this.damageButton = this.root.Q<Button>("damage-button");
            this.healButton = this.root.Q<Button>("heal-button");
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

            this.damageButton.clicked += this.OnTakeDamageClicked;
            this.healButton.clicked += this.OnHealClicked;
            this.resetButton.clicked += this.OnResetClicked;

            EditorApplication.playModeStateChanged += this.OnPlayModeStateChanged;
            this.root.TrackSerializedObjectValue(this.serializedObject, _ =>
            {
                this.PushSerializedInvulnerabilityToHealth();
                this.RefreshInspector();
            });
            this.RefreshInspector();
            return this.root;
        }

        private void DrawSerializedFields(VisualElement container)
        {
            var iterator = this.serializedObject.GetIterator();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script")
                {
                    continue;
                }

                container.Add(new PropertyField(iterator.Copy()));
            }
        }

        private void PushSerializedInvulnerabilityToHealth()
        {
            if (!Application.isPlaying || this.target is not HealthBehaviour behaviour || behaviour.Health == null)
            {
                return;
            }

            this.serializedObject.Update();
            var property = this.serializedObject.FindProperty("isInvulnerable");
            if (property == null)
            {
                return;
            }

            behaviour.Health.IsInvulnerable = property.boolValue;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= this.OnPlayModeStateChanged;
            this.UnbindLiveHealth();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            this.RefreshInspector();
        }

        private void OnTakeDamageClicked()
        {
            this.boundHealth?.TakeDamage(null, this.amountField.value, null);
        }

        private void OnHealClicked()
        {
            this.boundHealth?.Heal(null, this.amountField.value);
        }

        private void OnResetClicked()
        {
            this.boundHealth?.Reset();
        }

        private void RefreshInspector()
        {
            if (this.root == null)
            {
                return;
            }

            this.SyncLiveBinding();

            var hasLiveHealth = this.boundHealth != null;
            this.playModeHelp.style.display = hasLiveHealth ? DisplayStyle.None : DisplayStyle.Flex;
            this.actions.style.display = hasLiveHealth ? DisplayStyle.Flex : DisplayStyle.None;
            this.statsSection.style.display = hasLiveHealth ? DisplayStyle.Flex : DisplayStyle.None;

            float current;
            float maximum;

            if (hasLiveHealth)
            {
                current = this.boundCurrent.Value;
                maximum = this.boundMaximum.Value;
                this.PullLiveInvulnerabilityIntoSerializedField();
            }
            else
            {
                this.serializedObject.Update();
                maximum = this.serializedObject.FindProperty("baseMaximum").floatValue;
                current = maximum;
            }

            this.healthBar.lowValue = 0f;
            this.healthBar.highValue = Mathf.Max(maximum, 0.0001f);
            this.healthBar.value = Mathf.Clamp(current, 0f, this.healthBar.highValue);
            this.healthBar.title = $"{current:0.#} / {maximum:0.#}";
        }

        private void SyncLiveBinding()
        {
            if (!Application.isPlaying || this.target is not HealthBehaviour behaviour)
            {
                this.UnbindLiveHealth();
                return;
            }

            var health = behaviour.Health;
            if (health == null)
            {
                this.UnbindLiveHealth();
                return;
            }

            if (ReferenceEquals(this.boundHealth, health))
            {
                return;
            }

            this.UnbindLiveHealth();
            this.boundHealth = health;
            this.boundCurrent = health.Current;
            this.boundMaximum = health.Maximum;
            this.boundCurrent.Changed += this.OnLiveStatChanged;
            this.boundMaximum.Changed += this.OnLiveStatChanged;

            this.maximumStatElement.Stat = this.boundMaximum;
            this.currentStatElement.Stat = this.boundCurrent;
        }

        private void UnbindLiveHealth()
        {
            if (this.boundCurrent != null)
            {
                this.boundCurrent.Changed -= this.OnLiveStatChanged;
            }

            if (this.boundMaximum != null)
            {
                this.boundMaximum.Changed -= this.OnLiveStatChanged;
            }

            this.boundHealth = null;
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

        private void PullLiveInvulnerabilityIntoSerializedField()
        {
            if (this.target is not HealthBehaviour behaviour || behaviour.Health == null)
            {
                return;
            }

            var property = this.serializedObject.FindProperty("isInvulnerable");
            if (property == null || property.boolValue == behaviour.Health.IsInvulnerable)
            {
                return;
            }

            property.boolValue = behaviour.Health.IsInvulnerable;
            this.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
