using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Events
{
    /// <summary>
    /// One named trade. A conversation calls <see cref="Commit"/>; the graph does not know what a boon is.
    /// </summary>
    [CreateAssetMenu(fileName = "Boon Swap Service", menuName = "Scriptables/Services/Boon Swap Service")]
    public sealed class BoonSwapService : ScriptableObject
    {
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private RewardService rewardService;

        private IRunHost host;
        private RunEndTracker tracker;
        private IRunHost boundHost;
        private RunEndTracker boundTracker;
        private IBoon sacrifice;
        private IBoon replacement;
        private float baselineMaxHp = -1f;
        private float baselineMaxMana = -1f;
        private bool prepared;

        public bool HasOffer => this.prepared && this.sacrifice != null && this.replacement != null;

        public IBoon Sacrifice => this.sacrifice;

        public IBoon Replacement => this.replacement;

        public int HeldRank(IBoon boon)
        {
            return BoonOfferRules.StackCount(this.host ?? this.boundHost, boon);
        }

        public void BindRun(IRunHost host, RunEndTracker tracker)
        {
            this.boundHost = host;
            this.boundTracker = tracker;
        }

        public bool TryPrepare(CompositeOfferingPool pool, System.Random random = null)
        {
            return this.TryPrepare(this.ResolveHost(), this.ResolveTracker(), pool, random, -1f, -1f);
        }

        public bool TryPrepare(
            IRunHost host,
            RunEndTracker tracker,
            CompositeOfferingPool pool,
            System.Random random,
            float baselineMaxHp = -1f,
            float baselineMaxMana = -1f)
        {
            this.ClearOffer();
            if (host == null || tracker == null || pool == null || !RowsCanReplay(tracker))
            {
                return false;
            }

            if (!TryPick(host, tracker, pool, random ?? new System.Random(), out var give, out var take))
            {
                return false;
            }

            this.CaptureBaselines(ref baselineMaxHp, ref baselineMaxMana);
            this.host = host;
            this.tracker = tracker;
            this.sacrifice = give;
            this.replacement = take;
            this.baselineMaxHp = baselineMaxHp;
            this.baselineMaxMana = baselineMaxMana;
            this.prepared = true;
            return true;
        }

        public string Format(string text)
        {
            if (string.IsNullOrEmpty(text) || !this.HasOffer)
            {
                return text ?? string.Empty;
            }

            return text
                .Replace(BoonSwapChoices.SacrificeToken, this.sacrifice.DisplayName ?? string.Empty)
                .Replace(BoonSwapChoices.ReplacementToken, this.replacement.DisplayName ?? string.Empty);
        }

        public void Commit()
        {
            if (!this.HasOffer || this.host == null || this.tracker == null || this.signalBus == null || this.rewardService == null)
            {
                return;
            }

            var boundHost = this.host;
            var boundTracker = this.tracker;
            var give = this.sacrifice;
            var take = this.replacement;
            var maxHp = this.baselineMaxHp;
            var maxMana = this.baselineMaxMana;
            this.ClearOffer();

            var result = BoonBuildReplay.RemoveLatest(boundHost, boundTracker, give, maxHp, maxMana);
            if (!result.Removed)
            {
                return;
            }

            this.rewardService?.Grant(take, boundHost, RunChoiceSource.Offering, this.signalBus);
        }

        private void ClearOffer()
        {
            this.prepared = false;
            this.host = null;
            this.tracker = null;
            this.sacrifice = null;
            this.replacement = null;
            this.baselineMaxHp = -1f;
            this.baselineMaxMana = -1f;
        }

        private void CaptureBaselines(ref float maxHp, ref float maxMana)
        {
            if (maxHp >= 0f || maxMana >= 0f)
            {
                return;
            }

            var bootstrap = UnityEngine.Object.FindAnyObjectByType<RunMetaBootstrap>();
            if (bootstrap != null && bootstrap.TryGetVitalsBaselines(out var foundHp, out var foundMana))
            {
                maxHp = foundHp;
                maxMana = foundMana;
            }
        }

        private IRunHost ResolveHost()
        {
            if (this.boundHost != null)
            {
                return this.boundHost;
            }

            var bound = this.playerService != null
                ? RunHostAccess.FromPlayer(this.playerService.Player)
                : null;
            if (bound != null)
            {
                return bound;
            }

            return UnityEngine.Object.FindAnyObjectByType<RunHostBehaviour>();
        }

        private RunEndTracker ResolveTracker()
        {
            if (this.boundTracker != null)
            {
                return this.boundTracker;
            }

            var behaviour = UnityEngine.Object.FindAnyObjectByType<RunEndTrackerBehaviour>();
            return behaviour != null ? behaviour.Tracker : null;
        }

        private static bool RowsCanReplay(RunEndTracker tracker)
        {
            var build = tracker.Build;
            if (build == null)
            {
                return false;
            }

            for (var i = 0; i < build.Count; i++)
            {
                var row = build[i];
                if (row.Source == RunChoiceSource.Starter || string.IsNullOrEmpty(row.Id))
                {
                    continue;
                }

                if (!BoonAssetIndex.TryResolve(row.Id, out _, out _))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryPick(
            IRunHost host,
            RunEndTracker tracker,
            CompositeOfferingPool pool,
            System.Random random,
            out IBoon sacrifice,
            out IBoon replacement)
        {
            sacrifice = null;
            replacement = null;
            var owned = CollectOwned(tracker);
            if (owned.Count == 0)
            {
                return false;
            }

            var eligible = pool.CollectEligibleBoons(host);
            var pairs = new List<OfferPair>();
            for (var i = 0; i < owned.Count; i++)
            {
                var options = LegalReplacements(eligible, owned[i].Boon, owned[i].Count == 1);
                if (options.Count == 0)
                {
                    continue;
                }

                pairs.Add(new OfferPair(owned[i].Boon, options));
            }

            if (pairs.Count == 0)
            {
                return false;
            }

            var pair = pairs[random.Next(pairs.Count)];
            sacrifice = pair.Sacrifice;
            replacement = pair.Replacements[random.Next(pair.Replacements.Count)];
            return sacrifice != null && replacement != null;
        }

        private static List<OwnedStack> CollectOwned(RunEndTracker tracker)
        {
            var owned = new List<OwnedStack>();
            var build = tracker.Build;
            for (var i = 0; i < build.Count; i++)
            {
                var row = build[i];
                if (row.Source == RunChoiceSource.Starter || string.IsNullOrEmpty(row.Id))
                {
                    continue;
                }

                if (!BoonAssetIndex.TryResolve(row.Id, out var boon, out _))
                {
                    continue;
                }

                var found = -1;
                for (var j = 0; j < owned.Count; j++)
                {
                    if (ReferenceEquals(owned[j].Boon, boon))
                    {
                        found = j;
                        break;
                    }
                }

                if (found < 0)
                {
                    owned.Add(new OwnedStack(boon, 1));
                }
                else
                {
                    var current = owned[found];
                    owned[found] = new OwnedStack(current.Boon, current.Count + 1);
                }
            }

            return owned;
        }

        private static List<IBoon> LegalReplacements(List<IBoon> eligible, IBoon sacrifice, bool lastStack)
        {
            var options = new List<IBoon>();
            if (eligible == null)
            {
                return options;
            }

            for (var i = 0; i < eligible.Count; i++)
            {
                var candidate = eligible[i];
                if (candidate == null || ReferenceEquals(candidate, sacrifice))
                {
                    continue;
                }

                if (lastStack && Requires(candidate, sacrifice))
                {
                    continue;
                }

                if (!Contains(options, candidate))
                {
                    options.Add(candidate);
                }
            }

            return options;
        }

        private static bool Requires(IBoon candidate, IBoon sacrifice)
        {
            if (candidate is not IOfferingPrerequisites gated || sacrifice is not UnityEngine.Object required)
            {
                return false;
            }

            var prerequisites = gated.Prerequisites;
            if (prerequisites == null)
            {
                return false;
            }

            for (var i = 0; i < prerequisites.Length; i++)
            {
                if (prerequisites[i] is OwnsPrerequisite owns && ReferenceEquals(owns.Required, required))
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

        private readonly struct OwnedStack
        {
            public OwnedStack(IBoon boon, int count)
            {
                this.Boon = boon;
                this.Count = count;
            }

            public IBoon Boon { get; }

            public int Count { get; }
        }

        private readonly struct OfferPair
        {
            public OfferPair(IBoon sacrifice, List<IBoon> replacements)
            {
                this.Sacrifice = sacrifice;
                this.Replacements = replacements;
            }

            public IBoon Sacrifice { get; }

            public List<IBoon> Replacements { get; }
        }
    }
}
