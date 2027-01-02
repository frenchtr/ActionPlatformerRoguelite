using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using Unity.Properties;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    public sealed partial class BoonWorkbenchWindow
    {
        private const string HordeCompositePath = "Assets/Runtime/Content/Offerings/Composite Offering Pool.asset";
        private const string EliteCompositePath = "Assets/Runtime/Content/Offerings/Elite Composite Offering Pool.asset";
        private const string BossCompositePath = "Assets/Runtime/Content/Offerings/Boss Composite Offering Pool.asset";

        private VisualElement poolPicker;
        private VisualElement poolMembersPanel;
        private ScrollView poolMemberList;
        private VisualElement poolInsights;
        private Label poolMembersTitle;
        private Label poolMembersCount;
        private TextField poolMembersNameField;
        private TextField poolMembersDescriptionField;
        private VisualElement poolMembersKindRow;
        private VisualElement poolMembersMetaRow;
        private EnumField poolMembersKindField;
        private ObjectField poolMembersMetaField;
        private bool suppressPoolAuthoring;
        private BoonWorkbenchEntry dragEntry;
        private BoonPoolRef dragFromPool;
        private VisualElement dragGhost;
        private Vector2 dragStart;
        private bool dragArmed;
        private bool dragging;
        private int dragPointerId = -1;

        private void SetupPoolBuckets()
        {
            this.poolPicker = this.rootVisualElement.Q<VisualElement>("pool-picker");
            this.poolMembersPanel = this.rootVisualElement.Q<VisualElement>("pool-members-panel");
            this.poolMemberList = this.rootVisualElement.Q<ScrollView>("pool-member-list");
            this.poolInsights = this.rootVisualElement.Q<VisualElement>("pool-insights");
            this.poolMembersTitle = this.rootVisualElement.Q<Label>("pool-members-title");
            this.poolMembersCount = this.rootVisualElement.Q<Label>("pool-members-count");
            this.poolMembersNameField = this.rootVisualElement.Q<TextField>("pool-members-name-field");
            this.poolMembersDescriptionField = this.rootVisualElement.Q<TextField>("pool-members-description-field");
            this.poolMembersKindRow = this.rootVisualElement.Q<VisualElement>("pool-members-kind-row");
            this.poolMembersMetaRow = this.rootVisualElement.Q<VisualElement>("pool-members-meta-row");
            this.SetupPoolAuthoringFields();

            var addSelected = this.rootVisualElement.Q<Button>("pool-add-selected");
            if (addSelected != null)
            {
                addSelected.clicked += this.AddSelectedBoonToPool;
            }

            this.viewModel.PoolAuthoring.propertyChanged += this.OnPoolAuthoringChanged;
            this.listView.bindItem += this.BindBoonListDrag;
            this.rootVisualElement.RegisterCallback<PointerMoveEvent>(this.OnRootPointerMove);
            this.rootVisualElement.RegisterCallback<PointerUpEvent>(this.OnRootPointerUp);
        }

        private void BindBoonListDrag(VisualElement element, int index)
        {
            if (index < 0 || index >= this.viewModel.Items.Count)
            {
                element.userData = null;
                return;
            }

            element.userData = this.viewModel.Items[index].Entry;
            if (element.ClassListContains("wb-drag-bound"))
            {
                return;
            }

            element.AddToClassList("wb-drag-bound");
            element.RegisterCallback<PointerDownEvent>(this.OnBoonPointerDown);
        }

        private void RebuildPoolBuckets()
        {
            if (this.index == null)
            {
                return;
            }

            if (this.selectedPool == null && this.index.Providers.Count > 0)
            {
                this.selectedPool = this.index.Providers[0];
            }

            this.BuildPoolPicker();
            this.RebuildMemberList();
            this.RebuildPoolInsights();
        }

        private void BuildPoolPicker()
        {
            if (this.poolPicker == null)
            {
                return;
            }

            this.poolPicker.Clear();
            for (var i = 0; i < this.index.Providers.Count; i++)
            {
                var pool = this.index.Providers[i];
                var captured = pool;
                var chip = new Button(() =>
                {
                    this.selectedPool = captured;
                    this.RebuildPoolBuckets();
                })
                {
                    text = pool.Label,
                };
                chip.AddToClassList("wb-chip");
                chip.EnableInClassList("wb-chip--on", ReferenceEquals(this.selectedPool, pool));
                this.poolPicker.Add(chip);
            }
        }

        private void RebuildMemberList()
        {
            if (this.poolMemberList == null)
            {
                return;
            }

            this.poolMemberList.Clear();
            if (this.selectedPool == null)
            {
                if (this.poolMembersTitle != null)
                {
                    this.poolMembersTitle.text = "Members";
                }

                this.BindPoolAuthoring(false);
                return;
            }

            var members = this.MemberEntries(this.selectedPool);
            if (this.poolMembersTitle != null)
            {
                this.poolMembersTitle.text = this.selectedPool.Label;
            }

            this.BindPoolAuthoring(true, members.Count);

            var totalWeight = 0f;
            for (var i = 0; i < members.Count; i++)
            {
                totalWeight += BoonWorkbenchAuthoring.GetProviderWeight(this.selectedPool, members[i].Asset);
            }

            for (var i = 0; i < members.Count; i++)
            {
                this.poolMemberList.Add(this.MakePoolMemberRow(this.selectedPool, members[i], totalWeight));
            }
        }

        private VisualElement MakePoolMemberRow(BoonPoolRef pool, BoonWorkbenchEntry entry, float totalWeight)
        {
            var chip = new VisualElement();
            chip.AddToClassList("wb-pool-chip");
            chip.style.borderLeftColor = BoonRarityColors.For(entry.Rarity);
            chip.userData = entry;
            chip.RegisterCallback<PointerDownEvent>(evt => this.OnPoolChipPointerDown(evt, pool));

            var icon = new Image
            {
                sprite = entry.Presentation != null && entry.Presentation.Icon != null
                    ? entry.Presentation.Icon
                    : entry.Boon != null ? entry.Boon.Icon : null,
            };
            icon.AddToClassList("wb-pool-chip-icon");
            chip.Add(icon);

            var text = new VisualElement();
            text.AddToClassList("wb-pool-chip-text");
            chip.Add(text);

            var name = new Label(entry.DisplayName);
            name.AddToClassList("wb-pool-chip-name");
            text.Add(name);

            var description = new Label(PoolMemberDescription(entry));
            description.AddToClassList("wb-pool-chip-desc");
            text.Add(description);

            var rarity = new Label(entry.Rarity.ToString());
            rarity.AddToClassList("wb-pool-chip-rarity");
            rarity.style.color = BoonRarityColors.For(entry.Rarity);
            chip.Add(rarity);

            var weightValue = BoonWorkbenchAuthoring.GetProviderWeight(pool, entry.Asset);
            var share = totalWeight > 0f ? weightValue / totalWeight : 0f;
            var capturedPool = pool;
            var capturedEntry = entry;
            var slider = new Slider(0f, 100f) { value = share * 100f };
            slider.AddToClassList("wb-pool-weight");
            slider.RegisterCallback<PointerDownEvent>(evt =>
            {
                evt.StopPropagation();
                this.BeginPoolWeightUndo();
            });
            slider.RegisterCallback<PointerUpEvent>(_ => this.EndPoolWeightUndo());
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => this.EndPoolWeightUndo());
            slider.RegisterValueChangedCallback(evt => this.OnPoolWeightSliderChanged(capturedPool, capturedEntry, evt.newValue));
            chip.Add(slider);

            var shareLabel = new Label(FormatPoolShare(share));
            shareLabel.AddToClassList("wb-pool-share");
            shareLabel.tooltip = "Share of this pool's total weight. Slot rules still decide who is legal.";
            chip.Add(shareLabel);

            var remove = new Button(() => this.SetPoolMembership(capturedPool, capturedEntry, false))
            {
                text = "×",
            };
            remove.AddToClassList("wb-pool-chip-remove");
            chip.Add(remove);
            return chip;
        }

        private bool updatingPoolWeights;
        private int poolWeightUndoGroup = -1;

        private void BeginPoolWeightUndo()
        {
            if (this.poolWeightUndoGroup >= 0)
            {
                return;
            }

            Undo.IncrementCurrentGroup();
            this.poolWeightUndoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Change pool weight");
        }

        private void EndPoolWeightUndo()
        {
            if (this.poolWeightUndoGroup < 0)
            {
                return;
            }

            Undo.CollapseUndoOperations(this.poolWeightUndoGroup);
            this.poolWeightUndoGroup = -1;
        }

        private void OnPoolWeightSliderChanged(BoonPoolRef pool, BoonWorkbenchEntry entry, float sharePercent)
        {
            if (this.updatingPoolWeights || pool == null || entry == null)
            {
                return;
            }

            var members = this.MemberEntries(pool);
            if (members.Count == 0)
            {
                return;
            }

            var weights = new float[members.Count];
            var target = -1;
            for (var i = 0; i < members.Count; i++)
            {
                weights[i] = BoonWorkbenchAuthoring.GetProviderWeight(pool, members[i].Asset);
                if (ReferenceEquals(members[i].Asset, entry.Asset))
                {
                    target = i;
                }
            }

            if (target < 0)
            {
                return;
            }

            var newShare = Mathf.Clamp01(sharePercent / 100f);
            if (members.Count == 1)
            {
                newShare = 1f;
            }

            var others = 0f;
            for (var i = 0; i < weights.Length; i++)
            {
                if (i != target)
                {
                    others += weights[i];
                }
            }

            var remaining = 1f - newShare;
            var next = new float[weights.Length];
            next[target] = newShare;
            for (var i = 0; i < weights.Length; i++)
            {
                if (i == target)
                {
                    continue;
                }

                if (others > 0f)
                {
                    next[i] = remaining * (weights[i] / others);
                }
                else
                {
                    next[i] = remaining / Math.Max(1, weights.Length - 1);
                }
            }

            var assets = new List<ScriptableObject>(members.Count);
            var stored = new List<float>(members.Count);
            for (var i = 0; i < members.Count; i++)
            {
                assets.Add(members[i].Asset);
                stored.Add(next[i]);
            }

            if (!BoonWorkbenchAuthoring.SetProviderWeights(pool, assets, stored, out var error))
            {
                this.viewModel.StatusText = error;
                return;
            }

            this.updatingPoolWeights = true;
            this.RefreshPoolWeightSliders(members, next);
            this.updatingPoolWeights = false;
            this.RebuildPoolInsights();
            this.viewModel.StatusText = entry.DisplayName + " share is " + (newShare * 100f).ToString("0.0") + "%.";
        }

        private void RefreshMemberShares()
        {
            if (this.selectedPool == null)
            {
                return;
            }

            var members = this.MemberEntries(this.selectedPool);
            if (members.Count == 0)
            {
                return;
            }

            var totalWeight = 0f;
            var weights = new float[members.Count];
            for (var i = 0; i < members.Count; i++)
            {
                weights[i] = BoonWorkbenchAuthoring.GetProviderWeight(this.selectedPool, members[i].Asset);
                totalWeight += weights[i];
            }

            var shares = new float[members.Count];
            for (var i = 0; i < members.Count; i++)
            {
                shares[i] = totalWeight > 0f ? weights[i] / totalWeight : 0f;
            }

            this.updatingPoolWeights = true;
            this.RefreshPoolWeightSliders(members, shares);
            this.updatingPoolWeights = false;
        }

        private void RefreshPoolWeightSliders(List<BoonWorkbenchEntry> members, float[] shares)
        {
            if (this.poolMemberList == null)
            {
                return;
            }

            var rows = this.poolMemberList.contentContainer;
            for (var i = 0; i < rows.childCount && i < members.Count; i++)
            {
                var row = rows[i];
                var slider = row.Q<Slider>();
                var shareLabel = row.Q<Label>(className: "wb-pool-share");
                var share = shares[i] * 100f;
                if (slider != null)
                {
                    slider.SetValueWithoutNotify(share);
                }

                if (shareLabel != null)
                {
                    shareLabel.text = FormatPoolShare(shares[i]);
                }
            }
        }

        private static string FormatPoolShare(float share)
        {
            return (share * 100f).ToString("0.00") + "%";
        }

        private void SetupPoolAuthoringFields()
        {
            var authoring = this.viewModel.PoolAuthoring;
            if (this.poolMembersNameField != null)
            {
                this.poolMembersNameField.isDelayed = true;
                this.poolMembersNameField.AddToClassList("wb-pool-authoring-field");
                this.poolMembersNameField.SetBinding("value", new DataBinding
                {
                    dataSource = authoring,
                    dataSourcePath = new PropertyPath(nameof(PoolAuthoringViewModel.Name)),
                    bindingMode = BindingMode.TwoWay,
                });
            }

            if (this.poolMembersDescriptionField != null)
            {
                this.poolMembersDescriptionField.multiline = true;
                this.poolMembersDescriptionField.isDelayed = true;
                this.poolMembersDescriptionField.SetBinding("value", new DataBinding
                {
                    dataSource = authoring,
                    dataSourcePath = new PropertyPath(nameof(PoolAuthoringViewModel.Description)),
                    bindingMode = BindingMode.TwoWay,
                });
            }

            if (this.poolMembersKindRow != null)
            {
                this.poolMembersKindField = new EnumField("Kind", BoonKind.StatUpgrade);
                this.poolMembersKindField.AddToClassList("wb-pool-authoring-field");
                this.poolMembersKindField.SetBinding("value", new DataBinding
                {
                    dataSource = authoring,
                    dataSourcePath = new PropertyPath(nameof(PoolAuthoringViewModel.Kind)),
                    bindingMode = BindingMode.TwoWay,
                });
                this.poolMembersKindRow.Add(this.poolMembersKindField);
            }

            if (this.poolMembersMetaRow != null)
            {
                this.poolMembersMetaField = new ObjectField("Meta Progression")
                {
                    objectType = typeof(MetaProgressionService),
                    allowSceneObjects = false,
                };
                this.poolMembersMetaField.AddToClassList("wb-pool-authoring-field");
                this.poolMembersMetaField.SetBinding("value", new DataBinding
                {
                    dataSource = authoring,
                    dataSourcePath = new PropertyPath(nameof(PoolAuthoringViewModel.MetaProgression)),
                    bindingMode = BindingMode.TwoWay,
                });
                this.poolMembersMetaRow.Add(this.poolMembersMetaField);
            }
        }

        private void BindPoolAuthoring(bool poolSelected, int memberCount = 0)
        {
            this.suppressPoolAuthoring = true;
            var authoring = this.viewModel.PoolAuthoring;
            if (!poolSelected || this.selectedPool == null)
            {
                authoring.Clear();
                this.SetPoolAuthoringVisible(false, false, false);
                this.suppressPoolAuthoring = false;
                return;
            }

            authoring.HasPool = true;
            authoring.Name = BoonWorkbenchAuthoring.GetProviderName(this.selectedPool);
            authoring.Description = BoonWorkbenchAuthoring.GetProviderDescription(this.selectedPool);
            var hasKind = BoonWorkbenchAuthoring.TryGetProviderKind(this.selectedPool, out var kind);
            authoring.Kind = kind;
            authoring.ShowKind = hasKind;
            var hasMeta = BoonWorkbenchAuthoring.TryGetProviderMetaProgression(this.selectedPool, out var meta);
            authoring.MetaProgression = meta;
            authoring.ShowMetaProgression = hasMeta;
            this.SetPoolAuthoringVisible(true, hasKind, hasMeta);
            if (this.poolMembersCount != null)
            {
                this.poolMembersCount.text = memberCount + (memberCount == 1 ? " Boon" : " Boons");
            }

            this.suppressPoolAuthoring = false;
        }

        private void SetPoolAuthoringVisible(bool poolSelected, bool showKind, bool showMeta)
        {
            var display = poolSelected ? DisplayStyle.Flex : DisplayStyle.None;
            if (this.poolMembersNameField != null)
            {
                this.poolMembersNameField.style.display = display;
            }

            if (this.poolMembersCount != null)
            {
                this.poolMembersCount.style.display = display;
            }

            if (this.poolMembersDescriptionField != null)
            {
                this.poolMembersDescriptionField.style.display = display;
            }

            if (this.poolMembersKindRow != null)
            {
                this.poolMembersKindRow.style.display = showKind ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (this.poolMembersMetaRow != null)
            {
                this.poolMembersMetaRow.style.display = showMeta ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void OnPoolAuthoringChanged(object sender, BindablePropertyChangedEventArgs args)
        {
            if (this.suppressPoolAuthoring || this.selectedPool == null)
            {
                return;
            }

            var authoring = this.viewModel.PoolAuthoring;
            if (args.propertyName == nameof(PoolAuthoringViewModel.Name))
            {
                this.ApplyPoolName(authoring.Name);
                return;
            }

            if (args.propertyName == nameof(PoolAuthoringViewModel.Description))
            {
                if (!BoonWorkbenchAuthoring.SetProviderDescription(this.selectedPool, authoring.Description, out var error))
                {
                    this.viewModel.StatusText = error;
                    this.BindPoolAuthoring(true, this.MemberEntries(this.selectedPool).Count);
                    return;
                }

                this.RebuildPoolInsights();
                return;
            }

            if (args.propertyName == nameof(PoolAuthoringViewModel.Kind) && authoring.ShowKind)
            {
                if (!BoonWorkbenchAuthoring.SetProviderKind(this.selectedPool, authoring.Kind, out var error))
                {
                    this.viewModel.StatusText = error;
                    this.BindPoolAuthoring(true, this.MemberEntries(this.selectedPool).Count);
                }

                return;
            }

            if (args.propertyName == nameof(PoolAuthoringViewModel.MetaProgression) && authoring.ShowMetaProgression)
            {
                if (!BoonWorkbenchAuthoring.SetProviderMetaProgression(
                    this.selectedPool,
                    authoring.MetaProgression,
                    out var error))
                {
                    this.viewModel.StatusText = error;
                    this.BindPoolAuthoring(true, this.MemberEntries(this.selectedPool).Count);
                }
            }
        }

        private void ApplyPoolName(string name)
        {
            var previous = this.selectedPool.Label;
            if (!BoonWorkbenchAuthoring.SetProviderName(this.selectedPool, name, out var error))
            {
                this.viewModel.StatusText = error;
                this.BindPoolAuthoring(true, this.MemberEntries(this.selectedPool).Count);
                return;
            }

            if (string.Equals(previous, this.selectedPool.Label, System.StringComparison.Ordinal))
            {
                return;
            }

            this.viewModel.StatusText = "Renamed pool to '" + this.selectedPool.Label + "'.";
            this.BuildPoolPicker();
            this.RebuildMemberList();
            this.RebuildPoolInsights();
        }

        private static string PoolMemberDescription(BoonWorkbenchEntry entry)
        {
            if (entry == null || entry.Boon == null)
            {
                return string.Empty;
            }

            var preview = BoonWorkbenchPreview.For(entry.Boon, 1, entry.Presentation);
            if (!string.IsNullOrEmpty(preview.Description))
            {
                return preview.Description;
            }

            return entry.Boon.Description ?? string.Empty;
        }

        private void RebuildPoolInsights()
        {
            if (this.poolInsights == null)
            {
                return;
            }

            this.poolInsights.Clear();
            if (this.selectedPool == null)
            {
                return;
            }

            var members = this.MemberEntries(this.selectedPool);
            var title = new Label(this.selectedPool.Label);
            title.AddToClassList("wb-section-title");
            this.poolInsights.Add(title);

            var poolDescription = BoonWorkbenchAuthoring.GetProviderDescription(this.selectedPool);
            if (!string.IsNullOrEmpty(poolDescription))
            {
                var description = new Label(poolDescription);
                description.AddToClassList("wb-pool-description");
                this.poolInsights.Add(description);
            }

            var meta = new Label(PoolTypeLabel(this.selectedPool)
                + (this.selectedPool.AcceptedType != null ? "  ·  accepts " + this.selectedPool.AcceptedType.Name : string.Empty));
            meta.AddToClassList("wb-hint");
            this.poolInsights.Add(meta);

            var used = new Label("Used by  " + this.EncounterUseLabel(this.selectedPool));
            used.AddToClassList("wb-hint");
            this.poolInsights.Add(used);

            var totalWeight = 0f;
            var rarityCounts = new Dictionary<string, int>();
            var rarityWeights = new Dictionary<string, float>();
            for (var i = 0; i < members.Count; i++)
            {
                var rarity = members[i].Rarity.ToString();
                var weight = BoonWorkbenchAuthoring.GetProviderWeight(this.selectedPool, members[i].Asset);
                totalWeight += weight;
                rarityCounts[rarity] = rarityCounts.ContainsKey(rarity) ? rarityCounts[rarity] + 1 : 1;
                rarityWeights[rarity] = (rarityWeights.ContainsKey(rarity) ? rarityWeights[rarity] : 0f) + weight;
            }

            this.AddInsightChart("Boons by Rarity", "Count of members in this pool.", rarityCounts, members.Count);
            this.AddInsightWeightChart("Weight by Rarity", "Share of this pool's total weight.", rarityWeights, totalWeight);

            var note = new Label("A Hand still follows the Encounter recipe and slot rules. Weight only changes which legal Boon is picked.");
            note.AddToClassList("wb-hint");
            this.poolInsights.Add(note);

            var select = new Button(() =>
            {
                Selection.activeObject = this.selectedPool.Provider;
                EditorGUIUtility.PingObject(this.selectedPool.Provider);
            })
            {
                text = "Select Asset",
            };
            select.AddToClassList("wb-small-button");
            this.poolInsights.Add(select);
        }

        private void AddInsightChart(string title, string caption, Dictionary<string, int> counts, int total)
        {
            var chart = new VisualElement();
            chart.AddToClassList("wb-sheet-chart");
            this.poolInsights.Add(chart);
            var label = new Label(title);
            label.AddToClassList("wb-section-title");
            chart.Add(label);
            var note = new Label(caption);
            note.AddToClassList("wb-sheet-chart-caption");
            chart.Add(note);
            var max = 1;
            foreach (var pair in counts)
            {
                max = Mathf.Max(max, pair.Value);
            }

            foreach (var pair in counts)
            {
                this.AddBar(chart, pair.Key, pair.Value / (float)max, pair.Value + " / " + total);
            }
        }

        private void AddInsightWeightChart(string title, string caption, Dictionary<string, float> weights, float total)
        {
            var chart = new VisualElement();
            chart.AddToClassList("wb-sheet-chart");
            this.poolInsights.Add(chart);
            var label = new Label(title);
            label.AddToClassList("wb-section-title");
            chart.Add(label);
            var note = new Label(caption);
            note.AddToClassList("wb-sheet-chart-caption");
            chart.Add(note);
            foreach (var pair in weights)
            {
                var share = total > 0f ? pair.Value / total : 0f;
                this.AddBar(chart, pair.Key, share, (share * 100f).ToString("0.0") + "%");
            }
        }

        private string EncounterUseLabel(BoonPoolRef pool)
        {
            var parts = new List<string>();
            if (this.CompositeContains(HordeCompositePath, pool))
            {
                parts.Add("Horde");
            }

            if (this.CompositeContains(EliteCompositePath, pool))
            {
                parts.Add("Elite");
            }

            if (this.CompositeContains(BossCompositePath, pool))
            {
                parts.Add("Boss");
            }

            return parts.Count == 0 ? "no Encounter composite" : string.Join(", ", parts);
        }

        private bool CompositeContains(string path, BoonPoolRef pool)
        {
            var providers = LoadCompositeProviders(path);
            return pool != null && pool.Provider != null && providers.Contains(pool.Provider);
        }

        private void AddSelectedBoonToPool()
        {
            if (this.selectedPool == null || this.selected == null)
            {
                this.viewModel.StatusText = "Select a Boon on the left, then add it.";
                return;
            }

            this.SetPoolMembership(this.selectedPool, this.selected, true);
        }

        private List<BoonWorkbenchEntry> MemberEntries(BoonPoolRef pool)
        {
            var members = new List<BoonWorkbenchEntry>();
            var references = this.index.ReferencesInProvider(pool);
            var set = new HashSet<ScriptableObject>(references);
            for (var i = 0; i < this.index.Entries.Count; i++)
            {
                var entry = this.index.Entries[i];
                if (entry.Asset != null && set.Contains(entry.Asset))
                {
                    members.Add(entry);
                }
            }

            members.Sort((left, right) => string.Compare(left.DisplayName, right.DisplayName, System.StringComparison.OrdinalIgnoreCase));
            return members;
        }

        private static HashSet<ScriptableObject> LoadCompositeProviders(string path)
        {
            var set = new HashSet<ScriptableObject>();
            var pool = AssetDatabase.LoadAssetAtPath<CompositeOfferingPool>(path);
            if (pool == null)
            {
                return set;
            }

            var serialized = new SerializedObject(pool);
            var providers = serialized.FindProperty("providers");
            if (providers == null || !providers.isArray)
            {
                return set;
            }

            for (var i = 0; i < providers.arraySize; i++)
            {
                if (providers.GetArrayElementAtIndex(i).objectReferenceValue is ScriptableObject provider)
                {
                    set.Add(provider);
                }
            }

            return set;
        }

        private static bool PoolAccepts(BoonPoolRef pool, BoonWorkbenchEntry entry)
        {
            return pool != null
                && entry != null
                && entry.Asset != null
                && pool.AcceptedType != null
                && pool.AcceptedType.IsInstanceOfType(entry.Asset);
        }

        private void OnBoonPointerDown(PointerDownEvent evt)
        {
            if (this.view != ViewMode.Pools || evt.button != 0)
            {
                return;
            }

            var row = evt.currentTarget as VisualElement;
            this.BeginPoolDrag(row != null ? row.userData as BoonWorkbenchEntry : null, null, evt);
        }

        private void OnPoolChipPointerDown(PointerDownEvent evt, BoonPoolRef pool)
        {
            if (evt.button != 0)
            {
                return;
            }

            var chip = evt.currentTarget as VisualElement;
            this.BeginPoolDrag(chip != null ? chip.userData as BoonWorkbenchEntry : null, pool, evt);
            evt.StopPropagation();
        }

        private void BeginPoolDrag(BoonWorkbenchEntry entry, BoonPoolRef fromPool, PointerDownEvent evt)
        {
            if (entry == null)
            {
                return;
            }

            this.dragEntry = entry;
            this.dragFromPool = fromPool;
            this.dragStart = evt.position;
            this.dragArmed = true;
            this.dragging = false;
            this.dragPointerId = evt.pointerId;
            this.rootVisualElement.CapturePointer(evt.pointerId);
        }

        private void OnRootPointerMove(PointerMoveEvent evt)
        {
            if (!this.dragArmed || evt.pointerId != this.dragPointerId)
            {
                return;
            }

            if (!this.dragging && (evt.position - (Vector3)this.dragStart).sqrMagnitude < 36f)
            {
                return;
            }

            if (!this.dragging)
            {
                this.dragging = true;
                this.ShowDragGhost();
            }

            this.MoveDragGhost(evt.position);
            this.HighlightDropBucket(evt.position);
        }

        private void OnRootPointerUp(PointerUpEvent evt)
        {
            if (!this.dragArmed || evt.pointerId != this.dragPointerId)
            {
                return;
            }

            if (this.dragging)
            {
                this.FinishPoolDrop(evt.position);
            }

            this.EndPoolDrag();
        }

        private void ShowDragGhost()
        {
            this.ClearDragGhost();
            this.dragGhost = new Label(this.dragEntry != null ? this.dragEntry.DisplayName : "Boon");
            this.dragGhost.AddToClassList("wb-drag-ghost");
            this.dragGhost.pickingMode = PickingMode.Ignore;
            this.rootVisualElement.Add(this.dragGhost);
        }

        private void MoveDragGhost(Vector2 position)
        {
            if (this.dragGhost == null)
            {
                return;
            }

            var local = this.rootVisualElement.WorldToLocal(position);
            this.dragGhost.style.left = local.x + 12f;
            this.dragGhost.style.top = local.y + 12f;
        }

        private void HighlightDropBucket(Vector2 position)
        {
            if (this.poolMembersPanel == null)
            {
                return;
            }

            var over = this.poolMembersPanel.worldBound.Contains(position)
                && PoolAccepts(this.selectedPool, this.dragEntry);
            this.poolMembersPanel.EnableInClassList("wb-pool-members-panel--over", over);
        }

        private VisualElement BucketAt(Vector2 position)
        {
            if (this.poolMembersPanel != null && this.poolMembersPanel.worldBound.Contains(position))
            {
                return this.poolMembersPanel;
            }

            return null;
        }

        private void FinishPoolDrop(Vector2 position)
        {
            if (this.BucketAt(position) == null || this.dragEntry == null)
            {
                return;
            }

            if (!PoolAccepts(this.selectedPool, this.dragEntry))
            {
                this.viewModel.StatusText = this.selectedPool.Label + " does not accept " + this.dragEntry.DisplayName + ".";
                return;
            }

            this.SetPoolMembership(this.selectedPool, this.dragEntry, true);
        }

        private void SetPoolMembership(BoonPoolRef pool, BoonWorkbenchEntry entry, bool member)
        {
            if (pool == null || entry == null)
            {
                return;
            }

            if (!PoolAccepts(pool, entry) && member)
            {
                this.viewModel.StatusText = pool.Label + " does not accept " + entry.DisplayName + ".";
                return;
            }

            if (!BoonWorkbenchAuthoring.SetProviderMembership(pool, entry.Asset, member, out var error))
            {
                this.viewModel.StatusText = error;
                return;
            }

            this.viewModel.StatusText = (member ? "Added '" : "Removed '") + entry.DisplayName + "' "
                + (member ? "to " : "from ") + pool.Label + ".";
            this.ReloadPools();
            this.RefreshMemberShares();
            this.RefreshValidation();
        }

        private void EndPoolDrag()
        {
            if (this.dragPointerId >= 0 && this.rootVisualElement.HasPointerCapture(this.dragPointerId))
            {
                this.rootVisualElement.ReleasePointer(this.dragPointerId);
            }

            this.dragArmed = false;
            this.dragging = false;
            this.dragPointerId = -1;
            this.dragEntry = null;
            this.dragFromPool = null;
            this.ClearDragGhost();
            if (this.poolMembersPanel != null)
            {
                this.poolMembersPanel.EnableInClassList("wb-pool-members-panel--over", false);
            }
        }

        private void ClearDragGhost()
        {
            if (this.dragGhost == null)
            {
                return;
            }

            this.dragGhost.RemoveFromHierarchy();
            this.dragGhost = null;
        }
    }
}
