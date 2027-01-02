using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using Unity.Properties;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Inspects, previews, validates, and authors Boons in one editor window.
    /// Layout and bindings live in BoonWorkbench.uxml and the row item templates.
    /// </summary>
    public sealed partial class BoonWorkbenchWindow : EditorWindow
    {
        private enum ViewMode
        {
            Author = 0,
            Tune = 1,
            Validate = 2,
            Pools = 3,
        }

        private const string UxmlPath = "Assets/Runtime/Content/Boons/Editor/BoonWorkbench/BoonWorkbench.uxml";
        private const string UssPath = "Assets/Runtime/Content/Boons/Editor/BoonWorkbench/BoonWorkbench.uss";
        private static readonly Regex PlaceholderPattern = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        private readonly BoonWorkbenchViewModel viewModel = new BoonWorkbenchViewModel();
        private readonly List<BoonWorkbenchEntry> visible = new List<BoonWorkbenchEntry>();
        private readonly List<PropertyField> propertyFields = new List<PropertyField>();
        private readonly List<SentenceState> sentenceStates = new List<SentenceState>();
        private readonly Dictionary<ScriptableObject, List<BoonIssue>> issuesByAsset =
            new Dictionary<ScriptableObject, List<BoonIssue>>();

        private string search = string.Empty;
        private int kindFilter = -1;
        private int rarityFilter = -1;
        private int tagFilter = -1;
        private string sortField = "Name";
        private bool sortAscending = true;
        private string poolSearch = string.Empty;
        private ViewMode view = ViewMode.Author;
        private bool cardFocus;
        private bool tuneSheet;
        private bool tuneChartsOpen;
        private bool inspectorHidden;
        private float lastWorkbenchWidth;
        private bool filtersOpen;
        private bool shipCheckShown;
        private string pendingFieldHint;
        private bool filterHasError;
        private bool filterMissingPool;
        private bool filterMissingIcon;
        private bool filterNoBinding;
        private bool filterUnused;
        private BoonPoolRef selectedPool;

        private BoonWorkbenchIndex index;
        private BoonWorkbenchEntry selected;
        private BoonPresentation selectedPresentation;
        private bool showAllIssues;
        private bool suppressEvents;
        private bool ignorePropertyChanges;

        private ListView listView;
        private VisualElement headerButtons;
        private ScrollView editorScroll;
        private ScrollView validationScroll;
        private VisualElement validatePools;
        private Button tabAuthor;
        private Button tabTune;
        private Button tabValidate;
        private Button tabPools;
        private VisualElement page;
        private VisualElement leftPanel;
        private VisualElement rightPanel;
        private VisualElement filtersPanel;
        private DropdownField kindFilterField;
        private DropdownField rarityFilterField;
        private DropdownField tagFilterField;
        private ListView poolListView;
        private ListView poolBoonListView;
        private VisualElement poolHeaderButtons;
        private VisualElement compareContainer;
        private VisualElement wordingContainer;
        private VisualElement tableContainer;
        private VisualElement rankFilmstrip;
        private VisualElement wordingMarks;
        private Label poolCompose;
        private VisualElement poolComposeBar;
        private VisualElement authorCardSentence;
        private int pendingBindingIndex = -1;

        private BoonPreviewViewModel Preview => this.viewModel.Preview;

        [MenuItem("Tools/Boons/Boon Workbench")]
        public static void Open()
        {
            var window = GetWindow<BoonWorkbenchWindow>();
            window.titleContent = new GUIContent("Boon Workbench");
            window.minSize = new Vector2(940f, 560f);
            window.Show();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed -= this.OnUndoRedo;
            Undo.undoRedoPerformed += this.OnUndoRedo;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= this.OnUndoRedo;
        }

        private void OnUndoRedo()
        {
            if (this.rootVisualElement == null || this.listView == null)
            {
                return;
            }

            BoonWorkbenchAuthoring.SyncProviderAssetNamesAfterUndo();
            this.ReloadIndex();
            AssetDatabase.SaveAssets();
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
            this.BindView();

            this.listView = this.rootVisualElement.Q<ListView>("boon-list");
            this.listView.fixedItemHeight = 46f;
            this.listView.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            this.listView.selectionChanged += this.OnListSelectionChanged;
            this.SetupPoolBuckets();

            this.headerButtons = this.rootVisualElement.Q<VisualElement>("header-buttons");
            this.editorScroll = this.rootVisualElement.Q<ScrollView>("editor-scroll");
            this.validationScroll = this.rootVisualElement.Q<ScrollView>("validation-scroll");
            this.page = this.rootVisualElement.Q<VisualElement>("page");
            this.leftPanel = this.rootVisualElement.Q<VisualElement>("left-panel");
            this.rightPanel = this.rootVisualElement.Q<VisualElement>("right-panel");
            this.filtersPanel = this.rootVisualElement.Q<VisualElement>("filters");

            this.SetupFilters();
            this.SetupChrome();

            this.rootVisualElement.Q<Button>("new-button").clicked += this.OnNewClicked;
            this.rootVisualElement.Q<Button>("duplicate-button").clicked += this.OnDuplicateClicked;
            this.rootVisualElement.Q<Button>("validate-all-button").clicked += this.OnValidateAllClicked;

            this.ReloadIndex();
        }

        private void SetupChrome()
        {
            this.tabAuthor = this.rootVisualElement.Q<Button>("view-author");
            this.tabTune = this.rootVisualElement.Q<Button>("view-tune");
            this.tabValidate = this.rootVisualElement.Q<Button>("view-validate");
            this.tabPools = this.rootVisualElement.Q<Button>("view-pools");
            this.tabAuthor.clicked += () => this.SetView(ViewMode.Author);
            this.tabTune.clicked += () => this.SetView(ViewMode.Tune);
            this.tabValidate.clicked += () => this.SetView(ViewMode.Validate);
            this.tabPools.clicked += () => this.SetView(ViewMode.Pools);

            this.rootVisualElement.Q<Button>("save-button").clicked += this.SaveSelectedSet;
            this.rootVisualElement.Q<Button>("revert-button").clicked += this.RevertSelected;
            this.rootVisualElement.Q<Button>("inspector-toggle").clicked += () =>
            {
                this.inspectorHidden = !this.inspectorHidden;
                this.ApplyLayout();
            };
            this.rootVisualElement.RegisterCallback<GeometryChangedEvent>(this.OnWorkbenchResized);

            this.SetupPoolsBoard();
        }

        private void SetView(ViewMode mode)
        {
            this.view = mode;
            this.cardFocus = false;
            this.shipCheckShown = false;
            this.tabAuthor.EnableInClassList("wb-tab--active", mode == ViewMode.Author);
            this.tabTune.EnableInClassList("wb-tab--active", mode == ViewMode.Tune);
            this.tabValidate.EnableInClassList("wb-tab--active", mode == ViewMode.Validate);
            this.tabPools.EnableInClassList("wb-tab--active", mode == ViewMode.Pools);
            this.ApplyLayout();
            this.BuildEditor();
            this.RefreshPreview();
            this.RefreshValidation();
        }

        private void ApplyLayout()
        {
            var setLevel = this.view == ViewMode.Validate || this.view == ViewMode.Pools;
            if (this.page != null)
            {
                this.page.EnableInClassList("wb-page--set", setLevel);
                this.page.EnableInClassList("wb-page--pools", this.view == ViewMode.Pools);
                this.page.EnableInClassList("wb-page--inspector-hidden", this.inspectorHidden);
            }

            var toggle = this.rootVisualElement.Q<Button>("inspector-toggle");
            if (toggle != null)
            {
                toggle.text = this.inspectorHidden ? "Show Inspector" : "Inspector";
            }
        }

        private void OnWorkbenchResized(GeometryChangedEvent evt)
        {
            var width = evt.newRect.width;
            if (width <= 0f)
            {
                return;
            }

            var crossed = this.lastWorkbenchWidth <= 0f
                || (this.lastWorkbenchWidth < 1080f) != (width < 1080f);
            this.lastWorkbenchWidth = width;
            if (!crossed)
            {
                return;
            }

            this.inspectorHidden = width < 1080f;
            this.ApplyLayout();
        }

        private void SetupPoolsBoard()
        {
            this.validatePools = this.rootVisualElement.Q<VisualElement>("validate-pools");
            this.tableContainer = null;
        }

        private void BindView()
        {
            this.Bind("boon-list", "itemsSource", "Items");
            this.Bind("count-label", "text", "CountText");
            this.Bind("status-label", "text", "StatusText");
            this.Bind("dirty-label", "text", "DirtyText");
            this.Bind("filter-summary", "text", "FilterSummary");
            this.Bind("save-button", "text", "SaveLabel");
            this.Bind("boon-title", "text", "Title");
            this.Bind("boon-subtitle", "text", "Subtitle");
            this.Bind("validate-all-button", "text", "ValidateAllText");

            var preview = this.Preview;
            this.Bind("bindings-list", "itemsSource", "Bindings", BindingMode.ToTarget, preview);
            this.rankFilmstrip = null;
            this.wordingMarks = null;
            this.poolCompose = this.rootVisualElement.Q<Label>("pool-compose");
            this.poolComposeBar = this.rootVisualElement.Q<VisualElement>("pool-compose-bar");
            this.Preview.propertyChanged += (_, args) =>
            {
                if (args.propertyName == "Rank" || args.propertyName == "Description" || args.propertyName == "MaxRank")
                {
                    this.RefreshFilmstrip();
                    this.RefreshLiveCardSentence();
                    this.RefreshSentences();
                    if (args.propertyName == "Rank" && this.view == ViewMode.Tune)
                    {
                        this.rootVisualElement.schedule.Execute(() => this.BuildEditor());
                    }
                }
            };
        }

        private void Bind(
            string elementName,
            string property,
            string path,
            BindingMode mode = BindingMode.ToTarget,
            object source = null)
        {
            var element = this.rootVisualElement.Q(elementName);
            if (element == null)
            {
                return;
            }

            element.SetBinding(property, new DataBinding
            {
                dataSource = source ?? this.viewModel,
                dataSourcePath = new PropertyPath(path),
                bindingMode = mode,
            });
        }

        private void OnFocus()
        {
            if (this.index == null || this.selected == null)
            {
                return;
            }

            if (this.selected.Asset == null
                || (this.selectedPresentation != null && this.selectedPresentation == null))
            {
                this.ReloadIndex();
                return;
            }

            this.RefreshPreview();
            this.RefreshValidation();
        }

        private void SetupFilters()
        {
            var searchField = this.rootVisualElement.Q<TextField>("search-field");
            searchField.SetValueWithoutNotify(string.Empty);
            searchField.tooltip = "Search name, id, kind, or text";
            searchField.textEdition.placeholder = "Search name, id, kind, or text";
            searchField.RegisterValueChangedCallback(evt =>
            {
                this.search = evt.newValue ?? string.Empty;
                this.ApplyFiltersAndReselect();
            });

            this.rootVisualElement.Q<Button>("filter-toggle").clicked += () =>
            {
                this.filtersOpen = !this.filtersOpen;
                if (this.filtersPanel != null)
                {
                    this.filtersPanel.style.display = this.filtersOpen ? DisplayStyle.Flex : DisplayStyle.None;
                }
            };

            this.kindFilterField = this.rootVisualElement.Q<DropdownField>("kind-filter");
            var kindNames = new List<string> { "All" };
            foreach (var kind in Enum.GetValues(typeof(BoonKind)).Cast<BoonKind>())
            {
                kindNames.Add(BoonWorkbenchKinds.Label(kind));
            }

            this.kindFilterField.choices = kindNames;
            this.kindFilterField.SetValueWithoutNotify("All");
            this.kindFilterField.RegisterValueChangedCallback(evt =>
            {
                this.kindFilter = kindNames.IndexOf(evt.newValue) - 1;
                this.ApplyFiltersAndReselect();
            });

            this.rarityFilterField = this.rootVisualElement.Q<DropdownField>("rarity-filter");
            var rarityNames = new List<string> { "All" };
            foreach (var rarity in Enum.GetValues(typeof(BoonRarity)).Cast<BoonRarity>())
            {
                rarityNames.Add(rarity.ToString());
            }

            this.rarityFilterField.choices = rarityNames;
            this.rarityFilterField.SetValueWithoutNotify("All");
            this.rarityFilterField.RegisterValueChangedCallback(evt =>
            {
                this.rarityFilter = rarityNames.IndexOf(evt.newValue) - 1;
                this.ApplyFiltersAndReselect();
            });

            this.tagFilterField = this.rootVisualElement.Q<DropdownField>("tag-filter");
            var tagNames = new List<string> { "All" };
            foreach (var tag in Enum.GetValues(typeof(BuildTag)).Cast<BuildTag>())
            {
                tagNames.Add(ObjectNames.NicifyVariableName(tag.ToString()));
            }

            this.tagFilterField.choices = tagNames;
            this.tagFilterField.SetValueWithoutNotify("All");
            this.tagFilterField.RegisterValueChangedCallback(evt =>
            {
                this.tagFilter = tagNames.IndexOf(evt.newValue) - 1;
                this.ApplyFiltersAndReselect();
            });

            var sortFieldControl = this.rootVisualElement.Q<DropdownField>("sort-field");
            sortFieldControl.choices = new List<string> { "Name", "Rarity", "Kind", "Rank Cap" };
            sortFieldControl.SetValueWithoutNotify(this.sortField);
            sortFieldControl.RegisterValueChangedCallback(evt =>
            {
                this.sortField = string.IsNullOrEmpty(evt.newValue) ? "Name" : evt.newValue;
                this.ApplyFiltersAndReselect();
            });

            var sortDirection = this.rootVisualElement.Q<Button>("sort-direction");
            sortDirection.clicked += () =>
            {
                this.sortAscending = !this.sortAscending;
                sortDirection.text = this.sortAscending ? "Asc" : "Desc";
                this.ApplyFiltersAndReselect();
            };
        }

        private void ResetFilterControls()
        {
            this.search = string.Empty;
            this.kindFilter = -1;
            this.rarityFilter = -1;
            this.tagFilter = -1;
            var searchField = this.rootVisualElement.Q<TextField>("search-field");
            if (searchField != null)
            {
                searchField.SetValueWithoutNotify(string.Empty);
            }

            this.kindFilterField?.SetValueWithoutNotify("All");
            this.rarityFilterField?.SetValueWithoutNotify("All");
            this.tagFilterField?.SetValueWithoutNotify("All");
        }

        private void ReloadIndex()
        {
            var previousAsset = this.selected != null ? this.selected.Asset : null;
            this.index = BoonWorkbenchIndex.Load();
            this.RebuildIssueCache();
            this.ApplyFilters();
            var entry = previousAsset != null ? this.index.FindByAsset(previousAsset) : null;
            if (entry == null && this.selected == null && this.visible.Count > 0)
            {
                entry = this.visible[0];
            }

            this.SetSelected(entry);
            this.ReloadPools();
        }

        private void ReloadAndSelect(ScriptableObject asset)
        {
            this.selected = null;
            this.index = BoonWorkbenchIndex.Load();
            this.RebuildIssueCache();
            this.ApplyFilters();
            var entry = this.index.FindByAsset(asset);
            if (entry == null && this.visible.Count > 0)
            {
                entry = this.visible[0];
            }

            this.SetSelected(entry);
        }

        private void ApplyFiltersAndReselect()
        {
            var keep = this.selected;
            this.ApplyFilters();
            if (keep == null)
            {
                keep = this.visible.Count > 0 ? this.visible[0] : null;
            }

            this.SetSelected(keep);
            if (this.view == ViewMode.Validate)
            {
                this.BuildEditor();
            }
        }

        private void ApplyFilters()
        {
            if (this.index == null)
            {
                return;
            }

            this.visible.Clear();
            for (var i = 0; i < this.index.Entries.Count; i++)
            {
                var entry = this.index.Entries[i];
                if (this.MatchesFilters(entry))
                {
                    this.visible.Add(entry);
                }
            }

            this.visible.Sort((left, right) => BoonWorkbenchVisuals.CompareListEntries(
                left,
                right,
                this.sortField,
                this.sortAscending));
            var rows = new List<BoonListItemViewModel>();
            for (var i = 0; i < this.visible.Count; i++)
            {
                rows.Add(this.CreateListRow(this.visible[i]));
            }

            this.viewModel.Items = rows;
            this.viewModel.CountText = this.visible.Count + " of " + this.index.Entries.Count + " Boons";
            this.viewModel.FilterSummary = this.ActiveFilterSummary();
            var filterSummary = this.rootVisualElement.Q<Label>("filter-summary");
            if (filterSummary != null)
            {
                filterSummary.style.display = string.IsNullOrEmpty(this.viewModel.FilterSummary)
                    ? DisplayStyle.None
                    : DisplayStyle.Flex;
            }
        }

        private bool IsVisible(BoonWorkbenchEntry entry)
        {
            if (entry == null || entry.Asset == null)
            {
                return false;
            }

            for (var i = 0; i < this.visible.Count; i++)
            {
                if (this.visible[i] != null && ReferenceEquals(this.visible[i].Asset, entry.Asset))
                {
                    return true;
                }
            }

            return false;
        }

        private BoonListItemViewModel CreateListRow(BoonWorkbenchEntry entry)
        {
            var mark = string.Empty;
            var issueClass = string.Empty;
            if (entry != null && entry.Asset != null && this.issuesByAsset.TryGetValue(entry.Asset, out var issues))
            {
                var errors = 0;
                var warnings = 0;
                for (var i = 0; i < issues.Count; i++)
                {
                    if (issues[i].Severity == BoonIssueSeverity.Error)
                    {
                        errors++;
                    }
                    else
                    {
                        warnings++;
                    }
                }

                if (errors > 0)
                {
                    mark = "ERR";
                    issueClass = "error";
                }
                else if (warnings > 0)
                {
                    mark = "WARN";
                    issueClass = "warning";
                }
            }

            return new BoonListItemViewModel(entry, mark, issueClass);
        }

        private string ActiveFilterSummary()
        {
            var parts = new List<string>();
            if (this.kindFilter >= 0)
            {
                var kinds = Enum.GetValues(typeof(BoonKind)).Cast<BoonKind>().ToArray();
                if (this.kindFilter < kinds.Length)
                {
                    parts.Add(BoonWorkbenchKinds.Label(kinds[this.kindFilter]));
                }
            }

            if (this.rarityFilter >= 0)
            {
                parts.Add(((BoonRarity)this.rarityFilter).ToString());
            }

            if (this.tagFilter >= 0)
            {
                var tags = Enum.GetValues(typeof(BuildTag)).Cast<BuildTag>().ToArray();
                if (this.tagFilter < tags.Length)
                {
                    parts.Add(ObjectNames.NicifyVariableName(tags[this.tagFilter].ToString()));
                }
            }

            return parts.Count == 0 ? string.Empty : string.Join("  ·  ", parts);
        }

        private void RebuildIssueCache()
        {
            this.issuesByAsset.Clear();
            if (this.index == null)
            {
                return;
            }

            var issues = BoonWorkbenchValidator.ValidateAll(this.index);
            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                if (issue.BoonAsset == null)
                {
                    continue;
                }

                if (!this.issuesByAsset.TryGetValue(issue.BoonAsset, out var list))
                {
                    list = new List<BoonIssue>();
                    this.issuesByAsset[issue.BoonAsset] = list;
                }

                list.Add(issue);
            }
        }

        private bool MatchesFilters(BoonWorkbenchEntry entry)
        {
            if (this.kindFilter >= 0)
            {
                var kinds = Enum.GetValues(typeof(BoonKind)).Cast<BoonKind>().ToArray();
                if (this.kindFilter >= kinds.Length || entry.Kind != kinds[this.kindFilter])
                {
                    return false;
                }
            }

            if (this.rarityFilter >= 0 && (int)entry.Rarity != this.rarityFilter)
            {
                return false;
            }

            if (this.tagFilter >= 0)
            {
                var tags = Enum.GetValues(typeof(BuildTag)).Cast<BuildTag>().ToArray();
                if (this.tagFilter >= tags.Length || entry.Tags == null || !entry.Tags.Contains(tags[this.tagFilter]))
                {
                    return false;
                }
            }

            if (string.IsNullOrEmpty(this.search))
            {
                return true;
            }

            var needle = this.search.Trim();
            var inName = !string.IsNullOrEmpty(entry.DisplayName)
                && entry.DisplayName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
            var inId = !string.IsNullOrEmpty(entry.Id)
                && entry.Id.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
            var inKind = BoonWorkbenchKinds.Label(entry.Kind).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
            var text = CardTextOf(entry);
            var inText = !string.IsNullOrEmpty(text)
                && text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
            return inName || inId || inKind || inText;
        }

        private static string CardTextOf(BoonWorkbenchEntry entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            if (entry.Presentation != null)
            {
                return (entry.Presentation.Description ?? string.Empty) + " " + (entry.Presentation.FlavorText ?? string.Empty);
            }

            if (entry.Asset is RelicDefinition relic)
            {
                return (relic.Description ?? string.Empty) + " " + (relic.FlavorText ?? string.Empty);
            }

            if (entry.Asset is EvolutionDefinition evolution)
            {
                return (evolution.Description ?? string.Empty) + " " + (evolution.FlavorText ?? string.Empty);
            }

            return entry.Boon != null ? entry.Boon.Description ?? string.Empty : string.Empty;
        }

        private void OnListSelectionChanged(IEnumerable<object> items)
        {
            if (this.suppressEvents)
            {
                return;
            }

            var row = items != null ? items.FirstOrDefault() as BoonListItemViewModel : null;
            var entry = row != null ? row.Entry : null;
            if (ReferenceEquals(entry, this.selected))
            {
                return;
            }

            this.selected = entry;
            this.BuildEditor();
            this.RefreshPreview(false);
            this.RefreshValidation();
        }

        private void SetSelected(BoonWorkbenchEntry entry)
        {
            this.selected = entry;
            this.suppressEvents = true;
            if (entry != null && this.IsVisible(entry))
            {
                var visibleIndex = 0;
                for (var i = 0; i < this.visible.Count; i++)
                {
                    if (ReferenceEquals(this.visible[i].Asset, entry.Asset))
                    {
                        visibleIndex = i;
                        break;
                    }
                }

                this.listView.SetSelection(visibleIndex);
            }
            else
            {
                this.listView.ClearSelection();
            }

            this.suppressEvents = false;

            this.BuildEditor();
            this.RefreshPreview(false);
            this.RefreshValidation();
        }

        private void BuildEditor()
        {
            this.ignorePropertyChanges = true;
            this.rootVisualElement.schedule.Execute(() => this.ignorePropertyChanges = false);
            for (var i = 0; i < this.propertyFields.Count; i++)
            {
                if (this.propertyFields[i] != null)
                {
                    this.propertyFields[i].Unbind();
                }
            }

            this.propertyFields.Clear();
            this.sentenceStates.Clear();
            this.editorScroll.Clear();
            this.headerButtons.Clear();
            this.compareContainer = null;
            this.wordingContainer = null;
            this.tableContainer = null;
            this.authorCardSentence = null;
            this.wordingMarks = null;
            this.selectedPresentation = this.selected != null ? this.selected.Presentation : null;

            var showPools = this.view == ViewMode.Pools;
            this.editorScroll.style.display = showPools ? DisplayStyle.None : DisplayStyle.Flex;
            this.validatePools.style.display = showPools ? DisplayStyle.Flex : DisplayStyle.None;
            this.ApplyLayout();
            this.RefreshDirtyState();

            if (showPools)
            {
                this.viewModel.Title = "Pools";
                this.viewModel.Subtitle = "Pick a pool, edit membership and weights, then read the mix on the right.";
                this.ReloadPools();
                return;
            }

            if (this.view == ViewMode.Validate)
            {
                this.viewModel.Title = "Validate";
                this.viewModel.Subtitle = this.ActiveFilterSummary();
                this.BuildValidateEditor();
                return;
            }

            if (this.view == ViewMode.Tune && this.tuneSheet)
            {
                this.BuildTuneSheet();
                return;
            }

            if (this.selected == null || this.selected.Asset == null)
            {
                this.viewModel.Title = this.view == ViewMode.Tune ? "Tune" : "Boon Workbench";
                this.viewModel.Subtitle = "Select a Boon on the left.";
                if (this.view == ViewMode.Tune)
                {
                    var modes = new VisualElement();
                    modes.AddToClassList("wb-chips");
                    this.editorScroll.Add(modes);
                    this.AddTuneModeChip(modes, "Boon", false);
                    this.AddTuneModeChip(modes, "Sheet", true);
                }

                return;
            }

            var asset = this.selected.Asset;
            this.viewModel.Title = this.selected.DisplayName;
            var filteredOut = !this.IsVisible(this.selected);
            this.viewModel.Subtitle = BoonWorkbenchVisuals.QuietSubtitle(this.selected, filteredOut);

            this.AddHeaderButton("Select Asset", () =>
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }, true);
            if (this.selectedPresentation != null)
            {
                var presentation = this.selectedPresentation;
                this.AddHeaderButton("Select Presentation", () =>
                {
                    Selection.activeObject = presentation;
                    EditorGUIUtility.PingObject(presentation);
                }, true);
            }

            if (this.view == ViewMode.Author)
            {
                this.AddHeaderButton(this.cardFocus ? "Exit Card focus" : "Card focus", () =>
                {
                    this.cardFocus = !this.cardFocus;
                    this.BuildEditor();
                    this.RefreshWordingChecks();
                }, true);
            }
            else if (this.view == ViewMode.Tune)
            {
                this.AddHeaderButton("Open in Author", () => this.SetView(ViewMode.Author), true);
                this.AddHeaderButton("Sheet", () =>
                {
                    this.tuneSheet = true;
                    this.BuildEditor();
                }, true);
            }

            if (this.view == ViewMode.Author)
            {
                this.AddAuthorCard();
                this.BuildAuthorEditor();
            }
            else if (this.view == ViewMode.Tune)
            {
                this.AddAuthorCard();
                this.BuildTuneEditor();
            }

            this.JumpToPendingField();
        }

        private void BuildAuthorEditor()
        {
            var asset = this.selected.Asset;
            if (asset is BoonTemplate template)
            {
                this.BuildTemplateAuthor(template);
            }
            else if (asset is RelicDefinition relic)
            {
                this.BuildRelicAuthor(relic);
            }
            else if (asset is EvolutionDefinition evolution)
            {
                this.BuildEvolutionAuthor(evolution);
            }

            if (!this.cardFocus)
            {
                this.BuildPoolsSection();
            }
        }

        private void AddHeaderButton(string text, Action onClick, bool quiet = false)
        {
            var button = new Button(onClick)
            {
                text = text,
            };
            button.AddToClassList(quiet ? "wb-small-button" : "wb-button");
            this.headerButtons.Add(button);
        }

        private void BuildTemplateAuthor(BoonTemplate template)
        {
            var templateSo = new SerializedObject(template);
            if (this.cardFocus)
            {
                if (this.selectedPresentation != null)
                {
                    this.BuildTemplateCardSection(this.selectedPresentation, true);
                    this.AddWordingChecks();
                }
                else
                {
                    this.AddMissingPresentation(template);
                }

                return;
            }

            var identity = this.AddNamedSection("identity", "Identity");
            if (this.selectedPresentation != null)
            {
                var presentationSo = new SerializedObject(this.selectedPresentation);
                this.AddProperty(identity, presentationSo, "displayName", "Display Name");
                this.AddIconWell(identity, presentationSo, "icon");
            }
            else
            {
                this.AddMissingPresentation(template);
            }

            this.AddLockedKind(identity, template.Kind);
            this.AddProperty(identity, templateSo, "rarity", "Rarity");
            this.AddBuildTagChips(identity, templateSo, "tags", "Build Tags");

            if (this.selectedPresentation != null)
            {
                this.BuildTemplateCardSection(this.selectedPresentation, false);
            }

            var rules = this.AddNamedSection("rules", "Rules");
            this.AddRankCapField(rules, templateSo, template.RankCap);
            this.AddProperty(rules, templateSo, "isUnique", "Is Unique");
            this.AddRankModeChips(rules, templateSo);
            var advanced = new Foldout { text = "Offer Rules", value = false };
            advanced.AddToClassList("wb-raw-foldout");
            rules.Add(advanced);
            this.AddProperty(advanced, templateSo, "weaponFilter", "Weapon Filter");
            this.AddProperty(advanced, templateSo, "requiresVerb", "Required Verb");
            this.AddProperty(advanced, templateSo, "requiresBoon", "Required Boon");
            this.AddProperty(advanced, templateSo, "excludedIds", "Excluded Ids");
            this.AddProperty(advanced, templateSo, "prerequisites", "Prerequisites");

            this.AddEffectsSummary();
        }

        private void AddMissingPresentation(BoonTemplate template)
        {
            var partner = AddSection(
                this.editorScroll,
                "Card Presentation",
                "Card display text, icon, and value bindings live on the presentation asset.");
            partner.Add(new HelpBox(
                "No BoonPresentation links to this template. Card text and icon cannot show until you create or attach one.",
                HelpBoxMessageType.Warning));
            var create = new Button(() => this.OnCreatePresentation(template))
            {
                text = "Create Presentation",
            };
            partner.Add(create);
            if (this.selectedPresentation != null)
            {
                var row = new VisualElement();
                row.AddToClassList("wb-partner-row");
                var field = new ObjectField("Presentation")
                {
                    objectType = typeof(BoonPresentation),
                    allowSceneObjects = false,
                };
                field.AddToClassList("wb-partner-field");
                field.SetValueWithoutNotify(this.selectedPresentation);
                field.RegisterValueChangedCallback(evt =>
                    this.OnPresentationPicked(template, evt.newValue as BoonPresentation));
                row.Add(field);
                partner.Add(row);
            }
        }

        private void BuildTemplateCardSection(BoonPresentation presentation, bool focus)
        {
            var presentationSo = new SerializedObject(presentation);
            var card = this.AddNamedSection(
                "card",
                "Card",
                "Click a value on the card text to edit its source.");
            this.AddSentenceBinding(card, presentationSo, "description", "bindings", "Description");
            this.AddSentenceBinding(card, presentationSo, "rankDescriptionFormat", "rankBindings", "Rank description");
            this.AddSentenceBinding(card, presentationSo, "rankTextFormat", "rankBindings", "Rank text");
            var textFoldout = new Foldout { text = "Edit card text", value = focus };
            textFoldout.AddToClassList("wb-raw-foldout");
            card.Add(textFoldout);
            this.AddProperty(textFoldout, presentationSo, "description", "Description");
            this.AddProperty(textFoldout, presentationSo, "flavorText", "Flavor Text");
            this.AddProperty(textFoldout, presentationSo, "rankDescriptionFormat", "Rank Description Format");
            this.AddProperty(textFoldout, presentationSo, "rankTextFormat", "Rank Text Format");
            this.AddRawBindingsFoldout(card, presentationSo, "bindings", "rankBindings");
        }

        private void BuildRelicAuthor(RelicDefinition relic)
        {
            var serialized = new SerializedObject(relic);
            if (this.cardFocus)
            {
                this.BuildSentenceCardSection(serialized, true);
                this.AddWordingChecks();
                return;
            }

            var identity = this.AddNamedSection("identity", "Identity");
            this.AddProperty(identity, serialized, "id", "Id");
            this.AddProperty(identity, serialized, "displayName", "Display Name");
            this.AddIconWell(identity, serialized, "icon");
            this.AddLockedKind(identity, relic.Kind);
            this.AddProperty(identity, serialized, "rarity", "Rarity");
            this.AddBuildTagChips(identity, serialized, "tags", "Build Tags");

            this.BuildSentenceCardSection(serialized, false);

            var rules = this.AddNamedSection("rules", "Rules");
            this.AddRankCapField(rules, serialized, relic.RankCap);
            this.AddRankModeChips(rules, serialized);
            this.AddRuleCard(rules, serialized, relic);
            this.AddBuildTagChips(rules, serialized, "leanToward", "Favor Build Tags");
            this.AddBuildTagChips(rules, serialized, "drop", "Avoid Build Tags");
            var advanced = new Foldout { text = "Offer Rules", value = false };
            advanced.AddToClassList("wb-raw-foldout");
            rules.Add(advanced);
            this.AddProperty(advanced, serialized, "requiresMetaUnlock", "Requires Unlock");
            this.AddProperty(advanced, serialized, "weaponFilter", "Weapon Filter");
            this.AddProperty(advanced, serialized, "requiresVerb", "Required Verb");
            this.AddProperty(advanced, serialized, "excludedIds", "Excluded Ids");
            this.AddProperty(advanced, serialized, "prerequisites", "Prerequisites");

            this.AddEffectsSummary();
        }

        private void BuildSentenceCardSection(SerializedObject serialized, bool focus)
        {
            var card = this.AddNamedSection(
                "card",
                "Card",
                "Click a value on the card text to edit its source.");
            this.AddSentenceBinding(card, serialized, "description", "bindings", "Description");
            this.AddSentenceBinding(card, serialized, "rankDescriptionFormat", "rankBindings", "Rank description");
            var textFoldout = new Foldout { text = "Edit card text", value = focus };
            textFoldout.AddToClassList("wb-raw-foldout");
            card.Add(textFoldout);
            this.AddProperty(textFoldout, serialized, "description", "Description");
            this.AddProperty(textFoldout, serialized, "flavorText", "Flavor Text");
            this.AddProperty(textFoldout, serialized, "rankDescriptionFormat", "Rank Description Format");
            this.AddRawBindingsFoldout(card, serialized, "bindings", "rankBindings");
        }

        private void BuildEvolutionAuthor(EvolutionDefinition evolution)
        {
            var serialized = new SerializedObject(evolution);
            if (this.cardFocus)
            {
                var cardFocus = this.AddNamedSection("card", "Card");
                this.AddProperty(cardFocus, serialized, "description", "Description");
                this.AddProperty(cardFocus, serialized, "flavorText", "Flavor Text");
                this.AddWordingChecks();
                return;
            }

            var identity = this.AddNamedSection("identity", "Identity");
            this.AddProperty(identity, serialized, "id", "Id");
            this.AddProperty(identity, serialized, "displayName", "Display Name");
            this.AddIconWell(identity, serialized, "icon");
            this.AddLockedKind(identity, evolution.Kind);
            this.AddProperty(identity, serialized, "rarity", "Rarity");
            this.AddBuildTagChips(identity, serialized, "tags", "Build Tags");

            var card = this.AddNamedSection("card", "Card", "Evolution cards use authored text. Bindings are not on this asset.");
            this.AddProperty(card, serialized, "description", "Description");
            this.AddProperty(card, serialized, "flavorText", "Flavor Text");

            var rules = this.AddNamedSection("rules", "Rules");
            this.AddProperty(rules, serialized, "target", "Target");
            this.AddLinkedPassiveBoon(rules, serialized, "requiredRelicId");
            this.AddProperty(rules, serialized, "prerequisites", "Prerequisites");

            this.AddEffectsSummary();
        }

        private VisualElement AddNamedSection(string name, string title, string hint = null)
        {
            var section = AddSection(this.editorScroll, title, hint);
            section.name = "section-" + name;
            return section;
        }

        private void AddLockedKind(VisualElement parent, BoonKind kind)
        {
            var row = new VisualElement();
            row.AddToClassList("wb-partner-row");
            var label = new Label("Kind");
            label.AddToClassList("wb-tags-label");
            label.style.minWidth = 130;
            row.Add(label);
            var value = new Label(BoonWorkbenchKinds.Label(kind));
            value.AddToClassList("wb-hint");
            row.Add(value);
            parent.Add(row);
            var note = new Label("Kind is locked after create. Duplicate the Boon to author a different Kind.");
            note.AddToClassList("wb-hint");
            parent.Add(note);
        }

        private void AddRankCapField(VisualElement parent, SerializedObject serialized, int rankCap)
        {
            this.AddProperty(parent, serialized, "maxStacks", "Rank Cap");
            this.AddRankCapPips(parent, rankCap);
            var hint = new Label(rankCap <= 0 ? "Uncapped. Rank Cap 0 means this Boon has no highest Rank." : "Highest Rank this Boon can reach.");
            hint.AddToClassList("wb-hint");
            hint.name = "rank-cap-hint";
            parent.Add(hint);
        }

        private void AddWordingChecks()
        {
            var section = AddSection(this.editorScroll, "Wording Checks", "Hints only. They do not block saving.");
            this.wordingContainer = new VisualElement();
            section.Add(this.wordingContainer);
            this.RefreshWordingChecks();
        }

        private void RefreshWordingChecks()
        {
            if (this.wordingContainer == null || this.selected == null)
            {
                return;
            }

            this.wordingContainer.Clear();
            var displayName = this.selected.Boon.DisplayName ?? string.Empty;
            var description = this.selectedPresentation != null
                ? this.selectedPresentation.Description
                : this.selected.Boon.Description ?? string.Empty;
            string flavor = string.Empty;
            if (this.selectedPresentation != null)
            {
                flavor = this.selectedPresentation.FlavorText;
            }
            else if (this.selected.Asset is RelicDefinition relic)
            {
                flavor = relic.FlavorText;
            }
            else if (this.selected.Asset is EvolutionDefinition evolution)
            {
                flavor = evolution.FlavorText;
            }

            AddWordingRow("Display name", displayName.Length + " characters", displayName.Length == 0 ? "wb-bad" : displayName.Length > 24 ? "wb-warn" : "wb-ok");
            AddWordingRow("Description", description.Length + " characters", description.Length == 0 ? "wb-bad" : description.Length > 180 ? "wb-warn" : "wb-ok");
            AddWordingRow("Flavor text", flavor.Length == 0 ? "Not set" : flavor.Length + " characters", flavor.Length == 0 ? "wb-warn" : flavor.Length > 120 ? "wb-warn" : "wb-ok");
            var placeholderCount = PlaceholderPattern.Matches(description).Count;
            AddWordingRow("Placeholders in description", placeholderCount.ToString(), placeholderCount > 0 && this.selectedPresentation != null && this.selectedPresentation.Bindings.Count == 0 ? "wb-bad" : "wb-ok");
            var unused = 0;
            if (this.selectedPresentation != null)
            {
                var bindings = this.selectedPresentation.Bindings;
                for (var i = 0; i < bindings.Count; i++)
                {
                    if (bindings[i] != null && !PlaceholderUses(description, bindings[i].Index))
                    {
                        unused++;
                    }
                }
            }

            AddWordingRow("Unused bindings", unused == 0 ? "None" : unused.ToString(), unused == 0 ? "wb-ok" : "wb-warn");
        }

        private void AddWordingRow(string label, string value, string colorClass)
        {
            var row = new VisualElement();
            row.AddToClassList("wb-table-row");
            var name = new Label(label);
            name.AddToClassList("wb-table-cell");
            name.style.flexGrow = 1;
            row.Add(name);
            var valueLabel = new Label(value);
            valueLabel.AddToClassList("wb-table-cell");
            valueLabel.AddToClassList(colorClass);
            valueLabel.style.width = 130;
            valueLabel.style.flexShrink = 0;
            row.Add(valueLabel);
            this.wordingContainer.Add(row);
        }

        private void AddCardFocusPreview()
        {
            var preview = this.Preview;
            var card = new VisualElement();
            card.AddToClassList("wb-card");
            card.style.marginBottom = 8;
            card.SetBinding("style.borderTopColor", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RarityColor"), bindingMode = BindingMode.ToTarget });
            card.SetBinding("style.borderRightColor", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RarityColor"), bindingMode = BindingMode.ToTarget });
            card.SetBinding("style.borderBottomColor", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RarityColor"), bindingMode = BindingMode.ToTarget });
            card.SetBinding("style.borderLeftColor", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RarityColor"), bindingMode = BindingMode.ToTarget });
            var top = new VisualElement();
            top.AddToClassList("wb-card-top");
            card.Add(top);
            var icon = new Image();
            icon.AddToClassList("wb-card-icon");
            icon.SetBinding("sprite", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("Icon"), bindingMode = BindingMode.ToTarget });
            top.Add(icon);
            var heading = new VisualElement();
            heading.AddToClassList("wb-card-heading");
            top.Add(heading);
            var name = new Label();
            name.AddToClassList("wb-card-name");
            name.SetBinding("text", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("DisplayName"), bindingMode = BindingMode.ToTarget });
            heading.Add(name);
            var rank = new Label();
            rank.AddToClassList("wb-card-rank");
            rank.SetBinding("text", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RankLabel"), bindingMode = BindingMode.ToTarget });
            rank.SetBinding("style.color", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RarityColor"), bindingMode = BindingMode.ToTarget });
            heading.Add(rank);
            var sentence = new VisualElement();
            sentence.AddToClassList("wb-sentence");
            sentence.AddToClassList("wb-card-sentence");
            sentence.name = "author-card-sentence";
            card.Add(sentence);
            this.authorCardSentence = sentence;
            this.FillLiveCardSentence(sentence);
            var flavor = new Label();
            flavor.AddToClassList("wb-card-flavor");
            flavor.SetBinding("text", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("Flavor"), bindingMode = BindingMode.ToTarget });
            card.Add(flavor);
            var rankText = new Label();
            rankText.AddToClassList("wb-card-rank-text");
            rankText.SetBinding("text", new DataBinding { dataSource = preview, dataSourcePath = new PropertyPath("RankText"), bindingMode = BindingMode.ToTarget });
            card.Add(rankText);
            this.editorScroll.Add(card);
        }

        private void AddAuthorCard()
        {
            this.AddCardFocusPreview();
            var filmstrip = new VisualElement();
            filmstrip.AddToClassList("wb-filmstrip");
            filmstrip.name = "author-filmstrip";
            this.editorScroll.Add(filmstrip);
            this.FillFilmstrip(filmstrip);
            var marks = new VisualElement();
            marks.AddToClassList("wb-wording-marks");
            marks.name = "author-wording-marks";
            this.editorScroll.Add(marks);
            this.wordingMarks = marks;
            this.RefreshWordingMarks();
        }

        private void RefreshFilmstrip()
        {
            this.FillFilmstrip(this.rankFilmstrip);
            var authorStrip = this.editorScroll != null
                ? this.editorScroll.Q<VisualElement>("author-filmstrip")
                : null;
            this.FillFilmstrip(authorStrip);
        }

        private void RefreshLiveCardSentence()
        {
            this.FillLiveCardSentence(this.authorCardSentence);
        }

        private void FillLiveCardSentence(VisualElement sentence)
        {
            if (sentence == null)
            {
                return;
            }

            sentence.Clear();
            if (this.selected == null || this.selected.Boon == null)
            {
                return;
            }

            var preview = BoonWorkbenchPreview.For(
                this.selected.Boon,
                this.Preview.Rank,
                this.selectedPresentation);
            var text = preview.Description ?? string.Empty;
            if (string.IsNullOrEmpty(text))
            {
                var empty = new Label("No card text yet.");
                empty.AddToClassList("wb-hint");
                sentence.Add(empty);
                return;
            }

            var used = new bool[text.Length];
            var spans = new List<LiveCardSpan>();
            for (var i = 0; i < preview.Bindings.Count; i++)
            {
                var binding = preview.Bindings[i];
                if (!binding.Used
                    || string.IsNullOrEmpty(binding.Value)
                    || binding.Value == CardTextResolver.MissingValue)
                {
                    continue;
                }

                var start = 0;
                while (start < text.Length)
                {
                    var found = BoonWorkbenchVisuals.FindValueSpan(text, binding.Value, start);
                    if (found < 0)
                    {
                        break;
                    }

                    var overlaps = false;
                    for (var c = 0; c < binding.Value.Length && found + c < used.Length; c++)
                    {
                        if (used[found + c])
                        {
                            overlaps = true;
                            break;
                        }
                    }

                    var length = binding.Value.Length;
                    if (found + length < text.Length && text[found + length] == '%')
                    {
                        length++;
                    }

                    if (!overlaps && found + length <= used.Length)
                    {
                        for (var c = 0; c < length; c++)
                        {
                            used[found + c] = true;
                        }

                        spans.Add(new LiveCardSpan
                        {
                            Start = found,
                            Length = length,
                            Index = binding.Index,
                            Source = binding.Source,
                        });
                        break;
                    }

                    start = found + 1;
                }
            }

            spans.Sort((left, right) => left.Start.CompareTo(right.Start));
            var position = 0;
            for (var i = 0; i < spans.Count; i++)
            {
                var span = spans[i];
                if (span.Start > position)
                {
                    sentence.Add(MakeSentenceText(text.Substring(position, span.Start - position)));
                }

                var captured = span.Index;
                var token = new Button(() => this.OpenCardBinding(captured))
                {
                    text = text.Substring(span.Start, span.Length),
                };
                token.AddToClassList("wb-chip");
                token.AddToClassList("wb-sentence-token");
                token.AddToClassList("wb-card-token");
                token.tooltip = (span.Source ?? "Card value") + ". Click to edit this value.";
                sentence.Add(token);
                position = span.Start + span.Length;
            }

            if (position < text.Length)
            {
                sentence.Add(MakeSentenceText(text.Substring(position)));
            }
        }

        private void OpenCardBinding(int index)
        {
            this.pendingFieldHint = "card";
            this.pendingBindingIndex = index;
            if (this.view != ViewMode.Author)
            {
                this.SetView(ViewMode.Author);
                return;
            }

            this.BuildEditor();
        }

        private sealed class LiveCardSpan
        {
            public int Start;
            public int Length;
            public int Index;
            public string Source;
        }

        private void FillFilmstrip(VisualElement strip)
        {
            if (strip == null)
            {
                return;
            }

            strip.Clear();
            if (this.selected == null || this.selected.Boon == null)
            {
                return;
            }

            var count = Mathf.Max(1, this.Preview.MaxRank);
            for (var rank = 1; rank <= count; rank++)
            {
                var preview = BoonWorkbenchPreview.For(this.selected.Boon, rank, this.selectedPresentation);
                var captured = rank;
                var card = new Button(() => this.Preview.Rank = captured);
                card.AddToClassList("wb-filmstrip-card");
                card.EnableInClassList("wb-filmstrip-card--on", rank == this.Preview.Rank);
                var rankLabel = new Label("Rank " + rank);
                rankLabel.AddToClassList("wb-filmstrip-rank");
                card.Add(rankLabel);
                var hero = preview.Bindings.Count > 0 && !string.IsNullOrEmpty(preview.Bindings[0].Value)
                    ? preview.Bindings[0].Value
                    : preview.Description;
                var value = new Label(hero);
                value.AddToClassList("wb-filmstrip-value");
                card.Add(value);
                strip.Add(card);
            }
        }

        private void RefreshWordingMarks()
        {
            if (this.wordingMarks == null)
            {
                return;
            }

            this.wordingMarks.Clear();
            if (this.selected == null || this.selected.Boon == null)
            {
                return;
            }

            var description = this.selectedPresentation != null
                ? this.selectedPresentation.Description
                : this.selected.Boon.Description ?? string.Empty;
            this.AddWordingMark("Name " + (this.selected.DisplayName ?? string.Empty).Length, (this.selected.DisplayName ?? string.Empty).Length == 0);
            this.AddWordingMark("Text " + description.Length, description.Length == 0 || description.Length > 180);
            var placeholders = PlaceholderPattern.Matches(description).Count;
            var unbound = this.Preview.Bindings != null
                && this.Preview.Bindings.Exists(row => row.Text.IndexOf("Missing binding", StringComparison.Ordinal) >= 0);
            this.AddWordingMark(placeholders + " values", unbound);
        }

        private void AddWordingMark(string text, bool warn)
        {
            var chip = new Label(text);
            chip.AddToClassList("wb-chip");
            if (warn)
            {
                chip.AddToClassList("wb-chip--missing");
            }

            this.wordingMarks.Add(chip);
        }

        private void AddIconWell(VisualElement parent, SerializedObject serialized, string propertyName)
        {
            var property = serialized.FindProperty(propertyName);
            var well = new VisualElement();
            well.AddToClassList("wb-icon-well");
            var image = new Image();
            image.AddToClassList("wb-icon-well-image");
            image.sprite = property != null ? property.objectReferenceValue as Sprite : null;
            well.Add(image);
            parent.Add(well);
            this.AddProperty(parent, serialized, propertyName, "Icon");
        }

        private void AddRankModeChips(VisualElement parent, SerializedObject serialized)
        {
            var property = serialized.FindProperty("rankMode");
            if (property == null)
            {
                return;
            }

            var label = new Label("Rank Mode");
            label.AddToClassList("wb-tags-label");
            parent.Add(label);
            var chips = new VisualElement();
            chips.AddToClassList("wb-chips");
            parent.Add(chips);
            this.AddRankModeChip(chips, serialized, property, BoonRankMode.Additive, "Additive");
            this.AddRankModeChip(chips, serialized, property, BoonRankMode.Absolute, "Absolute");
            var hint = new Label(BoonWorkbenchVisuals.RankModeLabel((BoonRankMode)property.intValue));
            hint.AddToClassList("wb-hint");
            parent.Add(hint);
        }

        private void AddRankModeChip(
            VisualElement parent,
            SerializedObject serialized,
            SerializedProperty property,
            BoonRankMode mode,
            string label)
        {
            var chip = new Button(() =>
            {
                serialized.Update();
                property.intValue = (int)mode;
                serialized.ApplyModifiedProperties();
                this.OnPropertyChanged(serialized);
                this.BuildEditor();
            })
            {
                text = label,
            };
            chip.AddToClassList("wb-chip");
            chip.EnableInClassList("wb-chip--on", property.intValue == (int)mode);
            parent.Add(chip);
        }

        private void AddRankCapPips(VisualElement parent, int rankCap)
        {
            var pips = new VisualElement();
            pips.AddToClassList("wb-pips");
            parent.Add(pips);
            if (rankCap <= 0)
            {
                var badge = new Label("Uncapped");
                badge.AddToClassList("wb-chip");
                badge.AddToClassList("wb-chip--on");
                pips.Add(badge);
                return;
            }

            var shown = Mathf.Min(rankCap, 8);
            for (var i = 1; i <= shown; i++)
            {
                var pip = new VisualElement();
                pip.AddToClassList("wb-pip");
                pip.AddToClassList("wb-pip--on");
                pips.Add(pip);
            }
        }

        private void AddRankCurve(VisualElement parent, SerializedObject serialized)
        {
            var boon = this.selected != null ? this.selected.Boon : null;
            var values = BoonWorkbenchVisuals.RankCurveValues(boon);
            if (values.Count == 0)
            {
                return;
            }

            var authored = BoonWorkbenchVisuals.HasAuthoredRankValues(boon);
            if (!authored)
            {
                var hint = new Label(boon != null && boon.RankMode == BoonRankMode.Absolute
                    ? "No Rank Values yet. Absolute ranks need one value per Rank."
                    : "No Rank Values. Additive ranks reuse the effect number.");
                hint.AddToClassList("wb-hint");
                parent.Add(hint);
            }

            var max = 0.01f;
            for (var i = 0; i < values.Count; i++)
            {
                max = Mathf.Max(max, Mathf.Abs(values[i]));
            }

            var curve = new VisualElement();
            curve.AddToClassList("wb-curve");
            parent.Add(curve);
            var rankValues = serialized.FindProperty("rankValues");
            for (var i = 0; i < values.Count; i++)
            {
                var rank = i + 1;
                var column = new Button(() => this.Preview.Rank = rank);
                column.AddToClassList("wb-curve-bar");
                var fill = new VisualElement();
                fill.AddToClassList("wb-curve-fill");
                fill.EnableInClassList("wb-curve-fill--on", rank == this.Preview.Rank);
                fill.style.height = Mathf.Max(4f, Mathf.Clamp01(Mathf.Abs(values[i]) / max) * 88f);
                column.Add(fill);
                var label = new Label(
                    BoonWorkbenchVisuals.FormatCurveValue(
                        values[i],
                        boon != null ? boon.RankMode : BoonRankMode.Additive,
                        authored));
                label.AddToClassList("wb-curve-label");
                column.Add(label);
                curve.Add(column);

            }

            var selectedIndex = Mathf.Clamp(this.Preview.Rank, 1, values.Count) - 1;
            if (authored && rankValues != null && rankValues.isArray && selectedIndex < rankValues.arraySize)
            {
                var field = new FloatField("Rank " + (selectedIndex + 1))
                {
                    value = rankValues.GetArrayElementAtIndex(selectedIndex).floatValue,
                    isDelayed = true,
                };
                field.AddToClassList("wb-field");
                field.RegisterValueChangedCallback(evt =>
                {
                    serialized.Update();
                    var valuesProperty = serialized.FindProperty("rankValues");
                    if (valuesProperty == null || selectedIndex >= valuesProperty.arraySize)
                    {
                        return;
                    }

                    valuesProperty.GetArrayElementAtIndex(selectedIndex).floatValue = evt.newValue;
                    serialized.ApplyModifiedProperties();
                    this.OnPropertyChanged(serialized);
                    this.BuildEditor();
                });
                parent.Add(field);
            }
        }

        private void AddRuleCard(VisualElement parent, SerializedObject serialized, RelicDefinition relic)
        {
            var card = new VisualElement();
            card.AddToClassList("wb-rule-card");
            parent.Add(card);
            this.AddProperty(card, serialized, "rule", "Boon Rule");
            if (relic == null || relic.Rule == BoonRuleId.None)
            {
                var none = new Label("No Boon Rule. This Passive Boon uses effects.");
                none.AddToClassList("wb-hint");
                card.Add(none);
                return;
            }

            var name = new Label(ObjectNames.NicifyVariableName(relic.Rule.ToString()));
            name.AddToClassList("wb-rule-name");
            card.Add(name);
            BoonWorkbenchVisuals.RuleParamLabels(relic.Rule, out var primary, out var secondary);
            var usesPrimary = BoonWorkbenchVisuals.RuleUsesPrimary(relic);
            var usesSecondary = BoonWorkbenchVisuals.RuleUsesSecondary(relic);
            if (!usesPrimary && !usesSecondary)
            {
                var none = new Label("This rule uses no extra numbers.");
                none.AddToClassList("wb-hint");
                card.Add(none);
                return;
            }

            if (usesPrimary)
            {
                this.AddProperty(card, serialized, "rulePrimary", primary);
            }

            if (usesSecondary)
            {
                this.AddProperty(card, serialized, "ruleSecondary", secondary);
            }
        }

        private void AddLinkedPassiveBoon(VisualElement parent, SerializedObject serialized, string propertyName)
        {
            var property = serialized.FindProperty(propertyName);
            var currentId = property != null ? property.stringValue : string.Empty;
            BoonWorkbenchEntry match = null;
            if (this.index != null)
            {
                for (var i = 0; i < this.index.Entries.Count; i++)
                {
                    if (this.index.Entries[i].Kind == BoonKind.Relic
                        && string.Equals(this.index.Entries[i].Id, currentId, StringComparison.Ordinal))
                    {
                        match = this.index.Entries[i];
                        break;
                    }
                }
            }

            var row = new VisualElement();
            row.AddToClassList("wb-linked-boon");
            var icon = new Image();
            icon.AddToClassList("wb-linked-boon-icon");
            icon.sprite = match != null
                ? (match.Presentation != null && match.Presentation.Icon != null
                    ? match.Presentation.Icon
                    : match.Boon != null ? match.Boon.Icon : null)
                : null;
            row.Add(icon);
            var label = new Label(match != null ? match.DisplayName : string.IsNullOrEmpty(currentId) ? "No Passive Boon" : currentId);
            label.AddToClassList("wb-hint");
            row.Add(label);
            parent.Add(row);

            var choices = new List<string> { "None" };
            var ids = new List<string> { string.Empty };
            if (this.index != null)
            {
                for (var i = 0; i < this.index.Entries.Count; i++)
                {
                    var entry = this.index.Entries[i];
                    if (entry.Kind != BoonKind.Relic)
                    {
                        continue;
                    }

                    choices.Add(entry.DisplayName);
                    ids.Add(entry.Id);
                }
            }

            var dropdown = new DropdownField("Required Passive Boon", choices, Mathf.Max(0, ids.IndexOf(currentId)));
            dropdown.AddToClassList("wb-field");
            dropdown.RegisterValueChangedCallback(evt =>
            {
                var index = choices.IndexOf(evt.newValue);
                serialized.Update();
                var idProperty = serialized.FindProperty(propertyName);
                if (idProperty == null)
                {
                    return;
                }

                idProperty.stringValue = index >= 0 ? ids[index] : string.Empty;
                serialized.ApplyModifiedProperties();
                this.OnPropertyChanged(serialized);
                this.BuildEditor();
            });
            parent.Add(dropdown);
        }

        private string EmptyEffectsHint(bool tuneView)
        {
            if (this.selected != null
                && this.selected.Asset is RelicDefinition relic
                && relic.Rule != BoonRuleId.None)
            {
                return tuneView
                    ? "This Passive Boon uses a Boon Rule. Edit the rule numbers above."
                    : "This Passive Boon uses a Boon Rule. Edit rule numbers in the Tune view.";
            }

            return "No effects on this Boon yet.";
        }

        private void AddEffectsSummary()
        {
            var section = this.AddNamedSection("effects", "Effects", "Read-only here. Edit effect numbers in the Tune view.");
            var effects = EffectsOfCurrentAsset(this.selected);
            if (effects == null || effects.Count == 0)
            {
                var none = new Label(this.EmptyEffectsHint(false));
                none.AddToClassList("wb-hint");
                section.Add(none);
                return;
            }

            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                var row = new VisualElement();
                row.AddToClassList("wb-effect-head");
                var label = new Label(i + ": " + (effect != null ? EffectShortName(effect) : "(missing)"));
                label.AddToClassList("wb-effect-name");
                row.Add(label);
                var hero = BoonWorkbenchVisuals.EffectHeroValue(effect);
                if (!string.IsNullOrEmpty(hero))
                {
                    var heroLabel = new Label(hero);
                    heroLabel.AddToClassList("wb-effect-hero");
                    row.Add(heroLabel);
                }

                section.Add(row);
            }
        }

        private void BuildTuneEditor()
        {
            var modes = new VisualElement();
            modes.AddToClassList("wb-chips");
            this.editorScroll.Add(modes);
            this.AddTuneModeChip(modes, "Boon", false);
            this.AddTuneModeChip(modes, "Sheet", true);

            var asset = this.selected.Asset;
            if (asset is BoonTemplate template)
            {
                var templateSo = new SerializedObject(template);
                this.AddRankSection(templateSo);
                this.AddEffectEditors();
                var rules = this.AddNamedSection("rules", "Offer Rules");
                this.AddProperty(rules, templateSo, "weaponFilter", "Weapon Filter");
                this.AddProperty(rules, templateSo, "requiresVerb", "Required Verb");
                this.AddProperty(rules, templateSo, "requiresBoon", "Required Boon");
                this.AddProperty(rules, templateSo, "excludedIds", "Excluded Ids");
                this.AddProperty(rules, templateSo, "prerequisites", "Prerequisites");
            }
            else if (asset is RelicDefinition relic)
            {
                var serialized = new SerializedObject(relic);
                this.AddRankSection(serialized);
                var ruleSection = this.AddNamedSection(
                    "rules",
                    "Boon Rule",
                    "These numbers drive Passive Boon combat and, when bound, the card.");
                this.AddRuleCard(ruleSection, serialized, relic);
                this.AddEffectEditors();
                var offer = this.AddNamedSection("offer", "Offer Rules");
                this.AddBuildTagChips(offer, serialized, "leanToward", "Favor Build Tags");
                this.AddBuildTagChips(offer, serialized, "drop", "Avoid Build Tags");
                this.AddProperty(offer, serialized, "requiresMetaUnlock", "Requires Unlock");
                this.AddProperty(offer, serialized, "weaponFilter", "Weapon Filter");
                this.AddProperty(offer, serialized, "requiresVerb", "Required Verb");
                this.AddProperty(offer, serialized, "excludedIds", "Excluded Ids");
                this.AddProperty(offer, serialized, "prerequisites", "Prerequisites");
            }
            else if (asset is EvolutionDefinition evolution)
            {
                var serialized = new SerializedObject(evolution);
                this.AddEffectEditors();
                var rules = this.AddNamedSection("rules", "Offer Rules");
                this.AddProperty(rules, serialized, "target", "Target");
                this.AddLinkedPassiveBoon(rules, serialized, "requiredRelicId");
                this.AddProperty(rules, serialized, "prerequisites", "Prerequisites");
            }
        }

        private void AddRankSection(SerializedObject serialized)
        {
            var section = this.AddNamedSection("rules", "Rank Curve");
            this.AddRankModeChips(section, serialized);
            var cap = serialized.FindProperty("maxStacks");
            this.AddRankCapField(section, serialized, cap != null ? cap.intValue : 0);
            this.AddRankCurve(section, serialized);
            var valuesFoldout = new Foldout { text = "Edit Rank Values", value = false };
            valuesFoldout.AddToClassList("wb-raw-foldout");
            section.Add(valuesFoldout);
            this.AddProperty(valuesFoldout, serialized, "rankValues", "Rank Values");
        }

        private void AddEffectEditors()
        {
            var section = this.AddNamedSection(
                "effects",
                "Effects & Values",
                "Change numbers here, including nested values. The preview, card text, and validation update at once.");
            var effects = EffectsOfCurrentAsset(this.selected);
            if (effects == null || effects.Count == 0)
            {
                var none = new Label(this.EmptyEffectsHint(true));
                none.AddToClassList("wb-hint");
                section.Add(none);
                return;
            }

            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                var block = new VisualElement();
                block.AddToClassList("wb-effect-block");
                section.Add(block);
                var head = new VisualElement();
                head.AddToClassList("wb-effect-head");
                block.Add(head);
                var name = new Label(i + ": " + EffectShortName(effect));
                name.AddToClassList("wb-effect-name");
                head.Add(name);
                var hero = BoonWorkbenchVisuals.EffectHeroValue(effect);
                if (!string.IsNullOrEmpty(hero))
                {
                    var heroLabel = new Label(hero);
                    heroLabel.AddToClassList("wb-effect-hero");
                    block.Add(heroLabel);
                }

                var any = this.AddNumericFields(block, effect, effect, new HashSet<ScriptableObject>());
                var advanced = new Foldout { text = "Advanced", value = false };
                advanced.AddToClassList("wb-raw-foldout");
                var ping = new Button(() =>
                {
                    Selection.activeObject = effect;
                    EditorGUIUtility.PingObject(effect);
                })
                {
                    text = "Ping Effect",
                };
                ping.AddToClassList("wb-small-button");
                advanced.Add(ping);
                block.Add(advanced);

                if (!any)
                {
                    var hint = new Label("This effect has no editable number fields here. Open Advanced to ping the asset.");
                    hint.AddToClassList("wb-hint");
                    block.Add(hint);
                }
            }
        }

        private bool AddNumericFields(
            VisualElement parent,
            ScriptableObject target,
            EffectTemplate owner,
            HashSet<ScriptableObject> visited)
        {
            if (target == null || !visited.Add(target))
            {
                return false;
            }

            var serialized = new SerializedObject(target);
            var any = false;
            var iterator = serialized.GetIterator();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (iterator.name == "m_Script")
                {
                    continue;
                }

                if (iterator.isArray && iterator.propertyType != SerializedPropertyType.String)
                {
                    enterChildren = true;
                    continue;
                }

                if (iterator.propertyType == SerializedPropertyType.Generic)
                {
                    enterChildren = true;
                    continue;
                }

                if (iterator.propertyType == SerializedPropertyType.ObjectReference)
                {
                    var referenced = iterator.objectReferenceValue as ScriptableObject;
                    if (referenced != null && referenced != target)
                    {
                        var nested = new VisualElement();
                        nested.AddToClassList("wb-effect-nested");
                        var nestedLabel = new Label(ObjectNames.NicifyVariableName(iterator.displayName) + "  ·  " + referenced.name);
                        nestedLabel.AddToClassList("wb-hint");
                        nested.Add(nestedLabel);
                        parent.Add(nested);
                        any |= this.AddNumericFields(nested, referenced, owner, visited);
                    }

                    continue;
                }

                var type = iterator.propertyType;
                if (type != SerializedPropertyType.Float
                    && type != SerializedPropertyType.Integer
                    && type != SerializedPropertyType.Boolean)
                {
                    continue;
                }

                any = true;
                var path = iterator.propertyPath;
                var fieldLabel = ObjectNames.NicifyVariableName(iterator.displayName);
                var captured = target;
                if (type == SerializedPropertyType.Float)
                {
                    var field = new FloatField(fieldLabel) { value = iterator.floatValue, isDelayed = true };
                    field.AddToClassList("wb-expr-field");
                    field.RegisterValueChangedCallback(evt =>
                    {
                        var so = new SerializedObject(captured);
                        var property = so.FindProperty(path);
                        if (property == null)
                        {
                            return;
                        }

                        property.floatValue = evt.newValue;
                        so.ApplyModifiedProperties();
                        this.OnEffectEdited(owner);
                        EditorUtility.SetDirty(captured);
                    });
                    parent.Add(field);
                }
                else if (type == SerializedPropertyType.Integer)
                {
                    var field = new IntegerField(fieldLabel) { value = iterator.intValue, isDelayed = true };
                    field.AddToClassList("wb-expr-field");
                    field.RegisterValueChangedCallback(evt =>
                    {
                        var so = new SerializedObject(captured);
                        var property = so.FindProperty(path);
                        if (property == null)
                        {
                            return;
                        }

                        property.intValue = evt.newValue;
                        so.ApplyModifiedProperties();
                        this.OnEffectEdited(owner);
                        EditorUtility.SetDirty(captured);
                    });
                    parent.Add(field);
                }
                else
                {
                    var field = new Toggle(fieldLabel) { value = iterator.boolValue };
                    field.AddToClassList("wb-expr-field");
                    field.RegisterValueChangedCallback(evt =>
                    {
                        var so = new SerializedObject(captured);
                        var property = so.FindProperty(path);
                        if (property == null)
                        {
                            return;
                        }

                        property.boolValue = evt.newValue;
                        so.ApplyModifiedProperties();
                        this.OnEffectEdited(owner);
                        EditorUtility.SetDirty(captured);
                    });
                    parent.Add(field);
                }
            }

            return any;
        }

        private void OnEffectEdited(EffectTemplate effect)
        {
            if (effect != null)
            {
                EditorUtility.SetDirty(effect);
            }

            if (this.selected != null && this.selected.Asset != null)
            {
                EditorUtility.SetDirty(this.selected.Asset);
                var assetSerialized = new SerializedObject(this.selected.Asset);
                assetSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            this.RefreshPreview();
            this.RefreshValidation();
            this.RefreshSentences();
            this.RefreshCompareRanks();
            this.RefreshWordingChecks();
            this.RefreshDirtyState();
        }

        private void AddCompareSection()
        {
            var section = AddSection(this.editorScroll, "Compare Ranks", "Offline preview of each rank.");
            this.compareContainer = new VisualElement();
            section.Add(this.compareContainer);
            this.RefreshCompareRanks();
        }

        private void RefreshCompareRanks()
        {
            if (this.compareContainer == null)
            {
                return;
            }

            this.compareContainer.Clear();
            if (this.selected == null || this.selected.Boon == null)
            {
                return;
            }

            var cap = this.selected.Boon.RankCap > 0 ? this.selected.Boon.RankCap : 5;
            var shown = Mathf.Min(Mathf.Max(1, cap), 5);
            for (var rank = 1; rank <= shown; rank++)
            {
                var preview = BoonWorkbenchPreview.For(this.selected.Boon, rank, this.selectedPresentation);
                var row = new VisualElement();
                row.AddToClassList("wb-compare-row");
                var title = new Label("Rank " + rank);
                title.AddToClassList("wb-compare-title");
                row.Add(title);
                var text = new Label(preview.Description + (string.IsNullOrEmpty(preview.RankText) ? string.Empty : "\n" + preview.RankText));
                text.AddToClassList("wb-compare-text");
                row.Add(text);
                this.compareContainer.Add(row);
            }
        }

        private void BuildValidateEditor()
        {
            var chips = new VisualElement();
            chips.AddToClassList("wb-chips");
            this.editorScroll.Add(chips);
            this.AddValidateFilterChip(chips, "Has error", this.filterHasError, v => { this.filterHasError = v; this.BuildEditor(); });
            this.AddValidateFilterChip(chips, "Missing pool", this.filterMissingPool, v => { this.filterMissingPool = v; this.BuildEditor(); });
            this.AddValidateFilterChip(chips, "Missing icon", this.filterMissingIcon, v => { this.filterMissingIcon = v; this.BuildEditor(); });
            this.AddValidateFilterChip(chips, "No binding", this.filterNoBinding, v => { this.filterNoBinding = v; this.BuildEditor(); });
            this.AddValidateFilterChip(chips, "Unused", this.filterUnused, v => { this.filterUnused = v; this.BuildEditor(); });

            var actions = new VisualElement();
            actions.AddToClassList("wb-button-row");
            actions.style.marginBottom = 6;
            var ship = new Button(() =>
            {
                this.shipCheckShown = !this.shipCheckShown;
                this.BuildEditor();
            })
            {
                text = this.shipCheckShown ? "Hide Ship Check" : "Ship Check",
            };
            ship.AddToClassList("wb-small-button");
            actions.Add(ship);
            this.editorScroll.Add(actions);

            if (this.shipCheckShown)
            {
                this.BuildShipCheck();
            }

            this.tableContainer = new VisualElement();
            this.editorScroll.Add(this.tableContainer);
            this.BuildValidateTable();
        }

        private void BuildShipCheck()
        {
            var section = AddSection(this.editorScroll, "Ship Check", "Blockers only. Fix them before this set ships.");
            var issues = BoonWorkbenchValidator.ValidateAll(this.index);
            var blockers = new List<BoonIssue>();
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity == BoonIssueSeverity.Error)
                {
                    blockers.Add(issues[i]);
                }
            }

            if (blockers.Count == 0)
            {
                var ok = new Label("No blockers. Ready to ship.");
                ok.AddToClassList("wb-ok");
                section.Add(ok);
                return;
            }

            var summary = new Label(blockers.Count + (blockers.Count == 1 ? " blocker." : " blockers."));
            summary.AddToClassList("wb-bad");
            section.Add(summary);
            for (var i = 0; i < blockers.Count; i++)
            {
                var issue = blockers[i];
                var row = new Button(() => this.OnIssueClicked(issue))
                {
                    text = BoonWorkbenchValidator.FormatIssueRow(issue, this.index),
                };
                row.AddToClassList("wb-issue");
                row.AddToClassList("wb-issue--error");
                section.Add(row);
            }
        }

        private void AddValidateTabButton(VisualElement parent, string text, bool active, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("wb-small-button");
            button.EnableInClassList("wb-tab--active", active);
            parent.Add(button);
        }

        private void AddValidateFilterChip(VisualElement parent, string text, bool active, Action<bool> onChange)
        {
            var chip = new Button();
            chip.text = text;
            chip.AddToClassList("wb-chip");
            chip.EnableInClassList("wb-chip--on", active);
            chip.clicked += () => onChange(!active);
            parent.Add(chip);
        }

        private void BuildValidateTable()
        {
            if (this.tableContainer == null || this.index == null)
            {
                return;
            }

            this.tableContainer.Clear();
            var allIssues = BoonWorkbenchValidator.ValidateAll(this.index);
            var byAsset = new Dictionary<ScriptableObject, List<BoonIssue>>();
            for (var i = 0; i < allIssues.Count; i++)
            {
                var issue = allIssues[i];
                if (issue.BoonAsset == null)
                {
                    continue;
                }

                if (!byAsset.TryGetValue(issue.BoonAsset, out var list))
                {
                    list = new List<BoonIssue>();
                    byAsset[issue.BoonAsset] = list;
                }

                list.Add(issue);
            }

            var header = new VisualElement();
            header.AddToClassList("wb-table-header");
            this.AddTableCell(header, "Name", "wb-col-name");
            this.AddTableCell(header, "Kind", "wb-col-kind");
            this.AddTableCell(header, "Rarity", "wb-col-rarity");
            this.AddTableCell(header, "Pools", "wb-col-pools");
            this.AddTableCell(header, "Icon", "wb-col-icon");
            this.AddTableCell(header, "Text", "wb-col-text");
            this.AddTableCell(header, "Issues", "wb-col-issues");
            this.tableContainer.Add(header);

            var shown = 0;
            for (var i = 0; i < this.index.Entries.Count; i++)
            {
                var entry = this.index.Entries[i];
                if (!this.MatchesFilters(entry))
                {
                    continue;
                }

                var asset = entry.Asset;
                var poolsCount = this.CountPools(asset);
                var hasIcon = this.EntryHasIcon(entry);
                var state = this.EntryTextState(entry, out var hasBindingGap, out var hasUnused);
                byAsset.TryGetValue(asset, out var issuesList);
                var errors = 0;
                var warnings = 0;
                if (issuesList != null)
                {
                    for (var j = 0; j < issuesList.Count; j++)
                    {
                        if (issuesList[j].Severity == BoonIssueSeverity.Error)
                        {
                            errors++;
                        }
                        else
                        {
                            warnings++;
                        }
                    }
                }

                if (this.filterHasError && errors == 0) continue;
                if (this.filterMissingPool && poolsCount > 0) continue;
                if (this.filterMissingIcon && hasIcon) continue;
                if (this.filterNoBinding && !hasBindingGap) continue;
                if (this.filterUnused && !hasUnused) continue;

                shown++;
                var captured = entry;
                var row = new Button(() =>
                {
                    this.SetSelected(captured);
                    this.SetView(ViewMode.Author);
                });
                row.AddToClassList("wb-table-row");
                row.focusable = true;
                if (ReferenceEquals(entry, this.selected))
                {
                    row.AddToClassList("wb-table-row--selected");
                }

                this.AddTableCell(row, entry.DisplayName, "wb-col-name");
                this.AddTableCell(row, BoonWorkbenchKinds.Label(entry.Kind), "wb-col-kind");
                this.AddTableCell(row, entry.Rarity.ToString(), "wb-col-rarity");
                this.AddTableCell(row, BoonWorkbenchVisuals.ValidatePoolsText(poolsCount), "wb-col-pools", poolsCount > 0 ? null : "wb-bad");
                this.AddTableCell(row, BoonWorkbenchVisuals.ValidateIconText(hasIcon), "wb-col-icon", hasIcon ? null : "wb-bad");
                this.AddTableCell(
                    row,
                    BoonWorkbenchVisuals.ValidateTextState(state),
                    "wb-col-text",
                    hasBindingGap ? "wb-bad" : state == "OK" ? null : "wb-warn");
                var issuesText = BoonWorkbenchVisuals.ValidateIssuesText(errors, warnings);
                this.AddTableCell(row, issuesText, "wb-col-issues", errors > 0 ? "wb-bad" : warnings > 0 ? "wb-warn" : null);
                this.tableContainer.Add(row);
            }

            var filterSummary = this.ActiveFilterSummary();
            var summary = new Label("Showing " + shown + " of " + this.index.Entries.Count
                + (string.IsNullOrEmpty(filterSummary) ? string.Empty : "  ·  " + filterSummary)
                + (this.shipCheckShown ? "  ·  Ship check shown above." : string.Empty));
            summary.AddToClassList("wb-hint");
            this.tableContainer.Add(summary);
        }

        private void AddTableCell(VisualElement row, string text, string columnClass, string colorClass = null)
        {
            var cell = new Label(text ?? string.Empty);
            cell.AddToClassList("wb-table-cell");
            cell.AddToClassList(columnClass);
            if (!string.IsNullOrEmpty(colorClass))
            {
                cell.AddToClassList(colorClass);
            }

            row.Add(cell);
        }

        private int CountPools(ScriptableObject asset)
        {
            var pools = this.index.ProvidersFor(asset);
            var count = 0;
            for (var i = 0; i < pools.Count; i++)
            {
                if (this.index.IsInProvider(pools[i], asset))
                {
                    count++;
                }
            }

            return count;
        }

        private bool EntryHasIcon(BoonWorkbenchEntry entry)
        {
            if (entry.Presentation != null && entry.Presentation.Icon != null)
            {
                return true;
            }

            return entry.Boon != null && entry.Boon.Icon != null;
        }

        private string EntryTextState(BoonWorkbenchEntry entry, out bool hasBindingGap, out bool hasUnused)
        {
            hasBindingGap = false;
            hasUnused = false;
            string description = null;
            IReadOnlyList<CardValueBinding> bindings = null;
            IReadOnlyList<CardValueBinding> rankBindings = null;
            string rankFormat = string.Empty;
            string rankTextFormat = string.Empty;
            if (entry.Asset is BoonTemplate)
            {
                if (entry.Presentation == null)
                {
                    return "No card";
                }

                description = entry.Presentation.Description;
                bindings = entry.Presentation.Bindings;
                rankBindings = entry.Presentation.RankBindings;
                rankFormat = entry.Presentation.RankDescriptionFormat;
                rankTextFormat = entry.Presentation.RankTextFormat;
            }
            else if (entry.Asset is RelicDefinition relic)
            {
                description = relic.Description;
                bindings = relic.Bindings;
                rankBindings = relic.RankBindings;
                rankFormat = relic.RankDescriptionFormat;
            }
            else if (entry.Asset is EvolutionDefinition evolution)
            {
                description = evolution.Description;
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                return "Empty";
            }

            if (bindings != null && bindings.Count > 0)
            {
                for (var i = 0; i < bindings.Count; i++)
                {
                    var binding = bindings[i];
                    if (binding == null) continue;
                    if (!PlaceholderUses(description, binding.Index)
                        && (string.IsNullOrEmpty(rankFormat) || !PlaceholderUses(rankFormat, binding.Index)))
                    {
                        hasUnused = true;
                    }
                }
            }

            if (rankBindings != null && rankBindings.Count > 0)
            {
                for (var i = 0; i < rankBindings.Count; i++)
                {
                    var binding = rankBindings[i];
                    if (binding == null) continue;
                    if (!PlaceholderUses(rankTextFormat ?? string.Empty, binding.Index)
                        && !PlaceholderUses(rankFormat ?? string.Empty, binding.Index))
                    {
                        hasUnused = true;
                    }
                }
            }

            foreach (Match match in PlaceholderPattern.Matches(description))
            {
                if (int.TryParse(match.Groups[1].Value, out var index))
                {
                    var found = false;
                    if (bindings != null)
                    {
                        for (var i = 0; i < bindings.Count; i++)
                        {
                            if (bindings[i] != null && bindings[i].Index == index)
                            {
                                found = true;
                                break;
                            }
                        }
                    }

                    if (!found && rankBindings != null && !string.IsNullOrEmpty(rankFormat))
                    {
                        for (var i = 0; i < rankBindings.Count; i++)
                        {
                            if (rankBindings[i] != null && rankBindings[i].Index == index)
                            {
                                found = true;
                                break;
                            }
                        }
                    }

                    if (!found)
                    {
                        hasBindingGap = true;
                        return "No binding";
                    }
                }
            }

            return "OK";
        }

        private static bool PlaceholderUses(string text, int index)
        {
            return !string.IsNullOrEmpty(text) && text.Contains("{" + index + "}");
        }

        private void BuildPoolsSection()
        {
            var section = this.AddNamedSection("pools", "Pools");
            if (this.selectedPresentation != null)
            {
                if (this.index.Catalogs.Count == 0)
                {
                    var none = new Label("No Boon Presentation Catalog found.");
                    none.AddToClassList("wb-hint");
                    section.Add(none);
                }
                else
                {
                    var catalogChips = new VisualElement();
                    catalogChips.AddToClassList("wb-chips");
                    section.Add(catalogChips);
                    for (var i = 0; i < this.index.Catalogs.Count; i++)
                    {
                        var catalog = this.index.Catalogs[i];
                        var presentation = this.selectedPresentation;
                        var inCatalog = this.index.IsInCatalog(catalog, presentation);
                        var chip = new Button(() => this.OnCatalogToggled(catalog, presentation, null, !inCatalog))
                        {
                            text = catalog.name,
                        };
                        chip.AddToClassList("wb-chip");
                        chip.EnableInClassList("wb-chip--on", inCatalog);
                        catalogChips.Add(chip);
                    }
                }
            }

            var pools = this.index.ProvidersFor(this.selected.Asset);
            if (pools.Count == 0)
            {
                var none = new Label("No provider pool asset found for this Boon kind.");
                none.AddToClassList("wb-hint");
                section.Add(none);
            }

            var poolChips = new VisualElement();
            poolChips.AddToClassList("wb-chips");
            section.Add(poolChips);
            for (var i = 0; i < pools.Count; i++)
            {
                var pool = pools[i];
                var inPool = this.index.IsInProvider(pool, this.selected.Asset);
                var chip = new Button(() => this.OnPoolToggled(pool, null, !inPool))
                {
                    text = pool.Label,
                };
                chip.AddToClassList("wb-chip");
                chip.EnableInClassList("wb-chip--on", inPool);
                poolChips.Add(chip);
            }

            var usedIn = new List<string>();
            for (var i = 0; i < pools.Count; i++)
            {
                if (this.index.IsInProvider(pools[i], this.selected.Asset))
                {
                    usedIn.Add(pools[i].Label);
                }
            }

            var usedLabel = new Label(usedIn.Count == 0
                ? "Not in any pool yet. This Boon cannot be offered until you tick one."
                : "In pools: " + string.Join(", ", usedIn));
            usedLabel.AddToClassList("wb-hint");
            section.Add(usedLabel);
        }

        private VisualElement AddSection(VisualElement parent, string title, string hint = null)
        {
            var section = new VisualElement();
            section.AddToClassList("wb-section");
            var label = new Label(title);
            label.AddToClassList("wb-section-title");
            label.style.marginTop = 0;
            section.Add(label);
            if (!string.IsNullOrEmpty(hint))
            {
                var hintLabel = new Label(hint);
                hintLabel.AddToClassList("wb-hint");
                hintLabel.style.marginBottom = 4f;
                section.Add(hintLabel);
            }

            parent.Add(section);
            return section;
        }

        private PropertyField AddProperty(VisualElement parent, SerializedObject serialized, string propertyName, string label)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                var missing = new Label(label + ": property '" + propertyName + "' not found.");
                missing.AddToClassList("wb-hint");
                parent.Add(missing);
                return null;
            }

            var field = new PropertyField(property, label);
            field.AddToClassList("wb-field");
            field.Bind(serialized);
            field.RegisterCallback<SerializedPropertyChangeEvent>(_ => this.OnPropertyChanged(serialized));
            parent.Add(field);
            this.propertyFields.Add(field);
            return field;
        }

        private void AddBuildTagChips(VisualElement parent, SerializedObject serialized, string propertyName, string label)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
            {
                this.AddProperty(parent, serialized, propertyName, label);
                return;
            }

            var field = new VisualElement();
            field.AddToClassList("wb-tags-field");
            var labelElement = new Label(label);
            labelElement.AddToClassList("wb-tags-label");
            field.Add(labelElement);

            var chips = new VisualElement();
            chips.AddToClassList("wb-chips");
            field.Add(chips);

            foreach (var value in Enum.GetValues(typeof(BuildTag)))
            {
                var tag = (BuildTag)value;
                var chip = new Button();
                chip.text = ObjectNames.NicifyVariableName(tag.ToString());
                chip.AddToClassList("wb-chip");
                chip.EnableInClassList("wb-chip--on", HasBuildTag(serialized, propertyName, tag));
                chip.clicked += () => this.ToggleBuildTag(serialized, propertyName, tag, chip);
                chips.Add(chip);
            }

            parent.Add(field);
        }

        private static bool HasBuildTag(SerializedObject serialized, string propertyName, BuildTag tag)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
            {
                return false;
            }

            for (var i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).intValue == (int)tag)
                {
                    return true;
                }
            }

            return false;
        }

        private void ToggleBuildTag(SerializedObject serialized, string propertyName, BuildTag tag, Button chip)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
            {
                return;
            }

            var present = false;
            for (var i = property.arraySize - 1; i >= 0; i--)
            {
                if (property.GetArrayElementAtIndex(i).intValue == (int)tag)
                {
                    property.DeleteArrayElementAtIndex(i);
                    present = true;
                }
            }

            if (!present)
            {
                property.arraySize++;
                property.GetArrayElementAtIndex(property.arraySize - 1).intValue = (int)tag;
            }

            this.OnPropertyChanged(serialized);
            chip.EnableInClassList("wb-chip--on", HasBuildTag(serialized, propertyName, tag));
        }

        private void AddSentenceBinding(
            VisualElement parent,
            SerializedObject serialized,
            string textProperty,
            string bindingsProperty,
            string label)
        {
            var bindings = serialized.FindProperty(bindingsProperty);
            if (bindings == null || !bindings.isArray)
            {
                this.AddProperty(parent, serialized, bindingsProperty, label);
                return;
            }

            var block = new VisualElement();
            block.AddToClassList("wb-sentence-block");
            var header = new Label(label);
            header.AddToClassList("wb-tags-label");
            block.Add(header);

            var sentence = new VisualElement();
            sentence.AddToClassList("wb-sentence");
            block.Add(sentence);

            var editor = new VisualElement();
            editor.AddToClassList("wb-sentence-editor");
            editor.style.display = DisplayStyle.None;
            block.Add(editor);

            var unused = new VisualElement();
            unused.AddToClassList("wb-sentence-unused");
            block.Add(unused);

            sentence.RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (FindDroppedEffectIndex(EffectsOfCurrentAsset(this.selected)) >= 0)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                    evt.StopPropagation();
                }
            });
            sentence.RegisterCallback<DragPerformEvent>(evt =>
            {
                var effectIndex = FindDroppedEffectIndex(EffectsOfCurrentAsset(this.selected));
                if (effectIndex < 0)
                {
                    return;
                }

                var text = serialized.FindProperty(textProperty)?.stringValue ?? string.Empty;
                var target = FirstUnboundPlaceholder(serialized, bindingsProperty, text);
                if (target < 0)
                {
                    target = FirstPlaceholder(text);
                }

                if (target < 0)
                {
                    this.viewModel.StatusText = "Add a {0} placeholder in the text first.";
                    evt.StopPropagation();
                    return;
                }

                this.SetBinding(serialized, bindingsProperty, target, CardBindingKind.Effect, effectIndex, default, default);
                evt.StopPropagation();
            });

            parent.Add(block);

            var state = new SentenceState
            {
                Serialized = serialized,
                TextProperty = textProperty,
                BindingsProperty = bindingsProperty,
                Sentence = sentence,
                Editor = editor,
                Unused = unused,
            };
            this.sentenceStates.Add(state);
            this.RefreshSentence(state);
        }

        private sealed class SentenceState
        {
            public SerializedObject Serialized;
            public string TextProperty;
            public string BindingsProperty;
            public VisualElement Sentence;
            public VisualElement Editor;
            public VisualElement Unused;
            public int EditingIndex = -1;
        }

        private void AddRawBindingsFoldout(VisualElement parent, SerializedObject serialized, params string[] propertyNames)
        {
            var foldout = new Foldout
            {
                text = "Advanced: raw binding fields",
                value = false,
            };
            foldout.AddToClassList("wb-raw-foldout");
            parent.Add(foldout);
            for (var i = 0; i < propertyNames.Length; i++)
            {
                var label = propertyNames[i] == "rankBindings" ? "Rank Bindings" : "Bindings";
                this.AddProperty(foldout, serialized, propertyNames[i], label);
            }
        }

        private void RefreshSentences()
        {
            for (var i = 0; i < this.sentenceStates.Count; i++)
            {
                this.RefreshSentence(this.sentenceStates[i]);
            }
        }

        private void RefreshSentence(SentenceState state)
        {
            var sentence = state.Sentence;
            var unused = state.Unused;
            var serialized = state.Serialized;
            var bindingsProperty = state.BindingsProperty;
            sentence.Clear();
            unused.Clear();
            var textPropertyValue = serialized.FindProperty(state.TextProperty);
            var text = textPropertyValue != null ? textPropertyValue.stringValue ?? string.Empty : string.Empty;
            var effects = EffectsOfCurrentAsset(this.selected);
            var used = new HashSet<int>();
            var position = 0;
            foreach (Match match in PlaceholderPattern.Matches(text))
            {
                if (match.Index > position)
                {
                    sentence.Add(MakeSentenceText(text.Substring(position, match.Index - position)));
                }

                if (int.TryParse(match.Groups[1].Value, out var index))
                {
                    used.Add(index);
                    sentence.Add(this.MakeSentenceToken(state, index, effects, false));
                }

                position = match.Index + match.Length;
            }

            if (position < text.Length)
            {
                sentence.Add(MakeSentenceText(text.Substring(position)));
            }

            if (sentence.childCount == 0)
            {
                var hint = new Label("No text yet. Type text with {0} placeholders. Drag an Effect from the Project window onto a chip to bind it.");
                hint.AddToClassList("wb-hint");
                sentence.Add(hint);
                this.RefreshSlotEditor(state);
                return;
            }

            var bindings = serialized.FindProperty(bindingsProperty);
            if (bindings != null && bindings.isArray)
            {
                for (var i = 0; i < bindings.arraySize; i++)
                {
                    var element = bindings.GetArrayElementAtIndex(i);
                    var indexProperty = element.FindPropertyRelative("index");
                    var index = indexProperty != null ? indexProperty.intValue : i;
                    if (used.Contains(index))
                    {
                        continue;
                    }

                    if (unused.childCount == 0)
                    {
                        var label = new Label("Bindings not used in this text:");
                        label.AddToClassList("wb-hint");
                        unused.Add(label);
                    }

                    unused.Add(this.MakeSentenceToken(state, index, effects, true));
                }
            }

            this.RefreshSlotEditor(state);
        }

        private static Label MakeSentenceText(string text)
        {
            var label = new Label(text);
            label.AddToClassList("wb-sentence-text");
            return label;
        }

        private Button MakeSentenceToken(SentenceState state, int index, IReadOnlyList<EffectTemplate> effects, bool unused)
        {
            var serialized = state.Serialized;
            var bindingsProperty = state.BindingsProperty;
            var bindings = serialized.FindProperty(bindingsProperty);
            var element = FindBindingElement(bindings, index);
            var isEditing = state.EditingIndex == index;
            var chip = new Button();
            var sample = unused ? string.Empty : this.LiveBindingSample(index, state.TextProperty);
            chip.text = !string.IsNullOrEmpty(sample)
                ? sample
                : "{" + index + "} " + (element != null ? BindingSummary(element, effects) : "not bound");
            if (unused)
            {
                chip.text += "  (not in text)";
            }
            chip.AddToClassList("wb-chip");
            chip.AddToClassList("wb-sentence-token");
            if (element == null)
            {
                chip.AddToClassList("wb-chip--missing");
            }

            if (isEditing)
            {
                chip.AddToClassList("wb-sentence-token--active");
            }

            chip.tooltip = (element != null ? BindingSummary(element, effects) + ". " : string.Empty)
                + "Click to edit this value. Drag an Effect from the Project window onto this chip to bind it.";
            var placeholderIndex = index;
            chip.clicked += () =>
            {
                state.EditingIndex = state.EditingIndex == placeholderIndex ? -1 : placeholderIndex;
                this.RefreshSentence(state);
            };
            chip.RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (FindDroppedEffectIndex(EffectsOfCurrentAsset(this.selected)) >= 0)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                    evt.StopPropagation();
                }
            });
            chip.RegisterCallback<DragPerformEvent>(evt =>
            {
                var effectIndex = FindDroppedEffectIndex(EffectsOfCurrentAsset(this.selected));
                if (effectIndex < 0)
                {
                    return;
                }

                this.SetBinding(serialized, bindingsProperty, placeholderIndex, CardBindingKind.Effect, effectIndex, default, default);
                evt.StopPropagation();
            });
            return chip;
        }

        private void RefreshSlotEditor(SentenceState state)
        {
            var editor = state.Editor;
            editor.Clear();
            if (state.EditingIndex < 0)
            {
                editor.style.display = DisplayStyle.None;
                return;
            }

            editor.style.display = DisplayStyle.Flex;
            var index = state.EditingIndex;
            var serialized = state.Serialized;
            var bindingsProperty = state.BindingsProperty;
            var element = FindBindingElement(serialized.FindProperty(bindingsProperty), index);
            var effects = EffectsOfCurrentAsset(this.selected);

            var header = new VisualElement();
            header.AddToClassList("wb-expr-header");
            var title = new Label("Slot {" + index + "}");
            title.AddToClassList("wb-expr-title");
            header.Add(title);
            editor.Add(header);

            var close = new Button(() =>
            {
                state.EditingIndex = -1;
                this.RefreshSentence(state);
            });
            close.text = "Close";
            close.AddToClassList("wb-small-button");
            header.Add(close);
            if (element != null)
            {
                var clear = new Button(() => this.ClearBinding(serialized, bindingsProperty, index));
                clear.text = "Clear slot";
                clear.AddToClassList("wb-small-button");
                header.Add(clear);
            }

            var currentKind = element != null ? (CardBindingKind)ReadRelativeInt(element, "kind") : (CardBindingKind)(-1);
            var kindValues = new[]
            {
                CardBindingKind.Effect,
                CardBindingKind.AbilityOutput,
                CardBindingKind.Stat,
                CardBindingKind.StatBefore,
                CardBindingKind.StatAfter,
                CardBindingKind.RankValue,
                CardBindingKind.Rank,
                CardBindingKind.LiveManaStrikeCost,
            };
            var kindLabels = new[]
            {
                "Effect",
                "Ability",
                "Stat",
                "Before",
                "After",
                "Rank value",
                "Rank #",
                "Live mana strike cost",
            };
            var sourceRow = new VisualElement();
            sourceRow.AddToClassList("wb-expr-row");
            editor.Add(sourceRow);
            sourceRow.Add(MakeExprCaption("Reads from"));
            for (var i = 0; i < kindValues.Length; i++)
            {
                var kind = kindValues[i];
                var chip = new Button();
                chip.text = kindLabels[i];
                chip.AddToClassList("wb-chip");
                chip.EnableInClassList("wb-chip--on", kind == currentKind);
                chip.clicked += () =>
                {
                    if (kind == currentKind)
                    {
                        return;
                    }

                    this.SetBinding(serialized, bindingsProperty, index, kind, 0, default, default);
                };
                sourceRow.Add(chip);
            }

            if (element == null)
            {
                return;
            }

            if (currentKind == CardBindingKind.Effect)
            {
                var effectRow = new VisualElement();
                effectRow.AddToClassList("wb-expr-row");
                editor.Add(effectRow);
                effectRow.Add(MakeExprCaption("effect"));
                if (effects != null && effects.Count > 0)
                {
                    var currentEffect = Mathf.Clamp(ReadRelativeInt(element, "effectIndex"), 0, effects.Count - 1);
                    for (var i = 0; i < effects.Count; i++)
                    {
                        var effectIndex = i;
                        var chip = new Button();
                        chip.text = effectIndex + ": " + (effects[i] != null ? effects[i].name : "(missing)");
                        chip.AddToClassList("wb-chip");
                        chip.EnableInClassList("wb-chip--on", effectIndex == currentEffect);
                        chip.clicked += () => this.SetBinding(serialized, bindingsProperty, index, CardBindingKind.Effect, effectIndex, default, default);
                        effectRow.Add(chip);
                    }
                }
                else
                {
                    var none = new Label("No effects on this Boon yet.");
                    none.AddToClassList("wb-hint");
                    effectRow.Add(none);
                }
            }
            else if (currentKind == CardBindingKind.AbilityOutput)
            {
                var outputRow = new VisualElement();
                outputRow.AddToClassList("wb-expr-row");
                editor.Add(outputRow);
                outputRow.Add(MakeExprCaption("output"));
                var outputValues = (CardAbilityOutput[])Enum.GetValues(typeof(CardAbilityOutput));
                var currentOutput = (CardAbilityOutput)ReadRelativeInt(element, "abilityOutput");
                for (var i = 0; i < outputValues.Length; i++)
                {
                    var output = outputValues[i];
                    var chip = new Button();
                    chip.text = AbilityOutputLabel(output);
                    chip.AddToClassList("wb-chip");
                    chip.EnableInClassList("wb-chip--on", output == currentOutput);
                    chip.clicked += () => this.SetBinding(serialized, bindingsProperty, index, CardBindingKind.AbilityOutput, 0, default, output);
                    outputRow.Add(chip);
                }
            }
            else if (currentKind == CardBindingKind.Stat
                || currentKind == CardBindingKind.StatBefore
                || currentKind == CardBindingKind.StatAfter)
            {
                var statRow = new VisualElement();
                statRow.AddToClassList("wb-expr-row");
                editor.Add(statRow);
                statRow.Add(MakeExprCaption("stat"));
                var statValues = (CardStatId[])Enum.GetValues(typeof(CardStatId));
                var currentStat = (CardStatId)ReadRelativeInt(element, "stat");
                for (var i = 0; i < statValues.Length; i++)
                {
                    var stat = statValues[i];
                    var kind = currentKind;
                    var chip = new Button();
                    chip.text = CardTextResolver.StatLabel(stat);
                    chip.AddToClassList("wb-chip");
                    chip.EnableInClassList("wb-chip--on", stat == currentStat);
                    chip.clicked += () => this.SetBinding(serialized, bindingsProperty, index, kind, 0, stat, default);
                    statRow.Add(chip);
                }
            }

            var formatRow = new VisualElement();
            formatRow.AddToClassList("wb-expr-row");
            editor.Add(formatRow);
            formatRow.Add(MakeExprCaption("Number format"));
            var currentFormat = ReadRelativeString(element, "format");
            var previewValue = this.LiveBindingSample(index, state.TextProperty);
            if (!string.IsNullOrEmpty(previewValue))
            {
                var sample = new Label("Live sample: " + previewValue);
                sample.AddToClassList("wb-hint");
                editor.Add(sample);
            }

            var presets = new List<string> { "0.##", "0.###", "0.0", "percent", "integer" };
            if (!presets.Contains(currentFormat))
            {
                presets.Add(currentFormat);
            }

            for (var i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                var chip = new Button();
                chip.text = preset;
                chip.AddToClassList("wb-chip");
                chip.EnableInClassList("wb-chip--on", preset == currentFormat);
                chip.clicked += () =>
                {
                    if (preset == ReadRelativeString(element, "format"))
                    {
                        return;
                    }

                    SetRelativeString(element, "format", preset);
                    this.OnPropertyChanged(serialized);
                };
                formatRow.Add(chip);
            }

            var valueRow = new VisualElement();
            valueRow.AddToClassList("wb-expr-row");
            editor.Add(valueRow);
            valueRow.Add(MakeExprCaption("value"));
            if (currentKind == CardBindingKind.Effect)
            {
                this.AddExprInt(valueRow, "slot", serialized, element, "slot");
                this.AddExprBool(valueRow, "absolute", serialized, element, "absolute");
            }

            this.AddExprText(valueRow, "Number format", serialized, element, "format");

            var lookRow = new VisualElement();
            lookRow.AddToClassList("wb-expr-row");
            editor.Add(lookRow);
            lookRow.Add(MakeExprCaption("look"));
            this.AddExprText(lookRow, "Color", serialized, element, "color");
            this.AddExprText(lookRow, "icon", serialized, element, "icon");
        }

        private static Label MakeExprCaption(string text)
        {
            var label = new Label(text);
            label.AddToClassList("wb-expr-caption");
            return label;
        }

        private void AddExprInt(VisualElement row, string label, SerializedObject serialized, SerializedProperty element, string relative)
        {
            var field = new IntegerField(label)
            {
                value = ReadRelativeInt(element, relative),
                isDelayed = true,
            };
            field.AddToClassList("wb-expr-field");
            field.RegisterValueChangedCallback(evt =>
            {
                var value = Mathf.Max(0, evt.newValue);
                if (value == ReadRelativeInt(element, relative))
                {
                    return;
                }

                SetRelativeInt(element, relative, value);
                this.OnPropertyChanged(serialized);
            });
            row.Add(field);
        }

        private void AddExprBool(VisualElement row, string label, SerializedObject serialized, SerializedProperty element, string relative)
        {
            var field = new Toggle(label)
            {
                value = ReadRelativeInt(element, relative) != 0,
            };
            field.AddToClassList("wb-expr-field");
            field.RegisterValueChangedCallback(evt =>
            {
                var value = evt.newValue ? 1 : 0;
                if (value == ReadRelativeInt(element, relative))
                {
                    return;
                }

                SetRelativeInt(element, relative, value);
                this.OnPropertyChanged(serialized);
            });
            row.Add(field);
        }

        private void AddExprText(VisualElement row, string label, SerializedObject serialized, SerializedProperty element, string relative)
        {
            var field = new TextField(label)
            {
                value = ReadRelativeString(element, relative),
                isDelayed = true,
            };
            field.AddToClassList("wb-expr-field");
            field.RegisterValueChangedCallback(evt =>
            {
                var value = evt.newValue ?? string.Empty;
                if (value == ReadRelativeString(element, relative))
                {
                    return;
                }

                SetRelativeString(element, relative, value);
                this.OnPropertyChanged(serialized);
            });
            row.Add(field);
        }

        private static string ReadRelativeString(SerializedProperty parent, string name)
        {
            var property = parent.FindPropertyRelative(name);
            return property != null ? property.stringValue ?? string.Empty : string.Empty;
        }

        private void SetBinding(
            SerializedObject serialized,
            string bindingsProperty,
            int placeholderIndex,
            CardBindingKind kind,
            int effectIndex,
            CardStatId stat,
            CardAbilityOutput abilityOutput)
        {
            var bindings = serialized.FindProperty(bindingsProperty);
            if (bindings == null || !bindings.isArray)
            {
                return;
            }

            var element = FindBindingElement(bindings, placeholderIndex);
            var isNew = element == null;
            if (isNew)
            {
                bindings.arraySize++;
                element = bindings.GetArrayElementAtIndex(bindings.arraySize - 1);
                SetRelativeInt(element, "index", placeholderIndex);
            }

            var kindProperty = element.FindPropertyRelative("kind");
            var previousKind = isNew || kindProperty == null
                ? (CardBindingKind)(-1)
                : (CardBindingKind)kindProperty.intValue;

            SetRelativeInt(element, "kind", (int)kind);
            SetRelativeInt(element, "effectIndex", kind == CardBindingKind.Effect ? effectIndex : 0);
            var usesStat = kind == CardBindingKind.Stat
                || kind == CardBindingKind.StatBefore
                || kind == CardBindingKind.StatAfter;
            SetRelativeInt(element, "stat", usesStat ? (int)stat : 0);
            SetRelativeInt(element, "abilityOutput", kind == CardBindingKind.AbilityOutput ? (int)abilityOutput : 0);

            if (isNew || previousKind != kind)
            {
                SetRelativeString(
                    element,
                    "format",
                    kind == CardBindingKind.Rank ? "integer" : kind == CardBindingKind.RankValue ? "percent" : "0.##");
                SetRelativeString(element, "color", kind == CardBindingKind.Rank ? string.Empty : "#F0D27A");
                if (isNew)
                {
                    SetRelativeInt(element, "slot", 0);
                    SetRelativeInt(element, "absolute", 0);
                    SetRelativeString(element, "icon", string.Empty);
                }
            }

            this.OnPropertyChanged(serialized);
        }

        private void ClearBinding(SerializedObject serialized, string bindingsProperty, int placeholderIndex)
        {
            var bindings = serialized.FindProperty(bindingsProperty);
            if (bindings == null || !bindings.isArray)
            {
                return;
            }

            for (var i = 0; i < bindings.arraySize; i++)
            {
                var indexProperty = bindings.GetArrayElementAtIndex(i).FindPropertyRelative("index");
                if (indexProperty != null && indexProperty.intValue == placeholderIndex)
                {
                    bindings.DeleteArrayElementAtIndex(i);
                    break;
                }
            }

            this.OnPropertyChanged(serialized);
        }

        private static SerializedProperty FindBindingElement(SerializedProperty bindings, int index)
        {
            if (bindings == null || !bindings.isArray)
            {
                return null;
            }

            for (var i = 0; i < bindings.arraySize; i++)
            {
                var element = bindings.GetArrayElementAtIndex(i);
                var indexProperty = element.FindPropertyRelative("index");
                if (indexProperty != null && indexProperty.intValue == index)
                {
                    return element;
                }
            }

            return null;
        }

        private static void SetRelativeInt(SerializedProperty parent, string name, int value)
        {
            var property = parent.FindPropertyRelative(name);
            if (property != null)
            {
                property.intValue = value;
            }
        }

        private static void SetRelativeString(SerializedProperty parent, string name, string value)
        {
            var property = parent.FindPropertyRelative(name);
            if (property != null)
            {
                property.stringValue = value ?? string.Empty;
            }
        }

        private static int ReadRelativeInt(SerializedProperty parent, string name)
        {
            var property = parent.FindPropertyRelative(name);
            return property != null ? property.intValue : 0;
        }

        private static IReadOnlyList<EffectTemplate> EffectsOfCurrentAsset(BoonWorkbenchEntry entry)
        {
            var asset = entry != null ? entry.Asset : null;
            if (asset is BoonTemplate template)
            {
                return template.Effects;
            }

            if (asset is RelicDefinition relic)
            {
                return relic.Effects;
            }

            if (asset is EvolutionDefinition evolution)
            {
                return evolution.Effects;
            }

            return null;
        }

        private static int FindDroppedEffectIndex(IReadOnlyList<EffectTemplate> effects)
        {
            if (effects == null || effects.Count == 0)
            {
                return -1;
            }

            var references = DragAndDrop.objectReferences;
            for (var r = 0; r < references.Length; r++)
            {
                var effect = references[r] as EffectTemplate;
                if (effect == null)
                {
                    continue;
                }

                for (var i = 0; i < effects.Count; i++)
                {
                    if (ReferenceEquals(effects[i], effect))
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        private static int FirstPlaceholder(string text)
        {
            foreach (Match match in PlaceholderPattern.Matches(text))
            {
                if (int.TryParse(match.Groups[1].Value, out var index))
                {
                    return index;
                }
            }

            return -1;
        }

        private static int FirstUnboundPlaceholder(SerializedObject serialized, string bindingsProperty, string text)
        {
            var bindings = serialized.FindProperty(bindingsProperty);
            foreach (Match match in PlaceholderPattern.Matches(text))
            {
                if (int.TryParse(match.Groups[1].Value, out var index)
                    && FindBindingElement(bindings, index) == null)
                {
                    return index;
                }
            }

            return -1;
        }

        private static string BindingSummary(SerializedProperty element, IReadOnlyList<EffectTemplate> effects)
        {
            var kind = (CardBindingKind)ReadRelativeInt(element, "kind");
            var slot = ReadRelativeInt(element, "slot");
            var slotSuffix = slot != 0 ? " · slot " + slot : string.Empty;
            switch (kind)
            {
                case CardBindingKind.Effect:
                    var effectIndex = ReadRelativeInt(element, "effectIndex");
                    if (effects != null && effectIndex >= 0 && effectIndex < effects.Count && effects[effectIndex] != null)
                    {
                        return "Effect " + effectIndex + " · " + EffectShortName(effects[effectIndex]) + slotSuffix;
                    }

                    return "Effect " + effectIndex + " (missing)" + slotSuffix;
                case CardBindingKind.AbilityOutput:
                    return AbilityOutputLabel((CardAbilityOutput)ReadRelativeInt(element, "abilityOutput"));
                case CardBindingKind.Stat:
                    return "Stat · " + CardTextResolver.StatLabel((CardStatId)ReadRelativeInt(element, "stat"));
                case CardBindingKind.StatBefore:
                    return "Stat before · " + CardTextResolver.StatLabel((CardStatId)ReadRelativeInt(element, "stat"));
                case CardBindingKind.StatAfter:
                    return "Stat after · " + CardTextResolver.StatLabel((CardStatId)ReadRelativeInt(element, "stat"));
                case CardBindingKind.RankValue:
                    return "Rank Value";
                case CardBindingKind.LiveManaStrikeCost:
                    return "Mana Strike Cost (live)";
                case CardBindingKind.Rank:
                    return "Rank Number";
                default:
                    return kind.ToString();
            }
        }

        private static string EffectShortName(EffectTemplate effect)
        {
            var typeName = effect.GetType().Name;
            const string suffix = "EffectTemplate";
            if (typeName.EndsWith(suffix, StringComparison.Ordinal))
            {
                typeName = typeName.Substring(0, typeName.Length - suffix.Length);
            }

            return ObjectNames.NicifyVariableName(typeName);
        }

        private static string AbilityOutputLabel(CardAbilityOutput output)
        {
            switch (output)
            {
                case CardAbilityOutput.Damage:
                    return "Ability Damage";
                case CardAbilityOutput.Radius:
                    return "Ability Radius";
                case CardAbilityOutput.Count:
                    return "Ability Count";
                case CardAbilityOutput.AttackPowerRatio:
                    return "Attack Power Scaling";
                case CardAbilityOutput.AbilityPowerRatio:
                    return "Ability Power Scaling";
                default:
                    return output.ToString();
            }
        }

        private void OnPropertyChanged(SerializedObject serialized)
        {
            if (this.ignorePropertyChanges || serialized == null || serialized.targetObject == null)
            {
                return;
            }

            if (!serialized.hasModifiedProperties)
            {
                return;
            }

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(serialized.targetObject);

            if (this.selected != null && this.selected.Asset != null)
            {
                if (this.selectedPresentation != null && ReferenceEquals(serialized.targetObject, this.selectedPresentation))
                {
                    this.selected.DisplayName = this.selectedPresentation.DisplayName;
                }
                else
                {
                    this.selected.DisplayName = this.selected.Boon.DisplayName ?? string.Empty;
                }

                this.selected.Rarity = this.selected.Boon.Rarity;
                this.selected.Kind = this.selected.Boon.Kind;
                this.selected.Tags = this.selected.Boon.Tags;
                this.viewModel.Title = this.selected.DisplayName;
                this.viewModel.Subtitle = BoonWorkbenchVisuals.QuietSubtitle(
                    this.selected,
                    !this.IsVisible(this.selected));
                this.RefreshListRow();
            }

            this.RefreshPreview();
            this.RefreshValidation();
            this.RefreshSentences();
            this.RefreshCompareRanks();
            this.RefreshWordingChecks();
            this.RefreshDirtyState();
        }

        private void RefreshListRow()
        {
            if (this.selected == null)
            {
                return;
            }

            for (var i = 0; i < this.visible.Count; i++)
            {
                if (ReferenceEquals(this.visible[i], this.selected))
                {
                    var rows = new List<BoonListItemViewModel>(this.viewModel.Items);
                    if (i < rows.Count)
                    {
                        rows[i] = this.CreateListRow(this.selected);
                        this.viewModel.Items = rows;
                    }

                    this.suppressEvents = true;
                    this.listView.SetSelection(i);
                    this.suppressEvents = false;
                    return;
                }
            }
        }

        private void OnPresentationPicked(BoonTemplate template, BoonPresentation presentation)
        {
            if (presentation == null)
            {
                this.viewModel.StatusText = "A template needs a presentation asset.";
                this.BuildEditor();
                return;
            }

            if (!BoonWorkbenchAuthoring.AttachPresentation(template, presentation, out var error))
            {
                this.viewModel.StatusText = error;
                return;
            }

            this.viewModel.StatusText = "Linked presentation '" + presentation.name + "'.";
            this.ReloadAndSelect(template);
        }

        private void OnCreatePresentation(BoonTemplate template)
        {
            var presentation = BoonFactory.CreatePresentationFor(template, out var error);
            if (presentation == null)
            {
                this.viewModel.StatusText = error ?? "Could not create a presentation.";
                return;
            }

            this.viewModel.StatusText = "Created '" + presentation.name + "'.";
            this.ReloadAndSelect(template);
        }

        private void OnCatalogToggled(
            BoonPresentationCatalog catalog,
            BoonPresentation presentation,
            Toggle toggle,
            bool want)
        {
            if (!BoonWorkbenchAuthoring.SetCatalogMembership(catalog, presentation, want, out var error))
            {
                if (toggle != null)
                {
                    toggle.SetValueWithoutNotify(!want);
                }

                this.viewModel.StatusText = error;
                return;
            }

            this.viewModel.StatusText = want
                ? "Added to " + catalog.name + "."
                : "Removed from " + catalog.name + ".";
            this.BuildEditor();
            this.RefreshValidation();
        }

        private void OnPoolToggled(BoonPoolRef pool, Toggle toggle, bool want)
        {
            if (!BoonWorkbenchAuthoring.SetProviderMembership(pool, this.selected.Asset, want, out var error))
            {
                if (toggle != null)
                {
                    toggle.SetValueWithoutNotify(!want);
                }

                this.viewModel.StatusText = error;
                return;
            }

            this.viewModel.StatusText = want
                ? "Added to " + pool.Label + "."
                : "Removed from " + pool.Label + ".";
            this.BuildEditor();
            if (this.view == ViewMode.Pools)
            {
                this.ReloadPools();
                this.RefreshMemberShares();
            }

            this.RefreshValidation();
        }

        private void SaveSelectedSet()
        {
            var saved = this.CollectSelectedAssets();
            if (saved.Count == 0)
            {
                this.viewModel.StatusText = "Select a Boon to save.";
                return;
            }

            for (var i = 0; i < saved.Count; i++)
            {
                if (saved[i] != null)
                {
                    AssetDatabase.SaveAssetIfDirty(saved[i]);
                }
            }

            this.viewModel.StatusText = "Saved " + this.SelectedSetLabel() + ".";
            this.RefreshDirtyState();
        }

        private void RevertSelected()
        {
            if (this.selected == null || this.selected.Asset == null)
            {
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Revert Boon",
                    "Reload '" + this.selected.DisplayName + "', its presentation, effects, and nested Tune assets from disk? Unsaved Workbench edits on this set will be lost.",
                    "Revert",
                    "Cancel"))
            {
                return;
            }

            var assets = this.CollectSelectedAssets();
            for (var i = 0; i < assets.Count; i++)
            {
                var path = AssetDatabase.GetAssetPath(assets[i]);
                if (!string.IsNullOrEmpty(path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }

            this.viewModel.StatusText = "Reverted " + this.SelectedSetLabel() + " from disk.";
            this.ReloadIndex();
        }

        private List<UnityEngine.Object> CollectSelectedAssets()
        {
            var assets = new List<UnityEngine.Object>();
            if (this.selected == null || this.selected.Asset == null)
            {
                return assets;
            }

            assets.Add(this.selected.Asset);
            if (this.selectedPresentation != null)
            {
                assets.Add(this.selectedPresentation);
            }

            BoonWorkbenchAuthoring.CollectTuneAssets(EffectsOfCurrentAsset(this.selected), assets);
            return assets;
        }

        private string SelectedSetLabel()
        {
            var name = this.selected != null ? this.selected.DisplayName : "Boon";
            var parts = new List<string> { name };
            if (this.selectedPresentation != null)
            {
                parts.Add("presentation");
            }

            var effects = EffectsOfCurrentAsset(this.selected);
            if (effects != null && effects.Count > 0)
            {
                parts.Add("effects");
            }

            var tuneAssets = new List<UnityEngine.Object>();
            BoonWorkbenchAuthoring.CollectTuneAssets(effects, tuneAssets);
            var nested = 0;
            if (effects != null)
            {
                for (var i = 0; i < tuneAssets.Count; i++)
                {
                    var asset = tuneAssets[i] as EffectTemplate;
                    if (asset == null)
                    {
                        nested++;
                    }
                }
            }

            if (nested > 0)
            {
                parts.Add(nested == 1 ? "1 nested asset" : nested + " nested assets");
            }

            return string.Join(", ", parts);
        }

        private void RefreshDirtyState()
        {
            var dirty = new List<string>();
            if (this.selected != null && this.selected.Asset != null && EditorUtility.IsDirty(this.selected.Asset))
            {
                dirty.Add(this.selected.DisplayName);
            }

            if (this.selectedPresentation != null && EditorUtility.IsDirty(this.selectedPresentation))
            {
                dirty.Add("presentation");
            }

            var effects = EffectsOfCurrentAsset(this.selected);
            var tuneAssets = new List<UnityEngine.Object>();
            BoonWorkbenchAuthoring.CollectTuneAssets(effects, tuneAssets);
            var dirtyEffects = 0;
            var dirtyNested = 0;
            for (var i = 0; i < tuneAssets.Count; i++)
            {
                if (tuneAssets[i] == null || !EditorUtility.IsDirty(tuneAssets[i]))
                {
                    continue;
                }

                if (tuneAssets[i] is EffectTemplate)
                {
                    dirtyEffects++;
                }
                else
                {
                    dirtyNested++;
                }
            }

            if (dirtyEffects > 0)
            {
                dirty.Add(dirtyEffects == 1 ? "1 effect" : dirtyEffects + " effects");
            }

            if (dirtyNested > 0)
            {
                dirty.Add(dirtyNested == 1 ? "1 nested asset" : dirtyNested + " nested assets");
            }

            this.viewModel.DirtyText = dirty.Count == 0 ? string.Empty : "Unsaved: " + string.Join(", ", dirty);
            this.viewModel.SaveLabel = "Save Boon";
        }

        private void OnNewClicked()
        {
            NewBoonDialog.OpenCreate(this.index, asset =>
            {
                this.ReloadAndSelect(asset);
                this.viewModel.StatusText = this.CreateChecklist("Created '" + asset.name + "'.");
            });
        }

        private void OnDuplicateClicked()
        {
            if (this.selected == null || this.selected.Asset == null)
            {
                this.viewModel.StatusText = "Select a Boon to duplicate.";
                return;
            }

            NewBoonDialog.OpenDuplicate(this.index, this.selected.Asset, asset =>
            {
                this.ReloadAndSelect(asset);
                this.viewModel.StatusText = this.CreateChecklist("Duplicated as '" + asset.name + "'.");
            });
        }

        private string CreateChecklist(string prefix)
        {
            var missing = new List<string>();
            if (this.selected == null)
            {
                return prefix;
            }

            var hasIcon = this.EntryHasIcon(this.selected);
            if (!hasIcon)
            {
                missing.Add("icon");
            }

            var text = CardTextOf(this.selected);
            if (string.IsNullOrWhiteSpace(text))
            {
                missing.Add("card text");
            }

            var effects = EffectsOfCurrentAsset(this.selected);
            var hasNumbers = effects != null && effects.Count > 0;
            if (this.selected.Asset is RelicDefinition relic
                && (relic.Rule != BoonRuleId.None || relic.RankValues.Count > 0))
            {
                hasNumbers = true;
            }

            if (this.selected.Boon != null && this.selected.Boon.RankValues.Count > 0)
            {
                hasNumbers = true;
            }

            if (!hasNumbers)
            {
                missing.Add("numbers");
            }

            if (this.selected.Asset != null && this.index != null && !this.index.IsInAnyProvider(this.selected.Asset))
            {
                missing.Add("pool");
            }

            if (missing.Count == 0)
            {
                return prefix + " Next: icon, card text, numbers, and pool look filled in.";
            }

            return prefix + " Still needed: " + string.Join(", ", missing) + ".";
        }

        private void OnValidateAllClicked()
        {
            this.showAllIssues = !this.showAllIssues;
            this.viewModel.ValidateAllText = this.showAllIssues ? "Selected Only" : "Validate All";
            this.RefreshValidation();
        }

        private void RefreshPreview(bool keepRank = true)
        {
            if (this.selected == null || this.selected.Boon == null)
            {
                this.Preview.Clear();
                this.RefreshFilmstrip();
                this.RefreshWordingMarks();
                return;
            }

            var rank = keepRank ? this.Preview.Rank : 1;
            this.Preview.SetSource(this.selected.Boon, this.selectedPresentation, rank);
            this.RefreshFilmstrip();
            this.RefreshLiveCardSentence();
            this.RefreshWordingMarks();
        }

        private void RefreshValidation()
        {
            this.validationScroll.Clear();
            if (this.index == null)
            {
                return;
            }

            this.RebuildIssueCache();

            List<BoonIssue> issues;
            if (this.showAllIssues || this.selected == null)
            {
                issues = BoonWorkbenchValidator.ValidateAll(this.index);
            }
            else
            {
                issues = BoonWorkbenchValidator.Validate(this.index, this.selected.Asset);
            }

            if (issues.Count == 0)
            {
                var ok = new Label("No issues.");
                ok.AddToClassList("wb-hint");
                this.validationScroll.Add(ok);
                return;
            }

            issues.Sort((a, b) => a.Severity.CompareTo(b.Severity));
            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                var row = new Button(() => this.OnIssueClicked(issue))
                {
                    text = BoonWorkbenchValidator.FormatIssueRow(issue, this.index),
                };
                row.AddToClassList("wb-issue");
                row.AddToClassList(issue.Severity == BoonIssueSeverity.Error ? "wb-issue--error" : "wb-issue--warning");
                var target = issue.RelatedAsset != null ? issue.RelatedAsset : issue.BoonAsset;
                row.tooltip = target != null ? AssetDatabase.GetAssetPath(target) : string.Empty;
                this.validationScroll.Add(row);
            }
        }

        private void OnIssueClicked(BoonIssue issue)
        {
            if (issue == null)
            {
                return;
            }

            var target = issue.RelatedAsset != null ? issue.RelatedAsset : issue.BoonAsset;
            if (target != null)
            {
                EditorGUIUtility.PingObject(target);
            }

            var entry = issue.BoonAsset != null ? this.index.FindByAsset(issue.BoonAsset) : null;
            if (entry == null && issue.RelatedAsset is BoonPresentation presentation && presentation.Template != null)
            {
                entry = this.index.FindByAsset(presentation.Template);
            }

            if (entry == null)
            {
                return;
            }

            if (!this.IsVisible(entry))
            {
                this.ResetFilterControls();
                this.ApplyFilters();
            }

            this.SetSelected(entry);
            this.pendingFieldHint = string.IsNullOrEmpty(issue.FieldHint)
                ? BoonWorkbenchValidator.FieldHintFor(issue.Message)
                : issue.FieldHint;
            var targetView = this.pendingFieldHint == "effects" || this.pendingFieldHint == "rules"
                ? ViewMode.Tune
                : ViewMode.Author;
            this.SetView(targetView);
        }

        private void JumpToPendingField()
        {
            if (this.pendingBindingIndex >= 0)
            {
                var bindingIndex = this.pendingBindingIndex;
                this.pendingBindingIndex = -1;
                for (var i = 0; i < this.sentenceStates.Count; i++)
                {
                    var state = this.sentenceStates[i];
                    if (state.TextProperty != "description" && state.TextProperty != "rankDescriptionFormat")
                    {
                        continue;
                    }

                    state.EditingIndex = bindingIndex;
                    this.RefreshSentence(state);
                }
            }

            if (string.IsNullOrEmpty(this.pendingFieldHint) || this.editorScroll == null)
            {
                return;
            }

            var section = this.editorScroll.Q<VisualElement>("section-" + this.pendingFieldHint);
            this.pendingFieldHint = null;
            if (section == null)
            {
                return;
            }

            this.editorScroll.schedule.Execute(() => this.editorScroll.ScrollTo(section));
        }

        private string LiveBindingSample(int index, string textProperty)
        {
            if (this.selected == null || this.selected.Boon == null)
            {
                return string.Empty;
            }

            var scope = textProperty == "description" ? "Card" : "Rank";
            var preview = BoonWorkbenchPreview.For(this.selected.Boon, this.Preview.Rank, this.selectedPresentation);
            for (var i = 0; i < preview.Bindings.Count; i++)
            {
                if (preview.Bindings[i].Index == index && preview.Bindings[i].Scope == scope)
                {
                    return preview.Bindings[i].Value;
                }
            }

            return string.Empty;
        }

        private void ReloadPools()
        {
            if (this.index == null)
            {
                return;
            }

            this.ReselectPool();
            this.RebuildPoolBuckets();
        }

        private void ReselectPool()
        {
            if (this.index == null || this.selectedPool == null || this.selectedPool.Provider == null)
            {
                return;
            }

            for (var i = 0; i < this.index.Providers.Count; i++)
            {
                if (ReferenceEquals(this.index.Providers[i].Provider, this.selectedPool.Provider))
                {
                    this.selectedPool = this.index.Providers[i];
                    return;
                }
            }
        }

        private string PoolMeta(BoonPoolRef pool)
        {
            var references = this.index.ReferencesInProvider(pool);
            var count = 0;
            for (var i = 0; i < references.Count; i++)
            {
                if (references[i] is IBoon)
                {
                    count++;
                }
            }

            return PoolTypeLabel(pool) + "  ·  " + count + (count == 1 ? " Boon" : " Boons");
        }

        private static string PoolTypeLabel(BoonPoolRef pool)
        {
            var provider = pool != null ? pool.Provider : null;
            if (provider == null)
            {
                return "Pool";
            }

            var typeName = provider.GetType().Name;
            switch (typeName)
            {
                case "OfferingPool":
                    return "Offering Pool";
                case "StaticBoonProvider":
                    return "Static Provider";
                case "RelicBoonProvider":
                    return "Relic Provider";
                case "EvolveBoonProvider":
                    return "Evolution Provider";
                default:
                    return typeName;
            }
        }

        private void OnPoolSelectionChanged(IEnumerable<object> items)
        {
            if (this.suppressEvents)
            {
                return;
            }

            var row = items != null ? items.FirstOrDefault() as PoolListItemViewModel : null;
            var pool = row != null ? row.Pool : null;
            if (ReferenceEquals(pool, this.selectedPool))
            {
                return;
            }

            this.selectedPool = pool;
            this.RefreshPoolBoard();
        }

        private void RefreshPoolBoard()
        {
            this.RebuildPoolBuckets();
            if (this.poolHeaderButtons == null)
            {
                return;
            }

            this.poolHeaderButtons.Clear();
            if (this.index == null || this.selectedPool == null || this.selectedPool.Provider == null)
            {
                this.viewModel.PoolTitle = "Select a pool";
                this.viewModel.PoolSubtitle = string.Empty;
                this.viewModel.PoolCountText = string.Empty;
                this.viewModel.PoolBoons = new List<PoolBoonRowViewModel>();
                return;
            }

            var pool = this.selectedPool;
            this.viewModel.PoolTitle = pool.Label;
            this.viewModel.PoolSubtitle = PoolTypeLabel(pool)
                + (pool.AcceptedType != null ? "  ·  accepts " + pool.AcceptedType.Name : string.Empty);

            var provider = pool.Provider;
            this.AddPoolHeaderButton("Select Asset", () =>
            {
                Selection.activeObject = provider;
                EditorGUIUtility.PingObject(provider);
            });

            var references = this.index.ReferencesInProvider(pool);
            var members = new HashSet<ScriptableObject>(references);
            var needle = (this.poolSearch ?? string.Empty).Trim();
            var rows = new List<PoolBoonRowViewModel>();
            var memberEntries = new List<BoonWorkbenchEntry>();
            var total = 0;
            var inPool = 0;
            for (var i = 0; i < this.index.Entries.Count; i++)
            {
                var entry = this.index.Entries[i];
                if (pool.AcceptedType == null || !pool.AcceptedType.IsInstanceOfType(entry.Asset))
                {
                    continue;
                }

                total++;
                var isMember = members.Contains(entry.Asset);
                if (isMember)
                {
                    inPool++;
                    memberEntries.Add(entry);
                }

                if (needle.Length == 0 && !isMember)
                {
                    continue;
                }

                if (needle.Length > 0
                    && (entry.DisplayName ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0
                    && (entry.Id ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                rows.Add(new PoolBoonRowViewModel(entry, isMember, this.OnPoolMembershipToggled));
            }

            rows.Sort((left, right) => BoonWorkbenchVisuals.ComparePoolRows(
                left.IsMember,
                left.DisplayName,
                right.IsMember,
                right.DisplayName));
            this.viewModel.PoolBoons = rows;
            this.viewModel.PoolCountText = needle.Length == 0
                ? inPool + " in pool. Search to add another Boon."
                : "Showing " + rows.Count + " of " + total + "  ·  " + inPool + " in pool";
            if (this.poolCompose != null)
            {
                this.poolCompose.text = BoonWorkbenchVisuals.PoolComposition(memberEntries);
            }

            this.FillPoolComposeBar(memberEntries);
        }

        private void FillPoolComposeBar(List<BoonWorkbenchEntry> members)
        {
            if (this.poolComposeBar == null)
            {
                return;
            }

            this.poolComposeBar.Clear();
            if (members == null || members.Count == 0)
            {
                return;
            }

            var kinds = new Dictionary<BoonKind, int>();
            for (var i = 0; i < members.Count; i++)
            {
                var kind = members[i].Kind;
                kinds[kind] = kinds.ContainsKey(kind) ? kinds[kind] + 1 : 1;
            }

            foreach (var pair in kinds)
            {
                var segment = new VisualElement();
                segment.AddToClassList("wb-compose-seg");
                segment.style.flexGrow = pair.Value;
                segment.style.backgroundColor = ComposeColor(pair.Key);
                segment.tooltip = pair.Value + " " + BoonWorkbenchKinds.Label(pair.Key);
                this.poolComposeBar.Add(segment);
            }
        }

        private static Color ComposeColor(BoonKind kind)
        {
            switch (kind)
            {
                case BoonKind.Relic:
                    return new Color(0.62f, 0.48f, 0.86f);
                case BoonKind.AbilityUpgrade:
                    return new Color(0.40f, 0.68f, 0.86f);
                case BoonKind.WeaponUpgrade:
                    return new Color(0.86f, 0.58f, 0.32f);
                case BoonKind.Evolve:
                    return new Color(0.86f, 0.78f, 0.38f);
                case BoonKind.MaxHealth:
                    return new Color(0.44f, 0.78f, 0.52f);
                default:
                    return new Color(0.55f, 0.62f, 0.72f);
            }
        }

        private void AddPoolHeaderButton(string text, Action onClick)
        {
            var button = new Button(onClick)
            {
                text = text,
            };
            button.AddToClassList("wb-button");
            this.poolHeaderButtons.Add(button);
        }

        private void OnPoolMembershipToggled(PoolBoonRowViewModel row, bool want)
        {
            if (row == null || this.selectedPool == null)
            {
                return;
            }

            if (!BoonWorkbenchAuthoring.SetProviderMembership(this.selectedPool, row.Entry.Asset, want, out var error))
            {
                row.RevertMember(!want);
                this.viewModel.StatusText = error;
                return;
            }

            this.viewModel.StatusText = (want ? "Added '" : "Removed '") + row.DisplayName + "' "
                + (want ? "to " : "from ") + this.selectedPool.Label + ".";
            this.ReloadPools();
            this.RefreshMemberShares();
            this.RefreshValidation();
        }

        private void UpdatePoolRows()
        {
            for (var i = 0; i < this.viewModel.Pools.Count; i++)
            {
                if (ReferenceEquals(this.viewModel.Pools[i].Pool, this.selectedPool))
                {
                    var rows = new List<PoolListItemViewModel>(this.viewModel.Pools);
                    rows[i] = new PoolListItemViewModel(this.selectedPool, this.PoolMeta(this.selectedPool));
                    this.suppressEvents = true;
                    this.viewModel.Pools = rows;
                    this.poolListView.SetSelection(i);
                    this.suppressEvents = false;
                    break;
                }
            }

            var inPool = 0;
            for (var i = 0; i < this.viewModel.PoolBoons.Count; i++)
            {
                if (this.viewModel.PoolBoons[i].IsMember)
                {
                    inPool++;
                }
            }

            var total = 0;
            for (var i = 0; i < this.index.Entries.Count; i++)
            {
                var entry = this.index.Entries[i];
                if (this.selectedPool.AcceptedType != null && this.selectedPool.AcceptedType.IsInstanceOfType(entry.Asset))
                {
                    total++;
                }
            }

            this.viewModel.PoolCountText = "Showing " + this.viewModel.PoolBoons.Count + " of " + total
                + "  ·  " + inPool + " in pool";
        }
    }
}
