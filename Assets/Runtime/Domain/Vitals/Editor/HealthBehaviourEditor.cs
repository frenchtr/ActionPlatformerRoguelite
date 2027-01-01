using TravisRFrench.ActionPlatformerRoguelite.Editor.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Vitals
{
    [CustomEditor(typeof(HealthBehaviour))]
    public sealed class HealthBehaviourEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Assets/Runtime/Content/Vitals/Editor/HealthBehaviourEditor.uxml";
        private const string InvulnerablePropertyPath = "isInvulnerable";

        private VisualElement root;
        private HelpBox playModeHelp;
        private VisualElement actions;
        private VisualElement statsSection;
        private ProgressBar healthBar;
        private FloatField amountField;
        private Button damageButton;
        private Button healButton;
        private Button resetButton;
        private Toggle invulnerableToggle;
        private StatElement maximumStatElement;
        private StatElement currentStatElement;

        private HealthModel boundHealth;
        private IStat boundCurrent;
        private IStat boundMaximum;
        private bool suppressInvulnerableToggleCallback;

        public override VisualElement CreateInspectorGUI()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            this.root = visualTree.CloneTree();

            var scriptField = new PropertyField(this.serializedObject.FindProperty("m_Script"));
            scriptField.SetEnabled(false);
            this.root.Q<VisualElement>("script-field").Add(scriptField);

            var configFields = this.root.Q<VisualElement>("config-fields");
            this.invulnerableToggle = new Toggle("Is Invulnerable")
            {
                name = "is-invulnerable-toggle",
            };
            this.invulnerableToggle.AddToClassList("unity-base-field__aligned");
            this.invulnerableToggle.RegisterValueChangedCallback(this.OnInvulnerableToggleChanged);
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
            this.root.TrackSerializedObjectValue(this.serializedObject, _ => this.RefreshInspector());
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

                if (iterator.propertyPath == InvulnerablePropertyPath)
                {
                    container.Add(this.invulnerableToggle);
                    continue;
                }

                container.Add(new PropertyField(iterator.Copy()));
            }
        }

        private void OnInvulnerableToggleChanged(ChangeEvent<bool> evt)
        {
            if (this.suppressInvulnerableToggleCallback)
            {
                return;
            }

            var property = this.serializedObject.FindProperty(InvulnerablePropertyPath);
            if (property != null)
            {
                property.boolValue = evt.newValue;
                this.serializedObject.ApplyModifiedProperties();
            }

            if (UnityEngine.Application.isPlaying && this.target is HealthBehaviour behaviour && behaviour.Health != null)
            {
                behaviour.Health.IsInvulnerable = evt.newValue;
            }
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
            this.boundHealth?.TakeDamage(null, this.amountField.value, DamageTypes.Physical);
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
                this.SetInvulnerableToggle(this.boundHealth.IsInvulnerable);
            }
            else
            {
                this.serializedObject.Update();
                maximum = this.serializedObject.FindProperty("baseMaximum").floatValue;
                current = maximum;
                var invulnerableProperty = this.serializedObject.FindProperty(InvulnerablePropertyPath);
                this.SetInvulnerableToggle(invulnerableProperty is { boolValue: true });
            }

            this.healthBar.lowValue = 0f;
            this.healthBar.highValue = Mathf.Max(maximum, 0.0001f);
            this.healthBar.value = Mathf.Clamp(current, 0f, this.healthBar.highValue);
            this.healthBar.title = $"{current:0.#} / {maximum:0.#}";
        }

        private void SetInvulnerableToggle(bool value)
        {
            if (this.invulnerableToggle == null || this.invulnerableToggle.value == value)
            {
                return;
            }

            this.suppressInvulnerableToggleCallback = true;
            this.invulnerableToggle.SetValueWithoutNotify(value);
            this.suppressInvulnerableToggleCallback = false;
        }

        private void SyncLiveBinding()
        {
            if (!UnityEngine.Application.isPlaying || this.target is not HealthBehaviour behaviour)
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
            this.boundHealth.InvulnerabilityChanged += this.OnLiveInvulnerabilityChanged;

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

            if (this.boundHealth != null)
            {
                this.boundHealth.InvulnerabilityChanged -= this.OnLiveInvulnerabilityChanged;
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

        private void OnLiveInvulnerabilityChanged()
        {
            this.RefreshInspector();
        }
    }
}
