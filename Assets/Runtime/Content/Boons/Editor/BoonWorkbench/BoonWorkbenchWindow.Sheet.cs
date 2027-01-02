using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    public sealed partial class BoonWorkbenchWindow
    {
        private void BuildTuneSheet()
        {
            this.viewModel.Title = "Tune";
            this.viewModel.Subtitle = "Fresh run, Rank 1, no Draft Sympathy or Pity. Empty slots fall back to heal. Offer rates use the live pools and slot rules.";

            var modes = new VisualElement();
            modes.AddToClassList("wb-chips");
            this.editorScroll.Add(modes);
            this.AddTuneModeChip(modes, "Boon", false);
            this.AddTuneModeChip(modes, "Sheet", true);

            var sheet = new VisualElement();
            sheet.AddToClassList("wb-sheet");
            this.editorScroll.Add(sheet);

            var horde = BoonWorkbenchOfferMath.CollectPoolBoons(BoonWorkbenchOfferMath.HordePoolPath, this.index);
            var elite = BoonWorkbenchOfferMath.CollectPoolBoons(BoonWorkbenchOfferMath.ElitePoolPath, this.index);
            var boss = BoonWorkbenchOfferMath.CollectPoolBoons(BoonWorkbenchOfferMath.BossPoolPath, this.index);
            var hordeWeights = BoonWorkbenchOfferMath.CollectPoolWeights(BoonWorkbenchOfferMath.HordePoolPath, this.index);
            var eliteWeights = BoonWorkbenchOfferMath.CollectPoolWeights(BoonWorkbenchOfferMath.ElitePoolPath, this.index);
            var bossWeights = BoonWorkbenchOfferMath.CollectPoolWeights(BoonWorkbenchOfferMath.BossPoolPath, this.index);

            var rows = new List<TuneSheetRow>();
            for (var i = 0; i < this.index.Entries.Count; i++)
            {
                var entry = this.index.Entries[i];
                if (!this.IsVisible(entry))
                {
                    continue;
                }

                rows.Add(TuneSheetRow.From(entry, horde, elite, boss, hordeWeights, eliteWeights, bossWeights));
            }

            this.AddSheetTable(sheet, rows);
            this.AddSheetChartPane(sheet, horde, elite, boss, hordeWeights, eliteWeights, bossWeights, rows);
        }

        private void AddSheetChartPane(
            VisualElement parent,
            List<IBoon> horde,
            List<IBoon> elite,
            List<IBoon> boss,
            Dictionary<IBoon, float> hordeWeights,
            Dictionary<IBoon, float> eliteWeights,
            Dictionary<IBoon, float> bossWeights,
            List<TuneSheetRow> rows)
        {
            var pane = new Foldout
            {
                text = "Charts",
                value = this.tuneChartsOpen,
            };
            pane.AddToClassList("wb-sheet-chart-pane");
            pane.RegisterValueChangedCallback(evt => this.tuneChartsOpen = evt.newValue);
            parent.Add(pane);
            this.AddDealSummary(pane, horde, elite, boss, hordeWeights, eliteWeights, bossWeights);
            this.AddSheetCharts(pane, rows);
        }

        private void AddDealSummary(
            VisualElement parent,
            List<IBoon> horde,
            List<IBoon> elite,
            List<IBoon> boss,
            Dictionary<IBoon, float> hordeWeights,
            Dictionary<IBoon, float> eliteWeights,
            Dictionary<IBoon, float> bossWeights)
        {
            var charts = new VisualElement();
            charts.AddToClassList("wb-sheet-charts");
            parent.Add(charts);
            this.AddDealCard(charts, "Horde hand", horde, OfferingEncounter.Horde, hordeWeights);
            this.AddDealCard(charts, "Elite hand", elite, OfferingEncounter.Elite, eliteWeights);
            this.AddDealCard(charts, "Boss hand", boss, OfferingEncounter.Boss, bossWeights);
        }

        private void AddDealCard(
            VisualElement parent,
            string title,
            List<IBoon> pool,
            OfferingEncounter encounter,
            Dictionary<IBoon, float> weights)
        {
            var chart = this.AddChartCard(parent, title, DealCaption(encounter));
            chart.AddToClassList("wb-sheet-chart--deal");
            var gold = BoonWorkbenchOfferMath.DealExpectedGold(pool, encounter, weights);
            var goldLabel = new Label("Expected shop gold  " + gold.ToString("0"));
            goldLabel.AddToClassList("wb-sheet-gold");
            chart.Add(goldLabel);

            var cardsLabel = new Label("Expected cards in the hand");
            cardsLabel.AddToClassList("wb-sheet-chart-caption");
            chart.Add(cardsLabel);

            var rarities = BoonWorkbenchOfferMath.DealExpectedRarities(pool, encounter, weights);
            var shown = RecipeRarities(encounter);
            for (var i = 0; i < shown.Length; i++)
            {
                var rarity = shown[i];
                var count = rarities.ContainsKey(rarity) ? rarities[rarity] : 0f;
                this.AddBar(chart, rarity.ToString(), count / 3f, count.ToString("0.00"));
            }
        }

        private static string DealCaption(OfferingEncounter encounter)
        {
            switch (encounter)
            {
                case OfferingEncounter.Elite:
                    return "Uncommon, Rare, Featured. Rank 1 leaves Uncommon empty, so that slot is a heal. Gold is the shop price of the filled cards.";
                case OfferingEncounter.Boss:
                    return "Rare, Epic, Legendary. Rank 1 fills last-rank Boons only, one of each. Legendary has no rarity price, so shop gold uses 60.";
                default:
                    return "Common, Common, Featured. Featured is Uncommon or Rare. Epic needs Draft Sympathy, so it is 0 here.";
            }
        }

        private static BoonRarity[] RecipeRarities(OfferingEncounter encounter)
        {
            switch (encounter)
            {
                case OfferingEncounter.Elite:
                    return new[] { BoonRarity.Uncommon, BoonRarity.Rare, BoonRarity.Epic, BoonRarity.Legendary };
                case OfferingEncounter.Boss:
                    return new[] { BoonRarity.Rare, BoonRarity.Epic, BoonRarity.Legendary };
                default:
                    return new[] { BoonRarity.Common, BoonRarity.Uncommon, BoonRarity.Rare, BoonRarity.Epic };
            }
        }

        private void AddTuneModeChip(VisualElement parent, string text, bool sheet)
        {
            var chip = new Button(() =>
            {
                this.tuneSheet = sheet;
                this.BuildEditor();
            })
            {
                text = text,
            };
            chip.AddToClassList("wb-chip");
            chip.EnableInClassList("wb-chip--on", this.tuneSheet == sheet);
            parent.Add(chip);
        }

        private void AddSheetCharts(VisualElement parent, List<TuneSheetRow> rows)
        {
            var charts = new VisualElement();
            charts.AddToClassList("wb-sheet-charts");
            parent.Add(charts);
            this.AddCountChart(
                charts,
                "Boons by Rank Cap",
                "Count of visible Boons. Uncapped means Rank Cap 0.",
                CountBy(rows, row => row.CapLabel));
            this.AddCountChart(
                charts,
                "Boons by Rarity",
                "Count of visible Boons.",
                CountBy(rows, row => row.RarityLabel));
            this.AddAverageChart(
                charts,
                "Horde appear rate by kind",
                "Average chance a visible Boon of this kind is in a Horde hand.",
                AverageBy(rows, row => row.KindLabel, row => row.HordeRate),
                true);
        }

        private void AddCountChart(VisualElement parent, string title, string caption, Dictionary<string, int> counts)
        {
            var chart = this.AddChartCard(parent, title, caption);
            var max = 1;
            foreach (var pair in counts)
            {
                max = Math.Max(max, pair.Value);
            }

            foreach (var pair in counts)
            {
                this.AddBar(chart, pair.Key, pair.Value / (float)max, pair.Value.ToString());
            }
        }

        private void AddAverageChart(
            VisualElement parent,
            string title,
            string caption,
            Dictionary<string, float> values,
            bool asRate)
        {
            var chart = this.AddChartCard(parent, title, caption);
            var max = 0.01f;
            foreach (var pair in values)
            {
                max = Mathf.Max(max, Mathf.Abs(pair.Value));
            }

            foreach (var pair in values)
            {
                var shown = asRate
                    ? BoonWorkbenchOfferMath.FormatRate(pair.Value)
                    : pair.Value.ToString("0.##");
                this.AddBar(chart, pair.Key, Mathf.Abs(pair.Value) / max, shown);
            }
        }

        private VisualElement AddChartCard(VisualElement parent, string title, string caption)
        {
            var chart = new VisualElement();
            chart.AddToClassList("wb-sheet-chart");
            parent.Add(chart);
            var label = new Label(title);
            label.AddToClassList("wb-section-title");
            chart.Add(label);
            if (!string.IsNullOrEmpty(caption))
            {
                var note = new Label(caption);
                note.AddToClassList("wb-sheet-chart-caption");
                chart.Add(note);
            }

            return chart;
        }

        private void AddBar(VisualElement parent, string label, float amount, string value)
        {
            var row = new VisualElement();
            row.AddToClassList("wb-sheet-bar-row");
            parent.Add(row);
            var name = new Label(label);
            name.AddToClassList("wb-sheet-bar-label");
            row.Add(name);
            var track = new VisualElement();
            track.AddToClassList("wb-sheet-bar-track");
            row.Add(track);
            var fill = new VisualElement();
            fill.AddToClassList("wb-sheet-bar-fill");
            fill.style.width = Length.Percent(Mathf.Clamp01(amount) * 100f);
            track.Add(fill);
            var shown = new Label(value);
            shown.AddToClassList("wb-sheet-bar-label");
            shown.style.width = 56;
            row.Add(shown);
        }

        private void AddSheetTable(VisualElement parent, List<TuneSheetRow> rows)
        {
            var table = new VisualElement();
            table.AddToClassList("wb-sheet-table");
            parent.Add(table);
            table.Add(this.MakeSheetHeader());
            for (var i = 0; i < rows.Count; i++)
            {
                table.Add(this.MakeSheetRow(rows[i]));
            }
        }

        private VisualElement MakeSheetHeader()
        {
            var row = new VisualElement();
            row.AddToClassList("wb-sheet-row");
            row.AddToClassList("wb-sheet-row--header");
            this.AddSheetCell(row, string.Empty, "wb-sheet-icon", null);
            this.AddSheetCell(row, "Name", "wb-sheet-name", null);
            this.AddSheetCell(row, "Kind", "wb-sheet-kind", null);
            this.AddSheetCell(row, "Rank Cap", "wb-sheet-num", "0 means Uncapped.");
            this.AddSheetCell(row, "Rank 1", "wb-sheet-num", "Authored Rank 1 value.");
            this.AddSheetCell(row, "Payoff", "wb-sheet-kind", "Rank 1 value through Rank Cap.");
            this.AddSheetCell(row, "Price", "wb-sheet-num", "Shop price at Rank 1.");
            this.AddSheetCell(row, "Gold per R1", "wb-sheet-num", "Shop price divided by the displayed Rank 1 value. Lower means more Rank 1 value per gold.");
            this.AddSheetCell(row, "Horde", "wb-sheet-rate", "Chance this Boon is in a fresh Horde hand.");
            this.AddSheetCell(row, "Elite", "wb-sheet-rate", "Chance this Boon is in a fresh Elite hand.");
            this.AddSheetCell(row, "Boss", "wb-sheet-rate", "Chance this Boon is in a fresh Boss hand.");
            this.AddSheetCell(row, string.Empty, "wb-sheet-open", null);
            return row;
        }

        private VisualElement MakeSheetRow(TuneSheetRow data)
        {
            var captured = data.Entry;
            var row = new VisualElement();
            row.AddToClassList("wb-sheet-row");
            row.style.borderLeftColor = BoonRarityColors.For(data.Entry.Rarity);
            if (ReferenceEquals(this.selected, data.Entry))
            {
                row.AddToClassList("wb-sheet-row--selected");
            }

            row.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (!ReferenceEquals(this.selected, captured))
                {
                    this.SetSelected(captured);
                }
            });

            var iconSlot = this.AddSheetSlot(row, "wb-sheet-icon");
            var icon = new Image();
            icon.AddToClassList("wb-sheet-icon-image");
            icon.sprite = data.Icon;
            iconSlot.Add(icon);

            this.AddSheetName(row, data);
            this.AddSheetCell(row, data.KindLabel, "wb-sheet-kind", null);
            this.AddSheetNumber(row, data.Entry, "maxStacks", data.Cap);
            this.AddSheetRankOne(row, data);
            this.AddSheetCell(row, data.Payoff, "wb-sheet-kind", data.Payoff);
            this.AddSheetCell(row, data.Price > 0 ? data.Price.ToString() : "—", "wb-sheet-num", null);
            this.AddSheetCell(row, data.GoldPerValue, "wb-sheet-num", null);
            this.AddSheetCell(row, BoonWorkbenchOfferMath.FormatRate(data.HordeRate), "wb-sheet-rate", null);
            this.AddSheetCell(row, BoonWorkbenchOfferMath.FormatRate(data.EliteRate), "wb-sheet-rate", null);
            this.AddSheetCell(row, BoonWorkbenchOfferMath.FormatRate(data.BossRate), "wb-sheet-rate", null);

            var openSlot = this.AddSheetSlot(row, "wb-sheet-open");
            var open = new Button(() =>
            {
                this.tuneSheet = false;
                this.SetSelected(captured);
            })
            {
                text = "Open",
            };
            open.AddToClassList("wb-sheet-open-button");
            openSlot.Add(open);
            return row;
        }

        private VisualElement AddSheetSlot(VisualElement row, string columnClass)
        {
            var slot = new VisualElement();
            slot.AddToClassList("wb-sheet-slot");
            slot.AddToClassList(columnClass);
            row.Add(slot);
            return slot;
        }

        private void AddSheetCell(VisualElement row, string text, string columnClass, string tooltip)
        {
            var slot = this.AddSheetSlot(row, columnClass);
            var cell = new Label(text ?? string.Empty);
            cell.AddToClassList("wb-sheet-cell");
            if (!string.IsNullOrEmpty(tooltip))
            {
                cell.tooltip = tooltip;
            }

            slot.Add(cell);
        }

        private void AddSheetName(VisualElement row, TuneSheetRow data)
        {
            var slot = this.AddSheetSlot(row, "wb-sheet-name");
            var name = new Label(data.Entry.DisplayName ?? string.Empty);
            name.AddToClassList("wb-sheet-cell");
            name.AddToClassList("wb-sheet-name-label");
            if (!string.IsNullOrEmpty(data.Entry.DisplayName))
            {
                name.tooltip = data.Entry.DisplayName;
            }

            slot.Add(name);

            if (string.IsNullOrEmpty(data.Description))
            {
                return;
            }

            var description = new Label(data.Description);
            description.AddToClassList("wb-sheet-desc");
            description.tooltip = data.Description;
            slot.Add(description);
        }

        private static string RankOneDescription(BoonWorkbenchEntry entry)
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

        private void AddSheetNumber(VisualElement row, BoonWorkbenchEntry entry, string propertyName, int value)
        {
            if (entry.Asset == null)
            {
                this.AddSheetCell(row, value.ToString(), "wb-sheet-num", null);
                return;
            }

            var slot = this.AddSheetSlot(row, "wb-sheet-num");
            var field = new IntegerField { value = value, isDelayed = true };
            field.AddToClassList("wb-sheet-field");
            this.StyleSheetField(field);
            field.RegisterValueChangedCallback(evt =>
            {
                var serialized = new SerializedObject(entry.Asset);
                var property = serialized.FindProperty(propertyName);
                if (property == null)
                {
                    return;
                }

                property.intValue = evt.newValue;
                serialized.ApplyModifiedProperties();
                this.OnPropertyChanged(serialized);
                this.BuildEditor();
            });
            slot.Add(field);
        }

        private void AddSheetRankOne(VisualElement row, TuneSheetRow data)
        {
            if (!data.CanEditRankOne)
            {
                this.AddSheetCell(row, data.RankOneText, "wb-sheet-num", null);
                return;
            }

            var slot = this.AddSheetSlot(row, "wb-sheet-num");
            var field = new FloatField { value = data.RankOne, isDelayed = true };
            field.AddToClassList("wb-sheet-field");
            this.StyleSheetField(field);
            field.RegisterValueChangedCallback(evt => this.WriteRankOne(data.Entry, evt.newValue));
            slot.Add(field);
        }

        private void StyleSheetField(VisualElement field)
        {
            field.schedule.Execute(() =>
            {
                var input = field.Q(className: "unity-base-text-field__input")
                    ?? field.Q(className: "unity-base-field__input");
                if (input == null)
                {
                    return;
                }

                input.style.paddingLeft = 2;
                input.style.paddingRight = 4;
                input.style.unityTextAlign = TextAnchor.MiddleRight;
                input.style.backgroundColor = new Color(1f, 1f, 1f, 0.04f);
                input.style.borderTopWidth = 0;
                input.style.borderRightWidth = 0;
                input.style.borderBottomWidth = 0;
                input.style.borderLeftWidth = 0;
            });
        }

        private void WriteRankOne(BoonWorkbenchEntry entry, float value)
        {
            if (entry == null || entry.Asset == null)
            {
                return;
            }

            var serialized = new SerializedObject(entry.Asset);
            var rankValues = serialized.FindProperty("rankValues");
            if (rankValues != null && rankValues.isArray && rankValues.arraySize > 0)
            {
                rankValues.GetArrayElementAtIndex(0).floatValue = value;
                serialized.ApplyModifiedProperties();
                this.OnPropertyChanged(serialized);
                this.BuildEditor();
                return;
            }

            if (entry.Asset is RelicDefinition)
            {
                var primary = serialized.FindProperty("rulePrimary");
                if (primary != null)
                {
                    primary.floatValue = value;
                    serialized.ApplyModifiedProperties();
                    this.OnPropertyChanged(serialized);
                    this.BuildEditor();
                }
            }
        }

        private static Dictionary<string, int> CountBy(List<TuneSheetRow> rows, Func<TuneSheetRow, string> key)
        {
            var counts = new Dictionary<string, int>();
            for (var i = 0; i < rows.Count; i++)
            {
                var label = key(rows[i]) ?? "—";
                counts[label] = counts.ContainsKey(label) ? counts[label] + 1 : 1;
            }

            return counts;
        }

        private static Dictionary<string, float> AverageBy(
            List<TuneSheetRow> rows,
            Func<TuneSheetRow, string> key,
            Func<TuneSheetRow, float> value)
        {
            var sums = new Dictionary<string, float>();
            var counts = new Dictionary<string, int>();
            for (var i = 0; i < rows.Count; i++)
            {
                var label = key(rows[i]) ?? "—";
                sums[label] = (sums.ContainsKey(label) ? sums[label] : 0f) + value(rows[i]);
                counts[label] = (counts.ContainsKey(label) ? counts[label] : 0) + 1;
            }

            var averages = new Dictionary<string, float>();
            foreach (var pair in sums)
            {
                averages[pair.Key] = pair.Value / Math.Max(1, counts[pair.Key]);
            }

            return averages;
        }

        private sealed class TuneSheetRow
        {
            public BoonWorkbenchEntry Entry;
            public Sprite Icon;
            public string Description;
            public string KindLabel;
            public string RarityLabel;
            public string CapLabel;
            public int Cap;
            public float RankOne;
            public string RankOneText;
            public string Payoff;
            public int Price;
            public string GoldPerValue;
            public float HordeRate;
            public float EliteRate;
            public float BossRate;
            public bool CanEditRankOne;

            public static TuneSheetRow From(
                BoonWorkbenchEntry entry,
                List<IBoon> horde,
                List<IBoon> elite,
                List<IBoon> boss,
                Dictionary<IBoon, float> hordeWeights,
                Dictionary<IBoon, float> eliteWeights,
                Dictionary<IBoon, float> bossWeights)
            {
                var boon = entry.Boon;
                var rankOne = BoonWorkbenchOfferMath.RankOneValue(boon);
                var price = BoonWorkbenchOfferMath.ShopPrice(boon, 1);
                var authored = BoonWorkbenchVisuals.HasAuthoredRankValues(boon);
                var relic = entry.Asset as RelicDefinition;
                return new TuneSheetRow
                {
                    Entry = entry,
                    Icon = entry.Presentation != null && entry.Presentation.Icon != null
                        ? entry.Presentation.Icon
                        : boon != null ? boon.Icon : null,
                    Description = RankOneDescription(entry),
                    KindLabel = BoonWorkbenchKinds.Label(entry.Kind),
                    RarityLabel = entry.Rarity.ToString(),
                    Cap = boon != null ? boon.RankCap : 0,
                    CapLabel = BoonWorkbenchVisuals.RankCapLabel(boon != null ? boon.RankCap : 0),
                    RankOne = rankOne,
                    RankOneText = authored
                        ? BoonWorkbenchVisuals.FormatCurveValue(rankOne, boon.RankMode, true)
                        : rankOne.ToString("0.##"),
                    Payoff = BoonWorkbenchOfferMath.RankPayoff(boon),
                    Price = price,
                    GoldPerValue = BoonWorkbenchOfferMath.GoldPerValue(price, rankOne),
                    HordeRate = BoonWorkbenchOfferMath.AppearRate(boon, horde, OfferingEncounter.Horde, hordeWeights),
                    EliteRate = BoonWorkbenchOfferMath.AppearRate(boon, elite, OfferingEncounter.Elite, eliteWeights),
                    BossRate = BoonWorkbenchOfferMath.AppearRate(boon, boss, OfferingEncounter.Boss, bossWeights),
                    CanEditRankOne = authored || (relic != null && relic.Rule != BoonRuleId.None),
                };
            }
        }
    }
}
