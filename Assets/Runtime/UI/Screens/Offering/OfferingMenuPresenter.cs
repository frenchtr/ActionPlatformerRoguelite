using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public class OfferingMenuPresenter
    {
        public const int ChoiceCount = 3;

        private readonly IOfferingMenuView view;
        private readonly ISignalBus signalBus;
        private readonly IOfferingPool pool;
        private readonly IOfferingHost host;
        private readonly System.Random random;
        private readonly Action onCloseRequested;
        private readonly Action onBackRequested;
        private readonly int rerollsPerOffering;

        private readonly List<IOffering> currentChoices = new();
        private readonly List<IOffering> rejected = new();
        private readonly List<int> remainingRerolls = new();
        private IOfferingPool activePool;
        private bool isOpen;
        private bool allowBack;

        public OfferingMenuPresenter(
            IOfferingMenuView view,
            ISignalBus signalBus,
            IOfferingPool pool,
            IOfferingHost host,
            System.Random random = null,
            Action onCloseRequested = null,
            int rerollsPerOffering = 0,
            Action onBackRequested = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.pool = pool ?? throw new ArgumentNullException(nameof(pool));
            this.host = host;
            this.random = random ?? new System.Random();
            this.onCloseRequested = onCloseRequested;
            this.onBackRequested = onBackRequested;
            this.rerollsPerOffering = rerollsPerOffering < 0 ? 0 : rerollsPerOffering;
        }

        public bool IsOpen => this.isOpen;

        public int ChoiceCountOpen => this.isOpen ? this.currentChoices.Count : 0;

        public void Initialize()
        {
            this.view.OfferingChosen += this.OnOfferingChosen;
            this.view.RerollChosen += this.OnRerollChosen;
            this.view.BackChosen += this.OnBackChosen;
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

        public void Dispose()
        {
            this.view.OfferingChosen -= this.OnOfferingChosen;
            this.view.RerollChosen -= this.OnRerollChosen;
            this.view.BackChosen -= this.OnBackChosen;

            if (this.isOpen)
            {
                this.CloseChoices();
            }
        }

        public void OpenChoices(IOfferingPool poolOverride = null, bool allowBack = false)
        {
            if (this.isOpen)
            {
                return;
            }

            var drawPool = poolOverride ?? this.pool;
            var drawn = this.DrawChoices(drawPool);
            if (drawn == null || drawn.Count == 0)
            {
                var hostHint = this.host == null ? " (offering host is null)" : string.Empty;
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
            this.allowBack = allowBack;
            this.view.SetBackAvailable(allowBack);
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
            this.allowBack = false;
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

            var exclude = new HashSet<IOffering>();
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
            if (drawn == null || drawn.Count == 0 || drawn[0] == null || exclude.Contains(drawn[0]))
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

        private IReadOnlyList<IOffering> DrawChoices(IOfferingPool drawPool)
        {
            if (drawPool is CompositeOfferingPool composite
                && this.host != null
                && this.host.TryGet<IDraftSympathy>(out var sympathy)
                && sympathy.IsArmed)
            {
                var candidates = composite.CollectCandidates(this.host);
                if (DraftLean.TryDraw(
                        candidates,
                        sympathy.LeanToward,
                        sympathy.Drop,
                        ChoiceCount,
                        this.random,
                        out var leaned))
                {
                    sympathy.Disarm();
                    return leaned;
                }
            }

            return drawPool.Draw(ChoiceCount, this.host, this.random);
        }

        private static OfferingPresentation ToPresentation(IOffering offering)
        {
            return new OfferingPresentation
            {
                Title = offering != null ? offering.DisplayName : string.Empty,
                Description = offering != null ? offering.Description : string.Empty,
                Icon = offering != null ? offering.Icon : null,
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
            OfferingGrant.ApplyAsRoomReward(offering, this.host, this.signalBus);
            this.CloseChoices();
            this.onCloseRequested?.Invoke();
        }

        private void OnBackChosen()
        {
            if (!this.isOpen || !this.allowBack)
            {
                return;
            }

            this.CloseChoices();
            this.onBackRequested?.Invoke();
        }
    }
}
