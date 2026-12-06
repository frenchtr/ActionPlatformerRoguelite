using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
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

        private IReadOnlyList<IOffering> currentChoices = Array.Empty<IOffering>();
        private bool isOpen;

        public OfferingMenuPresenter(
            IOfferingMenuView view,
            ISignalBus signalBus,
            IOfferingPool pool,
            IOfferingHost host,
            System.Random random = null,
            Action onCloseRequested = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.pool = pool ?? throw new ArgumentNullException(nameof(pool));
            this.host = host;
            this.random = random ?? new System.Random();
            this.onCloseRequested = onCloseRequested;
        }

        public bool IsOpen => this.isOpen;

        public int ChoiceCountOpen => this.isOpen ? this.currentChoices.Count : 0;

        public void Initialize()
        {
            this.view.OfferingChosen += this.OnOfferingChosen;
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

            if (this.isOpen)
            {
                this.CloseChoices();
            }
        }

        public void OpenChoices(IOfferingPool poolOverride = null)
        {
            if (this.isOpen)
            {
                return;
            }

            var drawPool = poolOverride ?? this.pool;
            this.currentChoices = drawPool.Draw(ChoiceCount, this.host, this.random);
            if (this.currentChoices.Count == 0)
            {
                var hostHint = this.host == null ? " (offering host is null)" : string.Empty;
                Debug.LogWarning($"OfferingMenuPresenter: pool drew no offerings.{hostHint}");
                // Do not leave an empty pausing overlay on the stack.
                this.onCloseRequested?.Invoke();
                return;
            }

            var presentations = new OfferingPresentation[this.currentChoices.Count];
            for (var i = 0; i < this.currentChoices.Count; i++)
            {
                var offering = this.currentChoices[i];
                presentations[i] = new OfferingPresentation
                {
                    Title = offering.DisplayName,
                    Description = offering.Description,
                    Icon = offering.Icon,
                };
            }

            this.isOpen = true;
            this.view.Show(presentations);
        }

        public void CloseChoices()
        {
            if (!this.isOpen)
            {
                this.view.Hide();
                return;
            }

            this.isOpen = false;
            this.currentChoices = Array.Empty<IOffering>();
            this.view.Hide();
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
            offering.Apply(this.host);
            this.signalBus.Publish(new OfferingTakenSignal
            {
                DisplayName = offering.DisplayName,
                Description = offering.Description,
                Icon = offering.Icon,
                Source = RunChoiceSource.Offering,
            });
            this.CloseChoices();
            this.onCloseRequested?.Invoke();
        }
    }
}
