using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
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
        private readonly IOfferingsDraw draw;
        private readonly System.Random random;
        private readonly Action onCloseRequested;
        private readonly int rerollsPerOffering;

        private readonly List<OfferingChoice> currentChoices = new();
        private readonly List<OfferingChoice> rejected = new();
        private readonly List<int> remainingRerolls = new();
        private IOfferingPool activePool;
        private OfferingDrawResult currentHand;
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
            IRewards rewards = null,
            IOfferingsDraw draw = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.pool = pool ?? throw new ArgumentNullException(nameof(pool));
            this.host = host;
            this.rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
            this.draw = draw ?? new OfferingsDrawService();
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
            var result = this.draw.Draw(new OfferingDrawRequest
            {
                Pool = drawPool,
                Host = this.host,
                Encounter = this.encounter,
                Count = ChoiceCount,
                Random = this.random,
            });
            var drawn = result.Choices;
            if (drawn == null || drawn.Count == 0)
            {
                var hostHint = this.host == null ? " (run host is null)" : string.Empty;
                Debug.LogWarning($"OfferingMenuPresenter: pool drew no offerings.{hostHint}");
                // Do not leave an empty pausing overlay on the stack.
                this.onCloseRequested?.Invoke();
                return;
            }

            this.activePool = drawPool;
            this.currentHand = result;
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
            this.currentHand = null;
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

            var result = this.draw.Draw(new OfferingDrawRequest
            {
                Pool = this.activePool,
                Host = this.host,
                Encounter = this.encounter,
                Count = 1,
                Exclude = exclude,
                Random = this.random,
            });
            var drawn = result.Choices;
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
            this.ReplaceHandChoice(index, drawn[0], result.PityChanges);
            this.remainingRerolls[index]--;
            this.view.ReplaceCard(index, ToPresentation(drawn[0]), this.remainingRerolls[index] > 0);
        }

        private void ReplaceHandChoice(
            int index,
            OfferingChoice replacement,
            IReadOnlyList<OfferingPityChange> pityChanges)
        {
            var choices = new OfferingChoice[this.currentChoices.Count];
            for (var i = 0; i < choices.Length; i++)
            {
                choices[i] = this.currentChoices[i];
            }

            if (index >= 0 && index < choices.Length)
            {
                choices[index] = replacement;
            }

            var changes = this.currentHand != null ? this.currentHand.PityChanges : null;
            if (pityChanges != null && pityChanges.Count > 0)
            {
                var merged = new List<OfferingPityChange>();
                if (changes != null)
                {
                    merged.AddRange(changes);
                }

                merged.AddRange(pityChanges);
                changes = merged;
            }

            this.currentHand = new OfferingDrawResult(choices, changes);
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

        private OfferingPresentation ToPresentation(OfferingChoice offering)
        {
            var boon = offering != null && offering.IsBoon ? offering.Boon : null;
            var rank = offering != null ? offering.OfferRank : 0;
            var view = BoonViews.ForChoice(offering, this.host);
            return new OfferingPresentation
            {
                Title = view.DisplayName,
                Description = view.Description,
                Icon = view.Icon,
                ShowRarity = boon != null,
                Rarity = boon != null ? boon.Rarity : BoonRarity.Common,
                Rank = rank < 1 ? 1 : rank,
                RankCap = boon != null ? boon.RankCap : 0,
                Tooltip = BoonViews.Breakdown(offering, this.host),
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
            this.draw.RecordChoice(this.currentHand, offering, this.host);
            this.rewards.Grant(offering, this.host, RunChoiceSource.Offering, this.signalBus);

            this.signalBus.Publish(new OfferingResolvedSignal
            {
                GrantedBoon = offering != null && offering.IsBoon,
            });
            this.CloseChoices();
            this.onCloseRequested?.Invoke();
        }
    }
}
