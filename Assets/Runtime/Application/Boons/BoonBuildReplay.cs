using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;
using ManaState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Boons
{
    /// <summary>
    /// Drops one non-starter stack and rebuilds the rest of the run build.
    /// Current health and mana stay put. Unique heals stay taken, because a heal is not a build row.
    /// </summary>
    public static class BoonBuildReplay
    {
        public readonly struct Result
        {
            public Result(bool removed, string canonicalId, string[] unresolved)
            {
                this.Removed = removed;
                this.CanonicalId = canonicalId ?? string.Empty;
                this.Unresolved = unresolved ?? Array.Empty<string>();
            }

            public bool Removed { get; }

            public string CanonicalId { get; }

            public string[] Unresolved { get; }
        }

        public static Result RemoveLatest(
            IRunHost host,
            RunEndTracker tracker,
            IBoon offering,
            float baselineMaxHp = -1f,
            float baselineMaxMana = -1f)
        {
            if (host == null || tracker == null || offering == null)
            {
                return new Result(false, BoonIds.Of(offering), Array.Empty<string>());
            }

            var canonical = BoonIds.Of(offering);
            if (!BuildContains(tracker, canonical))
            {
                return new Result(false, canonical, Array.Empty<string>());
            }

            SnapshotVitals(host, out var healthCurrent, out var manaCurrent);
            var previous = CopyBuild(tracker);
            var sources = new List<IBoon>();
            CollectResolved(previous, sources);
            var remark = TakenAmong(host, sources);
            var heals = new List<HealOffering>();
            SnapshotHeals(host, heals);

            if (!tracker.TryRemoveLatestChoice(canonical))
            {
                return new Result(false, canonical, Array.Empty<string>());
            }

            BoonBuild.Clear(BoonBuildParts.FromHost(host));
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

                if (!BoonAssetIndex.TryResolve(row.Id, out var again, out _))
                {
                    AddUnique(skipped, row.Id);
                    continue;
                }

                if (ShouldReplay(again))
                {
                    BoonGrant.Apply(again, host);
                }
            }

            RemarkRemaining(host, tracker, remark);
            RestoreHeals(host, heals);
            RestoreCurrent(host, healthCurrent, manaCurrent);
            return new Result(true, canonical, skipped.ToArray());
        }

        private static bool ShouldReplay(IBoon offering)
        {
            if (offering is IRelic || offering is IEvolution)
            {
                return true;
            }

            return !IsPureRestore(offering);
        }

        private static bool IsPureRestore(IBoon offering)
        {
            var effects = EffectsOf(offering);
            return effects != null && AllRestores(effects);
        }

        private static IReadOnlyList<EffectTemplate> EffectsOf(IBoon offering)
        {
            switch (offering)
            {
                case StatUpgradeBoon stat:
                    return stat.Effects;
                case WeaponDamageBoon weapon:
                    return weapon.Effects;
                case AbilityCooldownBoon ability:
                    return ability.Effects;
                case MaxHealthBoon health:
                    return health.Effects;
                case BoonTemplate template:
                    return template.Effects;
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

        private static void SnapshotVitals(IRunHost host, out float? healthCurrent, out float? manaCurrent)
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

        private static void RestoreMaximumBases(IRunHost host, float baselineMaxHp, float baselineMaxMana)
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

        private static void RestoreCurrent(IRunHost host, float? healthCurrent, float? manaCurrent)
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

        private static void StripModifiers(IRunHost host, List<IBoon> sources)
        {
            var effectHost = EffectHosts.ForRunHost(host);
            var targets = (EffectStatTarget[])Enum.GetValues(typeof(EffectStatTarget));
            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                for (var t = 0; t < targets.Length; t++)
                {
                    EffectStatResolver.ResolveStat(effectHost, targets[t])?.RemoveModifiersFromSource(source);
                }
            }
        }

        private static void SnapshotHeals(IRunHost host, List<HealOffering> into)
        {
            if (host.TryGet<ITakenHeals>(out var taken))
            {
                taken.CopyTo(into);
            }
        }

        private static void RestoreHeals(IRunHost host, List<HealOffering> heals)
        {
            if (!host.TryGet<ITakenHeals>(out var taken))
            {
                return;
            }

            for (var i = 0; i < heals.Count; i++)
            {
                taken.Mark(heals[i]);
            }
        }

        private static List<IBoon> TakenAmong(IRunHost host, List<IBoon> sources)
        {
            var remark = new List<IBoon>();
            if (!host.TryGet<ITakenBoons>(out var taken))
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

        private static void RemarkRemaining(IRunHost host, RunEndTracker tracker, List<IBoon> remark)
        {
            if (!host.TryGet<ITakenBoons>(out var taken))
            {
                return;
            }

            for (var i = 0; i < remark.Count; i++)
            {
                if (BuildContains(tracker, BoonIds.Of(remark[i])))
                {
                    taken.Mark(remark[i]);
                }
            }
        }

        private static void CollectResolved(List<RunChoiceSummary> rows, List<IBoon> into)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Source == RunChoiceSource.Starter || string.IsNullOrEmpty(row.Id))
                {
                    continue;
                }

                if (BoonAssetIndex.TryResolve(row.Id, out var offering, out _) && !Contains(into, offering))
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

        private static bool Contains(List<IBoon> offerings, IBoon offering)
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
