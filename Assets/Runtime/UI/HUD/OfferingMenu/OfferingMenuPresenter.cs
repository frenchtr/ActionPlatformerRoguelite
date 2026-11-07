using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.OfferingMenu
{
    public class OfferingMenuPresenter
    {
        public const int ChoiceCount = 3;

        private readonly IOfferingMenuView view;
        private readonly ISignalBus signalBus;
        private readonly OfferingPool pool;
        private readonly IHasHealth recipient;
        private readonly System.Random random;

        private IReadOnlyList<IOffering> currentChoices = Array.Empty<IOffering>();
        private float timeScaleBeforeOpen = 1f;
        private bool isOpen;

        public OfferingMenuPresenter(
            IOfferingMenuView view,
            ISignalBus signalBus,
            OfferingPool pool,
            IHasHealth recipient,
            System.Random random = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.pool = pool ?? throw new ArgumentNullException(nameof(pool));
            this.recipient = recipient;
            this.random = random ?? new System.Random();
        }

        public bool IsOpen => this.isOpen;

        public void Initialize()
        {
            this.view.OfferingChosen += this.OnOfferingChosen;

            // Level-up seam: subscribe to LevelUpSignal here when that system exists.
            // this.signalBus.Subscribe<LevelUpSignal>(this.OnLevelUp);
            _ = this.signalBus;
        }

        public void Dispose()
        {
            this.view.OfferingChosen -= this.OnOfferingChosen;

            // Level-up seam: unsubscribe when LevelUpSignal exists.
            // this.signalBus.Unsubscribe<LevelUpSignal>(this.OnLevelUp);

            if (this.isOpen)
            {
                this.CloseWithoutApplying();
            }
        }

        public void Open()
        {
            if (this.isOpen)
            {
                return;
            }

            this.currentChoices = this.pool.Draw(ChoiceCount, this.random);
            if (this.currentChoices.Count == 0)
            {
                Debug.LogWarning("OfferingMenuPresenter: pool drew no offerings.");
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

            this.timeScaleBeforeOpen = Time.timeScale;
            Time.timeScale = 0f;
            this.isOpen = true;
            this.view.Show(presentations);
        }

        // Level-up seam handler — wire when LevelUpSignal is implemented.
        // private void OnLevelUp(LevelUpSignal signal) => this.Open();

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
            offering.Apply(this.recipient);
            this.CloseWithoutApplying();
        }

        private void CloseWithoutApplying()
        {
            this.isOpen = false;
            this.currentChoices = Array.Empty<IOffering>();
            this.view.Hide();
            Time.timeScale = this.timeScaleBeforeOpen;
        }
    }
}
