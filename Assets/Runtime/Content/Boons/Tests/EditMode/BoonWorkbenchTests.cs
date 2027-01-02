using System.Linq;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonWorkbenchTests
    {
        private const string QuickcastPath = "Assets/Runtime/Content/Offerings/Quickcast.asset";
        private const string QuickcastPresentationPath =
            "Assets/Runtime/Content/Boons/Quickcast Presentation.asset";
        private const string WindstepPath = "Assets/Runtime/Content/Offerings/Windstep.asset";
        private const string WindstepPresentationPath = "Assets/Runtime/Content/Boons/Windstep Presentation.asset";
        private const string AegisPath = "Assets/Runtime/Content/Boons/Relics/Aegis.asset";
        private const string WaltzOpenerPath = "Assets/Runtime/Content/Boons/Relics/Waltz Opener.asset";

        [Test]
        public void Preview_AegisRankThree_FillsTheRankValue()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            Assert.That(relic, Is.Not.Null);

            var preview = BoonWorkbenchPreview.For(relic, 3, null);

            Assert.That(preview.Description, Is.EqualTo("While you have mana, 50% of each hit is paid from mana."));
            Assert.That(preview.RankLabel, Is.EqualTo("Rare 3/4"));
            Assert.That(preview.PreviewMaxRank, Is.EqualTo(4));
            Assert.That(preview.Bindings.Count, Is.EqualTo(1));
            Assert.That(preview.Bindings[0].Value, Is.EqualTo("50"));
            Assert.That(preview.UnboundPlaceholders, Is.Empty);
        }

        [Test]
        public void Preview_QuickcastRankOne_FillsTheEffectValue()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(QuickcastPath);
            var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(QuickcastPresentationPath);
            Assert.That(template, Is.Not.Null);
            Assert.That(presentation, Is.Not.Null);

            var preview = BoonWorkbenchPreview.For(template, 1, presentation);

            Assert.That(preview.Description, Is.EqualTo("Ability cooldown is 0.15 seconds shorter."));
            Assert.That(preview.RankText, Is.EqualTo("Rank 1"));
            Assert.That(preview.RankLabel, Is.EqualTo("Uncommon 1/3"));
            Assert.That(preview.Bindings.Count, Is.GreaterThan(0));
            Assert.That(preview.Bindings.Any(b => b.Value == "0.15"), Is.True);
        }

        [Test]
        public void Preview_WindstepRankTwo_ShowsRankTextAndEffectValue()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(WindstepPath);
            var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(WindstepPresentationPath);
            Assert.That(template, Is.Not.Null);
            Assert.That(presentation, Is.Not.Null);

            var preview = BoonWorkbenchPreview.For(template, 2, presentation);

            Assert.That(preview.Description, Does.StartWith("Dash speed"));
            Assert.That(preview.RankText, Is.EqualTo("Rank 2"));
            Assert.That(preview.Uncapped, Is.True);
            Assert.That(preview.PreviewMaxRank, Is.EqualTo(BoonWorkbenchPreview.DefaultUncappedPreviewRanks));
        }

        [Test]
        public void Validate_ReportsMissingBindingAndMissingIcon()
        {
            var template = ScriptableObject.CreateInstance<BoonTemplate>();
            var presentation = ScriptableObject.CreateInstance<BoonPresentation>();
            try
            {
                var serialized = new SerializedObject(presentation);
                serialized.FindProperty("template").objectReferenceValue = template;
                serialized.FindProperty("displayName").stringValue = "Synthetic";
                serialized.FindProperty("description").stringValue = "Value {0}.";
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var index = SyntheticIndex(template, presentation);
                var issues = BoonWorkbenchValidator.Validate(index, template);

                Assert.That(HasError(issues, "Missing binding for placeholder {0}"), Is.True);
                Assert.That(HasWarning(issues, "Presentation has no icon"), Is.True);
                Assert.That(HasWarning(issues, "not in any Boon Presentation Catalog"), Is.True);
                Assert.That(HasWarning(issues, "Not in any provider pool"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(template);
                Object.DestroyImmediate(presentation);
            }
        }

        [Test]
        public void Validate_ReportsUnknownExcludedId()
        {
            var template = ScriptableObject.CreateInstance<BoonTemplate>();
            var presentation = ScriptableObject.CreateInstance<BoonPresentation>();
            try
            {
                var serialized = new SerializedObject(template);
                var excluded = serialized.FindProperty("excludedIds");
                excluded.arraySize = 1;
                excluded.GetArrayElementAtIndex(0).stringValue = "missing-id";
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var presentationSerialized = new SerializedObject(presentation);
                presentationSerialized.FindProperty("template").objectReferenceValue = template;
                presentationSerialized.FindProperty("displayName").stringValue = "Synthetic";
                presentationSerialized.ApplyModifiedPropertiesWithoutUndo();

                var index = SyntheticIndex(template, presentation);
                var issues = BoonWorkbenchValidator.Validate(index, template);

                Assert.That(HasError(issues, "Excluded id 'missing-id' does not match any Boon id"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(template);
                Object.DestroyImmediate(presentation);
            }
        }

        [Test]
        public void Validate_ReportsAbsoluteRankValueMismatch()
        {
            var template = ScriptableObject.CreateInstance<BoonTemplate>();
            var presentation = ScriptableObject.CreateInstance<BoonPresentation>();
            try
            {
                var serialized = new SerializedObject(template);
                serialized.FindProperty("rankMode").intValue = (int)BoonRankMode.Absolute;
                serialized.FindProperty("maxStacks").intValue = 3;
                var values = serialized.FindProperty("rankValues");
                values.arraySize = 1;
                values.GetArrayElementAtIndex(0).floatValue = 0.2f;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var presentationSerialized = new SerializedObject(presentation);
                presentationSerialized.FindProperty("template").objectReferenceValue = template;
                presentationSerialized.FindProperty("displayName").stringValue = "Synthetic";
                presentationSerialized.ApplyModifiedPropertiesWithoutUndo();

                var index = SyntheticIndex(template, presentation);
                var issues = BoonWorkbenchValidator.Validate(index, template);

                Assert.That(HasError(issues, "needs one Rank Value per rank"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(template);
                Object.DestroyImmediate(presentation);
            }
        }

        [Test]
        public void PreviewViewModel_SettingRank_RecalculatesAndNotifies()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            Assert.That(relic, Is.Not.Null);

            var viewModel = new BoonPreviewViewModel();
            var changed = new System.Collections.Generic.List<string>();
            viewModel.propertyChanged += (_, args) => changed.Add(args.propertyName);

            viewModel.SetSource(relic, null);

            Assert.That(viewModel.Description, Does.Contain("10%"));
            Assert.That(viewModel.Rank, Is.EqualTo(1));
            Assert.That(viewModel.MaxRank, Is.EqualTo(4));
            Assert.That(viewModel.RankLabel, Is.EqualTo("Rare 1/4"));
            Assert.That(viewModel.Bindings.Count, Is.EqualTo(1));
            Assert.That(viewModel.Bindings[0].Text, Does.Contain("10"));
            Assert.That(viewModel.Bindings[0].Text, Does.Contain("Rank Value"));

            changed.Clear();
            viewModel.Rank = 3;

            Assert.That(viewModel.Description, Does.Contain("50%"));
            Assert.That(viewModel.RankLabel, Is.EqualTo("Rare 3/4"));
            Assert.That(viewModel.RankCaption, Is.EqualTo("Rank 3 of 4"));
            Assert.That(viewModel.Bindings[0].Text, Does.Contain("50"));
            Assert.That(viewModel.Bindings[0].Text, Does.Contain("Rank Value"));
            Assert.That(changed, Does.Contain("Description"));
            Assert.That(changed, Does.Contain("RankLabel"));
            Assert.That(changed, Does.Contain("Bindings"));
        }

        [Test]
        public void PreviewViewModel_Clear_ResetsTheCard()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            var viewModel = new BoonPreviewViewModel();
            viewModel.SetSource(relic, null, 2);

            viewModel.Clear();

            Assert.That(viewModel.DisplayName, Is.Empty);
            Assert.That(viewModel.Description, Is.Empty);
            Assert.That(viewModel.Icon, Is.Null);
            Assert.That(viewModel.Rank, Is.EqualTo(1));
            Assert.That(viewModel.Bindings, Is.Not.Null);
        }

        [Test]
        public void WorkbenchViewModel_Items_CarryRowDisplayValues()
        {
            var index = BoonWorkbenchIndex.Load();
            var entry = index.Entries[0];
            var viewModel = new BoonWorkbenchViewModel();
            var notified = false;
            viewModel.propertyChanged += (_, args) => notified |= args.propertyName == "Items";

            viewModel.Items = new System.Collections.Generic.List<BoonListItemViewModel>
            {
                new BoonListItemViewModel(entry),
            };

            Assert.That(notified, Is.True);
            Assert.That(viewModel.Items[0].DisplayName, Is.EqualTo(entry.DisplayName));
            Assert.That(viewModel.Items[0].RarityColor, Is.EqualTo(BoonRarityColors.For(entry.Rarity)));
            Assert.That(viewModel.Items[0].Tooltip, Does.Contain("Id: " + entry.Id));
            Assert.That(viewModel.Items[0].KindAndRarity, Does.Contain(entry.Rarity.ToString()));
            Assert.That(viewModel.Items[0].KindLabel, Does.Not.Contain("Passive Boon"));
        }

        [Test]
        public void ListMeta_Aegis_ShowsBuildTagsInsteadOfPassiveBoon()
        {
            var index = BoonWorkbenchIndex.Load();
            BoonWorkbenchEntry aegis = null;
            for (var i = 0; i < index.Entries.Count; i++)
            {
                if (index.Entries[i].DisplayName == "Aegis")
                {
                    aegis = index.Entries[i];
                    break;
                }
            }

            Assert.That(aegis, Is.Not.Null);
            Assert.That(BoonWorkbenchVisuals.ListMeta(aegis), Is.EqualTo("Mana"));
            Assert.That(BoonWorkbenchVisuals.ListMeta(aegis), Does.Not.Contain("Passive Boon"));
        }

        [Test]
        public void ListMeta_Bastion_KeepsStatUpgradeKind()
        {
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Bastion.asset");
            Assert.That(template, Is.Not.Null);
            var entry = new BoonWorkbenchEntry
            {
                Boon = template,
                Asset = template,
                DisplayName = template.DisplayName,
                Kind = template.Kind,
                Rarity = template.Rarity,
                Tags = template.Tags,
            };
            Assert.That(BoonWorkbenchVisuals.ListMeta(entry), Is.EqualTo("Stat Upgrade"));
        }

        [Test]
        public void PoolAccepts_RelicProvider_TakesAegisAndRejectsBastion()
        {
            var index = BoonWorkbenchIndex.Load();
            BoonPoolRef relicPool = null;
            for (var i = 0; i < index.Providers.Count; i++)
            {
                if (index.Providers[i].AcceptedType == typeof(RelicDefinition))
                {
                    relicPool = index.Providers[i];
                    break;
                }
            }

            var aegis = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            var bastion = AssetDatabase.LoadAssetAtPath<BoonTemplate>("Assets/Runtime/Content/Offerings/Bastion.asset");
            Assert.That(relicPool, Is.Not.Null);
            Assert.That(relicPool.AcceptedType.IsInstanceOfType(aegis), Is.True);
            Assert.That(relicPool.AcceptedType.IsInstanceOfType(bastion), Is.False);
        }

        [Test]
        public void CompareListEntries_NameDescending_PutsLaterNamesFirst()
        {
            var left = new BoonWorkbenchEntry { DisplayName = "Aegis" };
            var right = new BoonWorkbenchEntry { DisplayName = "Backstab" };
            Assert.That(BoonWorkbenchVisuals.CompareListEntries(left, right, "Name", true), Is.LessThan(0));
            Assert.That(BoonWorkbenchVisuals.CompareListEntries(left, right, "Name", false), Is.GreaterThan(0));
        }

        [Test]
        public void Visuals_AegisRankCurve_UsesAuthoredPercents()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            Assert.That(relic, Is.Not.Null);

            var values = BoonWorkbenchVisuals.RankCurveValues(relic);
            Assert.That(values.Count, Is.EqualTo(4));
            Assert.That(values[0], Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(values[2], Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(BoonWorkbenchVisuals.FormatCurveValue(values[0], relic.RankMode, true), Is.EqualTo("10%"));
            Assert.That(BoonWorkbenchVisuals.ValidateIssuesText(0, 0), Is.EqualTo("—"));
            Assert.That(BoonWorkbenchVisuals.ValidateIconText(true), Is.EqualTo("—"));
            Assert.That(BoonWorkbenchVisuals.QuietSubtitle(
                new BoonWorkbenchEntry { Kind = BoonKind.Relic, Id = "mana-barrier" },
                false), Does.Contain("Passive Boon"));
        }

        [Test]
        public void Visuals_RuleCards_HideUnusedBlindsideNumbers()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/Runtime/Content/Boons/Relics/Backstab.asset");
            Assert.That(relic, Is.Not.Null);
            Assert.That(BoonWorkbenchVisuals.RuleUsesPrimary(relic), Is.False);
            Assert.That(BoonWorkbenchVisuals.RuleUsesSecondary(relic), Is.False);

            var smite = AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/Runtime/Content/Boons/Relics/Smite.asset");
            Assert.That(smite, Is.Not.Null);
            BoonWorkbenchVisuals.RuleParamLabels(smite.Rule, out var primary, out _);
            Assert.That(primary, Is.EqualTo("Mana spent"));
            Assert.That(BoonWorkbenchVisuals.RuleUsesPrimary(smite), Is.True);
        }

        [Test]
        public void Visuals_LiveCardTokens_FindAegisPercentValue()
        {
            Assert.That(
                BoonWorkbenchVisuals.FindValueSpan(
                    "While you have mana, 50% of each hit is paid from mana.",
                    "50",
                    0),
                Is.EqualTo(21));
            Assert.That(BoonWorkbenchVisuals.ValidatePoolsText(1), Is.EqualTo("1 pool"));
            Assert.That(BoonWorkbenchVisuals.ValidatePoolsText(0), Is.EqualTo("None"));
        }

        [Test]
        public void OfferMath_AegisPayoff_GoesFromTenToOneHundred()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            Assert.That(relic, Is.Not.Null);
            Assert.That(BoonWorkbenchOfferMath.RankPayoff(relic), Is.EqualTo("10% → 100%"));
            Assert.That(BoonWorkbenchOfferMath.ShopPrice(relic, 1), Is.EqualTo(60));
            Assert.That(BoonWorkbenchOfferMath.GoldPerValue(60, 0.1f), Is.EqualTo("6"));
            Assert.That(BoonWorkbenchOfferMath.GoldPerValue(25, 12f), Is.EqualTo("2.08"));
        }

        [Test]
        public void OfferMath_HordePool_GivesAegisAPositiveAppearRate()
        {
            var index = BoonWorkbenchIndex.Load();
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            var pool = BoonWorkbenchOfferMath.CollectPoolBoons(BoonWorkbenchOfferMath.HordePoolPath, index);
            Assert.That(pool.Count, Is.GreaterThan(0));
            Assert.That(BoonWorkbenchOfferMath.AppearRate(relic, pool, Domain.Offerings.OfferingEncounter.Horde), Is.GreaterThan(0f));
            Assert.That(BoonWorkbenchOfferMath.DealExpectedGold(pool, Domain.Offerings.OfferingEncounter.Horde), Is.GreaterThan(0f));
        }

        [Test]
        public void OfferMath_HordeDeal_SkipsEpicWithoutDraftSympathy()
        {
            var index = BoonWorkbenchIndex.Load();
            var epic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Content/Boons/Relics/Marked for Death.asset");
            var pool = BoonWorkbenchOfferMath.CollectPoolBoons(BoonWorkbenchOfferMath.HordePoolPath, index);
            Assert.That(epic, Is.Not.Null);
            Assert.That(pool.Contains(epic), Is.True);
            Assert.That(BoonWorkbenchOfferMath.AppearRate(epic, pool, Domain.Offerings.OfferingEncounter.Horde), Is.EqualTo(0f));
        }

        [Test]
        public void OfferMath_BossDeal_FillsOneLastRankCardPerRarity()
        {
            var index = BoonWorkbenchIndex.Load();
            var pool = BoonWorkbenchOfferMath.CollectPoolBoons(BoonWorkbenchOfferMath.BossPoolPath, index);
            var rarities = BoonWorkbenchOfferMath.DealExpectedRarities(pool, Domain.Offerings.OfferingEncounter.Boss);
            Assert.That(rarities[BoonRarity.Rare], Is.EqualTo(1f).Within(0.001f));
            Assert.That(rarities[BoonRarity.Epic], Is.EqualTo(1f).Within(0.001f));
            Assert.That(rarities[BoonRarity.Legendary], Is.EqualTo(1f).Within(0.001f));
            Assert.That(BoonWorkbenchOfferMath.DealExpectedGold(pool, Domain.Offerings.OfferingEncounter.Boss), Is.EqualTo(210f).Within(0.01f));
        }

        [Test]
        public void Authoring_SetProviderWeight_CanUndo()
        {
            var poolAsset = ScriptableObject.CreateInstance<TravisRFrench.ActionPlatformerRoguelite.Content.Offerings.OfferingPool>();
            var boon = ScriptableObject.CreateInstance<BoonTemplate>();
            try
            {
                var pool = new BoonPoolRef
                {
                    Provider = poolAsset,
                    ListProperty = "offerings",
                    AcceptedType = typeof(BoonTemplate),
                    Label = "Temp Pool",
                };

                Assert.That(BoonWorkbenchAuthoring.SetProviderMembership(pool, boon, true, out var membershipError), Is.True, membershipError);
                var before = BoonWorkbenchAuthoring.GetProviderWeight(pool, boon);
                Assert.That(BoonWorkbenchAuthoring.SetProviderWeight(pool, boon, 4f, out var weightError), Is.True, weightError);
                Assert.That(BoonWorkbenchAuthoring.GetProviderWeight(pool, boon), Is.EqualTo(4f).Within(0.001f));

                Undo.PerformUndo();

                Assert.That(BoonWorkbenchAuthoring.GetProviderWeight(pool, boon), Is.EqualTo(before).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(poolAsset);
                Object.DestroyImmediate(boon);
            }
        }

        [Test]
        public void Authoring_SetProviderKind_CanUndo()
        {
            var provider = ScriptableObject.CreateInstance<StaticBoonProvider>();
            try
            {
                var pool = new BoonPoolRef { Provider = provider, Label = "Temp Provider" };
                Assert.That(BoonWorkbenchAuthoring.TryGetProviderKind(pool, out var before), Is.True);
                Assert.That(BoonWorkbenchAuthoring.SetProviderKind(pool, BoonKind.WeaponUpgrade, out var error), Is.True, error);
                Assert.That(BoonWorkbenchAuthoring.TryGetProviderKind(pool, out var after), Is.True);
                Assert.That(after, Is.EqualTo(BoonKind.WeaponUpgrade));

                Undo.PerformUndo();

                Assert.That(BoonWorkbenchAuthoring.TryGetProviderKind(pool, out var undone), Is.True);
                Assert.That(undone, Is.EqualTo(before));
            }
            finally
            {
                Object.DestroyImmediate(provider);
            }
        }

        [Test]
        public void Authoring_SetProviderMetaProgression_CanUndo()
        {
            var provider = ScriptableObject.CreateInstance<TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics.RelicBoonProvider>();
            var meta = ScriptableObject.CreateInstance<MetaProgressionService>();
            try
            {
                var pool = new BoonPoolRef { Provider = provider, Label = "Temp Relic Pool" };
                Assert.That(BoonWorkbenchAuthoring.TryGetProviderMetaProgression(pool, out var before), Is.True);
                Assert.That(before, Is.Null);
                Assert.That(BoonWorkbenchAuthoring.SetProviderMetaProgression(pool, meta, out var error), Is.True, error);
                Assert.That(BoonWorkbenchAuthoring.TryGetProviderMetaProgression(pool, out var after), Is.True);
                Assert.That(after, Is.EqualTo(meta));

                Undo.PerformUndo();

                Assert.That(BoonWorkbenchAuthoring.TryGetProviderMetaProgression(pool, out var undone), Is.True);
                Assert.That(undone, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(provider);
                Object.DestroyImmediate(meta);
            }
        }

        [Test]
        public void Authoring_SetProviderName_RenamesAssetAndCanUndo()
        {
            const string folder = "Assets/Runtime/Content/Boons/Tests/EditMode";
            const string originalName = "Workbench Temp Pool";
            const string renamedName = "Workbench Temp Pool Renamed";
            var path = folder + "/" + originalName + ".asset";
            var renamedPath = folder + "/" + renamedName + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.DeleteAsset(renamedPath);

            var poolAsset = ScriptableObject.CreateInstance<TravisRFrench.ActionPlatformerRoguelite.Content.Offerings.OfferingPool>();
            AssetDatabase.CreateAsset(poolAsset, path);
            try
            {
                var pool = new BoonPoolRef { Provider = poolAsset, Label = originalName };
                Assert.That(BoonWorkbenchAuthoring.SetProviderName(pool, renamedName, out var error), Is.True, error);
                Assert.That(poolAsset.name, Is.EqualTo(renamedName));
                Assert.That(pool.Label, Is.EqualTo(renamedName));
                Assert.That(AssetDatabase.LoadAssetAtPath<TravisRFrench.ActionPlatformerRoguelite.Content.Offerings.OfferingPool>(renamedPath), Is.Not.Null);

                Undo.PerformUndo();

                Assert.That(poolAsset.name, Is.EqualTo(originalName));
                Assert.That(AssetDatabase.LoadAssetAtPath<TravisRFrench.ActionPlatformerRoguelite.Content.Offerings.OfferingPool>(path), Is.Not.Null);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.DeleteAsset(renamedPath);
            }
        }

        [Test]
        public void Authoring_TryGetProviderKind_IsOnlyOnStaticProviders()
        {
            var offering = ScriptableObject.CreateInstance<TravisRFrench.ActionPlatformerRoguelite.Content.Offerings.OfferingPool>();
            var provider = ScriptableObject.CreateInstance<StaticBoonProvider>();
            try
            {
                Assert.That(BoonWorkbenchAuthoring.TryGetProviderKind(new BoonPoolRef { Provider = offering }, out _), Is.False);
                Assert.That(BoonWorkbenchAuthoring.TryGetProviderKind(new BoonPoolRef { Provider = provider }, out _), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(offering);
                Object.DestroyImmediate(provider);
            }
        }

        [Test]
        public void PoolAuthoringViewModel_Name_Notifies()
        {
            var viewModel = new PoolAuthoringViewModel();
            var changed = new System.Collections.Generic.List<string>();
            viewModel.propertyChanged += (_, args) => changed.Add(args.propertyName);

            viewModel.Name = "Ability Upgrade Provider";
            viewModel.ShowKind = true;

            Assert.That(viewModel.Name, Is.EqualTo("Ability Upgrade Provider"));
            Assert.That(changed, Does.Contain("Name"));
            Assert.That(changed, Does.Contain("ShowKind"));
        }

        [Test]
        public void Authoring_ToId_MakesLowerCaseKebabCase()
        {
            Assert.That(BoonFactory.ToId("Keen Edge"), Is.EqualTo("keen-edge"));
            Assert.That(BoonFactory.ToId("  Hunter's  Reach! "), Is.EqualTo("hunter-s-reach"));
            Assert.That(BoonFactory.ToId("Spellblade"), Is.EqualTo("spellblade"));
        }

        [Test]
        public void ValidateAll_RealContent_HasNoErrors()
        {
            var index = BoonWorkbenchIndex.Load();
            Assert.That(index.Entries.Count, Is.GreaterThan(0));

            var errors = BoonWorkbenchValidator.ValidateAll(index)
                .Where(issue => issue.Severity == BoonIssueSeverity.Error)
                .Select(issue => AssetDatabase.GetAssetPath(issue.BoonAsset) + ": " + issue.Message)
                .ToArray();

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void ValidateAll_IssueRows_IncludeBoonDisplayName()
        {
            var index = BoonWorkbenchIndex.Load();
            var issues = BoonWorkbenchValidator.ValidateAll(index);
            for (var i = 0; i < issues.Count; i++)
            {
                var row = BoonWorkbenchValidator.FormatIssueRow(issues[i], index);
                var name = BoonWorkbenchValidator.ResolveBoonName(issues[i], index);
                Assert.That(name, Is.Not.Empty, row);
                Assert.That(row, Does.Contain(name), row);
            }

            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(WaltzOpenerPath);
            Assert.That(relic, Is.Not.Null);
            var named = BoonWorkbenchValidator.FormatIssueRow(
                new BoonIssue
                {
                    Severity = BoonIssueSeverity.Warning,
                    BoonAsset = relic,
                    Message = "Presentation has no icon.",
                    BoonName = relic.DisplayName,
                },
                index);
            Assert.That(named, Does.Contain("Waltz Opener"));
            Assert.That(named, Does.Contain("Presentation has no icon."));
        }

        [Test]
        public void Authoring_CollectTuneAssets_IncludesAegisNestedCondition()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(AegisPath);
            Assert.That(relic, Is.Not.Null);
            Assert.That(relic.Effects.Count, Is.GreaterThan(0));

            var assets = new System.Collections.Generic.List<UnityEngine.Object>();
            BoonWorkbenchAuthoring.CollectTuneAssets(relic.Effects, assets);

            Assert.That(assets, Does.Contain(relic.Effects[0]));
            Assert.That(assets.Count, Is.GreaterThan(relic.Effects.Count));
        }

        [Test]
        public void Validate_RuleDrivenRelic_DoesNotWarnHasNoEffects()
        {
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(WaltzOpenerPath);
            Assert.That(relic, Is.Not.Null);
            Assert.That(relic.Effects.Count, Is.EqualTo(0));
            Assert.That(relic.Rule, Is.Not.EqualTo(BoonRuleId.None));

            var index = BoonWorkbenchIndex.Load();
            var issues = BoonWorkbenchValidator.Validate(index, relic);

            Assert.That(HasWarning(issues, "Has no effects"), Is.False);
            Assert.That(HasWarning(issues, "Has no effects and no Boon Rule"), Is.False);
        }

        [Test]
        public void Validate_RelicWithoutRuleOrEffects_Warns()
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            try
            {
                var serialized = new SerializedObject(relic);
                serialized.FindProperty("displayName").stringValue = "Empty Passive";
                serialized.FindProperty("rule").intValue = (int)BoonRuleId.None;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var index = new BoonWorkbenchIndex();
                index.Entries.Add(new BoonWorkbenchEntry
                {
                    Boon = relic,
                    Asset = relic,
                    Path = string.Empty,
                    Id = "empty-passive",
                    DisplayName = "Empty Passive",
                    Kind = BoonKind.Relic,
                    Rarity = BoonRarity.Common,
                    Tags = new BuildTag[0],
                });

                var issues = BoonWorkbenchValidator.Validate(index, relic);
                Assert.That(HasWarning(issues, "Has no effects and no Boon Rule"), Is.True);
                Assert.That(
                    BoonWorkbenchValidator.FormatIssueRow(issues.Find(issue =>
                        issue.Message.IndexOf("Has no effects and no Boon Rule", System.StringComparison.Ordinal) >= 0), index),
                    Does.Contain("Empty Passive"));
            }
            finally
            {
                Object.DestroyImmediate(relic);
            }
        }

        private static BoonWorkbenchIndex SyntheticIndex(BoonTemplate template, BoonPresentation presentation)
        {
            var index = new BoonWorkbenchIndex();
            index.Presentations.Add(presentation);
            index.Entries.Add(new BoonWorkbenchEntry
            {
                Boon = template,
                Asset = template,
                Path = string.Empty,
                Id = "Synthetic",
                DisplayName = "Synthetic",
                Kind = BoonKind.StatUpgrade,
                Rarity = BoonRarity.Common,
                Presentation = presentation,
                Tags = new BuildTag[0],
            });
            return index;
        }

        private static bool HasError(System.Collections.Generic.List<BoonIssue> issues, string fragment)
        {
            return issues.Any(issue =>
                issue.Severity == BoonIssueSeverity.Error
                && issue.Message.IndexOf(fragment, System.StringComparison.Ordinal) >= 0);
        }

        private static bool HasWarning(System.Collections.Generic.List<BoonIssue> issues, string fragment)
        {
            return issues.Any(issue =>
                issue.Severity == BoonIssueSeverity.Warning
                && issue.Message.IndexOf(fragment, System.StringComparison.Ordinal) >= 0);
        }
    }
}
