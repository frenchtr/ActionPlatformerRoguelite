#if UNITY_EDITOR || DEBUG
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    public static class BoonDebugGrant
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

        public static string Add(IRunHost host, ISignalBus signalBus, string id)
        {
            if (host == null)
            {
                return "Run host not found.";
            }

            if (signalBus == null)
            {
                return "Signal bus not found.";
            }

            if (!BoonDebugCatalog.TryResolve(id, out var offering, out var error))
            {
                return error;
            }

            var canonical = BoonIds.Of(offering);
            if (offering is RelicDefinition relic
                && host.TryGet<IRelicInventory>(out var inventory)
                && inventory.Owns(relic)
                && !relic.CanApply(host))
            {
                return $"Relic '{canonical}' is already owned.";
            }

            if (offering is EvolutionDefinition evolution && !evolution.IsEligible(host))
            {
                return $"Evolution '{canonical}' is not eligible.";
            }

            if (host.TryGet<ITakenBoons>(out var taken) && taken.Contains(offering))
            {
                return $"Boon '{canonical}' is already taken.";
            }

            if (!offering.CanApply(host))
            {
                return $"Cannot add '{canonical}'.";
            }

            if (offering is IBoonTemplate)
            {
                BoonGrant.Apply(offering, host);
                signalBus.Publish(BoonGrantedSignals.Create(offering, host, RunChoiceSource.Offering));
            }
            else
            {
                BoonGrant.ApplyAsReward(offering, host, signalBus, RunChoiceSource.Offering);
            }

            return $"Added '{canonical}'.";
        }

        public static string Remove(
            IRunHost host,
            RunEndTracker tracker,
            string id,
            float baselineMaxHp = -1f,
            float baselineMaxMana = -1f)
        {
            if (host == null)
            {
                return "Run host not found.";
            }

            if (tracker == null)
            {
                return "Run tracker not found.";
            }

            if (!BoonAssetIndex.TryResolve(id, out var offering, out var error))
            {
                return error;
            }

            var result = BoonBuildReplay.RemoveLatest(
                host,
                tracker,
                offering,
                baselineMaxHp,
                baselineMaxMana);
            if (!result.Removed)
            {
                return $"Boon '{BoonIds.Of(offering)}' is not in the build.";
            }

            if (result.Unresolved.Length == 0)
            {
                return $"Removed '{result.CanonicalId}'.";
            }

            return $"Removed '{result.CanonicalId}'. Unresolved: {string.Join(", ", result.Unresolved)}.";
        }
    }
}
#endif
