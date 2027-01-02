using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using Unity.Properties;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Small utility window that creates a new Boon or duplicates an existing one.
    /// Layout and bindings live in NewBoonDialog.uxml.
    /// </summary>
    public sealed class NewBoonDialog : EditorWindow
    {
        private const string UxmlPath = "Assets/Runtime/Content/Boons/Editor/BoonWorkbench/NewBoonDialog.uxml";
        private const string UssPath = "Assets/Runtime/Content/Boons/Editor/BoonWorkbench/BoonWorkbench.uss";

        private readonly NewBoonDialogViewModel viewModel = new NewBoonDialogViewModel();

        private bool duplicate;
        private BoonWorkbenchIndex index;
        private ScriptableObject source;
        private Action<ScriptableObject> onDone;

        private readonly List<Button> kindChips = new List<Button>();
        private readonly List<Button> rarityChips = new List<Button>();
        private readonly List<Button> rankModeChips = new List<Button>();

        private TextField nameField;
        private VisualElement kindChipsContainer;
        private VisualElement rarityChipsContainer;
        private IntegerField capField;
        private VisualElement rankModeChipsContainer;
        private int kindIndex;
        private int rarityIndex;
        private int rankModeIndex;

        public static void OpenCreate(BoonWorkbenchIndex index, Action<ScriptableObject> onDone)
        {
            var window = CreateInstance<NewBoonDialog>();
            window.duplicate = false;
            window.index = index;
            window.onDone = onDone;
            window.titleContent = new GUIContent("New Boon");
            window.position = new Rect(480f, 320f, 430f, 330f);
            window.ShowUtility();
        }

        public static void OpenDuplicate(
            BoonWorkbenchIndex index,
            ScriptableObject source,
            Action<ScriptableObject> onDone)
        {
            var window = CreateInstance<NewBoonDialog>();
            window.duplicate = true;
            window.index = index;
            window.source = source;
            window.onDone = onDone;
            window.titleContent = new GUIContent("Duplicate Boon");
            window.position = new Rect(480f, 320f, 430f, 330f);
            window.ShowUtility();
        }

        private static BoonKind[] CreateKinds()
        {
            return new[]
            {
                BoonKind.Relic,
                BoonKind.AbilityUpgrade,
                BoonKind.WeaponUpgrade,
                BoonKind.StatUpgrade,
                BoonKind.MaxHealth,
                BoonKind.Evolve,
            };
        }

        private void CreateGUI()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                this.rootVisualElement.Add(new Label("Missing UI file: " + UxmlPath));
                return;
            }

            tree.CloneTree(this.rootVisualElement);
            var uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(UssPath);
            if (uss != null)
            {
                this.rootVisualElement.styleSheets.Add(uss);
            }

            this.rootVisualElement.dataSource = this.viewModel;
            this.rootVisualElement.Q<Label>("error-label").SetBinding("text", new DataBinding
            {
                dataSource = this.viewModel,
                dataSourcePath = new PropertyPath(nameof(NewBoonDialogViewModel.ErrorText)),
                bindingMode = BindingMode.ToTarget,
            });
            this.rootVisualElement.Q<Button>("confirm-button").SetBinding("text", new DataBinding
            {
                dataSource = this.viewModel,
                dataSourcePath = new PropertyPath(nameof(NewBoonDialogViewModel.ConfirmLabel)),
                bindingMode = BindingMode.ToTarget,
            });
            this.viewModel.ConfirmLabel = this.duplicate ? "Duplicate" : "Create";

            this.nameField = this.rootVisualElement.Q<TextField>("name-field");
            this.kindChipsContainer = this.rootVisualElement.Q<VisualElement>("kind-chips");
            this.rarityChipsContainer = this.rootVisualElement.Q<VisualElement>("rarity-chips");
            this.capField = this.rootVisualElement.Q<IntegerField>("cap-field");
            this.rankModeChipsContainer = this.rootVisualElement.Q<VisualElement>("rank-mode-chips");

            var initialKindIndex = 0;
            var initialRarityIndex = 0;
            var initialCap = 0;
            var initialModeIndex = 0;
            var initialName = string.Empty;

            if (this.duplicate && this.source != null)
            {
                var boon = this.source as IBoon;
                initialName = boon != null ? boon.DisplayName + " Copy" : this.source.name + " Copy";
                var kinds = CreateKinds();
                for (var i = 0; i < kinds.Length; i++)
                {
                    if (kinds[i] == (boon != null ? boon.Kind : BoonKind.StatUpgrade))
                    {
                        initialKindIndex = i;
                        break;
                    }
                }

                initialRarityIndex = boon != null ? (int)boon.Rarity : 0;
                initialCap = boon != null ? boon.RankCap : 1;
                initialModeIndex = boon != null && boon.RankMode == BoonRankMode.Absolute ? 1 : 0;

                this.rootVisualElement.Q<Label>("info-label").text =
                    "Duplicate of '" + (boon != null ? boon.DisplayName : this.source.name)
                    + "'. Rules, effects, bindings, icon, and pools are copied. Enter a new name.";
            }

            this.nameField.SetValueWithoutNotify(initialName);

            var kindNames = new List<string>();
            var kindValues = CreateKinds();
            for (var i = 0; i < kindValues.Length; i++)
            {
                kindNames.Add(KindLabel(kindValues[i]));
            }

            this.kindIndex = initialKindIndex;
            this.rarityIndex = initialRarityIndex;
            this.rankModeIndex = initialModeIndex;
            this.BuildChips(
                this.kindChipsContainer,
                kindNames,
                this.kindChips,
                initialKindIndex,
                picked =>
                {
                    this.kindIndex = picked;
                    this.OnKindChanged();
                });

            var rarityNames = new List<string>();
            foreach (var rarity in Enum.GetValues(typeof(BoonRarity)))
            {
                rarityNames.Add(rarity.ToString());
            }

            this.BuildChips(
                this.rarityChipsContainer,
                rarityNames,
                this.rarityChips,
                initialRarityIndex,
                picked => this.rarityIndex = picked);

            this.capField.SetValueWithoutNotify(Mathf.Max(0, initialCap));
            this.capField.SetEnabled(!this.duplicate);
            this.capField.RegisterValueChangedCallback(_ => this.RefreshCapHint());
            this.RefreshCapHint();

            this.BuildChips(
                this.rankModeChipsContainer,
                new List<string> { "Additive", "Absolute" },
                this.rankModeChips,
                initialModeIndex,
                picked => this.rankModeIndex = picked);

            var editable = !this.duplicate;
            this.kindChipsContainer.SetEnabled(editable);
            this.rarityChipsContainer.SetEnabled(editable);
            this.rankModeChipsContainer.SetEnabled(editable);

            if (!this.duplicate)
            {
                this.OnKindChanged();
            }

            this.rootVisualElement.Q<Button>("confirm-button").clicked += this.OnConfirm;
            this.rootVisualElement.Q<Button>("cancel-button").clicked += this.Close;
        }

        private void BuildChips(
            VisualElement container,
            List<string> choices,
            List<Button> chips,
            int initialIndex,
            Action<int> onPick)
        {
            container.Clear();
            chips.Clear();
            for (var i = 0; i < choices.Count; i++)
            {
                var picked = i;
                var chip = new Button(() =>
                {
                    SelectChips(chips, picked);
                    onPick?.Invoke(picked);
                });
                chip.text = choices[i];
                chip.AddToClassList("wb-chip");
                chips.Add(chip);
                container.Add(chip);
            }

            SelectChips(chips, initialIndex);
        }

        private static void SelectChips(List<Button> chips, int selectedIndex)
        {
            for (var i = 0; i < chips.Count; i++)
            {
                chips[i].EnableInClassList("wb-chip--on", i == selectedIndex);
            }
        }

        private void OnKindChanged()
        {
            var kind = CreateKinds()[Mathf.Clamp(this.kindIndex, 0, CreateKinds().Length - 1)];
            var isEvolution = kind == BoonKind.Evolve;
            var single = BoonFactory.IsSingleAssetKind(kind);
            this.capField.SetValueWithoutNotify(single ? 1 : 0);
            if (isEvolution)
            {
                this.rankModeIndex = 0;
                SelectChips(this.rankModeChips, 0);
            }

            this.capField.SetEnabled(!isEvolution);
            this.rankModeChipsContainer.SetEnabled(!isEvolution);
            this.RefreshCapHint();
        }

        private void RefreshCapHint()
        {
            var hint = this.rootVisualElement.Q<Label>("cap-hint");
            if (hint == null || this.capField == null)
            {
                return;
            }

            hint.text = this.capField.value <= 0
                ? "Uncapped. Rank Cap 0 lets this Boon be taken without a highest Rank."
                : "Highest Rank this Boon can reach.";
        }

        private void OnConfirm()
        {
            this.viewModel.ErrorText = string.Empty;
            var name = (this.nameField.value ?? string.Empty).Trim();

            if (this.duplicate)
            {
                if (!BoonFactory.TryDuplicate(this.source, name, this.index, out var clone, out var error))
                {
                    this.viewModel.ErrorText = error;
                    return;
                }

                var callback = this.onDone;
                this.Close();
                callback?.Invoke(clone);
                return;
            }

            var kind = CreateKinds()[Mathf.Clamp(this.kindIndex, 0, CreateKinds().Length - 1)];
            var rarity = (BoonRarity)Mathf.Clamp(this.rarityIndex, 0, (int)BoonRarity.Legendary);
            var rankMode = this.rankModeIndex == 1 ? BoonRankMode.Absolute : BoonRankMode.Additive;
            if (!BoonFactory.TryCreate(
                    kind,
                    name,
                    rarity,
                    this.capField.value,
                    rankMode,
                    null,
                    this.index,
                    out var created,
                    out var createError))
            {
                this.viewModel.ErrorText = createError;
                return;
            }

            var done = this.onDone;
            this.Close();
            done?.Invoke(created);
        }

        private static string KindLabel(BoonKind kind)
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
}
