using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public class ExperienceBarPresenter
    {
        private readonly IExperienceBarView view;
        private readonly ISignalBus signalBus;
        private readonly IHasExperience entity;
        private readonly IXpOrbFlight flight;
        private readonly int maxInFlight;
        private readonly Queue<Grant> queue = new();
        private Grant pendingLevelUp;
        private int inFlightOrbs;
        private int session;

        public ExperienceBarPresenter(
            IExperienceBarView view,
            ISignalBus signalBus,
            IHasExperience entity,
            IXpOrbFlight flight = null,
            int maxInFlight = XpOrbLedger.MaxInFlight)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.entity = entity;
            this.flight = flight;
            this.maxInFlight = Mathf.Max(1, maxInFlight);
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<ExperienceResetSignal>(this.OnExperienceReset);
            this.signalBus.Subscribe<ExperienceGainedSignal>(this.OnExperienceGained);
            this.signalBus.Subscribe<LevelUpSignal>(this.OnLevelUp);
        }

        public void Dispose()
        {
            this.session++;
            this.pendingLevelUp = null;
            this.queue.Clear();
            this.inFlightOrbs = 0;
            this.flight?.CancelAll();
            this.signalBus.Unsubscribe<ExperienceResetSignal>(this.OnExperienceReset);
            this.signalBus.Unsubscribe<ExperienceGainedSignal>(this.OnExperienceGained);
            this.signalBus.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
        }

        private void OnExperienceReset(ExperienceResetSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.session++;
            this.pendingLevelUp = null;
            this.queue.Clear();
            this.inFlightOrbs = 0;
            this.flight?.CancelAll();
            this.view.SetLevel(signal.Target.Experience.Level);
            this.view.SetTo(0f);
        }

        private void OnExperienceGained(ExperienceGainedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var experience = signal.Target.Experience;
            var percentage = experience.GetPercentage();
            var holdTrail = this.HoldTrailAtFull;
            var grant = new Grant
            {
                Amount = signal.Amount,
                Required = experience.Required.Value,
                Origin = signal.Origin,
                Percentage = percentage,
                TrailReserved = !holdTrail,
            };
            if (!holdTrail)
            {
                this.view.ReserveGain(percentage >= 1f ? 1f : percentage);
            }

            if (percentage >= 1f)
            {
                this.pendingLevelUp = grant;
                return;
            }

            this.Begin(grant);
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var percentage = signal.Target.Experience.GetPercentage();
            if (this.pendingLevelUp == null)
            {
                this.view.SetLevel(signal.NewLevel);
                this.view.AnimateLevelUp(percentage);
                return;
            }

            this.pendingLevelUp.FullFills++;
            this.pendingLevelUp.Level = signal.NewLevel;
            this.pendingLevelUp.Percentage = Mathf.Clamp01(percentage);
            if (percentage < 1f)
            {
                var grant = this.pendingLevelUp;
                this.pendingLevelUp = null;
                this.Begin(grant);
            }
        }

        private bool HoldTrailAtFull
        {
            get
            {
                if (this.pendingLevelUp != null || this.view.IsCelebratingLevelUp)
                {
                    return true;
                }

                foreach (var grant in this.queue)
                {
                    if (grant.FullFills > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private void Begin(Grant grant)
        {
            this.queue.Enqueue(grant);
            var count = this.flight == null || grant.Origin == null
                ? 0
                : XpOrbLedger.SpawnCount(grant.Amount, grant.Required, this.inFlightOrbs, this.maxInFlight);

            if (count <= 0)
            {
                if (grant.Origin != null && this.inFlightOrbs > 0 && this.flight != null)
                {
                    this.flight.EmphasizeOne();
                }

                this.MarkReady(grant);
                return;
            }

            var session = this.session;
            this.inFlightOrbs += count;
            var accepted = this.flight.TryLaunch(
                grant.Origin.Value,
                count,
                XpOrbLedger.Scale(grant.Amount, grant.Required),
                () => this.OnFirstArrived(grant, session),
                () => this.OnOrbFinished(session));

            if (!accepted)
            {
                this.inFlightOrbs = Mathf.Max(0, this.inFlightOrbs - count);
                this.MarkReady(grant);
            }
        }

        private void OnFirstArrived(Grant grant, int capturedSession)
        {
            if (capturedSession != this.session)
            {
                return;
            }

            this.MarkReady(grant);
        }

        private void OnOrbFinished(int capturedSession)
        {
            if (capturedSession != this.session)
            {
                return;
            }

            this.inFlightOrbs = Mathf.Max(0, this.inFlightOrbs - 1);
        }

        private void MarkReady(Grant grant)
        {
            if (grant.Ready)
            {
                return;
            }

            grant.Ready = true;
            while (this.queue.Count > 0 && this.queue.Peek().Ready)
            {
                this.Release(this.queue.Dequeue());
            }
        }

        private void Release(Grant grant)
        {
            if (grant.FullFills > 0)
            {
                this.view.SetLevel(grant.Level);
                for (var i = 0; i < grant.FullFills; i++)
                {
                    this.view.AnimateLevelUp(grant.Percentage);
                }

                return;
            }

            if (!grant.TrailReserved && !this.view.IsCelebratingLevelUp)
            {
                this.view.ReserveGain(grant.Percentage);
                grant.TrailReserved = true;
            }

            this.view.ReleaseFill(grant.Percentage);
        }

        private sealed class Grant
        {
            public float Amount { get; init; }
            public float Required { get; init; }
            public Vector3? Origin { get; init; }
            public float Percentage { get; set; }
            public int FullFills { get; set; }
            public int Level { get; set; }
            public bool Ready { get; set; }
            public bool TrailReserved { get; set; }
        }
    }
}
