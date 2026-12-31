using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings
{
    public class OfferingMenuPresenter
    {
        public const int ChoiceCount = 3;

        private readonly IOfferingMenuView view;
        private readonly ISignalBus signalBus;
        private readonly IOfferingPool pool;
        private readonly IRunHost host;
        private readonly IRewards rewards;
        private readonly System.Random random;
        private readonly Action onCloseRequested;
        private readonly int rerollsPerOffering;

        private readonly List<OfferingChoice> currentChoices = new();
        private readonly List<OfferingChoice> rejected = new();
        private readonly List<int> remainingRerolls = new();
        private IOfferingPool activePool;
        private OfferingEncounter encounter = OfferingEncounter.Horde;
        private bool isOpen;

        public OfferingMenuPresenter(
            IOfferingMenuView view,
            ISignalBus signalBus,
            IOfferingPool pool,
            IRunHost host,
            System.Random random = null,
            Action onCloseRequested = null,
            int rerollsPerOffering = 0,
            IRewards rewards = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.pool = pool ?? throw new ArgumentNullException(nameof(pool));
            this.host = host;
            this.rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
            this.random = random ?? new System.Random();
            this.onCloseRequested = onCloseRequested;
            this.rerollsPerOffering = rerollsPerOffering < 0 ? 0 : rerollsPerOffering;
        }

        public bool IsOpen => this.isOpen;

        public int ChoiceCountOpen => this.isOpen ? this.currentChoices.Count : 0;

        public void Initialize()
        {
            this.view.OfferingChosen += this.OnOfferingChosen;
            this.view.RerollChosen += this.OnRerollChosen;
        }

        public string DescribeChoices()
        {
            if (!this.isOpen || this.currentChoices.Count == 0)
            {
                return "No offering choices open.";
            }

            var parts = new string[this.currentChoices.Count];
            for (var i = 0; i < this.currentChoices.Count; i++)
            {
                parts[i] = $"{i}:{this.currentChoices[i]?.DisplayName ?? "(null)"}";
            }

            return string.Join(" | ", parts);
        }

        public bool TryPick(int index)
        {
            if (!this.isOpen)
            {
                return false;
            }

            if (index < 0 || index >= this.currentChoices.Count)
            {
                return false;
            }

            this.OnOfferingChosen(index);
            return true;
        }

        public bool TryReroll(int index)
        {
            if (!this.isOpen)
            {
                return false;
            }

            if (index < 0 || index >= this.currentChoices.Count || index >= this.remainingRerolls.Count)
            {
                return false;
            }

            if (this.remainingRerolls[index] <= 0)
            {
                return false;
            }

            var previous = this.currentChoices[index];
            this.OnRerollChosen(index);
            return !ReferenceEquals(this.currentChoices[index], previous);
        }

        public void Dispose()
        {
            this.view.OfferingChosen -= this.OnOfferingChosen;
            this.view.RerollChosen -= this.OnRerollChosen;

            if (this.isOpen)
            {
                this.CloseChoices();
            }
        }

        public void OpenChoices(IOfferingPool poolOverride = null, OfferingEncounter encounter = OfferingEncounter.Horde)
        {
            if (this.isOpen)
            {
                return;
            }

            this.encounter = encounter;

            var drawPool = poolOverride ?? this.pool;
            var drawn = this.DrawChoices(drawPool);
            if (drawn == null || drawn.Count == 0)
            {
                var hostHint = this.host == null ? " (run host is null)" : string.Empty;
                Debug.LogWarning($"OfferingMenuPresenter: pool drew no offerings.{hostHint}");
                // Do not leave an empty pausing overlay on the stack.
                this.onCloseRequested?.Invoke();
                return;
            }

            this.activePool = drawPool;
            this.currentChoices.Clear();
            this.rejected.Clear();
            this.remainingRerolls.Clear();
            var presentations = new OfferingPresentation[drawn.Count];
            var rerollAvailable = new bool[drawn.Count];
            for (var i = 0; i < drawn.Count; i++)
            {
                var offering = drawn[i];
                this.currentChoices.Add(offering);
                this.remainingRerolls.Add(this.rerollsPerOffering);
                presentations[i] = ToPresentation(offering);
                rerollAvailable[i] = this.rerollsPerOffering > 0;
            }

            this.isOpen = true;
            this.view.Show(presentations);
            this.view.SetRerollAvailable(rerollAvailable);
        }

        public void CloseChoices()
        {
            if (!this.isOpen)
            {
                this.view.Hide();
                return;
            }

            this.isOpen = false;
            this.activePool = null;
            this.currentChoices.Clear();
            this.rejected.Clear();
            this.remainingRerolls.Clear();
            this.view.Hide();
        }

        private void OnRerollChosen(int index)
        {
            if (!this.isOpen || this.activePool == null)
            {
                return;
            }

            if (index < 0 || index >= this.currentChoices.Count || index >= this.remainingRerolls.Count)
            {
                return;
            }

            if (this.remainingRerolls[index] <= 0)
            {
                return;
            }

            var exclude = new HashSet<OfferingChoice>();
            for (var i = 0; i < this.currentChoices.Count; i++)
            {
                if (this.currentChoices[i] != null)
                {
                    exclude.Add(this.currentChoices[i]);
                }
            }

            for (var i = 0; i < this.rejected.Count; i++)
            {
                if (this.rejected[i] != null)
                {
                    exclude.Add(this.rejected[i]);
                }
            }

            var drawn = this.activePool.Draw(1, this.host, this.random, exclude);
            if (drawn == null || drawn.Count == 0 || drawn[0] == null || ContainsAsset(exclude, drawn[0]))
            {
                return;
            }

            var previous = this.currentChoices[index];
            if (previous != null)
            {
                this.rejected.Add(previous);
            }

            this.currentChoices[index] = drawn[0];
            this.remainingRerolls[index]--;
            this.view.ReplaceCard(index, ToPresentation(drawn[0]), this.remainingRerolls[index] > 0);
        }

        private IReadOnlyList<OfferingChoice> DrawChoices(IOfferingPool drawPool)
        {
            if (drawPool is CompositeOfferingPool composite && this.host != null)
            {
                this.host.TryGet<IDraftSympathy>(out var sympathy);
                this.host.TryGet<IOfferingPity>(out var pity);
                var stamped = this.StampRanks(composite.CollectCandidates(this.host));
                return OfferingDeal.Draw(
                    stamped,
                    this.encounter,
                    sympathy,
                    pity,
                    ChoiceCount,
                    this.random);
            }

            return drawPool.Draw(ChoiceCount, this.host, this.random);
        }

        private List<OfferingChoice> StampRanks(List<OfferingChoice> candidates)
        {
            var stamped = new List<OfferingChoice>(candidates.Count);
            for (var i = 0; i < candidates.Count; i++)
            {
                var choice = candidates[i];
                if (choice == null || !choice.IsBoon)
                {
                    stamped.Add(choice);
                    continue;
                }

                stamped.Add(OfferingChoice.FromBoon(choice.Boon, this.NextRank(choice.Boon)));
            }

            return stamped;
        }

        private int NextRank(IBoon boon)
        {
            var count = BoonOfferRules.StackCount(this.host, boon);
            if (count < 1
                && boon is RelicDefinition relic
                && this.host.TryGet<IRelicInventory>(out var inventory)
                && inventory.Owns(relic))
            {
                count = 1;
            }

            return count + 1;
        }

        private static bool ContainsAsset(IReadOnlyCollection<OfferingChoice> exclude, OfferingChoice choice)
        {
            foreach (var item in exclude)
            {
                if (item != null && ReferenceEquals(item.Asset, choice.Asset))
                {
                    return true;
                }
            }

            return false;
        }

        private static OfferingPresentation ToPresentation(OfferingChoice offering)
        {
            var boon = offering != null && offering.IsBoon ? offering.Boon : null;
            var rank = offering != null ? offering.OfferRank : 0;
            return new OfferingPresentation
            {
                Title = offering != null ? offering.DisplayName : string.Empty,
                Description = offering != null ? offering.Description : string.Empty,
                Icon = offering != null ? offering.Icon : null,
                ShowRarity = boon != null,
                Rarity = boon != null ? boon.Rarity : BoonRarity.Common,
                Rank = rank < 1 ? 1 : rank,
                RankCap = boon != null ? boon.RankCap : 0,
            };
        }

        private void OnOfferingChosen(int index)
        {
            if (!this.isOpen)
            {
                return;
            }

            if (index < 0 || index >= this.currentChoices.Count)
            {
                return;
            }

            var offering = this.currentChoices[index];
            this.NoteEpicPasses(offering);
            this.rewards.Grant(offering, this.host, RunChoiceSource.Offering, this.signalBus);

            this.signalBus.Publish(new OfferingResolvedSignal
            {
                GrantedBoon = offering != null && offering.IsBoon,
            });
            this.CloseChoices();
            this.onCloseRequested?.Invoke();
        }

        private void NoteEpicPasses(OfferingChoice chosen)
        {
            if (this.host == null || !this.host.TryGet<IOfferingPity>(out var pity))
            {
                return;
            }

            for (var i = 0; i < this.currentChoices.Count; i++)
            {
                var choice = this.currentChoices[i];
                if (choice == null || !choice.IsBoon || choice.Boon.Rarity != BoonRarity.Epic)
                {
                    continue;
                }

                pity.NoteEpic(BoonIds.Of(choice.Boon), ReferenceEquals(choice, chosen));
            }
        }
    }
}
