#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;
using ManaState = TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    public static class OfferingDebugGrant
    {
        public static string DescribeBuild(RunEndTracker tracker)
        {
            if (tracker == null)
            {
                return "Run tracker not found.";
            }

            var build = tracker.Build;
            if (build == null || build.Count == 0)
            {
                return "build: (none)";
            }

            var sb = new StringBuilder("build:");
            for (var i = 0; i < build.Count; i++)
            {
                var row = build[i];
                sb.Append('\n')
                    .Append(row.Id)
                    .Append(" [")
                    .Append(row.Source)
                    .Append("] ")
                    .Append(row.Title);
            }

            return sb.ToString();
        }

        public static string Add(IOfferingHost host, ISignalBus signalBus, string id)
        {
            if (host == null)
            {
                return "Offering host not found.";
            }

            if (signalBus == null)
            {
                return "Signal bus not found.";
            }

            if (!OfferingDebugCatalog.TryResolve(id, out var offering, out var error))
            {
                return error;
            }

            var canonical = OfferingIds.Of(offering);
            if (offering is RelicDefinition relic
                && host.TryGet<IRelicInventory>(out var inventory)
                && inventory.Owns(relic))
            {
                return $"Relic '{canonical}' is already owned.";
            }

            if (offering is EvolutionDefinition evolution && !evolution.IsEligible(host))
            {
                return $"Evolution '{canonical}' is not eligible.";
            }

            if (host.TryGet<ITakenOfferings>(out var taken) && taken.Contains(offering))
            {
                return $"Offering '{canonical}' is already taken.";
            }

            if (!offering.CanOffer(host))
            {
                return $"Cannot add '{canonical}'.";
            }

            OfferingGrant.ApplyAsRoomReward(offering, host, signalBus);
            return $"Added '{canonical}'.";
        }

        public static string Remove(
            IOfferingHost host,
            RunEndTracker tracker,
            string id,
            float baselineMaxHp = -1f,
            float baselineMaxMana = -1f)
        {
            if (host == null)
            {
                return "Offering host not found.";
            }

            if (tracker == null)
            {
                return "Run tracker not found.";
            }

            if (!OfferingDebugCatalog.TryResolve(id, out var offering, out var error))
            {
                return error;
            }

            var canonical = OfferingIds.Of(offering);
            if (!BuildContains(tracker, canonical))
            {
                return $"Offering '{canonical}' is not in the build.";
            }

            SnapshotVitals(host, out var healthCurrent, out var manaCurrent);
            var previous = CopyBuild(tracker);
            var sources = new List<IOffering>();
            CollectResolved(previous, sources);
            var remark = TakenAmong(host, sources);

            if (!tracker.TryRemoveLatestChoice(canonical))
            {
                return $"Offering '{canonical}' is not in the build.";
            }

            RunMetaBootstrap.ClearOfferingBuild(host);
            RestoreMaximumBases(host, baselineMaxHp, baselineMaxMana);
            StripModifiers(host, sources);

            var skipped = new List<string>();
            var remaining = tracker.Build;
            for (var i = 0; i < remaining.Count; i++)
            {
                var row = remaining[i];
                if (row.Source == RunChoiceSource.Starter || string.IsNullOrEmpty(row.Id))
                {
                    continue;
                }

                if (!OfferingDebugCatalog.TryResolve(row.Id, out var again, out _))
                {
                    AddUnique(skipped, row.Id);
                    continue;
                }

                if (ShouldReplay(again))
                {
                    OfferingGrant.Apply(again, host);
                }
            }

            RemarkRemaining(host, tracker, remark);
            RestoreCurrent(host, healthCurrent, manaCurrent);

            if (skipped.Count == 0)
            {
                return $"Removed '{canonical}'.";
            }

            return $"Removed '{canonical}'. Unresolved: {string.Join(", ", skipped)}.";
        }

        private static bool ShouldReplay(IOffering offering)
        {
            if (offering is IRelic || offering is IEvolution)
            {
                return true;
            }

            return !IsPureRestore(offering);
        }

        private static bool IsPureRestore(IOffering offering)
        {
            if (offering is OfferingDefinition definition)
            {
                if (definition.Effects.Count > 0)
                {
                    return AllRestores(definition.Effects);
                }

                return definition.EffectType == OfferingEffectType.Heal;
            }

            var effects = EffectsOf(offering);
            return effects != null && AllRestores(effects);
        }

        private static IReadOnlyList<EffectTemplate> EffectsOf(IOffering offering)
        {
            switch (offering)
            {
                case StatUpgradeOffering stat:
                    return stat.Effects;
                case WeaponDamageUpgradeOffering weapon:
                    return weapon.Effects;
                case AbilityCooldownUpgradeOffering ability:
                    return ability.Effects;
                default:
                    return null;
            }
        }

        private static bool AllRestores(IReadOnlyList<EffectTemplate> effects)
        {
            var any = false;
            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                any = true;
                if (effect is not HealEffectTemplate && effect is not RestoreManaEffectTemplate)
                {
                    return false;
                }
            }

            return any;
        }

        private static void SnapshotVitals(IOfferingHost host, out float? healthCurrent, out float? manaCurrent)
        {
            healthCurrent = null;
            manaCurrent = null;
            if (host.TryGet<IHasHealth>(out var hasHealth) && hasHealth.Health is HealthState health)
            {
                healthCurrent = health.Current.Value;
            }

            if (host.TryGet<IHasMana>(out var hasMana) && hasMana.Mana is ManaState mana)
            {
                manaCurrent = mana.Current.Value;
            }
        }

        private static void RestoreMaximumBases(IOfferingHost host, float baselineMaxHp, float baselineMaxMana)
        {
            if (baselineMaxHp >= 0f
                && host.TryGet<IHasHealth>(out var hasHealth)
                && hasHealth.Health is HealthState health)
            {
                health.Maximum.Base = baselineMaxHp;
            }

            if (baselineMaxMana >= 0f
                && host.TryGet<IHasMana>(out var hasMana)
                && hasMana.Mana is ManaState mana)
            {
                mana.Maximum.Base = baselineMaxMana;
            }
        }

        private static void RestoreCurrent(IOfferingHost host, float? healthCurrent, float? manaCurrent)
        {
            if (healthCurrent.HasValue
                && host.TryGet<IHasHealth>(out var hasHealth)
                && hasHealth.Health is HealthState health)
            {
                health.Current.Base = Mathf.Clamp(healthCurrent.Value, 0f, health.Maximum.Value);
            }

            if (manaCurrent.HasValue
                && host.TryGet<IHasMana>(out var hasMana)
                && hasMana.Mana is ManaState mana)
            {
                mana.Current.Base = Mathf.Clamp(manaCurrent.Value, 0f, mana.Maximum.Value);
            }
        }

        private static void StripModifiers(IOfferingHost host, List<IOffering> sources)
        {
            var targets = (EffectStatTarget[])Enum.GetValues(typeof(EffectStatTarget));
            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                for (var t = 0; t < targets.Length; t++)
                {
                    EffectStatResolver.ResolveStat(host, targets[t])?.RemoveModifiersFromSource(source);
                }
            }
        }

        private static List<IOffering> TakenAmong(IOfferingHost host, List<IOffering> sources)
        {
            var remark = new List<IOffering>();
            if (!host.TryGet<ITakenOfferings>(out var taken))
            {
                return remark;
            }

            for (var i = 0; i < sources.Count; i++)
            {
                if (taken.Contains(sources[i]))
                {
                    remark.Add(sources[i]);
                }
            }

            return remark;
        }

        private static void RemarkRemaining(IOfferingHost host, RunEndTracker tracker, List<IOffering> remark)
        {
            if (!host.TryGet<ITakenOfferings>(out var taken))
            {
                return;
            }

            for (var i = 0; i < remark.Count; i++)
            {
                if (BuildContains(tracker, OfferingIds.Of(remark[i])))
                {
                    taken.Mark(remark[i]);
                }
            }
        }

        private static void CollectResolved(List<RunChoiceSummary> rows, List<IOffering> into)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Source == RunChoiceSource.Starter || string.IsNullOrEmpty(row.Id))
                {
                    continue;
                }

                if (OfferingDebugCatalog.TryResolve(row.Id, out var offering, out _) && !Contains(into, offering))
                {
                    into.Add(offering);
                }
            }
        }

        private static List<RunChoiceSummary> CopyBuild(RunEndTracker tracker)
        {
            var copy = new List<RunChoiceSummary>();
            var build = tracker.Build;
            for (var i = 0; i < build.Count; i++)
            {
                copy.Add(build[i]);
            }

            return copy;
        }

        private static bool BuildContains(RunEndTracker tracker, string id)
        {
            var build = tracker.Build;
            for (var i = 0; i < build.Count; i++)
            {
                var row = build[i];
                if (row.Source == RunChoiceSource.Starter)
                {
                    continue;
                }

                if (string.Equals(row.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(List<IOffering> offerings, IOffering offering)
        {
            for (var i = 0; i < offerings.Count; i++)
            {
                if (ReferenceEquals(offerings[i], offering))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddUnique(List<string> values, string value)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            values.Add(value);
        }
    }
}
#endif
